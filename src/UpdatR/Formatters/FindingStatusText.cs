using System.Globalization;

namespace UpdatR.Formatters;

internal static class FindingStatusText
{
    public static string Label(FindingStatus status, bool vulnerable) =>
        status switch
        {
            FindingStatus.FixedByUpdate => "Fixed by update",
            FindingStatus.NotFixedByUpdate => vulnerable
                ? "Still vulnerable after update"
                : "Still deprecated after update",
            FindingStatus.NotUpdated => "Not updated",
            FindingStatus.IntroducedByUpdate => vulnerable
                ? "Vulnerable after update"
                : "Deprecated after update",
            _ => throw new ArgumentOutOfRangeException(nameof(status), status, null),
        };

    public static string Emoji(FindingStatus status) =>
        status switch
        {
            FindingStatus.FixedByUpdate => "✅",
            FindingStatus.NotUpdated => "❌",
            _ => "⚠️",
        };

    /// <summary>
    /// E.g. "2 fixed by update, 1 not updated." - or <see langword="null"/> if there are no
    /// outcomes.
    /// </summary>
    public static string? Counts(IEnumerable<FindingOutcome> outcomes, bool vulnerable)
    {
        var counts = outcomes
            .GroupBy(x => x.Status)
            .OrderBy(x => x.Key)
            .Select(x =>
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"{x.Count()} {Label(x.Key, vulnerable).ToLowerInvariant()}"
                )
            )
            .ToList();

        return counts.Count == 0 ? null : string.Join(", ", counts) + ".";
    }
}
