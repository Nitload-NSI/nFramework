// -----------------------------------------------------------------------------
// file="MatrixProcAliases"
// Project: ['.] nFramework
// Copyright (c) Nitload.
// SPDX-License-Identifier: MIT
// -----------------------------------------------------------------------------

global using unsafe MatrixComputeProc = delegate* unmanaged[Cdecl]<nuint*, uint*, uint*, Nitload.Common.HighPerformance.ProcessorAbstraction.M256*, void>;
global using unsafe MatrixPackProc = delegate* unmanaged[Cdecl]<Nitload.Common.HighPerformance.Memory.L4.AddressSource*, void*, Nitload.Mathematics.Numeric.Linear.MatrixRectangleStride*, void>;
