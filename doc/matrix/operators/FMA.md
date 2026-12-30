# FMA scheduling

[Shared conventions](../OperatorAxes.md) · [Compute](../../../src/Nitload.Native/nfn-src/mk.fma.x86.c) · [Pack](../../../src/Nitload.Native/nfn-src/pack.fma.c)

## Input parameters

One call accumulates into one private 4 × 4 partial kernel. For a fresh product C = A × R,
initialize C once. The current `fma_pack_ans` clears the entire allocation.
Calling it between K contributions would discard earlier results.

| Parameter | Value at compute entry | Access |
| --- | --- | --- |
| buffer[0] | Packed Left A strip for output coordinate i | Read |
| buffer[1] | Packed Right R strip for output coordinate j | Read |
| buffer[2] | Partial C strip entry (i,j,b) | Read and accumulate |
| positions[2].width | Logical K depth k in kernels before padding | Read |
| positions[0,1,3], axes, scalar_pack | Caller handles output coordinates and waves | Unused by compute |

## Axes and scheduling

| Slot | Axis | Role | Operand projection |
| --- | --- | --- | --- |
| 0 | M | Independent output coordinate i | A.major, C.major |
| 1 | N | Independent output coordinate j | R.minor, C.minor |
| 2 | K | Reduction batch b | A.minor, R.major, C.wave |
| 3 | — | Reserved | No extra wave dimension |

Let q be the total K batch count (one for an unsplit reduction). Bind K to
logical axis 2. For dense storage the operator returns offsets in kernels.
With axis offsets i, j and k, A starts at `k * M + i`, R at `j * K + k`
and C at `j * M + i`. C keeps the same address across K batches.
Reuse A across N and R across M. The caller advances the two packed input
strips for each output coordinate. Within a tile of width m, each output
kernel owns s = 1 + g × q kernel slots. Reserve the first slot for the writeback
header and g slots per batch. For local coordinates (i,j) and
zero-based K batch b, select

```
buffer[2] = tileBase + ((j * m + i) * s + 1 + b * g) * B
```

Fetch clears the entire allocation once, before header initialization.
The current compute kernel reduces lanes into the first slot of each group.
Each batch writes only its own entry, so workers can compute concurrently without locking C. Keep the
allocation live across batches. After all q writers publish completion,
one owner sums each strip in batch order and writes the valid rectangle
once. Do not infer completion from the batch index. For accumulation into
an existing C, include the original value only once at writeback.

The [native test](../../../test/SingleFile/al.fma.test.c) models pointer selection
and final reduction. The managed worker still needs this dispatch, lifetime
and writeback logic. See [L4 lifetime](../../memory/L4.WriteBack.md).

## Alignment

Only K rounds up. Set p = ceil(k / g) × g and zero-fill the extra lanes on pack.
[Native alignment](../../../src/Nitload.Native/nfn-src/al.x86.c) reads (m,n,k,reserved) for both inputs.
It rounds lane 2 for both, returning m × p kernels for A and p × n for R. C returns (m,n,s,reserved). Lane 2 uses the total K batch count even for a short final slice.

| Layout | FP32 group g | FP64 group g |
| --- | ---: | ---: |
| SSE | 1 | 1 |
| AVX2 | 2 | 1 |
| AVX-512 / AVX10 loader path | 4 | 2 |

The [loader](../../../src/Nitload.Native/nfn-src/nfn.load_intrinsic.x86.c)
registers FP32 and FP64 alignment functions for all three operands.
AVX10 shares the AVX-512 path. Each function writes four uint32 widths
and returns the entire allocation in kernels.

## Predicted blocks

Right Pack takes one column per call (n = 1). The caller advances the source
by the original K extent for each column. The table and examples below give
aggregate sizes across the n columns of an output tile.

| Slot | Source rectangle | Allocation shape | Bytes | One compute call |
| --- | --- | --- | --- | --- |
| 0 A | m × k | m strips of p | m × p × B | One strip |
| 1 R | k × n | n strips of p | p × n × B | One strip |
| 3 C | m × n | m × n strips of s | m × n × s × B | One partial kernel |

With all three prefetch instructions enabled, m = 5, n = 3, k = 11,
FP32 AVX-512 and one K batch, the tile totals **3840, 2304, 4800 bytes**, including three 768-byte Right strips.
The caller needs 15 compute calls for this tile. Each reads depth 11 with a
packed pitch of 12. The next source slice still starts after 11 logical kernels.

With the same tile and K split as 4 + 4 + 3, all three missions predict
the same C allocation of 5 × 3 × 13 × 64 = 12480 bytes. The final destination
still holds 960 bytes. The last input depth is 3 and its packed pitch is 4.
Choose a smaller tile if the C allocation exceeds the L4 line limit.
