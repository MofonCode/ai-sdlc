using System.Diagnostics.CodeAnalysis;

namespace Sdlc.Cli;

/// <summary>
/// A parsed command line: a verb, its positional arguments, and its _options.
/// </summary>
/// <remarks>
/// Hand-rolled rather than taken from a command-line library, for two reasons that are specific to
/// this tool. A pre-tool hook invokes the gate on every tool call an agent makes, so start-up is on
/// the critical path of every edit and a parser graph built per run is a cost paid thousands of
/// times a day. And the hook verb reads a JSON payload from standard input and writes a JSON
/// decision, which no argument parser helps with. The surface is <c>sdlc &lt;verb&gt; [args]
/// [--option value]</c>; if it grows past what this reads clearly, that is the moment to revisit.
/// </remarks>
internal sealed class CommandLine
{
    private readonly Dictionary<string, string?> _options;

    // Every value an option was given, in order, for the few options a command takes more than once.
    private readonly Dictionary<string, List<string>> _values;

    private CommandLine(string verb, IReadOnlyList<string> arguments, Dictionary<string, string?> options, Dictionary<string, List<string>> values)
    {
        Verb = verb;
        Arguments = arguments;
        _options = options;
        _values = values;
    }

    /// <summary>The verb, lower-cased. Empty when none was given.</summary>
    public string Verb { get; }

    /// <summary>The positional arguments after the verb, in order.</summary>
    public IReadOnlyList<string> Arguments { get; }

    /// <summary>
    /// Parses an argument vector.
    /// </summary>
    /// <param name="args">The arguments, as received.</param>
    /// <returns>The parsed line.</returns>
    public static CommandLine Parse(IReadOnlyList<string> args)
    {
        ArgumentNullException.ThrowIfNull(args);

        string verb = args.Count > 0 && !args[0].StartsWith('-')
            ? args[0].ToLowerInvariant()
            : string.Empty;

        List<string> arguments = [];
        Dictionary<string, string?> _options = new(StringComparer.OrdinalIgnoreCase);
        Dictionary<string, List<string>> values = new(StringComparer.OrdinalIgnoreCase);

        void Keep(string name, string? value)
        {
            _options[name] = value;

            if (value is not null)
            {
                if (!values.TryGetValue(name, out List<string>? all))
                {
                    values[name] = all = [];
                }

                all.Add(value);
            }
        }

        for (int index = verb.Length > 0 ? 1 : 0; index < args.Count; index++)
        {
            string current = args[index];

            if (!current.StartsWith("--", StringComparison.Ordinal))
            {
                arguments.Add(current);
                continue;
            }

            string name = current[2..];
            int equals = name.IndexOf('=', StringComparison.Ordinal);

            if (equals >= 0)
            {
                Keep(name[..equals], name[(equals + 1)..]);
                continue;
            }

            // A following token that is not itself an option is this option's value; otherwise the
            // option is a flag. That keeps `--brief` and `--for intent` in one syntax.
            bool hasValue = index + 1 < args.Count
                && !args[index + 1].StartsWith("--", StringComparison.Ordinal);

            Keep(name, hasValue ? args[++index] : null);
        }

        return new CommandLine(verb, arguments, _options, values);
    }

    /// <summary>
    /// The same line with the first positional argument removed.
    /// </summary>
    /// <remarks>
    /// For a verb that takes a sub-verb. Dropping the consumed word here means everything downstream
    /// reads argument zero as the thing it expects, rather than each handler knowing how deep it sits.
    /// </remarks>
    /// <returns>A line whose arguments start after the first.</returns>
    public CommandLine WithoutFirstArgument() =>
        new(Verb, Arguments.Count == 0 ? [] : [.. Arguments.Skip(1)], _options, _values);

    /// <summary>Whether an option was given, with or without a value.</summary>
    /// <param name="name">The option name, without leading dashes.</param>
    /// <returns>True when it was given.</returns>
    public bool HasOption(string name) => _options.ContainsKey(name);

    /// <summary>The options given that are not among those named, in the order a person would read them.</summary>
    /// <remarks>
    /// The parser accepts any option, because most verbs ignoring one they do not read costs nothing. A
    /// verb where it does cost something asks this, so an option it does not take is refused rather than
    /// silently dropped.
    /// </remarks>
    /// <param name="known">The option names the verb takes, without leading dashes.</param>
    /// <returns>Every other option given, without leading dashes.</returns>
    public IReadOnlyList<string> OptionsOtherThan(params ReadOnlySpan<string> known)
    {
        List<string> other = [];

        foreach (string name in _options.Keys)
        {
            bool taken = false;

            foreach (string candidate in known)
            {
                taken |= string.Equals(name, candidate, StringComparison.OrdinalIgnoreCase);
            }

            if (!taken)
            {
                other.Add(name);
            }
        }

        other.Sort(StringComparer.Ordinal);
        return other;
    }

    /// <summary>Reads an option's value.</summary>
    /// <param name="name">The option name, without leading dashes.</param>
    /// <param name="value">The value, when the option was given with one.</param>
    /// <returns>True when the option was given with a value.</returns>
    public bool TryOption(string name, [NotNullWhen(true)] out string? value)
    {
        value = _options.TryGetValue(name, out string? found) ? found : null;
        return value is not null;
    }

    /// <summary>Every value an option was given, in the order given, for an option a command takes more than once.</summary>
    /// <param name="name">The option name, without leading dashes.</param>
    /// <returns>The values; none when it was not given with one.</returns>
    public IReadOnlyList<string> Values(string name) => _values.TryGetValue(name, out List<string>? all) ? all : [];
}
