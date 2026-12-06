# Nitload.Common

Shared infrastructure for the managed Nitload libraries. It includes native-memory management, processor and NUMA abstractions, specialized collections, threading, timing, pipelines, and state machines.

## Source layout

- [HighPerformance/Memory](HighPerformance/Memory) contains the allocators and L4 cache. See the [TLSF guide](../../doc/memory/TLSF.md) and [L4 guide](../../doc/memory/L4.md).
- [Processor abstractions](HighPerformance/ProcessorAbstraction) contain NUMA discovery and the managed SIMD types. See the [SIMDID specification](../../doc/simd/SIMDID.x86.md).
- [Collections](Collections), [Threading](Threading), [Timing](Timing), [PipeLine](PipeLine), and [State](State) provide shared runtime primitives.

Native-backed features use the [Nitload.Native library](../Nitload.Native/README.md).
