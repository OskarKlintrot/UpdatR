using NuGet.Versioning;
using UpdatR.Domain.Utils;

namespace UpdatR.Internals;

internal sealed class Result
{
    private readonly List<(string Name, string Source)> _unauthorizedSources = [];
    private readonly Dictionary<string, HashSet<string>> _unknownPackages = new(
        StringComparer.OrdinalIgnoreCase
    );
    private readonly string _rootPath;

    private Dictionary<string, ProjectWithPackages> _projects { get; } = new(PathComparer.Comparer);

    internal Result(string rootPath)
    {
        if (File.Exists(rootPath))
        {
            _rootPath = new FileInfo(rootPath).DirectoryName!;
        }
        else if (Directory.Exists(rootPath))
        {
            _rootPath = rootPath;
        }
        else
        {
            throw new ArgumentException("Root does not exist.", nameof(rootPath));
        }
    }

    internal IDictionary<string, IEnumerable<string>> UnknownPackages =>
        _unknownPackages.ToDictionary(x => x.Key, x => x.Value.AsEnumerable());

    internal IEnumerable<ProjectWithPackages> Projects => _projects.Values;

    internal IEnumerable<(string Name, string Source)> UnauthorizedSources => _unauthorizedSources;

    internal bool TryAddProject(ProjectWithPackages project)
    {
        // Reported paths are normalized to '/' regardless of OS so that summaries/markdown output
        // is deterministic across platforms - previously this always hardcoded '\', which meant
        // Linux/macOS runs incorrectly reported Windows-style paths.
        project = project with
        {
            Path = Path.GetRelativePath(_rootPath, project.Path)
                .Replace(Path.DirectorySeparatorChar, '/')
                .Replace(Path.AltDirectorySeparatorChar, '/'),
        };

        foreach (var unknown in project.UnknownPackages)
        {
            TryAddUnknownPackage(unknown, project.Path);
        }

        if (_projects.ContainsKey(project.Path))
        {
            return false;
        }
        else
        {
            _projects[project.Path] = project;

            return true;
        }
    }

    internal bool TryAddUnauthorizedSource(string name, string source)
    {
        if (_unauthorizedSources.Any(x => x.Name.Equals(name, StringComparison.Ordinal)))
        {
            return false;
        }
        else
        {
            _unauthorizedSources.Add((name, source));

            return true;
        }
    }

    internal bool TryAddUnknownPackage(string packageId, string project)
    {
        if (_unknownPackages.TryGetValue(packageId, out var projects))
        {
            projects.Add(project);
        }
        else
        {
            _unknownPackages[packageId] = [project];
        }
        return true;
    }
}

internal sealed record ProjectWithPackages
{
    private readonly HashSet<string> _unknownPackages = [];
    private readonly List<UpdatedPackage> _updatedPackages = [];
    private readonly List<DeprecatedPackage> _deprecatedPackages = [];
    private readonly List<VulnerablePackage> _vulnerablePackages = [];
    private readonly List<LicenseMismatchPackage> _licenseMismatchPackages = [];
    private readonly List<UnsupportedRangePackage> _unsupportedRangePackages = [];
    private readonly List<SkippedUpdatePackage> _skippedUpdatePackages = [];
    private readonly List<PackageFindingOutcome> _deprecationOutcomes = [];
    private readonly List<PackageFindingOutcome> _vulnerabilityOutcomes = [];

    public string Path { get; init; }
    public IEnumerable<string> UnknownPackages => _unknownPackages;
    public IEnumerable<UpdatedPackage> UpdatedPackages => _updatedPackages;
    public IEnumerable<DeprecatedPackage> DeprecatedPackages => _deprecatedPackages;
    public IEnumerable<VulnerablePackage> VulnerablePackages => _vulnerablePackages;
    public IEnumerable<LicenseMismatchPackage> LicenseMismatchPackages => _licenseMismatchPackages;
    public IEnumerable<UnsupportedRangePackage> UnsupportedRangePackages =>
        _unsupportedRangePackages;
    public IEnumerable<SkippedUpdatePackage> SkippedUpdatePackages => _skippedUpdatePackages;
    public IEnumerable<PackageFindingOutcome> DeprecationOutcomes => _deprecationOutcomes;
    public IEnumerable<PackageFindingOutcome> VulnerabilityOutcomes => _vulnerabilityOutcomes;

    public ProjectWithPackages(string path)
    {
        Path = path;
    }

    public void AddUnknownPackage(string packageId)
    {
        _unknownPackages.Add(packageId);
    }

