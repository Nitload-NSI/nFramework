// -----------------------------------------------------------------------------
// file="SImdContextManager"
// Project: ['.] nFramework
// Copyright (c) Nitload.
// SPDX-License-Identifier: MIT
// -----------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Text;

namespace Nitload.Mathematics.Numeric.Runtime
{
    public static class SimdContextManager
    {

        private static int _min_context_id = 1;             // 0 is reserved for the default context
        private static readonly Lock _lock = new();

        public static int GetContextId<TContext>() where TContext : unmanaged, ISimdContext
        {
            int id = SimdContext<TContext>.Id;
            if (id == 0 && !SimdContext<TContext>.IsDefault) {
                throw new InvalidOperationException($"The context of type {typeof(TContext).FullName} has not been registered.");
            }
            return id;
        }

        public static int RegisterContext<TContext>(
        ) where TContext : unmanaged, ISimdContext
        {
            if (SimdContext<TContext>.Id != 0) {
                return SimdContext<TContext>.Id;
            }
            lock (_lock)
            {
                int id = _min_context_id++;
                SimdContext<TContext>.Id = id;

                // add a slot

                return id;
            }
        }

    }

    internal struct SimdContext<TContext> where TContext : unmanaged, ISimdContext
    {

        internal static bool IsDefault { get; } = typeof(TContext) == typeof(MatrixComputeContext);

        public static int Id;

    }
}
