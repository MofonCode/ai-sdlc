using FluentResults;
using Microsoft.Extensions.DependencyInjection;
using MofonCode.Core;
using Sdlc.Core.Cycles;

namespace Sdlc.Core.Runs;

/// <summary>Which step of a wave a process is started for, when the step needs language.</summary>
public enum WaveStep
{
    /// <summary>Plan one item: a successor's intent and its spec and plan, or a parked cycle taken back and read again.</summary>
    Plan,

    /// <summary>Judge one cycle the wave's build left stopped: write the blocker it needs and park it, or leave it.</summary>
    Stops,
}

/// <summary>
/// What a wave starts for each step that needs language: the wave playbook, unattended, in a worktree of its own taken
/// from the wave's latest, for one item -- with its tools named as a build's are (D-234).
/// </summary>
/// <remarks>
/// <para><strong>One item, one process, one worktree.</strong> Only the binary writes the wave's own branch: it merges
/// what each step committed once the step ends. So two steps never edit one working copy, and a step a usage limit kills
/// loses only itself.</para>
/// <para><strong>Its skills are planning's</strong>: the intent, and the loop <c>to-plan</c> runs. Each cycle's build is a
/// process of its own, with a build's skills.</para>
/// </remarks>
public static class WaveSteps
{
    /// <summary>The skills the wave playbook runs unattended, itself or through the playbooks it runs.</summary>
    public static IReadOnlyList<string> Skills { get; } =
    [
        "wave",
        "intent",
        "to-plan",
        "spec",
        "plan",
        "interrogate",
        "refine",
        "steer",
    ];

    /// <summary>The tools a wave step's process may use: its skills, then what every build's process may use beside its own skills.</summary>
    public static IReadOnlyList<string> AllowedTools { get; } =
    [
        .. Skills.Select(skill => "Skill(sdlc:" + skill + ")"),
        .. BuildRun.AllowedTools.Where(tool => !tool.StartsWith("Skill(", StringComparison.Ordinal)),
    ];

    /// <summary>Registers this operation's handler.</summary>
    /// <param name="services">The collection to add to.</param>
    /// <returns>The same collection, for chaining.</returns>
    public static IServiceCollection AddWaveStepsRequestHandler(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        return services.AddTransient<IRequestHandler<Launch, AgentExit>, Handler>();
    }

    /// <summary>What a wave step's process is asked to do.</summary>
    /// <param name="wave">The wave's id.</param>
    /// <param name="step">Which step.</param>
    /// <param name="subject">The item's key for <see cref="WaveStep.Plan"/>; the cycle's id for <see cref="WaveStep.Stops"/>.</param>
    /// <param name="stops">For <see cref="WaveStep.Stops"/>, the file saying what stopped it and what its build handed back.</param>
    /// <param name="note">For <see cref="WaveStep.Stops"/>, the file <c>sdlc wave note</c> writes why it is taken out to (D-249).</param>
    /// <returns>The prompt.</returns>
    public static string PromptFor(string wave, WaveStep step, string subject, string? stops = null, string? note = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(wave);
        ArgumentException.ThrowIfNullOrWhiteSpace(subject);

        return step == WaveStep.Stops
            ? "/sdlc:wave " + wave.Trim() + " --unattended --step stops --cycle " + subject.Trim() + " --stops \"" + stops + "\"" + (note is null ? string.Empty : " --note \"" + note + "\"")
            : "/sdlc:wave " + wave.Trim() + " --unattended --step plan --item " + subject.Trim();
    }

    /// <summary>The arguments a wave step's process starts with, after the word <c>claude</c>.</summary>
    /// <param name="prompt">What it is asked.</param>
    /// <param name="pluginDirectory">This release's skills.</param>
    /// <param name="buildTools">The commands the solution's <c>build_tools</c> names, or none.</param>
    /// <returns>The arguments, one each; the named tools last, because the option takes every word after it.</returns>
    public static IReadOnlyList<string> ArgumentsFor(string prompt, string pluginDirectory, IReadOnlyList<string>? buildTools = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pluginDirectory);

        return
        [
            .. BuildRun.ModelArguments(),
            "--plugin-dir",
            pluginDirectory,
            "-p",
            prompt,
            .. BuildRun.OutputFormat,
            "--allowedTools",
            .. AllowedTools.Concat((buildTools ?? []).SelectMany(BuildRun.RulesFor)).Distinct(StringComparer.Ordinal),
        ];
    }

    /// <summary>Starts a wave step's process in its worktree, and waits for it.</summary>
    /// <param name="Worktree">The step's own worktree.</param>
    /// <param name="Prompt">What it is asked, from <see cref="PromptFor"/>.</param>
    /// <param name="PluginDirectory">This release's skills.</param>
    public sealed record Launch(string Worktree, string Prompt, string PluginDirectory) : IRequest<AgentExit>;

    private sealed class Handler(IAgentProcess agents) : IRequestHandler<Launch, AgentExit>
    {
        public Task<Result<AgentExit>> Handle(Launch request, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);

            return BuildRun.Start(agents, request.Worktree, tools => ArgumentsFor(request.Prompt, request.PluginDirectory, tools), cancellationToken);
        }
    }
}
