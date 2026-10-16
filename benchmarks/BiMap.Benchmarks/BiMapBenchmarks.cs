using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;

namespace BiMap.Benchmarks;

/// <summary>
/// Compares <see cref="BiMap{TLeft, TRight}"/> with the two ways people usually hand-roll a
/// bidirectional map: a pair of plain dictionaries (fast, not thread-safe) and the same pair
/// guarded by a single <c>lock</c> (thread-safe, readers block each other).
/// Every benchmark processes <see cref="N"/> pairs, so the numbers are per batch, not per call.
/// </summary>
[MemoryDiagnoser]
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
[CategoriesColumn]
public class BiMapBenchmarks
{
    [Params(1_000, 100_000)]
    public int N;

    private int[] _ids = null!;
    private string[] _codes = null!;

    private BiMap<int, string> _biMap = null!;
    private TwoDictionaries _plain = null!;
    private LockedTwoDictionaries _locked = null!;

    [GlobalSetup]
    public void Setup()
    {
        _ids = Enumerable.Range(0, N).ToArray();
        _codes = _ids.Select(i => "CODE-" + i.ToString("D6")).ToArray();

        _biMap = new BiMap<int, string>();
        _plain = new TwoDictionaries();
        _locked = new LockedTwoDictionaries();
        for (var i = 0; i < N; i++)
        {
            _biMap.Add(_ids[i], _codes[i]);
            _plain.Add(_ids[i], _codes[i]);
            _locked.Add(_ids[i], _codes[i]);
        }
    }

    [GlobalCleanup]
    public void Cleanup() => _biMap.Dispose();

    // ---- Add: build a fresh map of N pairs ----

    [Benchmark(Baseline = true), BenchmarkCategory("Add")]
    public int Add_TwoDictionaries()
    {
        var map = new TwoDictionaries();
        for (var i = 0; i < _ids.Length; i++) map.Add(_ids[i], _codes[i]);
        return map.Count;
    }

    [Benchmark, BenchmarkCategory("Add")]
    public int Add_LockedTwoDictionaries()
    {
        var map = new LockedTwoDictionaries();
        for (var i = 0; i < _ids.Length; i++) map.Add(_ids[i], _codes[i]);
        return map.Count;
    }

    [Benchmark, BenchmarkCategory("Add")]
    public int Add_BiMap()
    {
        using var map = new BiMap<int, string>();
        for (var i = 0; i < _ids.Length; i++) map.Add(_ids[i], _codes[i]);
        return map.Count;
    }

    // ---- Lookup: left -> right for every key ----

    [Benchmark(Baseline = true), BenchmarkCategory("Lookup")]
    public int Lookup_TwoDictionaries()
    {
        var hits = 0;
        for (var i = 0; i < _ids.Length; i++)
            if (_plain.TryGetRight(_ids[i], out _)) hits++;
        return hits;
    }

    [Benchmark, BenchmarkCategory("Lookup")]
    public int Lookup_LockedTwoDictionaries()
    {
        var hits = 0;
        for (var i = 0; i < _ids.Length; i++)
            if (_locked.TryGetRight(_ids[i], out _)) hits++;
        return hits;
    }

    [Benchmark, BenchmarkCategory("Lookup")]
    public int Lookup_BiMap()
    {
        var hits = 0;
        for (var i = 0; i < _ids.Length; i++)
            if (_biMap.TryGetLeftToRight(_ids[i], out _)) hits++;
        return hits;
    }

    // ---- Reverse lookup: right -> left for every key ----

    [Benchmark(Baseline = true), BenchmarkCategory("ReverseLookup")]
    public int ReverseLookup_TwoDictionaries()
    {
        var hits = 0;
        for (var i = 0; i < _codes.Length; i++)
            if (_plain.TryGetLeft(_codes[i], out _)) hits++;
        return hits;
    }

    [Benchmark, BenchmarkCategory("ReverseLookup")]
    public int ReverseLookup_LockedTwoDictionaries()
    {
        var hits = 0;
        for (var i = 0; i < _codes.Length; i++)
            if (_locked.TryGetLeft(_codes[i], out _)) hits++;
        return hits;
    }

    [Benchmark, BenchmarkCategory("ReverseLookup")]
    public int ReverseLookup_BiMap()
    {
        var hits = 0;
        for (var i = 0; i < _codes.Length; i++)
            if (_biMap.TryGetRightToLeft(_codes[i], out _)) hits++;
        return hits;
    }

