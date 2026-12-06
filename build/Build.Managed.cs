using Nuke.Common;
using Nuke.Common.ProjectModel;
using Nuke.Common.Tools.DotNet;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using static Nuke.Common.Tools.DotNet.DotNetTasks;

internal sealed partial class Build
{

    private Target Compile => _ => _
        .Description("Build the native library followed by the core C# projects")
        .DependsOn(CompileNative)
        .Executes(() => {
            Project[] projects = CoreSolution.AllProjects
                                              .Where(project => project.Path.Extension == ".csproj" &&
                                                                project.Path != BuildProjectFile)
                                              .ToArray();
            string[] platforms = GetManagedPlatforms().ToArray();
            if (platforms.Length == 0)
            {
                throw new InvalidDataException(
                    "The configured build targets contain no managed platform supported by this host OS.");
            }
            foreach (string platform in platforms)
            {
                foreach (Project project in projects)
                {
                    DotNetBuild(settings => settings
                        .SetProjectFile(project.Path)
                        .SetConfiguration(Config.Configuration.ToString())
                        .SetProperty("Platform", platform)
                        .SetProperty("BuildNativeBeforeManaged", false)
                        .SetProperty("RequireNativeLibrary", true));
                }
            }
        });

}