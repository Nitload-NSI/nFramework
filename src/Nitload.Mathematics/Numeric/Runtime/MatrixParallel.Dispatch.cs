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
    public static partial class MatrixParallel
    {

        private static (L4 Domain, int NumaId)[] _dispatchDomains = [];
        private static int _dispatchTicket = -1;

        /// <summary>Publish direct batches. Return false when the caller must execute them inline.</summary>
        internal static bool PublishMission(MatrixParallelScheduler scheduler, bool allowPool)
        {
            scheduler.PublishDirect();
            if (!allowPool || !IsParallelMeaningful || !TrySelectDispatchDomain(out var domain, out _)) {
                return false;
            }

            domain.RegistPredictor(scheduler);
            // The caller owns the three pins until every claimed batch has finished.
            SpinWait wait = default;
            while (!scheduler.IsFullyCompleted) {
                wait.SpinOnce();
            }
            return true;
        }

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
