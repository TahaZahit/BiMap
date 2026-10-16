```

BenchmarkDotNet v0.15.8, macOS Tahoe 26.6.2 (25G83) [Darwin 25.6.0]
Apple M3 Max, 1 CPU, 16 logical and 16 physical cores
.NET SDK 10.0.100
  [Host]     : .NET 10.0.0 (10.0.0, 10.0.25.52411), Arm64 RyuJIT armv8.0-a
  DefaultJob : .NET 10.0.0 (10.0.0, 10.0.25.52411), Arm64 RyuJIT armv8.0-a

Categories=ConcurrentLookup  

```
| Method                                 | N      | Mean         | Error       | StdDev      | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------------- |------- |-------------:|------------:|------------:|-------:|--------:|-------:|----------:|------------:|
| **ConcurrentLookup_TwoDictionaries**       | **1000**   |     **4.366 μs** |   **0.0834 μs** |   **0.0961 μs** |   **1.00** |    **0.03** | **0.3204** |   **2.66 KB** |        **1.00** |
| ConcurrentLookup_LockedTwoDictionaries | 1000   |    54.215 μs |   0.8191 μs |   0.7662 μs |  12.42 |    0.32 | 0.3662 |   3.18 KB |        1.20 |
| ConcurrentLookup_BiMap                 | 1000   |    24.415 μs |   0.1314 μs |   0.1026 μs |   5.59 |    0.12 | 0.3662 |   3.18 KB |        1.20 |
|                                        |        |              |             |             |        |         |        |           |             |
| **ConcurrentLookup_TwoDictionaries**       | **100000** |    **35.881 μs** |   **0.7121 μs** |   **0.7312 μs** |   **1.00** |    **0.03** |      **-** |   **3.17 KB** |        **1.00** |
| ConcurrentLookup_LockedTwoDictionaries | 100000 | 7,338.058 μs | 215.8783 μs | 615.9129 μs | 204.59 |   17.55 |      - |   3.26 KB |        1.03 |
| ConcurrentLookup_BiMap                 | 100000 | 2,173.098 μs |  42.8055 μs |  93.0555 μs |  60.59 |    2.83 |      - |   3.26 KB |        1.03 |
