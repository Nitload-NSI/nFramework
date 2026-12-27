// -----------------------------------------------------------------------------
// file="ISimdContext"
// Project: ['.] nFramework
// Copyright (c) Nitload.
// SPDX-License-Identifier: MIT
// -----------------------------------------------------------------------------

namespace Nitload.Mathematics.Numeric.Runtime
{
    public interface ISimdContext
    {

        /// <summary>
        ///   Returns a synchronous kernel taking three four-entry arrays (operand addresses, axis
        ///   widths in kernels, axis batch counts) and a read-only 32-byte scalar block. Do not
        ///   assume 32-byte alignment or retain pointers.
        /// </summary>
        unsafe MatrixComputeProc GetMultiKernelMatrixComputeHandle(
                                 MatrixSimdInstruction instruction
        );

        /// <summary>
        ///   Returns a synchronous pack kernel taking the source, destination and a borrowed
        ///   rectangle pointer. Dimensions and source stride are measured in kernels.
        /// </summary>
        unsafe MatrixPackProc GetMultiKernelMatrixPackHandle(
                              MatrixSimdInstruction instruction
        );

        void InitBySIMDID(
             SIMDID id
        );

    }
}
