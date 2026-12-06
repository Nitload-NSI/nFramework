using Nuke.Common;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Serilog;

internal sealed partial class Build
{

    private BuildConfiguration? _configuration;
    private BuildConfiguration Config => _configuration ??= LoadConfiguration();

    private Target ValidateConfig => _ => _
        .Description("Load and validate the JSON build configuration")
        .Executes(() => {
            BuildConfiguration configuration = Config;
            Log.Information(
                "Validated build configuration {Configuration} with {NativeTargetCount} native target(s).",
                configuration.Configuration,
                configuration.Targets.Length);
        });

    private BuildConfiguration LoadConfiguration()
    {
        string configurationPath = string.IsNullOrWhiteSpace(ConfigFile) ?
                                   Path.Combine(AppContext.BaseDirectory, "build.config.json") :
                                   Path.GetFullPath(ConfigFile, RootDirectory);
        if (!File.Exists(configurationPath))
        {
            throw new FileNotFoundException("Build configuration file was not found.", configurationPath);
        }

        using FileStream stream = File.OpenRead(configurationPath);
        BuildConfiguration configuration = JsonSerializer.Deserialize(
            stream,
            BuildConfigurationJsonContext.Default.BuildConfiguration) ??
            throw new InvalidDataException($"Build configuration is empty: {configurationPath}");
        configuration.Validate();
        return configuration;
    }

}

internal enum ManagedBuildConfiguration
{
    Debug,
    Release
}

internal enum TargetOperatingSystem
{
    Auto,
    Windows,
    Linux
}

internal enum TargetArchitecture
{
    Auto,
    X86_64,
    Arm64,
    Riscv64,
    Ppc64le
}

internal sealed class BuildConfiguration
{

    public int SchemaVersion { get; init; } = 1;

    public ManagedBuildConfiguration Configuration { get; init; } = ManagedBuildConfiguration.Release;

    public BuildTarget[] Targets { get; init; } = [];

    public void Validate()
    {
        if (SchemaVersion != 1)
        {
            throw new InvalidDataException($"Unsupported build configuration schema version: {SchemaVersion}");
        }
        if (!Enum.IsDefined(Configuration))
        {
            throw new InvalidDataException($"Unsupported managed build configuration: {Configuration}");
        }
        if (Targets is null || Targets.Length == 0)
        {
            throw new InvalidDataException("At least one build target must be configured.");
        }

        HashSet<(TargetOperatingSystem OperatingSystem, TargetArchitecture Architecture)> targets = [];
        foreach (BuildTarget? target in Targets)
        {
            if (target is null)
            {
                throw new InvalidDataException("Build target entries cannot be null.");
            }
            if (!Enum.IsDefined(target.OperatingSystem) || !Enum.IsDefined(target.Architecture))
            {
                throw new InvalidDataException("A build target contains an unsupported OS or architecture value.");
            }
            if (!targets.Add((target.OperatingSystem, target.Architecture)))
            {
                throw new InvalidDataException(
                    $"Duplicate build target: {target.OperatingSystem}/{target.Architecture}");
            }
        }
    }

}

internal sealed class BuildTarget
{

    public TargetOperatingSystem OperatingSystem { get; init; } = TargetOperatingSystem.Auto;

    public TargetArchitecture Architecture { get; init; } = TargetArchitecture.Auto;

    public string? ToolchainFile { get; init; }

}

[JsonSourceGenerationOptions(
    PropertyNameCaseInsensitive = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UseStringEnumConverter = true,
    GenerationMode = JsonSourceGenerationMode.Metadata)]
[JsonSerializable(typeof(BuildConfiguration))]
internal partial class BuildConfigurationJsonContext : JsonSerializerContext
{
}