/*****************************
 * Records
 *****************************/
public record BuildData(
    string Version,
    bool IsMainBranch,
    bool ShouldNotPublish,
    bool IsRunningOnGitHubActions,
    string? WorkflowRef,
    DirectoryPath ProjectRoot,
    DirectoryPath SampleRoot,
    DotNetMSBuildSettings MSBuildSettings,
    DirectoryPath ArtifactsPath,
    DirectoryPath OutputPath
    )
{
    private const string IntegrationTest = "integrationtest";

    public DirectoryPath NuGetOutputPath { get; } = OutputPath.Combine("nuget");
    public DirectoryPath BinaryOutputPath { get; } = OutputPath.Combine("bin");
    public DirectoryPath IntegrationTestPath { get; } = OutputPath.Combine(IntegrationTest);

    public DirectoryPath SampleProjectPath => SampleRoot.Combine("Devlead.Rex.Client.Sample");
    public DirectoryPath IntegrationTestsProjectPath => ProjectRoot.Combine("Devlead.Rex.Client.IntegrationTests");
    public DirectoryPath IntegrationTestSamplePath => IntegrationTestPath.Combine("Devlead.Rex.Client.Sample");
    public DirectoryPath IntegrationTestTestsPath => IntegrationTestPath.Combine("Devlead.Rex.Client.IntegrationTests");

    public string? GitHubNuGetSource { get; } = System.Environment.GetEnvironmentVariable("GH_PACKAGES_NUGET_SOURCE");
    public string? GitHubNuGetApiKey { get; } = System.Environment.GetEnvironmentVariable("GITHUB_TOKEN");

    public bool ShouldPushGitHubPackages() =>   !ShouldNotPublish
                                                && !string.IsNullOrWhiteSpace(GitHubNuGetSource)
                                                && !string.IsNullOrWhiteSpace(GitHubNuGetApiKey);

    public string? NuGetSource { get; } = System.Environment.GetEnvironmentVariable("NUGET_SOURCE");
    public string? NuGetApiUser { get; } = System.Environment.GetEnvironmentVariable("NUGET_USER");
    public string? NuGetApiKey { get; set; } = System.Environment.GetEnvironmentVariable("NUGET_APIKEY");

    public bool ShouldLoginNuGet() =>
        !ShouldNotPublish
        && IsRunningOnGitHubActions
        && (IsMainBranch
            || (WorkflowRef?.StartsWith("refs/tags/v", StringComparison.Ordinal) ?? false));

    public bool ShouldPushNuGetPackages() =>    IsMainBranch &&
                                                !ShouldNotPublish &&
                                                !string.IsNullOrWhiteSpace(NuGetSource) &&
                                                !string.IsNullOrWhiteSpace(NuGetApiKey);

    public bool ShouldReportDPI() =>
        !string.IsNullOrWhiteSpace(System.Environment.GetEnvironmentVariable("NuGetReportSettings_Endpoint"))
        && !string.IsNullOrWhiteSpace(System.Environment.GetEnvironmentVariable("NuGetReportSettings_RuleId"));

    public string? AzureTenantId { get; } = System.Environment.GetEnvironmentVariable("AZURE_TENANT_ID");
    public string? AzureClientId { get; } = System.Environment.GetEnvironmentVariable("AZURE_CLIENT_ID");

    public bool ShouldPrepareAzureWorkloadIdentity() =>
        IsRunningOnGitHubActions
        && !string.IsNullOrWhiteSpace(AzureTenantId)
        && !string.IsNullOrWhiteSpace(AzureClientId);

    // Builds the copied sample and live tests against the packed Devlead.Rex.Client.
    public DotNetMSBuildSettings IntegrationTestMSBuildSettings() => new DotNetMSBuildSettings()
                                                                        .SetConfiguration("Release")
                                                                        .WithProperty("RexClientFromPackage", "true");

    // The live tests need a Rex terminal to run in, which CI doesn't have.
    public bool ShouldRunLiveTests() =>
        !string.IsNullOrWhiteSpace(System.Environment.GetEnvironmentVariable("REX_SERVER"))
        && !string.IsNullOrWhiteSpace(System.Environment.GetEnvironmentVariable("REX_BLOCK"));

    public ICollection<DirectoryPath> DirectoryPathsToClean = [
        ArtifactsPath,
        OutputPath,
        OutputPath.Combine(IntegrationTest)
    ];
}

internal record ExtensionHelper(Func<string, CakeTaskBuilder> TaskCreate, Func<CakeReport> Run);
