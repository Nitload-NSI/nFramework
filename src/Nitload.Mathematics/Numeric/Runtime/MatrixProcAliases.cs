// -----------------------------------------------------------------------------
// file="MatrixProcAliases"
// Project: ['.] nFramework
// Copyright (c) Nitload.
// SPDX-License-Identifier: MIT
// -----------------------------------------------------------------------------

global using unsafe MatrixAlignProc = delegate* unmanaged[Cdecl]<
    Nitload.Mathematics.Numeric.Runtime.MatrixIterationAxis*,
    Nitload.Mathematics.Numeric.Runtime.MatrixAxisPosition*, uint*, uint>;
global using unsafe MatrixComputeProc = delegate* unmanaged[Cdecl]<nuint*,
    Nitload.Mathematics.Numeric.Runtime.MatrixIterationAxis*,
    Nitload.Mathematics.Numeric.Runtime.MatrixAxisPosition*,
    Nitload.Common.HighPerformance.ProcessorAbstraction.M256*, void>;
global using unsafe MatrixPackProc = delegate* unmanaged[Cdecl]<
    Nitload.Common.HighPerformance.Memory.L4.AddressSource*, void*,
    Nitload.Mathematics.Numeric.Runtime.MatrixIterationAxis*,
    Nitload.Mathematics.Numeric.Runtime.MatrixAxisPosition*, void*, void>;
