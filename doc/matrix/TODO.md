# Matrix runtime TODO

The first milestone is a single-layout matrix multiplication path. Each fused multiply-add (FMA) call consumes two packed K strips and accumulates into one 4×4 output kernel. The scheduler selects the output coordinates M and N. Reduce SIMD lanes inside compute. Reduce independent K batch results at final writeback.

## 1. Pass local and L4-domain capabilities to context loading

**Scope.** Change the loading API and propagate both inputs. Defer compatibility kernels and their registration.

- [ ] Collect each worker's local `SIMDID` before loading its context. For each L4 domain, select the strongest packing capability supported by an actual participating worker. Keep the existing common-feature intersection separate. Combining feature bits with OR could describe a processor that no worker has.
- [ ] Update the [native declaration](../../src/Nitload.Native/nfn-head/NitloadFrameWork.h), [x86 loader](../../src/Nitload.Native/nfn-src/nfn.load_intrinsic.x86.c) and [managed import](../../src/Nitload.Mathematics/Numeric/Runtime/MatrixParallel.cs) together. Pass `(context, localSimdId, domainSimdId)` in that order. Audit the global, worker and custom context initialization paths, including [ISimdContext](../../src/Nitload.Mathematics/Numeric/Runtime/ISimdContext.cs).
- [ ] Use the local ID to constrain executable instructions. Reserve the domain ID for layout selection. Until compatible entries exist, select a common supported layout for all participating workers or reject an unsupported pairing before publishing work. Keep the compatibility field empty.

**Verify** that a uniform domain still selects its native entries. Simulate two domains with different maxima and a weaker worker in one domain. Check that no worker receives unsupported instructions or a buffer it cannot consume.

## 2. Introduce a matrix operation type

- [x] Declare [operator axes and operand maps](OperatorAxes.md) once per operation. Preserve the identity of unsliced dimensions when binding iteration axes.

- [x] Add [MatrixOperator](../../src/Nitload.Mathematics/Numeric/Runtime/MatrixOperator.cs) for one invocation. Keep matrix addresses, kernel sizes and instructions on the operator in argument order.
- [ ] In each concrete `MatrixCompute` function, call `PinMemory()` before taking addresses and pair every successful pin with `ReleaseMemoryPin()` in `finally` after the last worker and final writeback.
- [ ] Let `MatrixCompute` validate inputs, create the operation, select execution and expose its result. Keep the same lifetime across inline, single-worker asynchronous and pooled execution.
- [ ] Group Layout, per-operand Fetch, Compute and WriteBack instructions under one operation. Resolve compatible function pointers once per participating context before the mission loop. Keep the layout fixed for shared buffers.
- [ ] Keep output storage and pins alive until all contributions and final writeback complete. Define cleanup for failure and cancellation. Follow the [L4 writeback discussion](../memory/L4.WriteBack.md) for the distinction between releasing a handle and committing a result.

**Verify** that all three execution paths produce equivalent results for the same inputs. Check cleanup after success and an injected failure. A partial K contribution must update only its selected strip entry.

- [ ] Keep the C source address fixed across K batches, select the [private C entry](operators/FMA.md) after fetch, keep the allocation pinned until all writers finish and reduce each strip once at writeback.

## 3. Move packing and rounding rules into Native Layout

- [x] Register FMA alignment callbacks for Left, Right and Ans. Each returns the allocation in kernels and writes four packed widths.
- [x] Include K batch multiplicity and the writeback header in native Ans capacity. Convert kernels to bytes once with checked arithmetic in the scheduler.
- [ ] Generate layout results during operation setup. For shape-only layouts, cache the combinations of short and long axis slices. Four axes yield at most 16 combinations per fixed operation and layout. Reuse the same result for prediction and consumption.
- [x] Return [MatrixIterationAxis](../../src/Nitload.Mathematics/Numeric/Runtime/MatrixIterationAxis.cs) to logical partitioning and remainder distribution.
- [ ] Fetch reads the logical rectangle and zero-fills missing K lanes. Compute uses the agreed packed extent. WriteBack copies only valid output elements. Preserve the original source offsets when one slice needs padding.

**Verify** the following example against [Pack](../../src/Nitload.Native/nfn-src/pack.fma.c) and [Compute](../../src/Nitload.Native/nfn-src/mk.fma.x86.c). For one FP32 output kernel, K = 11, one wave and one writeback header, each input kernel occupies 64 bytes.

| Layout | K kernels per group | Packed K | Bytes per input strip | Bytes for C |
| --- | ---: | ---: | ---: | ---: |
| SSE | 1 | 11 | 704 | 128 |
| AVX | 2 | 12 | 768 | 192 |
| AVX-512 | 4 | 12 | 768 | 320 |

Extend the [packing tests](../../test/SingleFile/pack.fma.test.c) and [FMA tests](../../test/SingleFile/mk.fma.test.c) to compare predicted and written byte counts, tail zeros, split-K accumulation and untouched neighbouring output kernels. Include FP64 and uneven slices.

## Deferred work

Revisit cross-ISA compatibility kernels after uniform execution works. Measure the cost of carrying wider partial sums before moving lane reduction to WriteBack. Intermediate eviction and restoration of dirty strips remain separate L4 work.