    // ---- Concurrent lookup: the same N lookups split across 8 reader threads ----
    // The plain pair is safe here only because nothing writes; it is the upper bound.

    private const int ReaderThreads = 8;

    [Benchmark(Baseline = true), BenchmarkCategory("ConcurrentLookup")]
    public int ConcurrentLookup_TwoDictionaries() =>
        ReadInParallel(i => _plain.TryGetRight(_ids[i], out _));

    [Benchmark, BenchmarkCategory("ConcurrentLookup")]
    public int ConcurrentLookup_LockedTwoDictionaries() =>
        ReadInParallel(i => _locked.TryGetRight(_ids[i], out _));

    [Benchmark, BenchmarkCategory("ConcurrentLookup")]
    public int ConcurrentLookup_BiMap() =>
        ReadInParallel(i => _biMap.TryGetLeftToRight(_ids[i], out _));

    private int ReadInParallel(Func<int, bool> lookup)
    {
        var hits = 0;
        var slice = N / ReaderThreads;
        Parallel.For(0, ReaderThreads, new ParallelOptions { MaxDegreeOfParallelism = ReaderThreads }, t =>
        {
            var local = 0;
            for (var i = t * slice; i < (t + 1) * slice; i++)
                if (lookup(i)) local++;
            Interlocked.Add(ref hits, local);
        });
        return hits;
    }

    // ---- Remove: add N pairs, then remove them all by the left key ----
    // Removal needs a full map each time, so the build cost is included; compare with "Add".

    [Benchmark(Baseline = true), BenchmarkCategory("AddThenRemove")]
    public int AddThenRemove_TwoDictionaries()
    {
        var map = new TwoDictionaries();
        for (var i = 0; i < _ids.Length; i++) map.Add(_ids[i], _codes[i]);
        for (var i = 0; i < _ids.Length; i++) map.RemoveByLeft(_ids[i]);
        return map.Count;
    }

    [Benchmark, BenchmarkCategory("AddThenRemove")]
    public int AddThenRemove_LockedTwoDictionaries()
    {
        var map = new LockedTwoDictionaries();
        for (var i = 0; i < _ids.Length; i++) map.Add(_ids[i], _codes[i]);
        for (var i = 0; i < _ids.Length; i++) map.RemoveByLeft(_ids[i]);
        return map.Count;
    }

    [Benchmark, BenchmarkCategory("AddThenRemove")]
    public int AddThenRemove_BiMap()
    {
        using var map = new BiMap<int, string>();
        for (var i = 0; i < _ids.Length; i++) map.Add(_ids[i], _codes[i]);
        for (var i = 0; i < _ids.Length; i++) map.RemoveByLeft(_ids[i]);
        return map.Count;
    }
}

/// <summary>The usual hand-rolled bidirectional map. Not thread-safe.</summary>
internal sealed class TwoDictionaries
{
    private readonly Dictionary<int, string> _leftToRight = new();
    private readonly Dictionary<string, int> _rightToLeft = new();

    public int Count => _leftToRight.Count;

    public bool Add(int left, string right)
    {
        if (_leftToRight.ContainsKey(left) || _rightToLeft.ContainsKey(right)) return false;
        _leftToRight.Add(left, right);
        _rightToLeft.Add(right, left);
        return true;
    }

    public bool RemoveByLeft(int left)
    {
        if (!_leftToRight.Remove(left, out var right)) return false;
        _rightToLeft.Remove(right);
        return true;
    }

    public bool TryGetRight(int left, out string? right) => _leftToRight.TryGetValue(left, out right);

    public bool TryGetLeft(string right, out int left) => _rightToLeft.TryGetValue(right, out left);
}

/// <summary>The same pair of dictionaries made thread-safe with one exclusive lock.</summary>
internal sealed class LockedTwoDictionaries
{
    private readonly TwoDictionaries _inner = new();
    private readonly Lock _gate = new();

    public int Count
    {
        get { lock (_gate) return _inner.Count; }
    }

    public bool Add(int left, string right)
    {
        lock (_gate) return _inner.Add(left, right);
    }

    public bool RemoveByLeft(int left)
    {
        lock (_gate) return _inner.RemoveByLeft(left);
    }

    public bool TryGetRight(int left, out string? right)
    {
        lock (_gate) return _inner.TryGetRight(left, out right);
    }

    public bool TryGetLeft(string right, out int left)
    {
        lock (_gate) return _inner.TryGetLeft(right, out left);
    }
}
