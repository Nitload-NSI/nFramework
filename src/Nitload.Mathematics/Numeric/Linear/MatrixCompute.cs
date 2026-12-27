// -----------------------------------------------------------------------------
// file="MatrixCompute"
// Project: ['.] nFramework
// Copyright (c) Nitload.
// SPDX-License-Identifier: MIT
// -----------------------------------------------------------------------------

using Nitload.Common.HighPerformance.Memory;
using Nitload.Common.HighPerformance.ProcessorAbstraction;
using Nitload.Common.Internal;
using Nitload.Mathematics;
using Nitload.Mathematics.Numeric.Runtime;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace Nitload.Mathematics.Numeric.Linear
{
    public static unsafe partial class MatrixCompute
    {

        /// <summary>
        ///   The operator must call matrix.Storage.ReleaseMemoryPin() in a finally block
        ///   after the last use of the returned slicer, including write-back.
        /// </summary>
        internal static MatrixSlicer Pin<T>(
                                     Matrix<T> matrix,
                                     sbyte major,
                                     sbyte minor,
                                     sbyte wave = -1
        ) where T : unmanaged, INumber<T>
        {
            ArgumentNullException.ThrowIfNull(matrix);
            if (matrix.Layout != MatrixLayout.DenseRectangle) {
                throw new NotSupportedException("Direct rectangular projection requires dense storage.");
            }

            MatrixStorage<T> storage = matrix.Storage;
            storage.PinMemory();
            bool acquired = false;
            try
            {
                MatrixSlicer slicer = new(major, minor, wave, (ulong)Unsafe.AsPointer(ref storage.First),
                                          (ulong)matrix.KernelColumnLength, (ulong)matrix.KernelRowLength,
                                          (uint)MatrixKernel<T>.Size);
                acquired = true;
                return slicer;
            }
            finally
            {
                if (!acquired) {
                    storage.ReleaseMemoryPin();
                }
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static unsafe MatrixKernel* GetKernelAddressUnsafe<T>(
                                             MatrixKernel<T>* buffer,
                                             int colLength,
                                             int x,
                                             int y
        ) where T : unmanaged, INumber<T>
        {
            return (MatrixKernel*)(buffer + ((colLength * x) + y));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void SequentialOperation(
                            nuint* addresses,
                            uint* widths,
                            uint* batches,
                            M256* scalars,
                            MatrixSimdInstruction instruction,
                            long count
        )
        {
            if ((count <= 256) || !MatrixParallel.IsParallelMeaningful)
            {
                MatrixComputeProc op = NumericalModule.GlobalContext.GetMultiKernelMatrixComputeHandle(instruction);
                op(addresses, widths, batches, scalars);
                return;
            }

            throw new NotSupportedException("Parallel matrix dispatch is not yet implemented.");
        }

    }
}