    public void AddUpdatedPackage(UpdatedPackage package)
    {
        _updatedPackages.Add(package);
    }

    public void AddDeprecatedPackage(DeprecatedPackage package)
    {
        _deprecatedPackages.Add(package);
    }

    public void AddVulnerablePackage(VulnerablePackage package)
    {
        _vulnerablePackages.Add(package);
    }

    public void AddLicenseMismatchPackage(LicenseMismatchPackage package)
    {
        _licenseMismatchPackages.Add(package);
    }

    public void AddUnsupportedRangePackage(UnsupportedRangePackage package)
    {
        _unsupportedRangePackages.Add(package);
    }

    public void AddSkippedUpdatePackage(SkippedUpdatePackage package)
    {
        _skippedUpdatePackages.Add(package);
    }

    public void AddDeprecationOutcome(PackageFindingOutcome outcome)
    {
        _deprecationOutcomes.Add(outcome);
    }

    public void AddVulnerabilityOutcome(PackageFindingOutcome outcome)
    {
        _vulnerabilityOutcomes.Add(outcome);
    }

    public bool AnyPackages() =>
        _updatedPackages.Count > 0
        || _deprecatedPackages.Count > 0
        || _vulnerablePackages.Count > 0
        || _licenseMismatchPackages.Count > 0
        || _unsupportedRangePackages.Count > 0
        || _skippedUpdatePackages.Count > 0;
}

internal sealed class UpdatedPackage(string packageId, NuGetVersion from, NuGetVersion to)
{
    public string PackageId { get; } = packageId;
    public NuGetVersion From { get; } = from;
    public NuGetVersion To { get; } = to;
}

internal sealed class DeprecatedPackage(
    string packageId,
    NuGetVersion version,
    PackageDeprecationMetadata deprecationMetadata
)
{
    public string PackageId { get; } = packageId;
    public NuGetVersion Version { get; } = version;
    public PackageDeprecationMetadata DeprecationMetadata { get; } = deprecationMetadata;
}

internal sealed class VulnerablePackage(
    string packageId,
    NuGetVersion version,
    IEnumerable<PackageVulnerabilityMetadata> vulnerabilities
)
{
    public string PackageId { get; } = packageId;
    public NuGetVersion Version { get; } = version;
    public IEnumerable<PackageVulnerabilityMetadata> Vulnerabilities { get; } = vulnerabilities;
}

internal sealed class PackageFindingOutcome(
    string packageId,
    NuGetVersion installed,
    NuGetVersion? updatedTo,
    FindingStatus status
)
{
    public string PackageId { get; } = packageId;
    public NuGetVersion Installed { get; } = installed;
    public NuGetVersion? UpdatedTo { get; } = updatedTo;
    public FindingStatus Status { get; } = status;
}

internal sealed class LicenseMismatchPackage(
    string packageId,
    NuGetVersion version,
    string license,
    bool isInstalledVersion
)
{
    public string PackageId { get; } = packageId;
    public NuGetVersion Version { get; } = version;
    public string License { get; } = license;

    /// <summary>
    /// <see langword="true"/> if <see cref="Version"/> is the version currently installed in the
    /// project; <see langword="false"/> if it's a newer version that was skipped because its
    /// license isn't allowed.
    /// </summary>
    public bool IsInstalledVersion { get; } = isInstalledVersion;
}

internal sealed class UnsupportedRangePackage(string packageId, string versionRange)
{
    public string PackageId { get; } = packageId;

    /// <summary>
    /// The original, unmodified version range/floating version string as written in the
    /// project, e.g. "[1.0,2.0)" or "1.0.*-*".
    /// </summary>
    public string VersionRange { get; } = versionRange;
}

internal sealed class SkippedUpdatePackage(
    string packageId,
    NuGetVersion version,
    SkippedUpdateReason reason
)
{
    public string PackageId { get; } = packageId;

    /// <summary>The newer version that exists but wasn't applied.</summary>
    public NuGetVersion Version { get; } = version;
    public SkippedUpdateReason Reason { get; } = reason;
}

internal record PackageMetadata(
    NuGetVersion Version,
    IEnumerable<NuGet.Frameworks.NuGetFramework> TargetFrameworks,
    PackageDeprecationMetadata? DeprecationMetadata,
    IEnumerable<PackageVulnerabilityMetadata>? Vulnerabilities,
    string? LicenseExpression = null,
    DateTimeOffset? Published = null,
    bool BlockedByMinPublishAge = false
);
