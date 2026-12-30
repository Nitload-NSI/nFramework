# Technical Documentation

## Memory

- [L4](memory/L4.md) covers cache lines, address prediction, mapping, and handle lifetime.
- [TLSF](memory/TLSF.md) covers the arena allocator, allocation API, coalescing, and benchmark workload.

## Matrix Runtime

- [Scheduling conventions](matrix/OperatorAxes.md) cover prediction and operand maps for [FMA](matrix/operators/FMA.md), [streaming operations](matrix/operators/Streaming.md) and [transpose](matrix/operators/Transpose.md).
- [Matrix runtime TODO](matrix/TODO.md) tracks context loading, operation lifecycle and native packing rules.
- [Implementation walkthrough](matrix/MatrixRuntime.svg) follows the source-level runtime and marks unfinished handoffs.
- [Logical design](matrix/MatrixRuntimeDesign.svg) follows the target execution flow and lists proposed extension points for custom operators.
- [Operator and native kernel coverage](matrix/OperatorCoverage.md) tracks the BLAS and basic arithmetic requirements against the existing C prototypes.
- [Nitload.Mathematics](../src/Nitload.Mathematics/README.md) introduces the managed matrix API and source layout.

## SIMD

- [SIMDID and its x86-64 profile](simd/SIMDID.x86.md) defines capability encoding, detection, matching, and serialization.

## User Interface

- [VSS architecture](vss/VSS_Arch.md) explains state ownership, view lifetime, and how commands and snapshots flow.
- [VSS design](vss/VSS_Design.md) describes the proposed prototype, acceptance scenario, and verification cases.

Use the [source project index](../src/README.md) for project-specific build and source notes.
