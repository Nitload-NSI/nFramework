# Nitload.Native

The C runtime provides platform services and SIMD kernels used by the managed libraries.
See the [SIMDID specification](../../doc/simd/SIMDID.x86.md) for capability encoding and detection,
and the [native naming guide](naming.md) for source and symbol conventions.

## Naming convention

The C implementation uses `nfn` for Nitload Framework Native: exported functions use
`nfn_`, macros and CMake cache options use `NFN_`, and native source folders and
headers use `nfn-` and `nfn_`. The shared library remains named `Nitload.Native`.
The longer prefix also distinguishes these names from Linux Netfilter's `nf_` names.

This migration renames the exported C symbols from `nif_*` to `nfn_*`. Native
binaries and managed assemblies must therefore be rebuilt and deployed together;
pre-migration P/Invoke entry points are not compatible with a newly built library.
The old `NIF_*` CMake cache options are no longer used. Reconfigure an existing
build tree with the corresponding `NFN_*` options, or use a fresh build tree.

## COMPILE

Though this project do has a .vcxproj file,  
you can only edit but not compile in visul studio.  
Currently you can only compile this lib via Clang and cmake.

## Build output and managed deployment

From the repository root:

```powershell
# On Windows, add your LLVM bin directory if clang is not already on PATH.
$env:PATH = 'C:\Program Files\LLVM\bin;' + $env:PATH
cmake --preset clang-debug -S src/Nitload.Native
cmake --build cmake_build/clang-debug --target Nitload.Native
```

The presets require `clang` on `PATH`. If an existing CMake cache was configured
with an absolute compiler path, make `clang` available on `PATH` before running
the preset again. The `NFN_*` options replace the former `NIF_*` options.

CMake writes `Nitload.Native.dll` and its linker PDB to `bin/win-x64` on Windows x64
(Linux uses `bin/linux-x64/libNitload.Native.so`). Debug and release presets currently
share this platform directory; the most recent native build is the deployed version.
`NFN_BUILD_OUTPUT_DIR` can override the destination. Managed builds pass their expected
RID as `NFN_EXPECTED_RID` so an incompatible native target is rejected before deployment.

Managed library builds copy an existing native artifact into their output directory.
Managed-output staging never copies deployed native files back over the CMake artifact.

Native builds require a matching Clang/Ninja environment and the local GLFW static library.

## Select a native target with NUKE

Use `CompileNative` to build for another OS or ISA. For example, with a Linux ARM64
CMake toolchain file available locally, run:

```powershell
.\build.ps1 CompileNative --target-os linux --target-arch arm64 --toolchain-file path/to/linux-arm64.cmake
```

On Linux, use `bash build.sh` with the same arguments. `--target-os` and `--target-arch`
select the native source configuration and default to `auto`. The CMake toolchain
provides the matching compiler target and platform libraries. NUKE keeps separate
CMake caches for explicit target and toolchain selections. The default `Compile`
target uses the host platform for C# and checks that the native artifact targets
the same platform.

## clangd in VS Code

The `.clangd` file searches for `compile_commands.json` in `src/Nitload.Native`.
When using CMake Tools, set `cmake.copyCompileCommands` to
`${workspaceFolder}/src/Nitload.Native/compile_commands.json` so the active Debug or Release preset
updates that file after configuration. For command-line configuration, copy
`cmake_build/<preset>/compile_commands.json` to `src/Nitload.Native`. Restart
clangd after changing the database or renaming headers.

## Code Layout

Conventions:

- src/        : project C sources and CMakeLists.txt calling add_library/add_executable
- include/    : public headers (if used)
- external/   : third-party libraries, each library lives in its own folder
    - libname/
        - head/   : header files for the library
        - lib/    : static or shared lib files (or CMake build for that lib)

The root `CMakeLists.txt` in this folder includes `ExternalLibs.cmake` if present.
