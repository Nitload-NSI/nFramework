# Matrix operator scheduling

| Operator | Scheduling unit | Native work per call |
| --- | --- | --- |
| [FMA](operators/FMA.md) | One output tile and its K panels | Accumulate two K strips into one private partial kernel |
| [Streaming](operators/Streaming.md) | Fill, Add, Sub or ScalarMul on a contiguous run | Process the run in order |
| [Transpose](operators/Transpose.md) | One source kernel and its swapped destination | Transpose one FP32 kernel |

These pages describe the scheduling contract for the registered x86 compute kernels.
The managed operation types and end-to-end dispatch are still [in progress](TODO.md).
[Operator coverage](OperatorCoverage.md) also lists unregistered prototypes and future operations.

## Reading the tables

A kernel contains 4 × 4 elements. Write shapes as **major × minor** in kernels.
Let B be the kernel size in bytes (64 for FP32, 128 for FP64). Lowercase dimensions
denote the current slice. A source with major stride S and kernel offsets (u,v)
starts at `base + (v*S + u)*B`. Padding never changes this source address.

[Compute](../../src/Nitload.Native/nfn-head/nfn_intrinsic.std.h) takes up to four consecutive matrix pointers.
`[Ans]`, `[Right, Ans]` and `[Left, Right, Ans]` all start at `buffer[0]`. The operator defines
the logical order of `axes[4]` and `positions[4]`. The scheduler shares four 24-byte descriptors
in `axes[4]` on x64. Each stores the full length (uint64), batch count, base
stride and remainder (uint32 each). The constructor computes the remainder once.
The first `remainder` slices each receive one additional kernel. Pack reads
the storage length directly and retains the logical partition. Unbound entries are
zero except for the K batch count, which is one for unsplit FMA Ans.
Each position holds a kernel offset (uint64), zero-based batch index (uint32)
and current logical width (uint32). Four positions occupy 64 bytes.
Compute receives buffers, axes, positions and the scalar pack, in that order.
The 32-byte scalar pack is read only by operators that specify a scalar.

[Alignment](../../src/Nitload.Native/nfn-head/nfn_intrinsic.h) receives `axes`, `positions`
and separate output storage in `aligned_width`. The return value is the allocation size in kernels.
Callers must ensure that packed widths and the total kernel count fit in uint32
before calling AL. The scheduler checks the subsequent conversion to bytes.
FMA Ans includes a header and one SIMD group per K batch in each output strip.

## What the predictor emits

1. The [scheduler](../../src/Nitload.Mathematics/Numeric/Runtime/MatrixParallelScheduler.cs)
   decodes a batch with the last bound axis varying fastest. Longer slices come first
   when a length divides unevenly. Assignment order does not guarantee completion order.
2. Each [MatrixSlicer](../../src/Nitload.Mathematics/Numeric/Runtime/MatrixSlicer.cs)
   computes its source address from the original axes and current positions.
   A linear run uses the major offset alone. A two-axis slice adds the minor
   offset multiplied by the full major length, or by an explicit physical
   leading dimension for padded storage. This changes the source address only.
   The scheduler obtains capacity from AL and multiplies by
   B once. Every matrix requires an AL instruction. Use the flow AL for a
   contiguous run whose capacity equals the current width of axis 0.
3. Prediction emits one L4 address source per occupied slot with prefetch enabled,
   compacted in slot order. It carries address, byte size, pack instruction and
   description. The shapes below explain those sizes. Pack takes the source, destination, axes, positions and a null
   auxiliary pointer. The source already includes the slice offset. AL, Pack and Compute receive
   the same axes and positions. Each kernel selects the axes it needs. The dense
   FMA Left pack reads its leading dimension from `axes[0].Length`. A direct operand has no prediction record.

## Operation binding

Each [MatrixOperator](../../src/Nitload.Mathematics/Numeric/Runtime/MatrixOperator.cs)
describes one invocation. Call `AppendAxis` first, then `Bind` each slicer and
its instructions in kernel argument order. Creating the scheduler seals the
operator. Use a single full-length iteration for an unsplit dimension.

Binding appends each matrix at the next index. Workers use the same index for
operands, sources, handles and compute addresses. Prediction skips direct
operands while retaining the original operand index in the L4 description.

The first worker calls `InitAlignment` with its context slots, including the
default context at index 0. The scheduler publishes the AL entry points once
in operand order. It never retains a worker's stack buffers. L4 pauses at an
unbound scheduler until a worker finishes binding it. Prediction and consumption
use the same AL entry points. Workers resolve Pack and Compute locally, so all
workers sharing an L4 domain must agree on the packed layout.

The concrete `MatrixCompute` function calls `PinMemory()` before taking a
matrix address. `Bind` borrows that address. Pair each successful pin with
`ReleaseMemoryPin()` in a `finally` block covering configuration, execution and
final writeback. For asynchronous operations, await completion before releasing
the pins. Workers release their own temporary L4 mappings.
