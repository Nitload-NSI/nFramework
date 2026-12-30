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
        ///   Returns a synchronous alignment kernel or null. Pass four fixed axis descriptors,
        ///   four current positions and four separate output widths in logical axis order.
        ///   The caller guarantees that packed widths and the returned kernel count fit in uint.
        ///   FMA Ans lane 2 includes a header and one group per K batch. Pass one batch for
        ///   unsplit K. Do not retain pointers or assume SIMD alignment.
        /// </summary>
        unsafe MatrixAlignProc GetMultiKernelMatrixAlignHandle(
                               MatrixSimdInstruction instruction
        ) ;

        /// <summary>
        ///   Returns a synchronous kernel taking three four-entry arrays (operand addresses, fixed
        ///   axis descriptors, current positions) and a read-only 32-byte scalar block. Do not
        ///   assume 32-byte alignment or retain pointers.
        /// </summary>
        unsafe MatrixComputeProc GetMultiKernelMatrixComputeHandle(
                                 MatrixSimdInstruction instruction
        );

        /// <summary>
        ///   Returns a synchronous pack kernel taking the source, destination, four fixed axis
        ///   descriptors, current positions and optional borrowed metadata. Dense pack accepts null.
        /// </summary>
        unsafe MatrixPackProc GetMultiKernelMatrixPackHandle(
                              MatrixSimdInstruction instruction
        );

        void InitBySIMDID(
             SIMDID id
        );

    }
}
