// -----------------------------------------------------------------------------
// file="MatrixParallel.Dispatch"
// Project: ['.] nFramework
// Copyright (c) Nitload.
// SPDX-License-Identifier: MIT
// -----------------------------------------------------------------------------

using Nitload.Common.HighPerformance.Memory;
using System;
using System.Diagnostics.CodeAnalysis;
using System.Threading;

namespace Nitload.Mathematics.Numeric.Runtime
{
    public static unsafe partial class MatrixParallel
    {

        private static (L4 Domain, int NumaId)[] _dispatchDomains = [];
        private static int _dispatchTicket = -1;

        internal static void PublishMission(
                             MatrixParallelScheduler scheduler
        ) { }

        internal static bool TrySelectDispatchDomain(
                             [NotNullWhen(true)] out L4? domain,
                             out int numaId
        )
        {
            (L4 Domain, int NumaId)[] candidates = Volatile.Read(ref _dispatchDomains);
            if (candidates.Length == 0)
            {
                domain = null;
                numaId = default;
                return false;
            }

            uint ticket = unchecked((uint)Interlocked.Increment(ref _dispatchTicket));
            (domain, numaId) = candidates[(int)(ticket % (uint)candidates.Length)];
            return true;
        }

    }
}
