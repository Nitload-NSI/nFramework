using Nuke.Common;
using Nuke.Common.IO;
using Nuke.Common.Tooling;
using System;
using System.IO;
using System.Security.Cryptography;
using System.Linq;
using System.Text;

internal sealed partial class Build
{

    private Target CompileNative => _ => _
        .Description("Build the native library with CMake")
        .Executes(() => {
            BuildConfiguration configuration = Config;
            string preset = configuration.Configuration == ManagedBuildConfiguration.Debug ?
                            "clang-debug" :
                            "clang-release";
            bool managedBuildScheduled = ScheduledTargets.Contains(Compile);
            if (managedBuildScheduled)
            {
                string[] platforms = GetManagedPlatforms().ToArray();
                if (platforms.Length == 0)
                {
                    throw new InvalidDataException(
                        "The configured build targets contain no managed platform supported by this host OS.");
                }
                foreach (string platform in platforms)
                {
                    int matchingTargets = configuration.Targets.Count(target =>
                        IsHostOperatingSystem(target.OperatingSystem) &&
                        ResolveManagedPlatform(target.Architecture) == platform);
                    if (matchingTargets != 1)
                    {
                        throw new InvalidDataException(
                            $"Managed platform {platform} requires exactly one matching build target for the host OS; found {matchingTargets}.");
                    }
                }
            }
            foreach (BuildTarget target in configuration.Targets)
            {
                BuildNativeTarget(target, preset, managedBuildScheduled);
            }
        });

    private void BuildNativeTarget(BuildTarget target, string preset, bool managedBuildScheduled)
    {
        string os = target.OperatingSystem.ToString().ToLowerInvariant();
        string arch = target.Architecture.ToString().ToLowerInvariant();
        string? toolchain = target.ToolchainFile;
        string cacheName = os == "auto" && arch == "auto" && string.IsNullOrEmpty(toolchain) ?
                           preset :
                           $"{preset}-{os}-{arch}";
        string? toolchainArgument = null;
        if (!string.IsNullOrEmpty(toolchain))
        {
            string path = Path.GetFullPath(toolchain, RootDirectory);
            byte[] key = SHA256.HashData(Encoding.UTF8.GetBytes(path));
            cacheName += $"-{Convert.ToHexString(key.AsSpan(0, 6))}";
            toolchainArgument = $"-DCMAKE_TOOLCHAIN_FILE:FILEPATH={path}";
        }
        AbsolutePath nativeSource = RootDirectory / "src" / "Nitload.Native";
        AbsolutePath cacheDirectory = RootDirectory / "cmake_build" / cacheName;
        string? managedPlatform = managedBuildScheduled ? GetManagedPlatformForTarget(target) : null;
        string expectedRid = managedPlatform is null ? string.Empty : ManagedRid(managedPlatform);
        string osArgument = $"-DNFN_TARGET_OS:STRING={os}";
        string archArgument = $"-DNFN_TARGET_ARCH:STRING={arch}";
        string ridArgument = $"-DNFN_EXPECTED_RID:STRING={expectedRid}";
        Tool cmake = ToolResolver.GetPathTool("cmake");
        ArgumentStringHandler configure = $"--preset {preset} -S {nativeSource} -B {cacheDirectory} {osArgument} {archArgument} {ridArgument}";
        if (expectedRid.Length != 0)
        {
            configure.AppendLiteral(" ");
            configure.AppendFormatted($"-DNFN_BUILD_OUTPUT_DIR:PATH={RootDirectory / "bin" / expectedRid}");
        }
        if (toolchainArgument is not null)
        {
            configure.AppendLiteral(" ");
            configure.AppendFormatted(toolchainArgument);
        }

        cmake(configure);
        cmake($"--build {cacheDirectory} --target Nitload.Native");
    }

    private string? GetManagedPlatformForTarget(BuildTarget target)
    {
        return IsHostOperatingSystem(target.OperatingSystem) ?
               ResolveManagedPlatform(target.Architecture) :
               null;
    }

}