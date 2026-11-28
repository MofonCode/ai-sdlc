using System.Globalization;

namespace Sdlc.Core.Chain;

/// <summary>
/// Which pull-request checks each release added or tightened, so a cycle a newer release refuses on a check that
/// changed after it passed is told so, and a person may accept it rather than rebuild it (D-237).
/// </summary>
/// <remarks>
/// <para><strong>Why it is needed.</strong> A series moved to a newer release partway through, to take a fix, had its
/// finished cycles judged again by checks that did not exist when they passed. Nothing they did changed; the rules did.
/// Remediating them spends a build on a cycle that was right when it was made.</para>
/// <para><strong>Kept by hand, in the change that moves a check.</strong> A check added, or one that refuses something
/// it passed before, gets an entry here naming the check as it reports itself and the release line it ships in. A check
/// loosened, or one only reworded, gets none: nothing it passed before is refused.</para>
/// <para><strong>Which release judged a cycle</strong> is the newest release any of its findings rounds records (D-131,
/// D-160): a cycle interrogated again under the newer release was judged by it, and accepts nothing.</para>
/// </remarks>
public static class CheckChanges
{
    /// <summary>One check added or tightened.</summary>
    /// <param name="Check">The check, by the name it reports.</param>
    /// <param name="Release">The release line it changed in, as in <c>0.61</c>.</param>
    /// <param name="What">What changed, in a sentence a person accepting it reads.</param>
    public sealed record Change(string Check, string Release, string What);

    /// <summary>Every check added or tightened, oldest release first. Empty until a release tightens one.</summary>
    public static IReadOnlyList<Change> All { get; } = [];

    /// <summary>The change to a check made after the release that judged a cycle, or null when there is none.</summary>
    /// <param name="check">The check, by the name it reports.</param>
    /// <param name="judged">The release that judged the cycle, as a round records it; null when no round records one.</param>
    /// <param name="changes">The changes to read: <see cref="All"/>, or a list a test gives.</param>
    /// <returns>The latest such change, or null.</returns>
    public static Change? ChangedSince(string check, string? judged, IReadOnlyList<Change> changes)
    {
        ArgumentNullException.ThrowIfNull(changes);

        if (Line(judged) is not { } was)
        {
            return null;
        }

        return changes
            .Where(change => string.Equals(change.Check, check, StringComparison.Ordinal) && Line(change.Release) is { } at && at > was)
            .OrderBy(change => Line(change.Release))
            .LastOrDefault();
    }

    /// <summary>The newer of two releases by their line, either possibly null.</summary>
    /// <param name="first">One release.</param>
    /// <param name="second">The other.</param>
    /// <returns>The newer, or whichever is not null.</returns>
    public static string? Newer(string? first, string? second) =>
        Line(first) is not { } a ? second : Line(second) is not { } b ? first : a >= b ? first : second;

    /// <summary>A release's line, <c>major.minor</c>, from <c>0.61</c>, <c>0.61.4</c> or <c>0.61.0-local</c>.</summary>
    private static Version? Line(string? release)
    {
        if (string.IsNullOrWhiteSpace(release))
        {
            return null;
        }

        string[] parts = release.Trim().Split('-')[0].Split('.');

        return parts.Length >= 2
            && int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out int major)
            && int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int minor)
                ? new Version(major, minor)
                : null;
    }
}
