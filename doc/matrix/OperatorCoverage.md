# Matrix Operator and Native Kernel Coverage

Source audit of the native kernels at `a32ccf74`. The baseline combines classic Netlib BLAS Levels 1–3 with basic matrix arithmetic. BLAS precision prefixes are `S` for real binary32, `D` for real binary64, `C` for complex binary32, and `Z` for complex binary64. The real `S/D` implementation is a useful first milestone. Full baseline coverage includes `C/Z` and the applicable mixed-precision routines. [Netlib BLAS](https://netlib.org/blas/) · [Quick reference](https://netlib.org/lapack/lug/node145.html) · [Reference BLAS source list](https://github.com/Reference-LAPACK/lapack/blob/master/BLAS/SRC/CMakeLists.txt)

| Status | Meaning |
| --- | --- |
| **Prototype** | A C function body performs the main arithmetic on a block or panel. |
| **Partial** | A narrower helper exists for the operation. |
| **Missing** | The source has no dedicated C function body for the operation. Any reuse listed is a possible implementation route. |

The statuses describe source coverage. Registration, managed/native ABI compatibility, and numerical validation are separate checks. Managed multi-kernel compute takes three pointers to four-entry arrays (operand addresses, axis widths in kernels, axis batch counts) and an `M256*` pointing to a read-only 32-byte scalar block. Native code must not assume 32-byte alignment. The C header declares the same four pointers, but the built-in compute lookup remains guarded while kernel bodies migrate. Pack receives the source, destination and a pointer to the slot's rectangle (columns, rows and source stride in kernels). Passing the rectangle does not imply every native pack kernel uses it yet. Public `MatrixCompute.Add` for `float` currently runs as a managed loop. [Managed signatures](../../src/Nitload.Mathematics/Numeric/Runtime/MatrixProcAliases.cs) · [Dispatch guard](../../src/Nitload.Mathematics/Numeric/Runtime/ComputeContext.cs) · [C declarations](../../src/Nitload.Native/nfn-head/nfn_intrinsic.h#L144) · [Managed Add](../../src/Nitload.Mathematics/Numeric/Linear/MatrixCompute.Single.cs#L15)

The operator calls `MatrixCompute.Pin` and releases each successful pin with `matrix.Storage.ReleaseMemoryPin()` in `finally` after all work, including write-back. Neither `MatrixOperand` nor the scheduler owns storage. Pass `(slot, operand)` pairs and omit unused slots. The scheduler stores each operand in its assigned slot and tracks occupancy with one mask. Omitted prefetch and write-back instructions use `MatrixSimdInstruction.None` (`0xFFFFFFFF`); zero remains a valid instruction. An occupied slot without prefetch uses its source address directly. Each worker resolves compute and prefetch instructions in its own SIMD context. Write-back is described but not yet executed.

## Basic Arithmetic

The basic arithmetic scope below includes same-shape matrix operations, scalar arithmetic, and ordinary matrix multiplication. Matrix `×` means the matrix product. Use explicit names for elementwise multiplication and division. Express matrix–matrix division through an equation such as `AX = B` or `XA = B`. Triangular solves belong to BLAS and general solves belong to the LAPACK-level API. [Netlib BLAS operation guide](https://netlib.org/lapack/lug/node145.html) · [LAPACK general solve](https://www.netlib.org/lapack/explore-html/d8/da6/group__gesv.html)

| Operation | Native status | Work required |
| --- | --- | --- |
| Matrix addition `A + B` | **Prototype**, `S/D` | Integrate the block `add` kernels with slicing, edges, and output placement. [C body](../../src/Nitload.Native/nfn-src/mk.bufop.x86.c#L80) |
| Matrix subtraction `A - B` | **Prototype**, `S/D` | Integrate the block `sub` kernels with the same execution path. [C body](../../src/Nitload.Native/nfn-src/mk.bufop.x86.c#L183) |
| Scalar multiplication `A * s` | **Prototype**, `S/D` | Reuse `scalar_mul` for contiguous blocks. Define the in-place and strided vector cases for `SCAL`. [C body](../../src/Nitload.Native/nfn-src/mk.bufop.x86.c#L269) |
| Scalar addition and subtraction `A + s`, `A - s`, `s - A` | **Missing** | Add scalar broadcast variants to the elementwise path. |
| Elementwise multiplication and division | **Missing** | Add multiply and divide for corresponding elements of equally shaped operands. |
| Scalar division `A / s`, `s / A` | **Missing** | Implement division with the declared floating-point behavior for zeros, subnormals, infinities, and NaNs. Decide separately whether a reciprocal-and-multiply optimization is acceptable. |
| Matrix multiplication `A × B` | **Prototype**, `S/D` | Connect packed tile accumulation, output initialization, arbitrary dimensions, and edge handling through the GEMM path. [Multi-block FMA](../../src/Nitload.Native/nfn-src/mk.fma.x86.c#L15) · [Single-block FMA](../../src/Nitload.Native/nfn-src/sk.fma.x86.c) |

The arithmetic statuses above apply to the real kernels. Complex arithmetic support requires its own implementation. Integer matrices may define their own arithmetic policies, including division and overflow.

## BLAS Level 1 — Vector Operations

Strides, in-place behavior, reductions, and argument cases belong to the vector entry points. The fixed-width helpers can serve selected contiguous segments inside them. [Netlib Level 1 reference](https://netlib.org/lapack/lug/node145.html) · [Reference precision variants](https://github.com/Reference-LAPACK/lapack/blob/master/BLAS/SRC/CMakeLists.txt)

| Required family | Precisions or variants | Native status |
| --- | --- | --- |
| `SCAL` | `S/D/C/Z`, plus `CSSCAL/ZDSCAL` for real scaling of complex vectors | **Prototype** for real blocks via `scalar_mul`. The BLAS vector entry points remain to be implemented. |
| `AXPY` | `S/D/C/Z` | **Missing** as a dedicated kernel. Real `scalar_mul` and `add` provide a starting point for composition. |
| `COPY`, `SWAP` | `S/D/C/Z` | **Missing** as general vector operations. The packer contains a contiguous copy path. [Pack source](../../src/Nitload.Native/nfn-src/pack.fma.c#L25) |
| `DOT` | `S/D`, plus `DSDOT` and `SDSDOT` for mixed precision | **Partial** for `S`. The `dot_41` and `dot_42` helpers compute fixed four-element dot products for one or two vectors against a tile. General reduction, increments, `D`, and mixed-precision outputs are missing. [Dot helpers](../../src/Nitload.Native/nfn-src/vector_dot.c) |
| `DOTU`, `DOTC` | `C/Z` | **Missing**. Implement unconjugated and conjugated vector products. |
| `NRM2`, `ASUM`, `IAMAX` | Real and complex variants, including `SCNRM2/DZNRM2`, `SCASUM/DZASUM`, and `ISAMAX/IDAMAX/ICAMAX/IZAMAX` | **Missing**. `f32_normalize` processes a fixed vector segment and returns a transformed vector through its output. A general scalar reduction remains to be implemented. [Vector helper](../../src/Nitload.Native/nfn-src/vector.c) |
| `ROTG`, `ROT` | `SROTG/DROTG/CROTG/ZROTG`, `SROT/DROT`, and `CSROT/ZDROT` | **Missing**. Generate and apply plane rotations. [Netlib rotation routines](https://netlib.org/lapack/explore-html/d1/d45/group__rot.html) · [Rotation generation](https://netlib.org/lapack/explore-html/d7/dc5/group__rotg.html) |
| `ROTMG`, `ROTM` | `S/D` | **Missing**. Generate and apply modified plane rotations. |

## BLAS Level 2 — Matrix–Vector Operations

| Required family | Precisions | Native status |
| --- | --- | --- |
| `GEMV` | `S/D/C/Z` | **Partial** for `S) via `dot_41` and `dot_42`. Still needs general `M/N`, leading dimensions, vector increments, transpose modes, and `α/β`. [Dot helpers](../../src/Nitload.Native/nfn-src/vector_dot.c) |
| `GBMV` | `S/D/C/Z` | **Missing**. General band matrix–vector product. |
| `SYMV`, `SBMV`, `SPMV` | `S/D` | **Missing**. Symmetric full, band, and packed products. |
| `HEMV`, `HBMV`, `HPMV` | `C/Z` | **Missing**. Hermitian full, band, and packed products. |
| `TRMV`, `TBMV`, `TPMV` | `S/D/C/Z` | **Missing**. Triangular full, band, and packed products. |
| `TRSV`, `TBSV`, `TPSV` | `S/D/C/Z` | **Missing**. Triangular full, band, and packed solves with one right-hand side. |
| `GER` and `GERU/GERC` | `GER` for `S/D` and `GERU/GERC` for `C/Z` | **Missing**. General rank-1 updates. |
| `SYR`, `SPR`, `SYR2`, `SPR2` | `S/D` | **Missing**. Symmetric rank-1 and rank-2 updates for full and packed storage. |
| `HER`, `HPR`, `HER2`, `HPR2` | `C/Z` | **Missing**. Hermitian rank-1 and rank-2 updates for full and packed storage. |

The Level 2 interface includes full, band, and packed representations. An entry point may adapt those layouts to a shared kernel. Triangular routines also need the specified triangle, transpose, and unit-diagonal semantics. [Netlib Level 2 reference](https://netlib.org/lapack/lug/node145.html)

## BLAS Level 3 — Matrix–Matrix Operations

| Required family | Precisions | Native status |
| --- | --- | --- |
| `GEMM` | `S/D/C/Z` | **Prototype** for `S/D` tile accumulation `C_tile += A_panel × B_panel`. A full entry point must implement `C = α op(A) op(B) + β C` over the requested shape and layout. [FMA prototype](../../src/Nitload.Native/nfn-src/mk.fma.x86.c) |
| `SYMM` | `S/D/C/Z` | **Missing**. Symmetric matrix product. The real GEMM accumulator is a candidate for reuse once packing supplies the reflected entries. |
| `HEMM` | `C/Z` | **Missing**. Hermitian matrix product. |
| `SYRK`, `SYR2K` | `S/D/C/Z` | **Missing**. Symmetric rank-k and rank-2k updates. A shared accumulator can update tiles in the addressed triangle. |
| `HERK`, `HER2K` | `C/Z` | **Missing**. Hermitian updates with conjugation and a real diagonal. |
| `TRMM` | `S/D/C/Z` | **Missing**. Triangular matrix product. Packing and scheduling must honor side, stored triangle, transpose, unit diagonal, and in-place dependencies. |
| `TRSM` | `S/D/C/Z` | **Missing**. Triangular solve with multiple right-hand sides. A blocked implementation can use GEMM for trailing updates and a triangular solve on each diagonal block. |

For GEMM, handle `β` once per output tile even when K is split across jobs. A `β = 0` path initializes the result independently of the previous contents of C. Handle transpose, and conjugate transpose where applicable, when describing or packing operands. The native kernel interface can stay smaller than the full BLAS entry point. [Netlib Level 3 reference](https://netlib.org/lapack/lug/node145.html) · [Reference GEMM](https://www.netlib.org/lapack/explore-html/dd/d09/group__gemm_ga8cad871c590600454d22564eff4fed6b.html)

## Native Inventory and Integration Gaps

- `mk.bufop.x86.c` contains real `add`, `sub`, `scalar_mul`, and `fill` bodies for the SSE, AVX, and 512-bit variants. The loader assigns them to the `F32/F64` multi-block tables. [Block operators](../../src/Nitload.Native/nfn-src/mk.bufop.x86.c) · [Loader](../../src/Nitload.Native/nfn-src/nfn.load_intrinsic.x86.c#L42)
- `mk.transpose.x86.c` contains single-tile `float` transpose bodies for SSE, AVX, and 512-bit variants. The loader leaves the `double` transpose slots empty. Matrix-wide transpose and conjugation can also be handled by packing or views. [Transpose source](../../src/Nitload.Native/nfn-src/mk.transpose.x86.c) · [Loader](../../src/Nitload.Native/nfn-src/nfn.load_intrinsic.x86.c#L42)
- `mk.fma.x86.c` and `sk.fma.x86.c` contain `float/double` tile multiply-add bodies. The multi-block loader selects the corresponding real kernels. The `float` SSE multi-block loop currently reloads the original left and right pointers on every K iteration, so multi-block K traversal needs correction and testing. [Multi-block FMA](../../src/Nitload.Native/nfn-src/mk.fma.x86.c#L15) · [Single-block FMA](../../src/Nitload.Native/nfn-src/sk.fma.x86.c) · [Loader](../../src/Nitload.Native/nfn-src/nfn.load_intrinsic.x86.c)
- `pack.fma.c` has `float` SSE and AVX left-pack bodies using the L4 I/O signature. The right-pack bodies in that file use the matrix-task signature, while the loader requests the L4 I/O signature. I/O bodies for the requested right-pack symbols and bodies for the declared `fma_unpack` variants are missing from the native source tree. Align pack signatures, dispatch, and writeback with the new task ABI before counting GEMM as runnable. [Pack source](../../src/Nitload.Native/nfn-src/pack.fma.c) · [Native declarations](../../src/Nitload.Native/nfn-head/nfn_intrinsic.context.x86.h#L119) · [Loader](../../src/Nitload.Native/nfn-src/nfn.load_intrinsic.x86.c#L63)
- `m.solve.x86.c` contains a `float` SSE 4×4 pivoted LU trial and a tile quality helper. The loader leaves the pivot slots empty. `mk.p_scan.x86.c` also has a `k_quality` stub. These are factorization experiments. A general triangular solve still needs its own implementation. [LU prototype](../../src/Nitload.Native/nfn-src/m.solve.x86.c#L12) · [Quality stub](../../src/Nitload.Native/nfn-src/mk.p_scan.x86.c#L14) · [Loader](../../src/Nitload.Native/nfn-src/nfn.load_intrinsic.x86.c#L42)

## Implementation Milestones

1. Bring up the real elementwise path with add, subtract, scale, and fill. Add elementwise multiplication and division and the scalar arithmetic variants. Validate the new C# and C task layout together with boundary tiles and output placement.
2. Bring up `SGEMM/DGEMM` with correct packing, K traversal, and `α/β` handling. Add a general `SGEMV/DGEMV` path and real Level 1 routines. These provide coverage for short or strided views and reusable reductions.
3. Add the structured Level 2 and Level 3 variants, including Level 2 band and packed storage. Cover the classic complex variants and mixed-precision dot products. Test against the reference implementation across data types, leading dimensions, routine-specific vector strides, in-place updates, transpose and triangular options, and edge cases. [Reference BLAS test definitions](https://raw.githubusercontent.com/Reference-LAPACK/lapack/master/BLAS/TESTING/CMakeLists.txt)

If external binary compatibility is required, freeze the target CBLAS header and test its symbols, argument conventions, and layout options as an additional interface requirement. The Reference-LAPACK source list also covers `AXPBY`, `GEMMTR`, the real skew-symmetric families `SKEWSYMV/SKEWSYR2/SKEWSYMM/SKEWSYR2K`, and the complex magnitude helpers `SCABS1/DCABS1`. Those entries have no dedicated native prototypes in this audit. The complex-sine rotation helpers `CROT/ZROT` are supplied by LAPACK and likewise have no native prototypes here. [Reference CBLAS header](https://www.netlib.org/lapack/explore-html/de/da0/cblas_8h.html) · [Reference BLAS source list](https://github.com/Reference-LAPACK/lapack/blob/master/BLAS/SRC/CMakeLists.txt) · [Reference rotations](https://netlib.org/lapack/explore-html/d1/d45/group__rot.html)
