#!/usr/bin/env dotnet
#:sdk Cake.Sdk@7.1.0
#:property IncludeAdditionalFiles=./build/*.cs

/*****************************
 * Setup
 *****************************/
Setup(
    static context => {
        InstallTool("dotnet:https://api.nuget.org/v3/index.json?package=DPI&version=2026.12.9.594");
        InstallTool("dotnet:https://api.nuget.org/v3/index.json?package=GitVersion.Tool&version=7.0.2");
        var assertedVersions = context.GitVersion(new GitVersionSettings
        {
            OutputType = GitVersionOutput.Json,
            MinToolVersion = 7
        });

        var branchName = assertedVersions.BranchName;
        var isMainBranch = StringComparer.OrdinalIgnoreCase.Equals("main", branchName);

        var buildDate = DateTime.UtcNow;
        var runNumber = GitHubActions.IsRunningOnGitHubActions
                            ? GitHubActions.Environment.Workflow.RunNumber
                            : 0;

        var suffix = runNumber == 0
                       ? $"-{(short)((buildDate - buildDate.Date).TotalSeconds / 3)}"
                       : string.Empty;

        var version = FormattableString
                          .Invariant($"{buildDate:yyyy.M.d}.{runNumber}{suffix}");

        context.Information("Building version {0} (Branch: {1}, IsMain: {2})",
            version,
            branchName,
            isMainBranch);

        var artifactsPath = context
                            .MakeAbsolute(context.Directory("./artifacts"));

        return new BuildData(
            version,
            isMainBranch,
            !context.IsRunningOnWindows(),
            GitHubActions.IsRunningOnGitHubActions,
            GitHubActions.IsRunningOnGitHubActions ? GitHubActions.Environment.Workflow.Ref : null,
            context.MakeAbsolute(context.Directory("./src")),
            context.MakeAbsolute(context.Directory("./sample")),
            new DotNetMSBuildSettings()
                .SetConfiguration("Release")
                .SetVersion(version)
                .WithProperty("Copyright", $"Mattias Karlsson © {DateTime.UtcNow.Year}")
                .WithProperty("Authors", "devlead")
                .WithProperty("Company", "devlead")
                .WithProperty("PackageLicenseExpression", "MIT")
                .WithProperty("PackageTags", "Rex;Terminal;CLI;Client")
                .WithProperty("PackageProjectUrl", "https://github.com/devlead/Devlead.Rex.Client")
                .WithProperty("RepositoryUrl", "https://github.com/devlead/Devlead.Rex.Client.git")
                .WithProperty("RepositoryType", "git")
                .WithProperty("ContinuousIntegrationBuild", GitHubActions.IsRunningOnGitHubActions ? "true" : "false")
                .WithProperty("EmbedUntrackedSources", "true"),
            artifactsPath,
            artifactsPath.Combine(version)
            );
    }
);

/*****************************
 * Tasks
 *****************************/

// Local only, not part of the default chain: publishes the sample with Native AOT and lists the trim and AOT
// warnings (IL2xxx/IL3xxx), to show how far apps built on the client are from AOT. It never fails the build.
Task("AOT-Check")
    .Does<BuildData>(
        static (context, data) =>
        {
            var output = data.OutputPath.Combine("aot");
            var log = output.CombineWithFilePath("warnings.log");
            context.EnsureDirectoryExists(output);

            context.DotNetPublish(
                data.SampleProjectPath.CombineWithFilePath("Devlead.Rex.Client.Sample.csproj").FullPath,
                new DotNetPublishSettings
                {
                    Runtime = System.Runtime.InteropServices.RuntimeInformation.RuntimeIdentifier,
                    OutputDirectory = output.Combine("publish"),
                    MSBuildSettings = new DotNetMSBuildSettings()
                        .SetConfiguration("Release")
                        .WithProperty("PublishAot", "true")
                        .WithProperty("TreatWarningsAsErrors", "false")
                        .WithProperty("ILLinkTreatWarningsAsErrors", "false"),
                    ArgumentCustomization = args => args.Append($"-flp:warningsonly;logfile={log.FullPath.Quote()}"),
                    HandleExitCode = _ => true
                }
            );

            var warnings = System.IO.File.Exists(log.FullPath)
                ? System.IO.File.ReadLines(log.FullPath)
                    .Where(line => System.Text.RegularExpressions.Regex.IsMatch(line, @"warning IL[23]\d{3}"))
                    .Select(line => System.Text.RegularExpressions.Regex.Replace(line, @"^\s*\d+(:\d+)?>", string.Empty))
                    .Distinct()
                    .ToArray()
                : [];

            context.Information("AOT-Check: {0} trim/AOT warning(s), full log in {1}", warnings.Length, log.FullPath);
            foreach (var warning in warnings)
            {
                context.Warning(warning);
            }
        }
    );

