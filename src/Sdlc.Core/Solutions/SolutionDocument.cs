using System.Globalization;
using FluentResults;
using Sdlc.Core.Artifacts;
using Sdlc.Core.Cycles;
using Sdlc.Core.Init;
using YamlDotNet.Core;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace Sdlc.Core.Solutions;

/// <summary>Where a governed solution's code came from.</summary>
/// <remarks>
/// A historical fact, and the one key that must never change. It decided whether a profile's defaults
/// bind until <see cref="SolutionStandard"/> existed, and now it only decides what that key means when
/// it is absent: a scaffolded solution starts on the profile's patterns, an adopted one on its own.
/// </remarks>
public enum SolutionOrigin
{
    /// <summary>The framework created the solution, so its defaults are the solution's defaults.</summary>
    Scaffolded,

    /// <summary>The code existed first. Constraints govern the change, never what predates adoption.</summary>
    Adopted,
}

/// <summary>Which code standard this solution's new work is held to.</summary>
/// <remarks>
/// Separate from <see cref="SolutionOrigin"/> because the two answer different questions and only one of
/// them is allowed to move. The origin is where the code came from, and it is a historical fact. The
/// standard is a decision a team is entitled to revisit, and an adopted solution that has decided to
/// migrate needs somewhere to say so.
/// <para>
/// Deriving it from the origin is what the framework did before this key existed, and it left no way to
/// opt in: a team that wanted the profile's conventions had the origin saying the surrounding code wins
/// for the life of the repository. D-56.
/// </para>
/// </remarks>
public enum SolutionStandard
{
    /// <summary>The surrounding code wins. What an adopted solution starts as.</summary>
    Existing,

    /// <summary>The profile's patterns win, and a plan departing from them has to say why.</summary>
    Profile,
}

/// <summary>Whether a person's approval is required before a cycle is built.</summary>
/// <remarks>
/// <para><strong>It switches the person's signature, never the gate.</strong> Under
/// <see cref="None"/> every planning document is still interrogated and a blocking finding still stops the
/// build (D-27); what is not required is an <c>approval.md</c>. An approval a person places anyway is
/// honoured in full, a refusal included (D-137).</para>
/// <para>A key in <c>solution.md</c> because a person writes that file. Anywhere an agent writes -- a cycle's
/// documents, an environment variable, an option -- would be a gate the agent could open itself.</para>
/// </remarks>
public enum ApprovalRequirement
{
    /// <summary>A person approves the three planning documents before the build. The default.</summary>
    Required,

    /// <summary>The documents interrogated clean are what is built, and no person signs them.</summary>
    None,
}

