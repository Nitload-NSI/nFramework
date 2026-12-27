# Nitload.Benchmark

BenchmarkDotNet workloads for the [TLSF allocator](../../doc/memory/TLSF.md) and the L4 Swiss table's x86-64 lookup and update paths. Run from the repository root with filters to select the workload.

```powershell
dotnet run --project src/Nitload.Benchmark/Nitload.Benchmark.csproj -c Release -- --filter '*TlsfAllocatorBench*'
dotnet run --project src/Nitload.Benchmark/Nitload.Benchmark.csproj -c Release -- --filter '*SwissX86Bench*'
```

`LoadPercent` is relative to the 8,192-key working set, not the 16,384 physical slots. The three cases seed 2,048, 4,096 and 8,192 keys. Both implementations store the same metadata addresses without dereferencing them. Reads use the published buffer; updates use the inactive buffer. One remove-and-reinsert operation removes a key and restores its original value.

Use `--disasm-swiss` in place of the filter arguments to inspect raw and table-level reads and writes.
