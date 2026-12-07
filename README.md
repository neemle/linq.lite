# Linq.Lite P0 laboratory

This is an incomplete experiment, not a library or a reliable Strict compiler. See [the report](docs/p0-report.md) for reproduction, measured results, and blockers. The original specification is `Linq.Lite-Specification.md`.

Licensed under the [MIT License](LICENSE).

The newest measurements of the library against plain System.Linq (NativeAOT, speed, allocations, instructions) are published at <https://github.com/neemle/linq.lite/blob/benchmarks/latest.md> after every push to `main`; method and noise note in [docs/benchmarks.md](docs/benchmarks.md).

## Limitations

The concrete type of a deferred query that escapes a method is not guaranteed to match the internal .NET iterator type; interfaces and behaviour are the same. See [docs/limitations.md](docs/limitations.md).
