// -----------------------------------------------------------------------------
// file="MatrixParallelTask"
// Project: ['.] nFramework
// Copyright (c) Nitload.
// SPDX-License-Identifier: MIT
// -----------------------------------------------------------------------------

using Nitload.Common.HighPerformance.Memory;
using Nitload.Common.HighPerformance.ProcessorAbstraction;
using Nitload.Mathematics.Numeric.Linear;
using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Nitload.Mathematics.Numeric.Runtime
{
    internal readonly struct MatrixParallelTaskMemoryDescription
    {

        private readonly SlicerArray slicer;

        private readonly SlicerExistsArray exists;

        private MatrixParallelTaskMemoryDescription(MatrixSlicer s0, MatrixSlicer s1, MatrixSlicer s2, MatrixSlicer s3)
        {
            Unsafe.SkipInit(out slicer);
            slicer[0] = s0;
            exists[0] = !MatrixSlicer.IsNullOrEmpty(s0);
            slicer[1] = s1;
            exists[1] = !MatrixSlicer.IsNullOrEmpty(s1);
            slicer[2] = s2;
            exists[2] = !MatrixSlicer.IsNullOrEmpty(s2);
            slicer[3] = s3;
            exists[3] = !MatrixSlicer.IsNullOrEmpty(s3);
        }

        [Obsolete("Use the constructor that takes slicers.", true)]
        public MatrixParallelTaskMemoryDescription()
        {
            throw new NotSupportedException("Use the constructor that takes slicers.");
        }

        public static MatrixParallelTaskMemoryDescription MakeLeftRightAns(
                                                          MatrixSlicer left,
                                                          MatrixSlicer right,
                                                          MatrixSlicer ans)
        {
            return new MatrixParallelTaskMemoryDescription(left, right, MatrixSlicer.Empty, ans);
        }

        public bool TryGetSlicer(int index, out MatrixSlicer slicer)
        {
            switch (index)
            {
                case < 0 or >= 4:
                    slicer = MatrixSlicer.Empty;
                    return false;
                default:
                    slicer = this.slicer[index];
                    return slicer is not null;
            }
        }

        [InlineArray(MatrixParallelTaskDescription.SourceCount)]
        private struct SlicerArray
        {

            public MatrixSlicer _slicer;

        }

        [InlineArray(MatrixParallelTaskDescription.SourceCount)]
        private struct SlicerExistsArray
        {

            public bool _slicer;

        }

    }

    /// <summary>
    ///   Compute operand with a window measured in kernels from the mapped buffer address.
    /// </summary>
    [StructLayout(LayoutKind.Explicit, Size = 16)]
    public record struct MatrixComputeOperand
    {

        [FieldOffset(12)] public uint LengthKernels;
        [FieldOffset(8)] public uint OffsetKernels;
        [FieldOffset(0)] public ulong Address;

    }

    [InlineArray(MatrixParallelTask.OperandCount)]
    public struct MatrixComputeOperandArray
    {

        private MatrixComputeOperand _operand;

    }

    [StructLayout(LayoutKind.Explicit, Size = 24)]
    internal struct MatrixPredictedSource
    {

        [FieldOffset(12)] public MatrixSimdInstruction PackInstruction;
        [FieldOffset(8)] public uint Size;
        [FieldOffset(0)] public ulong Address;
        [FieldOffset(16)]public ulong Config;

        public readonly L4.AddressSource ToAddressSource(ulong description)
        {
            return new L4.AddressSource
            {
                Address = Address,
                Size = Size,
                PackInstruction = PackInstruction.Mask,
                Description = description,
            };
        }

    }

    [InlineArray(MatrixParallelTaskDescription.SourceCount)]
    internal struct MatrixParallelTaskDescription
    {

        internal const int SourceCount = MatrixParallelTask.OperandCount;

        private MatrixPredictedSource _source;

    }

    [StructLayout(LayoutKind.Explicit, Size = 112)]
    public unsafe struct MatrixParallelTask : IEquatable<MatrixParallelTask>
    {

        internal const int OperandCount = 4;

        [FieldOffset(96)] public M128 ScalarPack;

        [FieldOffset(0)] public MatrixComputeOperandArray Buffer;
        [FieldOffset(72)] public uint K;

        // Shared effective dimensions in matrix elements.
        [FieldOffset(64)] public uint M;
        [FieldOffset(68)] public uint N;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Copy(MatrixParallelTask* source, MatrixParallelTask* target)
        {
            System.Buffer.MemoryCopy(source, target, sizeof(MatrixParallelTask), sizeof(MatrixParallelTask));
        }

        public readonly bool Equals(MatrixParallelTask other)
        {
            if (M != other.M || N != other.N || K != other.K || ScalarPack != other.ScalarPack) {
                return false;
            }
            for (int i = 0; i < OperandCount; i++)
            {
                if (Buffer[i] != other.Buffer[i]) {
                    return false;
                }
            }
            return true;
        }

        public override readonly bool Equals(object? obj)
        {
            return obj is MatrixParallelTask other && Equals(other);
        }

        public override readonly int GetHashCode()
        {
            HashCode hash = new();
            hash.Add(M);
            hash.Add(N);
            hash.Add(K);
            hash.Add(ScalarPack);
            for (int i = 0; i < OperandCount; i++) {
                hash.Add(Buffer[i]);
            }
            return hash.ToHashCode();
        }

        public static bool operator !=(MatrixParallelTask left, MatrixParallelTask right)
        {
            return !left.Equals(right);
        }

        public static bool operator ==(MatrixParallelTask left, MatrixParallelTask right)
        {
            return left.Equals(right);
        }

    }
}

