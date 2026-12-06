# Source Projects

This directory contains the production source code, native runtime, supporting applications, and benchmarks for Nitload. Managed projects inherit the .NET 10 target from [Directory.Build.props](../Directory.Build.props). The native project is built separately with CMake and provides platform and SIMD functionality consumed by managed projects.

## Directory map

| Directory | Purpose |
| --- | --- |
| [Nitload.Common](Nitload.Common/README.md) | Shared collections, memory management, threading, pipelines, platform abstractions, and other foundational APIs. |
| [Nitload.Mathematics](Nitload.Mathematics/README.md) | Numeric types, vectors, matrices, geometry, and managed access to accelerated math operations. |
| [Nitload.Graphics](Nitload.Graphics/README.md) | OpenGL bindings, rendering infrastructure, shaders, textures, windows, and input integration. |
| [Nitload.Native](Nitload.Native/README.md) | C runtime, GLFW and STBI integration, platform code, and optimized SIMD and matrix kernels. |
| [Nitload.RegularAnalysis](Nitload.RegularAnalysis/README.md) | NGRA syntax and token infrastructure, transitioning toward ε-NFA sequence analysis. |
| [Nitload.UserInterface](Nitload.UserInterface/README.md) | State-oriented user-interface framework and its incremental source generator. |
| [Nitload.Benchmark](Nitload.Benchmark/README.md) | BenchmarkDotNet workloads for selected runtime and allocation behavior. |
| [Nitload.Script](Nitload.Script/README.md) | Retained sources from the earlier EXPRESS implementation. The planned Script layer will build on NGRA. |
| [Nitload.Model](Nitload.Model/README.md) | Placeholder project whose design is being reconsidered. |
| [Nitload.Tools](Nitload.Tools/README.md) | Retained OpenGL binding comparison artifacts. |

## Build notes

Build the native library before running managed components that require it:

```powershell
cmake --preset clang-release -S src/Nitload.Native
cmake --build cmake_build/clang-release
dotnet build src/Nitload.Mathematics/Nitload.Mathematics.csproj -c Release
```

Managed library builds copy an existing native binary when one is available. Update files under `Nitload.Graphics/OpenGL/Generated` through [Nitload.GenerateGL](../tools/Nitload.GenerateGL/README.md).
