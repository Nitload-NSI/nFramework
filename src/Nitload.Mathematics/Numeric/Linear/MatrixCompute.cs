// -----------------------------------------------------------------------------
// file="MatrixCompute"
// Project: ['.] nFramework
// Copyright (c) Nitload.
// SPDX-License-Identifier: MIT
// -----------------------------------------------------------------------------

using Nitload.Common.HighPerformance.Memory;
using Nitload.Common.HighPerformance.ProcessorAbstraction;
using Nitload.Mathematics.Numeric.Runtime;
using System;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace Nitload.Mathematics.Numeric
{
    public static unsafe partial class MatrixCompute
    {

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

        private static void SequentialOperation(MatrixParallelScheduler scheduler, MatrixComputeProc compute)
        {
            MatrixOperator operation = scheduler.Operator;
            Span<L4.AddressSource> sources = stackalloc L4.AddressSource[MatrixOperator.MaxOperandCount];
            Span<MatrixAxisPosition> positions = stackalloc MatrixAxisPosition[MatrixOperator.MaxAxisCount];
            nuint* addresses = stackalloc nuint[MatrixOperator.MaxOperandCount];
            fixed (MatrixIterationAxis* axes = operation.Axes)
            fixed (MatrixAxisPosition* current = positions)
            fixed (M256* scalars = &operation.Scalars)
            {
                while (scheduler.TryGetNextMission(sources, positions, out _))
                {
                    for (int i = 0; i < operation.OperandCount; i++) {
                        addresses[i] = (nuint)sources[i].Address;
                    }
                    compute(addresses, axes, current, scalars);
                    scheduler.ReportMissionCompleted();
                }
            }
        }

    }
}
