# Transpose scheduling

[Shared conventions](../OperatorAxes.md) · [Native kernel](../../../src/Nitload.Native/nfn-src/mk.transpose.x86.c)

## Input parameters

| Parameter | Value | Access |
| --- | --- | --- |
| buffer[0] Right | One FP32 source kernel at (i,j) | Read |
| buffer[1] Ans | One disjoint FP32 destination kernel at (j,i) | Write |
| axes, positions, scalar_pack | The caller selects both addresses | Unused by compute |

The [loader](../../../src/Nitload.Native/nfn-src/nfn.load_intrinsic.x86.c)
leaves the FP64 transpose entry null.

## Axes and scheduling

| Slot | Axis | Source | Destination | Slice length |
| --- | --- | --- | --- | --- |
| 0 | I | Major | Minor | 1 |
| 1 | J | Minor | Major | 1 |
| 2–3 | Unused | — | — | — |

Bind Right to (I,J) and Ans to (J,I). Schedule one mission per kernel pair.
For strides S and D, the kernel offsets are j × S + i and i × D + j.
The caller swaps the kernel coordinates. Compute transposes the 16 elements
inside the kernel. Disjoint output kernels are independent for out-of-place
transpose. In-place exchange needs a separate dependency strategy.

## Alignment

Both axes retain their logical widths. There is no K padding. A direct call
uses the existing kernel addresses and requires no alignment callback.

## Predicted blocks

Right and Ans each project to **1 × 1**, 64 bytes apiece. Direct slots produce
no L4 records. If both slots are staged with prefetch enabled, prediction emits
two 64-byte records in order 0, 1. A 5 × 3 input produces a 3 × 5 output in
15 calls. A larger predicted tile would require an explicit loop over its
kernel pairs before writeback.
