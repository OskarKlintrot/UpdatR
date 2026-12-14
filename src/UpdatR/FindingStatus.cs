namespace UpdatR;

/// <summary>
/// What an update did to a deprecated or vulnerable package reference - see
/// <see cref="DeprecatedPackage.Outcomes"/> and <see cref="VulnerablePackage.Outcomes"/>.
/// Deprecation and vulnerabilities are judged separately, so the same reference can e.g. be
/// <see cref="FixedByUpdate"/> for a vulnerability but <see cref="IntroducedByUpdate"/> for a
/// deprecation.
/// </summary>
public enum FindingStatus
{
    /// <summary>The installed version was flagged; the version it was updated to isn't.</summary>
    FixedByUpdate,

    /// <summary>Both the installed version and the version it was updated to are flagged.</summary>
    NotFixedByUpdate,

    /// <summary>
    /// The installed version is flagged and wasn't updated, e.g. because no newer version exists
    /// or a newer version was skipped - see <see cref="Summary.SkippedUpdatePackages"/>.
    /// </summary>
    NotUpdated,

    /// <summary>The installed version wasn't flagged; the version it was updated to is.</summary>
    IntroducedByUpdate,
}
