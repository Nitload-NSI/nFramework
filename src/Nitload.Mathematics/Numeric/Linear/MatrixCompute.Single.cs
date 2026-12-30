// -----------------------------------------------------------------------------
// file="MatrixCompute.Single"
// Project: ['.] nFramework
// Copyright (c) Nitload.
// SPDX-License-Identifier: MIT
// -----------------------------------------------------------------------------

using Nitload.Mathematics.Numeric.Linear;
using Nitload.Mathematics.Numeric.Runtime;
using System;
using System.Runtime.CompilerServices;

namespace Nitload.Mathematics.Numeric
{
    public static unsafe partial class MatrixCompute
    {

        public static void Add(
                           Matrix<float> left,
                           Matrix<float> right,
                           Matrix<float> ans
        )
        {
            ArgumentNullException.ThrowIfNull(left, nameof(left));
            ArgumentNullException.ThrowIfNull(right, nameof(right));
            ArgumentNullException.ThrowIfNull(ans, nameof(ans));
            if ((left.ColumnLength != right.ColumnLength) ||
                (left.RowLength != right.RowLength) ||
                (left.ColumnLength != ans.ColumnLength) ||
                (left.RowLength != ans.RowLength)) {
                throw new MatrixDimensionMismatchException<float>(
                    left, right, ans
                    );
            }

            left.Storage.PinMemory();
            int pinned = 1;
            try
            {
                right.Storage.PinMemory();
                pinned++;
                ans.Storage.PinMemory();
                pinned++;
                if (!TryAddDense(left, right, ans)) {
                    AddElements(left, right, ans);
                }
            }
            finally
            {
                if (pinned == 3) {
                    ans.Storage.ReleaseMemoryPin();
                }
                if (pinned >= 2) {
                    right.Storage.ReleaseMemoryPin();
                }
                left.Storage.ReleaseMemoryPin();
            }
        }

        private static bool TryAddDense(Matrix<float> left, Matrix<float> right, Matrix<float> ans)
        {
            if (left.Layout != MatrixLayout.DenseRectangle || right.Layout != MatrixLayout.DenseRectangle ||
                ans.Layout != MatrixLayout.DenseRectangle || left.KernelCount == 0) {
                return false;
            }

            ulong a = (ulong)Unsafe.AsPointer(ref left.Storage.First);
            ulong b = (ulong)Unsafe.AsPointer(ref right.Storage.First);
            ulong c = (ulong)Unsafe.AsPointer(ref ans.Storage.First);
            ulong count = (ulong)left.KernelCount;
            uint size = (uint)MatrixKernel<float>.Size;
            ulong bytes = checked(count * size);
            // The native output is restrict-qualified and SIMD loads require aligned buffers.
            if (ulong.Max(a, c) - ulong.Min(a, c) < bytes || ulong.Max(b, c) - ulong.Min(b, c) < bytes ||
                ((a | b | c) & (ulong)(NumericalModule.DefaultSIMDAlignment - 1)) != 0) {
                return false;
            }

            MatrixSimdInstruction add = new((uint)MatrixIntrinsicHandle.Add);
            MatrixSimdInstruction flow = new(0);
            MatrixSimdInstruction none = MatrixSimdInstruction.None;
            MatrixComputeContext context = NumericalModule.GlobalContext;
            MatrixComputeProc compute = context.GetMultiKernelMatrixComputeHandle(add);
            if (compute == null || context.GetMultiKernelMatrixAlignHandle(flow) == null) {
                return false;
            }

            MatrixOperator operation = new(add);
            operation.AppendAxis(count, 256);
            operation.Bind(new(a, size), flow, none, none);
            operation.Bind(new(b, size), flow, none, none);
            operation.Bind(new(c, size), flow, none, none);

            MatrixParallelScheduler scheduler = new(operation);
            // A worker can use a wider ISA than the common context.
            bool allowPool = ((a | b | c) & 63) == 0 && operation.BatchCount > 1;
            if (!MatrixParallel.PublishMission(scheduler, allowPool))
            {
                SimdContextSlot slot = SimdContext<MatrixComputeContext>.Slot;
                slot.Buffer = &context;
                scheduler.InitAlignment(new ReadOnlySpan<SimdContextSlot>(in slot));
                SequentialOperation(scheduler, compute);
            }
            return true;
        }

        private static void AddElements(Matrix<float> left, Matrix<float> right, Matrix<float> ans)
        {
            for (int x = 0; x < ans.RowLength; x++)
            {
                for (int y = 0; y < ans.ColumnLength; y++) {
                    ans[x, y] = left[x, y] + right[x, y];
                }
            }
        }

    }
}
