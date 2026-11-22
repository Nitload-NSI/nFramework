// -----------------------------------------------------------------------------
// file="NumericalModule"
// Project: ['.] nFramework
// Copyright (c) Nitload.
// SPDX-License-Identifier: MIT
// -----------------------------------------------------------------------------

using Nitload.Mathematics.Numeric.Runtime;
using System.Runtime.CompilerServices;

namespace Nitload.Mathematics.Numeric
{
    public class NumericalModule : IStaticModule
    {

        public static int DefaultSIMDAlignment { get; internal set; } = 8;

        public string ModuleName => "Math.Numerical";

        internal static MatrixComputeContext GlobalContext { get; set; } = new();

        internal static SIMDID GlobalIntrinsicMask { get; set; }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void InitializeModule(
                    IModuleInitializeConfiguration profile
        )
        {
            MatrixLayoutGuard.VerifyLayouts();

            try
            {
                NumericModuleInitProfile? p = profile as NumericModuleInitProfile;
                p ??= NumericModuleInitProfile.Default;
                MatrixParallel.Init(p);
            }
            finally
            {
                GC.Collect();
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void UninitializeModule()
        {
            MatrixParallel.Deinit();
        }

    }
}