/// <summary>
/// What a solution is, where its code came from, and where it is pushed.
/// </summary>
/// <remarks>
/// <para>A few keys and no more. There is deliberately no baseline field: constraints govern a change
/// rather than code that predates adoption, so an existing repository is not in violation on its first
/// day and has nothing to record as forgiven. <c>standard</c> is not one either -- it says which
/// conventions new work follows, and nothing at all about the code already there.</para>
/// <para><strong><c>platform</c> is recorded rather than inferred, and that is the whole reason it is a
/// key.</strong> A solution with no pipeline is either local by choice or a broken install, and nothing
/// on disk tells those apart -- so <c>doctor</c> reported every local repository as missing the one check
/// that is the guarantee, which is true and useless. Absent, it reads as GitHub: that is what every
/// solution adopted before the key existed chose by default, so reading it any other way would silently
/// reclassify them (D-53).</para>
/// </remarks>
/// <param name="Origin">Where the code came from.</param>
/// <param name="Standard">Which conventions this solution's new work follows.</param>
/// <para><strong><c>integration_branch</c> names where approved plans wait and built cycles land</strong>
/// (D-83). The factory checks it out and targets it, and a cycle's diff is measured from where it
/// diverged from it, so the framework has to know the name. Absent, it reads as
/// <see cref="DefaultIntegrationBranch"/>; a solution with no such branch still measures from its
/// default branch, because the branch named here is tried first and only when it exists.</para>
/// <param name="Platform">Where it is pushed, and whether a pull-request check governs the merge.</param>
/// <param name="IntegrationBranch">The integration branch: where plans wait and built cycles land.</param>
/// <param name="Telemetry">
/// Where production's errors are read from, as <c>appinsights:&lt;application id&gt;</c>, or null when the
/// solution declares none (D-89). Optional, and written only when set: most solutions have no Operate run.
/// The tracker Operate files into is the platform's own, so it needs no key of its own.
/// </param>
/// <param name="Approval">
/// Whether a person approves each cycle before it is built. Absent reads as
/// <see cref="ApprovalRequirement.Required"/>, for the reason every added key does (D-53): a solution adopted
/// before the key existed keeps the gate it had (D-137).
/// </param>
/// <param name="CoverageFloor">
/// The whole-codebase line rate at or above which the codebase need not hold its baseline, as a fraction
/// (D-157). Absent reads as <see cref="DefaultCoverageFloor"/>. Below it, the codebase may not fall at all.
/// </param>
/// <param name="BuildTools">
/// The commands the build's own process may run beyond the ones every build is given, each a bare command name or
/// one command line that starts with one (D-202, D-224). Absent reads as none, which is what every build had before the key existed.
/// </param>
/// <param name="SuiteCommand">
/// The one command line that runs the solution's whole suite when a merge into a run's branch is checked, in place of
/// <c>dotnet build</c> and <c>dotnet test</c> (D-242). Absent reads as none, and the merge is checked as it was before the
/// key existed.
/// </param>
public sealed record SolutionDocument(
    SolutionOrigin Origin,
    SolutionStandard Standard,
    Platform Platform = Platform.GitHub,
    string IntegrationBranch = SolutionDocument.DefaultIntegrationBranch,
    string? Telemetry = null,
    ApprovalRequirement Approval = ApprovalRequirement.Required,
    double CoverageFloor = SolutionDocument.DefaultCoverageFloor,
    IReadOnlyList<string>? BuildTools = null,
    string? SuiteCommand = null)
{
    /// <summary>The commands the build's own process may run beyond its own, never null.</summary>
    public IReadOnlyList<string> ExtraBuildTools => BuildTools ?? [];

    /// <summary>The integration branch a solution has when it names none. D-83.</summary>
    public const string DefaultIntegrationBranch = "development";

    /// <summary>The coverage floor a solution has when it names none. D-157.</summary>
    /// <remarks>
    /// <strong>Absent loosens rather than keeps, unlike the other added keys</strong> (D-53). What it loosens
    /// is a check that refused cycles which did nothing wrong: a codebase measured at 99% had twenty uncovered
    /// lines of headroom, and one file the coverage tool cannot see used them up. Nothing a cycle did is
    /// refused under it that would have passed before, so no solution blocks on the upgrade.
    /// </remarks>
    public const double DefaultCoverageFloor = 0.80;

    /// <summary>
    /// What the standard is when the key is absent.
    /// </summary>
    /// <remarks>
    /// The origin decided this on its own before the key existed, so deriving the absent value from it
    /// reads every solution adopted before now exactly as it already behaved. Defaulting to
    /// <see cref="SolutionStandard.Profile"/> instead would hold a decade of existing code's successors
    /// to conventions nobody chose, silently, on the next upgrade of the binary.
    /// </remarks>
    /// <param name="origin">Where the code came from.</param>
    /// <returns>The standard that origin implies.</returns>
    public static SolutionStandard DefaultFor(SolutionOrigin origin) => origin switch
    {
        SolutionOrigin.Scaffolded => SolutionStandard.Profile,
        SolutionOrigin.Adopted => SolutionStandard.Existing,
        _ => throw new ArgumentOutOfRangeException(nameof(origin)),
    };

    /// <summary>
    /// The frontmatter keys, in the order the file carries them.
    /// </summary>
    /// <remarks>
    /// <strong>One home for the block, because three callers write it and a key added to two of them is
    /// a migration that silently does not take.</strong> Adoption writes it, <c>draft solution</c> writes
    /// it beside the real file, and adoption prints it again when a flag asks for a standard the
    /// protected file will not let it change. Each had its own list, with nothing asserting the three
    /// agreed -- the shape F-22 names, one level down.
    /// </remarks>
    /// <param name="origin">Where the code came from.</param>
    /// <param name="standard">Which conventions new work follows.</param>
    /// <param name="platform">Where it is pushed.</param>
    /// <param name="integrationBranch">Where approved plans wait and built cycles land.</param>
    /// <param name="telemetry">Where production's errors are read from, or null to leave the key out.</param>
    /// <param name="approval">
    /// Whether a person approves each cycle. Always written, unlike telemetry: the default is the one a team
    /// may want to change, and a key it cannot see is one it does not know it has.
    /// </param>
    /// <param name="coverageFloor">The coverage floor. Always written, for the reason the approval is.</param>
    /// <param name="buildTools">The build's extra commands, or null or empty to leave the key out, as telemetry is.</param>
    /// <param name="suiteCommand">The command that runs the whole suite, or null to leave the key out, as telemetry is.</param>
    /// <returns>One line per key, without the fences.</returns>
    public static string[] Keys(
        SolutionOrigin origin,
        SolutionStandard standard,
        Platform platform,
        string integrationBranch = DefaultIntegrationBranch,
        string? telemetry = null,
        ApprovalRequirement approval = ApprovalRequirement.Required,
        double coverageFloor = DefaultCoverageFloor,
        IReadOnlyList<string>? buildTools = null,
        string? suiteCommand = null) =>
    [
        "origin: " + NameOf(origin),
        "standard: " + NameOf(standard),
        "platform: " + NameOf(platform),
        "integration_branch: " + integrationBranch,
        "approval: " + NameOf(approval),
        "coverage_floor: " + FloorName(coverageFloor),
        .. telemetry is null ? Array.Empty<string>() : ["telemetry: " + telemetry],
        .. buildTools is null or { Count: 0 } ? Array.Empty<string>() : ["build_tools: " + string.Join(", ", buildTools)],
        .. suiteCommand is null ? Array.Empty<string>() : ["suite_command: " + suiteCommand],
    ];

    /// <summary>
    /// Reads a <c>solution.md</c>.
    /// </summary>
    /// <param name="text">The file's contents.</param>
    /// <param name="source">What to call it in an error message.</param>
    /// <returns>The document, or a failure saying what is wrong with it.</returns>
    public static Result<SolutionDocument> Read(string text, string source)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentException.ThrowIfNullOrWhiteSpace(source);

        Result<FrontmatterDocument> split = Frontmatter.Read(text, source);
        if (split.IsFailed)
        {
            return split.ToResult<SolutionDocument>();
        }

        Shape? shape;
        try
        {
            shape = new DeserializerBuilder()
                .WithNamingConvention(UnderscoredNamingConvention.Instance)
                .IgnoreUnmatchedProperties()
                .Build()
                .Deserialize<Shape>(split.Value.Yaml);
        }
        catch (YamlException error)
        {
            return Result.Fail<SolutionDocument>(string.Create(
                CultureInfo.InvariantCulture,
                $"{source}: the frontmatter is not valid YAML. {error.Message}"));
        }

        List<IError> errors = [];

        if (!TryReadOrigin(shape?.Origin, out SolutionOrigin origin))
        {
            errors.Add(new Error(string.Create(
                CultureInfo.InvariantCulture,
                $"{source}: origin is '{shape?.Origin}'. Expected scaffolded or adopted.")));
        }

        // Absent is GitHub, which is what the option defaulted to before this key existed. A missing key
        // is not a malformed one: every solution adopted before now would otherwise fail to read at all.
        if (!TryReadPlatform(shape?.Platform, out Platform platform))
        {
            errors.Add(new Error(string.Create(
                CultureInfo.InvariantCulture,
                $"{source}: platform is '{shape?.Platform}'. Expected github, azure-devops or local.")));
        }

        // Absent derives from the origin, which decided this alone before the key existed. A value
        // nobody recognises still fails, for the reason a misspelt platform does.
        if (!TryReadStandard(shape?.Standard, origin, out SolutionStandard standard))
        {
            errors.Add(new Error(string.Create(
                CultureInfo.InvariantCulture,
                $"{source}: standard is '{shape?.Standard}'. Expected existing or profile.")));
        }

        // Absent is the default, for the reason the other added keys are: a file written before the key
        // existed must still read. A value git would refuse as a branch name fails, because the factory
        // would check it out and every diff would be measured from it.
        string integration = string.IsNullOrWhiteSpace(shape?.IntegrationBranch)
            ? DefaultIntegrationBranch
            : shape.IntegrationBranch.Trim();

        if (!IsBranchName(integration))
        {
            errors.Add(new Error(string.Create(
                CultureInfo.InvariantCulture,
                $"{source}: integration_branch is '{integration}', which git would not take as a branch name.")));
        }

        // Absent is required, the gate every solution had before the key existed. A value nobody recognises
        // fails rather than reading as either: `approval: no` is a typo of something, and guessing which
        // would either open a gate a person meant shut or shut one they meant open.
        if (!TryReadApproval(shape?.Approval, out ApprovalRequirement approval))
        {
            errors.Add(new Error(string.Create(
                CultureInfo.InvariantCulture,
                $"{source}: approval is '{shape?.Approval}'. Expected required or none.")));
        }

        // Absent is the default. A value that is not a whole percentage fails rather than reading as either
        // end: `coverage_floor: 0.8` is most likely 80% meant, and reading it as nothing would switch the
        // floor off for the codebase it was meant to hold.
        if (!TryReadFloor(shape?.CoverageFloor, out double floor))
        {
            errors.Add(new Error(string.Create(
                CultureInfo.InvariantCulture,
                $"{source}: coverage_floor is '{shape?.CoverageFloor}'. Expected a whole percentage from 0 to 100, such as 80%.")));
        }

        // Absent is none. Each entry is a bare command, or one command line that starts with one (D-224), because the
        // binary allows `Bash(<entry> *)` for it: a wildcard, a path in place of the command or anything a shell reads
        // as more than one command would allow something other than what the person named.
        List<string> tools = [];
        foreach (string written in (shape?.BuildTools ?? string.Empty).Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            string tool = string.Join(' ', written.Split(' ', StringSplitOptions.RemoveEmptyEntries));

            if (!IsCommandLine(tool))
            {
                errors.Add(new Error(string.Create(
                    CultureInfo.InvariantCulture,
                    $"{source}: build_tools names '{written}'. Expected commands separated by commas, each a bare command name or one command line that starts with one, such as pwsh, docker build -- no wildcard, path in place of the command, quote, variable or second command.")));
            }
            else if (!tools.Contains(tool, StringComparer.Ordinal))
            {
                tools.Add(tool);
            }
        }

        // Absent is none, and a merge is checked by the native build and runner as before (D-242). The binary starts it
        // without a shell, so it is held to the shape a build_tools entry is: a bare command name, then words that are
        // only words. Anything a shell would read as more would reach the command as a literal argument instead.
        string? suite = string.IsNullOrWhiteSpace(shape?.SuiteCommand)
            ? null
            : string.Join(' ', shape.SuiteCommand.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));

        if (suite is not null && !IsCommandLine(suite))
        {
            errors.Add(new Error(string.Create(
                CultureInfo.InvariantCulture,
                $"{source}: suite_command is '{shape?.SuiteCommand?.Trim()}'. Expected one command line that starts with a bare command name, such as pwsh eng/suite.ps1 -- no wildcard, path in place of the command, quote, variable or second command.")));
        }

        return errors.Count > 0
            ? Result.Fail<SolutionDocument>(errors)
            : Result.Ok(new SolutionDocument(
                origin,
                standard,
                platform,
                integration,
                string.IsNullOrWhiteSpace(shape?.Telemetry) ? null : shape.Telemetry.Trim(),
                approval,
                floor,
                tools.Count == 0 ? null : tools,
                suite));
    }

    /// <summary>Whether a build tool's name is a bare command: letters, digits, dots, hyphens and underscores.</summary>
    /// <param name="name">The name as written.</param>
    /// <returns>True when the binary may allow <c>Bash(&lt;name&gt; *)</c> for it.</returns>
    public static bool IsCommandName(string name) =>
        !string.IsNullOrEmpty(name)
        && char.IsAsciiLetterOrDigit(name[0])
        && name.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or '_');

    /// <summary>
    /// Whether a build tool entry is one command: a bare command name, then any words that fix the command line it
    /// starts, such as <c>docker build</c> or <c>pwsh -File scripts/evidence.ps1</c> (D-224).
    /// </summary>
    /// <remarks>
    /// The words after the command may hold a relative path, an option or a value, and nothing a shell reads as
    /// something else: no wildcard, quote, variable, redirection, escape or second command. Each word is checked
    /// apart, so a line that reads as one command to a person reads as one to the host's permission rule.
    /// </remarks>
    /// <param name="entry">The entry, its words separated by single spaces.</param>
    /// <returns>True when the binary may allow <c>Bash(&lt;entry&gt; *)</c> for it.</returns>
    public static bool IsCommandLine(string entry)
    {
        if (string.IsNullOrEmpty(entry))
        {
            return false;
        }

        string[] words = entry.Split(' ');

        return IsCommandName(words[0])
            && words.Skip(1).All(word => word.Length > 0
                && !word.Contains("..", StringComparison.Ordinal)
                && word.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or '_' or '/' or ':' or '=' or '@' or '+' or '%'));
    }

    /// <summary>
    /// Reads the solution document of a solution on disk.
    /// </summary>
    /// <param name="solutionRoot">The solution's root.</param>
    /// <param name="cancellationToken">Token observed while reading.</param>
    /// <returns>The document, or a failure naming the path.</returns>
    public static async Task<Result<SolutionDocument>> ReadFile(
        string solutionRoot,
        CancellationToken cancellationToken)
    {
        string path = PathIn(solutionRoot);

        if (!File.Exists(path))
        {
            string draft = DraftPathIn(solutionRoot);

            return Result.Fail<SolutionDocument>(File.Exists(draft)
                ? string.Create(
                    CultureInfo.InvariantCulture,
                    $"{path} has not been placed yet. Adoption wrote it as {draft}: fill in the paragraph there, then rename it into place.")
                : string.Create(
                    CultureInfo.InvariantCulture,
                    $"{path} does not exist. This repository holds no governed solution yet; run 'sdlc init'."));
        }

        string text = await File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false);
        return Read(text, path);
    }

    /// <summary>
    /// Reads the solution document, or the draft adoption wrote of it when a person has not placed it yet.
    /// </summary>
    /// <remarks>
    /// For a caller that needs the <em>keys</em> and nothing else -- the origin, the platform, the
    /// integration branch. Adoption writes the document as a draft (D-94), so between adoption and the
    /// rename those keys exist only there. Reading the placed file alone would have a second run of
    /// <c>sdlc init</c> find no recorded origin and decide a fresh one, which on a repository holding the
    /// hooks adoption just committed would reclassify a new solution as adopted. Never used for whether a
    /// solution is ready: that is the placed file's question, and <c>doctor</c> asks it.
    /// </remarks>
    /// <param name="solutionRoot">The solution's root.</param>
    /// <param name="cancellationToken">Token observed while reading.</param>
    /// <returns>The document, the draft's keys, or a failure when neither is readable.</returns>
    public static async Task<Result<SolutionDocument>> ReadFileOrDraft(
        string solutionRoot,
        CancellationToken cancellationToken)
    {
        string draft = DraftPathIn(solutionRoot);

        return File.Exists(PathIn(solutionRoot)) || !File.Exists(draft)
            ? await ReadFile(solutionRoot, cancellationToken).ConfigureAwait(false)
            : Read(await File.ReadAllTextAsync(draft, cancellationToken).ConfigureAwait(false), draft);
    }

    /// <summary>Where the draft of the solution document sits, beside the real one.</summary>
    /// <param name="solutionRoot">The solution's root.</param>
    /// <returns>The draft's absolute path.</returns>
    public static string DraftPathIn(string solutionRoot) =>
        Path.Combine(Path.GetDirectoryName(PathIn(solutionRoot)) ?? solutionRoot, WriteSolutionDraft.DraftFileName);

    /// <summary>
    /// The integration branch a solution on disk names, or the default when it cannot be read.
    /// </summary>
    /// <remarks>
    /// Never a failure. Every caller is measuring a diff, and a missing or malformed solution document is
    /// reported by <c>doctor</c> and by every command that reads the whole file; refusing to measure over
    /// it here would be a second report of the same thing from somewhere that cannot fix it.
    /// </remarks>
    /// <param name="solutionRoot">The solution's root.</param>
    /// <param name="cancellationToken">Token observed while reading.</param>
    /// <returns>The branch name.</returns>
    public static async Task<string> IntegrationBranchOf(string solutionRoot, CancellationToken cancellationToken)
    {
        if (!File.Exists(PathIn(solutionRoot)) && !File.Exists(DraftPathIn(solutionRoot)))
        {
            return DefaultIntegrationBranch;
        }

        Result<SolutionDocument> read = await ReadFileOrDraft(solutionRoot, cancellationToken).ConfigureAwait(false);
        return read.IsSuccess ? read.Value.IntegrationBranch : DefaultIntegrationBranch;
    }

    /// <summary>
    /// Whether a solution on disk requires a person's approval, reading as required when it cannot tell.
    /// </summary>
    /// <remarks>
    /// <strong>Never a failure, and never <see cref="ApprovalRequirement.None"/> by default.</strong> The
    /// gate asks this, and "could not tell" must never read as the permissive answer: a missing, unplaced
    /// or malformed document reads as required, which is the gate the solution had before the key existed.
    /// A malformed document is reported by <c>doctor</c> and by every command that reads the whole file.
    /// The draft adoption wrote is not read: a key nobody has placed is not one a person has decided.
    /// </remarks>
    /// <param name="solutionRoot">The solution's root.</param>
    /// <param name="cancellationToken">Token observed while reading.</param>
    /// <returns>The requirement.</returns>
    public static async Task<ApprovalRequirement> ApprovalOf(string solutionRoot, CancellationToken cancellationToken)
    {
        if (!File.Exists(PathIn(solutionRoot)))
        {
            return ApprovalRequirement.Required;
        }

        Result<SolutionDocument> read = await ReadFile(solutionRoot, cancellationToken).ConfigureAwait(false);
        return read.IsSuccess ? read.Value.Approval : ApprovalRequirement.Required;
    }

    /// <summary>
    /// The coverage floor a solution on disk declares, or null when it cannot tell.
    /// </summary>
    /// <remarks>
    /// <strong>Never a failure, and never the default when the file cannot be read.</strong> A floor lets a
    /// fall through, so "could not tell" reads as no floor at all: the codebase holds its baseline, which is
    /// the check every solution had before the key existed. A malformed document is reported by
    /// <c>doctor</c> and by every command that reads the whole file. Read from the working tree, as the
    /// approval is: only a person writes the file, so a cycle cannot lower the floor it is held to.
    /// </remarks>
    /// <param name="solutionRoot">The solution's root.</param>
    /// <param name="cancellationToken">Token observed while reading.</param>
    /// <returns>The floor, or null.</returns>
    public static async Task<double?> CoverageFloorOf(string solutionRoot, CancellationToken cancellationToken)
    {
        if (!File.Exists(PathIn(solutionRoot)))
        {
            return null;
        }

        Result<SolutionDocument> read = await ReadFile(solutionRoot, cancellationToken).ConfigureAwait(false);
        return read.IsSuccess ? read.Value.CoverageFloor : null;
    }

    /// <summary>How a coverage floor is written in the file.</summary>
    /// <param name="floor">The floor, as a fraction.</param>
    /// <returns>It as a whole percentage, such as <c>80%</c>.</returns>
    public static string FloorName(double floor) =>
        string.Create(CultureInfo.InvariantCulture, $"{Math.Round(floor * 100):0}%");

    /// <summary>Where the solution document lives inside a solution.</summary>
    /// <param name="solutionRoot">The solution's root.</param>
    /// <returns>The path, whether or not the file is there.</returns>
    public static string PathIn(string solutionRoot) =>
        Path.Combine(solutionRoot, Cycle.SdlcDirectoryName, Cycle.SolutionFileName);

    /// <summary>How an origin is written in the file.</summary>
    /// <param name="origin">The origin.</param>
    /// <returns>Its name.</returns>
    public static string NameOf(SolutionOrigin origin) => origin switch
    {
        SolutionOrigin.Scaffolded => "scaffolded",
        SolutionOrigin.Adopted => "adopted",
        _ => throw new ArgumentOutOfRangeException(nameof(origin)),
    };

    /// <summary>How a standard is written in the file.</summary>
    /// <param name="standard">The standard.</param>
    /// <returns>Its name.</returns>
    public static string NameOf(SolutionStandard standard) => standard switch
    {
        SolutionStandard.Existing => "existing",
        SolutionStandard.Profile => "profile",
        _ => throw new ArgumentOutOfRangeException(nameof(standard)),
    };

    /// <summary>How a platform is written in the file.</summary>
    /// <param name="platform">The platform.</param>
    /// <returns>Its name.</returns>
    public static string NameOf(Platform platform) => platform switch
    {
        Platform.GitHub => "github",
        Platform.AzureDevOps => "azure-devops",
        Platform.Local => "local",
        _ => throw new ArgumentOutOfRangeException(nameof(platform)),
    };

    /// <summary>How an approval requirement is written in the file.</summary>
    /// <param name="approval">The requirement.</param>
    /// <returns>Its name.</returns>
    public static string NameOf(ApprovalRequirement approval) => approval switch
    {
        ApprovalRequirement.Required => "required",
        ApprovalRequirement.None => "none",
        _ => throw new ArgumentOutOfRangeException(nameof(approval)),
    };

    /// <summary>
    /// Reads the approval key, treating its absence as required.
    /// </summary>
    /// <param name="text">The value, or null when the key is absent.</param>
    /// <param name="approval">The requirement read.</param>
    /// <returns>True unless a value was given that is neither of the two.</returns>
    public static bool TryReadApproval(string? text, out ApprovalRequirement approval)
    {
        approval = ApprovalRequirement.Required;

        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }

        switch (text.Trim())
        {
            case string required when required.Equals("required", StringComparison.OrdinalIgnoreCase):
                return true;
            case string none when none.Equals("none", StringComparison.OrdinalIgnoreCase):
                approval = ApprovalRequirement.None;
                return true;
            default:
                return false;
        }
    }

    /// <summary>
    /// Reads the coverage floor key, treating its absence as the default.
    /// </summary>
    /// <param name="text">The value, such as <c>80%</c> or <c>80</c>, or null when the key is absent.</param>
    /// <param name="floor">The floor read, as a fraction.</param>
    /// <returns>True unless a value was given that is not a whole percentage from 0 to 100.</returns>
    public static bool TryReadFloor(string? text, out double floor)
    {
        floor = DefaultCoverageFloor;

        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }

        string number = text.Trim().TrimEnd('%').TrimEnd();

        if (!int.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out int percent) || percent > 100)
        {
            return false;
        }

        floor = percent / 100.0;
        return true;
    }

    /// <summary>
    /// Reads the platform key, treating its absence as GitHub.
    /// </summary>
    /// <remarks>
    /// Unlike <see cref="TryReadOrigin"/>, a missing value succeeds. The key was added after solutions
    /// had been adopted, and refusing to read a file written before it existed would make an upgrade of
    /// the binary look like a corrupted repository. A value nobody recognises still fails: that is a typo,
    /// and reading <c>platform: gitub</c> as GitHub would hide it.
    /// </remarks>
    private static bool TryReadPlatform(string? text, out Platform platform)
    {
        platform = Platform.GitHub;

        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }

        switch (text.Trim().Replace("-", string.Empty, StringComparison.Ordinal))
        {
            case string github when github.Equals("github", StringComparison.OrdinalIgnoreCase):
                platform = Platform.GitHub;
                return true;
            case string ado when ado.Equals("azuredevops", StringComparison.OrdinalIgnoreCase)
                || ado.Equals("ado", StringComparison.OrdinalIgnoreCase):
                platform = Platform.AzureDevOps;
                return true;
            case string local when local.Equals("local", StringComparison.OrdinalIgnoreCase):
                platform = Platform.Local;
                return true;
            default:
                return false;
        }
    }

    /// <summary>
    /// Reads the standard key, deriving its absence from the origin.
    /// </summary>
    /// <remarks>
    /// Absent succeeds, on the same terms as <see cref="TryReadPlatform"/>: the key was added after
    /// solutions had been adopted, and refusing to read a file written before it existed would make an
    /// upgrade of the binary look like a corrupted repository.
    /// </remarks>
    /// <param name="text">The value, or null when the key is absent.</param>
    /// <param name="origin">Where the code came from, which decides what absent means.</param>
    /// <param name="standard">The standard read.</param>
    /// <returns>True unless a value was given that is neither of the two.</returns>
    private static bool TryReadStandard(string? text, SolutionOrigin origin, out SolutionStandard standard)
    {
        standard = DefaultFor(origin);

        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }

        switch (text.Trim())
        {
            case string existing when existing.Equals("existing", StringComparison.OrdinalIgnoreCase):
                standard = SolutionStandard.Existing;
                return true;
            case string profile when profile.Equals("profile", StringComparison.OrdinalIgnoreCase):
                standard = SolutionStandard.Profile;
                return true;
            default:
                return false;
        }
    }

    /// <summary>
    /// Whether git would take a name as a branch, by the rules of <c>git check-ref-format</c> that a
    /// person is likely to break.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns>True when it is usable.</returns>
    private static bool IsBranchName(string name) =>
        name.Length > 0
        && !name.StartsWith('-')
        && !name.StartsWith('/')
        && !name.EndsWith('/')
        && !name.EndsWith(".lock", StringComparison.Ordinal)
        && !name.Contains("..", StringComparison.Ordinal)
        && !name.Contains("//", StringComparison.Ordinal)
        && !name.Contains("@{", StringComparison.Ordinal)
        && !name.Any(c => char.IsWhiteSpace(c) || char.IsControl(c) || "~^:?*[\\".Contains(c, StringComparison.Ordinal));

    private static bool TryReadOrigin(string? text, out SolutionOrigin origin)
    {
        origin = default;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        switch (text.Trim())
        {
            case string scaffolded when scaffolded.Equals("scaffolded", StringComparison.OrdinalIgnoreCase):
                origin = SolutionOrigin.Scaffolded;
                return true;
            case string adopted when adopted.Equals("adopted", StringComparison.OrdinalIgnoreCase):
                origin = SolutionOrigin.Adopted;
                return true;
            default:
                return false;
        }
    }

    // CA1812 does not fire: it is in NoWarn repository-wide, so the attribute that stood
    // here suppressed nothing and its justification -- "scoped here rather than suppressed
    // repository-wide" -- asserted the inverse of what the build does. Kept as a comment,
    // which reads the same and claims nothing: this shape is constructed by YamlDotNet
    // through reflection, which is why it looks dead. F-18.
    private sealed class Shape
    {
        public string? Origin { get; set; }

        public string? Standard { get; set; }

        public string? Platform { get; set; }

        public string? IntegrationBranch { get; set; }

        public string? Telemetry { get; set; }

        public string? Approval { get; set; }

        public string? CoverageFloor { get; set; }

        public string? BuildTools { get; set; }

        public string? SuiteCommand { get; set; }
    }

}
