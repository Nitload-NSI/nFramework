// -----------------------------------------------------------------------------
// file="MatrixSlicer"
// Project: ['.] nFramework
// Copyright (c) Nitload.
// SPDX-License-Identifier: MIT
// -----------------------------------------------------------------------------

using Nitload.Mathematics.Numeric.Linear;
using System;

namespace Nitload.Mathematics.Numeric.Runtime
{
    /// <summary>
    ///   Describes an operand's axis mapping and storage. An axis index of -1 means unused. Lengths
    ///   are measured in kernels and kernel size in bytes.
    /// </summary>
    public readonly struct MatrixSlicer(
                           sbyte major,
                           sbyte minor,
                           sbyte wave,
                           ulong base_addr,
                           ulong major_length,
                           ulong minor_length,
                           uint size_of_kernel
    )
    {

        internal static readonly MatrixSlicer Empty = new(-1, -1, -1, 0, 0, 0, 0);

        [Obsolete("Specify the axis mapping and storage parameters.", true)]
        public MatrixSlicer() : this(-1, -1, -1, 0, 0, 0, 0)
        {
            throw new NotSupportedException("Specify the axis mapping and storage parameters.");
        }

        // Zero-initialized struct slots are empty too, even though their axis indices are zero.
        internal bool IsEmpty => KernelSize == 0;

        public sbyte MajorAxis { get; } = major;

        public sbyte MinorAxis { get; } = minor;

        public sbyte WaveAxis { get; } = wave;

        public uint KernelSize { get; } = size_of_kernel;

        public ulong BaseAddress { get; } = base_addr;

        public ulong MajorLength { get; } = major_length;

        public ulong MinorLength { get; } = minor_length;

        /// <summary>Projects one operand without decoding the batch or interpreting its cache key.</summary>
        internal MatrixPredictSource Project(
            ReadOnlySpan<MatrixAxisPosition> positions,
            ulong description,
            out MatrixRectangleStride rectangle,
            MatrixSimdInstruction prefetch = default)
        {
            var column = ProjectAxis(positions, MajorAxis, MajorLength);
            var row = ProjectAxis(positions, MinorAxis, MinorLength);
            rectangle = new MatrixRectangleStride(column.Length, row.Length, MajorLength);

            // An unsliced dimension has no axis position to supply its padded extent.
            if (MajorAxis == -1 && prefetch.IsFloatFmaPack && (MatrixPackType)prefetch.OpCode == MatrixPackType.FmaLeft) {
                column.AlignedLength = MatrixIterationAxis.Align(column.Length, prefetch.PackGroup);
            }
            if (MinorAxis == -1 && prefetch.IsFloatFmaPack && (MatrixPackType)prefetch.OpCode == MatrixPackType.FmaRight) {
                row.AlignedLength = MatrixIterationAxis.Align(row.Length, prefetch.PackGroup);
            }

            if (WaveAxis < -1 || WaveAxis >= positions.Length) {
                throw new ArgumentOutOfRangeException(nameof(WaveAxis));
            }
            // All waves share a single allocation; their indices do not change the source rectangle.
            ulong waves = WaveAxis == -1 ? 1 : positions[WaveAxis].Count;
            checked
            {
                ulong offset = row.Offset * MajorLength + column.Offset;
                return new MatrixPredictSource
                {
                    Address = BaseAddress + offset * KernelSize,
                    Size = (uint)((ulong)column.AlignedLength * row.AlignedLength * KernelSize * waves),
                    Config = description
                };
            }
        }

        private static (ulong Offset, uint Length, uint AlignedLength) ProjectAxis(
            ReadOnlySpan<MatrixAxisPosition> positions, sbyte axis, ulong extent)
        {
            if (axis == -1) {
                uint length = checked((uint)extent);
                return (0, length, length);
            }
            ArgumentOutOfRangeException.ThrowIfNegative(axis);
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual((int)axis, positions.Length);
            ref readonly var slice = ref positions[axis];
            if (slice.Offset > extent || slice.Length > extent - slice.Offset) {
                throw new ArgumentOutOfRangeException(nameof(extent), "Slice exceeds the operand extent.");
            }
            return (slice.Offset, slice.Length, slice.AlignedLength);
        }

    }
}

