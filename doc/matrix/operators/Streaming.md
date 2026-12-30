# Streaming operator scheduling

[Shared conventions](../OperatorAxes.md) · [Native kernels](../../../src/Nitload.Native/nfn-src/mk.bufop.x86.c)

## Input parameters

Each FP32 or FP64 call processes t consecutive kernels. All occupied matrix slots
have the same shape. The output must be disjoint from the inputs.

| Operation | buffer[0] | buffer[1] | buffer[2] | scalar_pack[0] |
| --- | --- | --- | --- | --- |
| Fill | Write s | — | — | s |
| Add | Read A | Read R | Write A + R | — |
| Sub | Read A | Read R | Write A − R | — |
| ScalarMul | Read R | Write R × s | — | s |

Compute reads only `positions[0].width` for its loop bound. It ignores the batch
counts. Pass scalars through the scalar pack without allocating an operand slot.

## Axes and scheduling

| Slot | Axis | Binding |
| --- | --- | --- |
| 0 | T | Contiguous kernel run, sliced to length t on every operand's major axis |
| 1 | Row | Optional minor coordinate, one row per slice for strided rectangles |
| 2–3 | Unused | No reduction or wave required |

For dense contiguous storage, expose a flat T × 1 view with the same traversal
order for every operand. For a strided view, bind the minor axis to Row and
schedule each row separately. Passing a multirow rectangle with only its major
width would process just the first row. Runs with disjoint outputs can execute
independently. Advance all active operands by the same logical run offset.

## Alignment

Use t unchanged for every ISA. SIMD instructions operate within a kernel.
The [loader](../../../src/Nitload.Native/nfn-src/nfn.load_intrinsic.x86.c)
registers the identity alignment entry for FP32 Flow. FP64 Flow has no registered
alignment callback. Direct runs need no packing. Preserve the address alignment
required by the selected compute kernel.

## Predicted blocks

Each occupied slot projects to **t × 1**, or t × B bytes for one wave.
The table shows candidate blocks if staged. With direct addresses and
`Prefetch.None` on all operands, the predictor emits **zero records**.

| Operation | Read blocks | Written block |
| --- | --- | --- |
| Fill | None | 0 |
| Add, Sub | 0, 1 | 2 |
| ScalarMul | 0 | 1 |

For a 5 × 3 FP32 rectangle with source stride 8, use three calls of width 5.
Each run spans 320 bytes per active operand. The source starts advance by
512 bytes each row. For dense stride 5 on every operand, a flat run of 15
covers the same 960 bytes per operand in one call.