// Local only, not part of the default chain: builds container/Containerfile, an isolated .NET SDK with a Rex server,
// with wslc, podman or docker (--container-engine picks one; otherwise the first found), runs it with its plain HTTP
// port published to the loopback only, and runs the live tests against it. --rex-channel picks the Rex channel.
Task("Container-Test")
    .IsDependentOn("Integration-Test")
    .Does<BuildData>(
        static (context, data) =>
        {
            var engine = ContainerEngine.Resolve(context, context.Argument<string?>("container-engine", null));
            var image = "rex-dotnet:test";
            var name = $"rex-dotnet-test-{Guid.NewGuid():N}"[..24];
            var port = ContainerEngine.FreeLoopbackPort();
            var containerPath = context.MakeAbsolute(context.Directory("./container"));

            context.Information("Container-Test: building {0} with {1} ({2})", image, engine.Name, engine.Executable);
            engine.Invoke(
                TimeSpan.FromMinutes(20),
                "build",
                // Without the cache, so the install step fetches the channel's current release, not one cached earlier.
                "--no-cache",
                "-t", image,
                "-f", containerPath.CombineWithFilePath("Containerfile").FullPath,
                "--build-arg", $"REX_CHANNEL={context.Argument("rex-channel", "preview")}",
                containerPath.FullPath);

            try
            {
                engine.Invoke(TimeSpan.FromMinutes(2), "run", "-d", "--rm", "--name", name, "-p", $"127.0.0.1:{port}:7297", image);

                var deadline = DateTime.UtcNow.AddMinutes(1);
                string? block = null;
                while (block is null)
                {
                    if (engine.Run(TimeSpan.FromSeconds(20), "exec", name, "cat", "/var/lib/rex/block") is (0, var output)
                        && output.StartsWith("block:", StringComparison.Ordinal))
                    {
                        block = output;
                    }
                    else if (DateTime.UtcNow > deadline)
                    {
                        throw new InvalidOperationException(
                            $"The container's Rex server wasn't ready within a minute:\n{engine.Run(TimeSpan.FromSeconds(20), "logs", name).Output}");
                    }
                    else
                    {
                        System.Threading.Thread.Sleep(500);
                    }
                }

                var server = $"http://127.0.0.1:{port}";
                context.Information("Container-Test: REX_SERVER={0} REX_BLOCK={1}", server, block);
                context.DotNetTest(
                    data.IntegrationTestTestsPath.CombineWithFilePath("Devlead.Rex.Client.IntegrationTests.csproj").FullPath,
                    new DotNetTestSettings {
                        MSBuildSettings = data.IntegrationTestMSBuildSettings(),
                        PathType = DotNetTestPathType.Project,
                        EnvironmentVariables = new Dictionary<string, string?> {
                            ["REX_SERVER"] = server,
                            ["REX_BLOCK"] = block,
                            ["REX_TEST_ISOLATED"] = "1",
                        }
                    }
                );
            }
            finally
            {
                // run --rm removes it once stopped; remove covers an engine that kept it.
                engine.Run(TimeSpan.FromMinutes(1), "stop", name);
                engine.Run(TimeSpan.FromMinutes(1), engine.RemoveCommand, "-f", "-v", name);
            }
        }
    );

Task("NuGet-Login")
    .WithCriteria<BuildData>(static (_, data) => data.ShouldLoginNuGet())
    .Does<BuildData>(static async (context, data) =>
    {
        ArgumentException.ThrowIfNullOrEmpty(data.NuGetApiUser);

        context.Information("Logging in to NuGet...");
        data.NuGetApiKey = await GitHubActions.Commands.NuGetLogin(data.NuGetApiUser);
        ArgumentException.ThrowIfNullOrEmpty(data.NuGetApiKey);
    })
