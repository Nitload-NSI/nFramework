// -----------------------------------------------------------------------------
// file="MatrixOperator"
// Project: ['.] nFramework
// Copyright (c) Nitload.
// SPDX-License-Identifier: MIT
// -----------------------------------------------------------------------------

using Nitload.Common.HighPerformance.ProcessorAbstraction;
using System;
using System.Runtime.CompilerServices;

namespace Nitload.Mathematics.Numeric.Runtime
{
    /// <summary>
    ///   One invocation. The caller keeps all source addresses valid through writeback.
    /// </summary>
    internal sealed class MatrixOperator
    {

        internal const int MaxAxisCount = 4;
        internal const int MaxOperandCount = 4;

        private AxisArray _axes;
        private BufferArray<MatrixSimdInstruction> _alignment;
        private BufferArray<MatrixSlicer> _slicers;
        private BufferArray<MatrixSimdInstruction> _prefetch;
        private BufferArray<MatrixSimdInstruction> _writeBack;

        private bool _sealed;

        internal readonly M256 Scalars;

        internal MatrixOperator(
                  MatrixSimdInstruction compute,
                  in M256 scalars = default
        )
        {
            if (compute.IsNone) {
                throw new ArgumentException("A compute instruction is required.", nameof(compute));
            }
            Compute = compute;
            Scalars = scalars;
        }

        internal byte ScalarType => Compute.TypeCode;

        internal byte AxisCount { get; private set; }

        internal byte OperandCount { get; private set; }

        internal MatrixSimdInstruction Compute { get; }

        internal ReadOnlySpan<MatrixIterationAxis> Axes => _axes;

        internal ReadOnlySpan<MatrixSimdInstruction> Alignment => _alignment[..OperandCount];

        internal ReadOnlySpan<MatrixSimdInstruction> Prefetch => _prefetch[..OperandCount];

        internal ReadOnlySpan<MatrixSimdInstruction> WriteBack => _writeBack[..OperandCount];

        internal ReadOnlySpan<MatrixSlicer> Slicers => _slicers[..OperandCount];

        internal ulong BatchCount { get; private set; } = 1;

        internal void Seal()
        {
            if (_sealed) {
                throw new InvalidOperationException("A matrix operator represents a single invocation.");
            }
            _sealed = true;
        }

        internal void AppendAxis(
                       ulong length,
                       int recommendedStride
        )
        {
            if (_sealed || AxisCount == MaxAxisCount || OperandCount != 0) {
                throw new InvalidOperationException("Configure up to four axes before binding matrices.");
            }
            MatrixIterationAxis axis = new(length, recommendedStride);
            BatchCount = checked(BatchCount * axis.Count);
            _axes[AxisCount++] = axis;
        }

        /// <summary>
        ///   Borrow a matrix address through final writeback.
        /// </summary>
        internal void Bind(
                       MatrixSlicer slicer,
                       MatrixSimdInstruction alignment,
                       MatrixSimdInstruction pack,
                       MatrixSimdInstruction writeBack
        )
        {
            if (_sealed || OperandCount == MaxOperandCount) {
                throw new InvalidOperationException("Bind up to four matrices during configuration.");
            }
            ArgumentOutOfRangeException.ThrowIfZero(slicer.KernelSize);
            if (slicer.MajorAxis >= AxisCount || slicer.MinorAxis < -1 || slicer.MinorAxis >= AxisCount) {
                throw new ArgumentOutOfRangeException(nameof(slicer), "Bind the source axes before the matrix.");
            }
            if (alignment.IsNone) {
                throw new ArgumentException("Every matrix requires an alignment instruction.", nameof(alignment));
            }
            if (pack.IsNone && !writeBack.IsNone) {
                throw new ArgumentException("Writeback requires a cached buffer.", nameof(writeBack));
            }
            if (AxisCount < 3 && alignment.IsFmaAns) {
                _axes[2] = MatrixIterationAxis.Unsplit;
            }

            int i = OperandCount++;
            _slicers[i] = slicer;
            _alignment[i] = alignment;
            _prefetch[i] = pack;
            _writeBack[i] = writeBack;
        }

        [InlineArray(MaxAxisCount)]
        private struct AxisArray
        {

            private MatrixIterationAxis _first;

        }

        [InlineArray(MaxOperandCount)]
        private struct BufferArray<T>
        {

            private T _first;

        }
    }
}
