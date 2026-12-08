# Benchmarks

There are no benchmark results or performance claims yet. The MVP is an educational tool, and its JSON persistence plus row scans are not designed for large workloads.

A future benchmark should identify the .NET SDK, machine, dataset size, warm-up method, measured operation, and repeat count. It should compare identical data and queries and be kept separate from correctness tests. Do not use the current `CREATE INDEX` metadata as evidence of index performance.
