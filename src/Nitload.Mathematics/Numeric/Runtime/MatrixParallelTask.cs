// -----------------------------------------------------------------------------
// file="MatrixParallelTask"
// Project: ['.] nFramework
// Copyright (c) Nitload.
// SPDX-License-Identifier: MIT
// -----------------------------------------------------------------------------

using Nitload.Common.HighPerformance.Memory;
using Nitload.Common.HighPerformance.ProcessorAbstraction;
using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Nitload.Mathematics.Numeric.Runtime
{
    /// <summary>Compute operand with a window measured in kernels from the mapped buffer address.</summary>
    [StructLayout(LayoutKind.Explicit, Size = 16)]
    public record struct MatrixComputeOperand
    {
        [FieldOffset(0)] public ulong Address;
        [FieldOffset(8)] public uint OffsetKernels;
        [FieldOffset(12)] public uint LengthKernels;
    }

    [InlineArray(MatrixParallelTask.OperandCount)]
    public struct MatrixComputeOperandArray
    {
        private MatrixComputeOperand _operand;
    }

    [StructLayout(LayoutKind.Explicit, Size = 16)]
    internal struct MatrixPredictedSource
    {
        [FieldOffset(0)] public ulong Address;
        [FieldOffset(8)] public uint Size;
        [FieldOffset(12)] public MatrixSimdInstruction PackInstruction;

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

        [FieldOffset(0)] public MatrixComputeOperandArray Buffer;
        // Shared effective dimensions in matrix elements.
        [FieldOffset(64)] public uint M;
        [FieldOffset(68)] public uint N;
        [FieldOffset(72)] public uint K;
        [FieldOffset(96)] public M128 ScalarPack;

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
            for (int i = 0; i < OperandCount; i++) {
                if (Buffer[i] != other.Buffer[i]) {
                    return false;
                }
            }
            return true;
        }

        public override readonly bool Equals(object? obj) => obj is MatrixParallelTask other && Equals(other);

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

        public static bool operator ==(MatrixParallelTask left, MatrixParallelTask right) => left.Equals(right);

        public static bool operator !=(MatrixParallelTask left, MatrixParallelTask right) => !left.Equals(right);
    }
}
