// -----------------------------------------------------------------------------
// file="SImdContextManager"
// Project: ['.] nFramework
// Copyright (c) Nitload.
// SPDX-License-Identifier: MIT
// -----------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;

namespace Nitload.Mathematics.Numeric.Runtime
{
    public static class SimdContextManager
    {

        private static int _min_context_id = 1;             // 0 is reserved for the default context
        private static readonly List<SimdContextSlot> _slots = [SimdContext<MatrixComputeContext>.Slot];
        private static readonly Lock _lock = new();

        internal static int LeastUnusedContextId => Volatile.Read(ref _min_context_id);

        public static int GetContextId<TContext>() where TContext : unmanaged, ISimdContext
        {
            int id = Volatile.Read(ref SimdContext<TContext>.Id);
            if (id == 0 && !SimdContext<TContext>.IsDefault) {
                throw new InvalidOperationException($"The context of type {typeof(TContext).FullName} has not been registered.");
            }
            return id;
        }

        public static int RegisterContext<TContext>(
        ) where TContext : unmanaged, ISimdContext
        {
            lock (_lock)
            {
                if (SimdContext<TContext>.Id != 0) {
                    return SimdContext<TContext>.Id;
                }
                int id = _min_context_id;
                _slots.Add(SimdContext<TContext>.Slot);
                Volatile.Write(ref _min_context_id, id + 1);
                Volatile.Write(ref SimdContext<TContext>.Id, id);
                return id;
            }
        }

        internal static SimdContextSlot GetContextSlot(
                                        int contextId
        )
        {
            lock (_lock) {
                return _slots[contextId];
            }
        }

    }

    internal unsafe struct SimdContextSlot
    {

        public delegate* managed<void*, MatrixSimdInstruction, MatrixAlignProc> GetAlignHandle { get; init; }

        public delegate* managed<void*, MatrixSimdInstruction, MatrixComputeProc> GetMKHandle { get; init; }

        public delegate* managed<void*, MatrixSimdInstruction, MatrixPackProc> GetPackHandle { get; init; }

        public delegate* managed<void*, SIMDID, void> InitBySIMDID { get; init; }

        public void* Buffer { get; set; }

        public int Size { get; init; }

    }

    internal unsafe struct SimdContext<TContext> where TContext : unmanaged, ISimdContext
    {

        internal static bool IsDefault { get; } = typeof(TContext) == typeof(MatrixComputeContext);

        public static int Id;

        internal static SimdContextSlot Slot { get; } = new()
        {
            GetAlignHandle = &GetMultiKernelMatrixAlignHandle,
            GetMKHandle = &GetMultiKernelMatrixComputeHandle,
            GetPackHandle = &GetMultiKernelMatrixPackHandle,
            InitBySIMDID = &InitBySIMDID,
            Size = Unsafe.SizeOf<TContext>()
        };

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static MatrixAlignProc GetMultiKernelMatrixAlignHandle(
                                       void* contextPtr,
                                       MatrixSimdInstruction instruction
        )
        {
            return ((TContext*)contextPtr)->GetMultiKernelMatrixAlignHandle(instruction);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static MatrixComputeProc
                         GetMultiKernelMatrixComputeHandle(
                         void* contextPtr,
                         MatrixSimdInstruction instruction
        )
        {
            return ((TContext*)contextPtr)->GetMultiKernelMatrixComputeHandle(instruction);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static MatrixPackProc
                         GetMultiKernelMatrixPackHandle(
                         void* contextPtr,
                         MatrixSimdInstruction instruction
        )
        {
            return ((TContext*)contextPtr)->GetMultiKernelMatrixPackHandle(instruction);
        }

        /*
        void InitBySIMDID(
             SIMDID id
        );
        */
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void InitBySIMDID(
                            void* contextPtr,
                            SIMDID id
        )
        {
            ((TContext*)contextPtr)->InitBySIMDID(id);
        }

    }
}