.Then("Clean")
    .Does<BuildData>(
        static (context, data) => context.CleanDirectories(data.DirectoryPathsToClean)
    )
.Then("Restore")
    .Does<BuildData>(
        static (context, data) => context.DotNetRestore(
            data.ProjectRoot.FullPath,
            new DotNetRestoreSettings {
                MSBuildSettings = data.MSBuildSettings
            }
        )
    )
.Then("DPI")
    .Does<BuildData>(
        static async (context, data) =>
        {
            var workload = data.ShouldReportDPI() && data.ShouldPrepareAzureWorkloadIdentity()
                            ? await GitHubActions.Commands.AzurePrepareWorkloadIdentity(data.AzureTenantId!, data.AzureClientId!)
                            : null;

            Command(
                new CommandSettings
                {
                    ToolName = "dpi",
                    ToolExecutableNames = ["dpi", "dpi.exe"],
                    EnvironmentVariables = workload is null
                        ? []
                        : new Dictionary<string, string>
                        {
                            ["AZURE_TENANT_ID"] = workload.TenantId,
                            ["AZURE_CLIENT_ID"] = workload.ClientId,
                            ["AZURE_FEDERATED_TOKEN_FILE"] = workload.FederatedTokenFile.FullPath
                        }
                },
                new ProcessArgumentBuilder()
                    .Append("nuget")
                    .Append("--silent")
                    .AppendSwitchQuoted("--output", "table")
                    .Append(
                        data.ShouldReportDPI()
                            ? "report"
                            : "analyze"
                        )
                    .AppendSwitchQuoted("--buildversion", data.Version)
            );
        }
    )
.Then("Build")
    .Does<BuildData>(
        static (context, data) => context.DotNetBuild(
            data.ProjectRoot.FullPath,
            new DotNetBuildSettings
            {
                NoRestore = true,
                MSBuildSettings = data.MSBuildSettings
            }
        )
    )
.Then("Test")
    .DoesForEach<BuildData, FilePath>(
        GetFiles("./src/**/*.Tests.csproj"),
        static (data, item, context) => context.DotNetTest(
            item.FullPath,
            new DotNetTestSettings
            {
                NoRestore = true,
                NoBuild = true,
                MSBuildSettings = data.MSBuildSettings,
                PathType = DotNetTestPathType.Project
            }
        )
    )
.Then("Pack")
    .Does<BuildData>(
        static (context, data) => context.DotNetPack(
            data.ProjectRoot.FullPath,
            new DotNetPackSettings
            {
                NoBuild = true,
                NoRestore = true,
                OutputDirectory = data.NuGetOutputPath,
                MSBuildSettings = data.MSBuildSettings
            }
        )
    )
.Then("Upload-Artifacts")
    .WithCriteria<BuildData>((context, data) => data.ShouldPushGitHubPackages())
    .Does<BuildData>(
        static (context, data) => GitHubActions
            .Commands
            .UploadArtifact(data.ArtifactsPath, "artifacts")
    )
.Then("Prepare-Integration-Test")
    .Does<BuildData>(
        static (context, data) =>
        {
            // The sample and the live tests, built from the packages instead of the projects.
            foreach (var (source, target) in new[] {
                (data.SampleProjectPath, data.IntegrationTestSamplePath),
                (data.IntegrationTestsProjectPath, data.IntegrationTestTestsPath)
            })
            {
                context.CopyDirectory(source, target);
                context.CleanDirectories(
                    [
                        target.Combine("bin").FullPath,
                        target.Combine("obj").FullPath
                    ]
                );
            }

            foreach (var file in new[] { "Directory.Build.props", "Directory.Build.targets" })
            {
                context.CopyFile(data.ProjectRoot.CombineWithFilePath(file), data.IntegrationTestPath.CombineWithFilePath(file));
            }

            System.IO.File.WriteAllText(
                data.IntegrationTestPath.CombineWithFilePath("nuget.config").FullPath,
                $"""
                <configuration>
                    <packageSources>
                        <clear />
                        <add key="artifacts" value="{data.NuGetOutputPath}" />
                        <add key="nuget" value="https://api.nuget.org/v3/index.json" />
                    </packageSources>
                    <packageSourceMapping>
                        <packageSource key="artifacts">
                            <package pattern="Devlead.Rex.*" />
                        </packageSource>
                        <packageSource key="nuget">
                            <package pattern="*" />
                        </packageSource>
                    </packageSourceMapping>
                </configuration>
                """
            );

            // The repo's central versions, plus the packages just built.
            var packages = System.IO.File.ReadAllText(data.ProjectRoot.CombineWithFilePath("Directory.Packages.props").FullPath);
            var index = packages.LastIndexOf("</ItemGroup>", StringComparison.Ordinal);
            System.IO.File.WriteAllText(
                data.IntegrationTestPath.CombineWithFilePath("Directory.Packages.props").FullPath,
                packages.Insert(index, $"""
                      <PackageVersion Include="Devlead.Rex.Client" Version="{data.Version}" />

                    """)
            );
        }
    )
