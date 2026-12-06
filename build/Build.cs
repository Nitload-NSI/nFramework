// -----------------------------------------------------------------------------
// file="Build"
// Project: ['.] nFramework
// Copyright (c) Nitload.
// SPDX-License-Identifier: MIT
// -----------------------------------------------------------------------------

using Nuke.Common;
using Nuke.Common.IO;
using Nuke.Common.ProjectModel;
using Serilog;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;

internal sealed partial class Build : NukeBuild
{

    [Solution("nFramework.slnx")]
    private readonly Solution CoreSolution = null!;

    [Parameter("Path to the JSON build configuration")]
    private readonly string? ConfigFile = null;

    private string? ResolveManagedPlatform(TargetArchitecture target) => target switch
    {
        TargetArchitecture.Auto => RuntimeInformation.OSArchitecture switch
        {
            Architecture.Arm64 => "ARM64",
            Architecture.X64 => "x64",
            _ => null
        },
        TargetArchitecture.X86_64 => "x64",
        TargetArchitecture.Arm64 => "ARM64",
        _ => null
    };

    private IEnumerable<string> GetManagedPlatforms() => Config.Targets
        .Where(target => IsHostOperatingSystem(target.OperatingSystem))
        .Select(target => ResolveManagedPlatform(target.Architecture))
        .Where(platform => platform is not null)
        .Select(platform => platform!)
        .Distinct(StringComparer.Ordinal);

    private bool IsHostOperatingSystem(TargetOperatingSystem targetOperatingSystem) =>
        targetOperatingSystem == TargetOperatingSystem.Auto ||
        (OperatingSystem.IsWindows() && targetOperatingSystem == TargetOperatingSystem.Windows) ||
        (OperatingSystem.IsLinux() && targetOperatingSystem == TargetOperatingSystem.Linux);

    private string ManagedRid(string platform)
    {
        if (OperatingSystem.IsWindows())
        {
            return $"win-{platform.ToLowerInvariant()}";
        }
        if (OperatingSystem.IsLinux())
        {
            return $"linux-{platform.ToLowerInvariant()}";
        }
        throw new PlatformNotSupportedException("The combined native and C# build supports Windows and Linux hosts.");
    }

    private Target ShowPaths => _ => _
        .Description("Show the NUKE project and native build directories")
        .Executes(() => {
            Log.Information("NUKE project directory: {Directory}", RootDirectory / "build");
            Log.Information("CMake build directory: {Directory}", RootDirectory / "cmake_build");
        });

    public static int Main()
    {
        return Execute<Build>(build => build.Compile);
    }

}
