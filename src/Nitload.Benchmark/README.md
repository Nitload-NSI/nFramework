# Nitload.Benchmark

BenchmarkDotNet workloads for the [TLSF allocator](../../doc/memory/TLSF.md) and the L4 Swiss table's x86-64 lookup and update paths. Run from the repository root with filters to select the workload.

```powershell
dotnet run --project src/Nitload.Benchmark/Nitload.Benchmark.csproj -c Release -- --filter '*TlsfAllocatorBench*'
dotnet run --project src/Nitload.Benchmark/Nitload.Benchmark.csproj -c Release -- --filter '*SwissX86Bench*'
```

Use `--disasm-swiss` in place of the filter arguments to select the dedicated Swiss lookup disassembly workload.