.Then("Integration-Test")
    .Does<BuildData>(
        static (context, data) =>
        {
            var sample = data.IntegrationTestSamplePath.CombineWithFilePath("Devlead.Rex.Client.Sample.csproj");
            var settings = data.IntegrationTestMSBuildSettings();

            context.DotNetBuild(sample.FullPath, new DotNetBuildSettings { MSBuildSettings = settings });

            // Commands that need no Rex server, so they run in CI too.
            foreach (var args in new[] {
                new[] { "--help" },
                ["forward", "parse", "-L", "8080:localhost:80", "-R", "9000:localhost:3000"],
                ["info", "env"]
            })
            {
                context.Information("rexsample {0}", string.Join(' ', args));
                context.DotNetRun(
                    sample.FullPath,
                    ProcessArgumentBuilder.FromStrings(args),
                    new DotNetRunSettings {
                        NoBuild = true,
                        NoRestore = true,
                        MSBuildSettings = settings
                    }
                );
            }
        }
    )
.Then("Live-Test")
    .WithCriteria<BuildData>( (context, data) => data.ShouldRunLiveTests())
    .Does<BuildData>(
        static (context, data) => context.DotNetTest(
            data.IntegrationTestTestsPath.CombineWithFilePath("Devlead.Rex.Client.IntegrationTests.csproj").FullPath,
            new DotNetTestSettings {
                MSBuildSettings = data.IntegrationTestMSBuildSettings(),
                PathType = DotNetTestPathType.Project
            }
        )
    )
    .Default()
.Then("Push-GitHub-Packages")
    .WithCriteria<BuildData>((context, data) => data.ShouldPushGitHubPackages())
    .DoesForEach<BuildData, FilePath>(
        static (data, context)
            => context.GetFiles(data.NuGetOutputPath.FullPath + "/*.nupkg"),
        static (data, item, context)
            => context.DotNetNuGetPush(
                item.FullPath,
            new DotNetNuGetPushSettings
            {
                Source = data.GitHubNuGetSource,
                ApiKey = data.GitHubNuGetApiKey
            }
        )
    )
.Then("Push-NuGet-Packages")
    .WithCriteria<BuildData>( (context, data) => data.ShouldPushNuGetPackages())
    .DoesForEach<BuildData, FilePath>(
        static (data, context)
            => context.GetFiles(data.NuGetOutputPath.FullPath + "/*.nupkg"),
        static (data, item, context)
            => context.DotNetNuGetPush(
                item.FullPath,
                new DotNetNuGetPushSettings
                {
                    Source = data.NuGetSource,
                    ApiKey = data.NuGetApiKey
                }
        )
    )
.Then("Create-GitHub-Release")
    .WithCriteria<BuildData>((context, data) => data.ShouldPushNuGetPackages())
    .Does<BuildData>(
        static (context, data) => context
            .Command(
                new CommandSettings
                {
                    ToolName = "GitHub CLI",
                    ToolExecutableNames = ["gh.exe", "gh"],
                    EnvironmentVariables = { { "GH_TOKEN", data.GitHubNuGetApiKey } }
                },
                new ProcessArgumentBuilder()
                    .Append("release")
                    .Append("create")
                    .Append(data.Version)
                    .AppendSwitchQuoted("--title", data.Version)
                    .Append("--generate-notes")
                    .Append(string.Join(
                        ' ',
                        context
                            .GetFiles(data.NuGetOutputPath.FullPath + "/*.nupkg")
                            .Select(path => path.FullPath.Quote())
                        ))

            )
    )
.Then("GitHub-Actions")
.Run();
