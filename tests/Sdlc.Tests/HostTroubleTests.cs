using Sdlc.Core;
using Sdlc.Core.Cycles;
using Sdlc.Core.Runs;

namespace Sdlc.Tests;

/// <summary>
/// A process that ended on its host's account -- a usage limit, a failed service, a sign-in -- told apart from one that did
/// the work and failed at it, and the run's log a person follows (D-239).
/// </summary>
[TestClass]
public sealed class HostTroubleTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 29, 2, 54, 0, TimeSpan.Zero);

    [TestMethod]
    public void A_usage_limit_with_its_reset_in_unix_seconds_is_a_limit_that_resets_then()
    {
        long reset = Now.AddHours(2).ToUnixTimeSeconds();

        var trouble = HostTrouble.Of(Exited("Claude AI usage limit reached|" + reset), didNothing: true, Now);

        Assert.IsNotNull(trouble);
        Assert.AreEqual(HostTroubleKind.Limit, trouble.Kind);
        Assert.AreEqual(Now.AddHours(2), trouble.Resets);
    }

    [TestMethod]
    public void A_limit_that_resets_at_a_time_of_day_in_a_zone_resets_at_the_next_one()
    {
        // 02:54 UTC is 21:54 the evening before in New York; midnight there is 05:00 UTC.
        var trouble = HostTrouble.Of(Exited("You've hit your limit · resets 12am (America/New_York)"), didNothing: true, Now);

        Assert.IsNotNull(trouble);
        Assert.AreEqual(HostTroubleKind.Limit, trouble.Kind);
        Assert.AreEqual(new DateTimeOffset(2026, 11, 29, 5, 0, 0, TimeSpan.Zero), trouble.Resets);
    }

    [TestMethod]
    public void A_limit_named_for_its_kind_is_a_limit_and_waits_for_its_reset()
    {
        // The host's own words in a real series: read as a failure, they were retried six times and the wave stopped.
        var session = HostTrouble.Of(
            new AgentExit(1, false, "claude exited 1 and said nothing.") { Said = "You've hit your session limit · resets 3:30am (America/New_York)" },
            didNothing: true,
            Now);

        Assert.IsNotNull(session);
        Assert.AreEqual(HostTroubleKind.Limit, session.Kind);
        Assert.AreEqual(new DateTimeOffset(2026, 11, 29, 8, 30, 0, TimeSpan.Zero), session.Resets);
        Assert.AreEqual(HostTroubleKind.Limit, HostTrouble.Of(Exited("You’ve hit your weekly Opus limit · resets 10pm (UTC)"), didNothing: true, Now)?.Kind);
    }

    [TestMethod]
    public void A_failed_service_is_unavailable_and_a_sign_in_needs_a_person()
    {
        Assert.AreEqual(HostTroubleKind.Unavailable, HostTrouble.Of(Exited("API Error: 529 overloaded_error"), didNothing: false, Now)?.Kind);
        Assert.AreEqual(HostTroubleKind.NeedsPerson, HostTrouble.Of(Exited("Invalid API key · Please run /login"), didNothing: true, Now)?.Kind);
        Assert.AreEqual(HostTroubleKind.NeedsPerson, HostTrouble.Of(new AgentExit(-1, false, "claude is not on the PATH.", NeverStarted: true), didNothing: true, Now)?.Kind);
    }

    [TestMethod]
    public void A_process_that_failed_having_done_nothing_and_said_nothing_is_host_trouble()
    {
        var trouble = HostTrouble.Of(new AgentExit(1, false, "claude exited 1 and said nothing."), didNothing: true, Now);

        Assert.IsNotNull(trouble, "The step never got as far as the work: it is not a verdict on the item.");
        Assert.AreEqual(HostTroubleKind.Unavailable, trouble.Kind);
    }

    [TestMethod]
    public void Work_that_failed_is_not_host_trouble_even_when_it_talks_about_a_rate_limit()
    {
        string handBack = "The plan bounds retries against the feed's rate limit, resets 3am backoff included. " + new string('x', 700);

        Assert.IsNull(HostTrouble.Of(Exited(handBack), didNothing: false, Now), "A long hand-back is the work's, not the host's.");
        Assert.IsNull(HostTrouble.Of(new AgentExit(1, false, "Tests failed."), didNothing: false, Now), "A process that did work and failed failed on the work's account.");
        Assert.IsNull(HostTrouble.Of(new AgentExit(0, false, null) { Said = "usage limit reached" }, didNothing: true, Now), "A clean exit is never host trouble.");
        Assert.IsNull(HostTrouble.Of(new AgentExit(-1, true, "It ran past 60 minutes and was stopped."), didNothing: true, Now), "A time limit is the run's own.");
    }

    [TestMethod]
    public void A_run_log_marks_each_level_ignores_itself_and_hands_each_event_on()
    {
        string root = Path.Combine(Path.GetTempPath(), "sdlc-log-" + Guid.NewGuid().ToString("N"));
        List<RunEvent> heard = [];

        try
        {
            RunLog log = new(RunLog.PathFor(root, RunKind.Series, "20261129_0009_30"), new Heard(heard), new FixedClock(Now));
            log.Info("Wave 1 starts.");
            log.Error("Claude's usage limit was reached.");

            string[] lines = File.ReadAllLines(log.Path);
            Assert.AreEqual(Path.Combine(root, ".sdlc", "logs", "series-20261129_0009_30.log"), log.Path);
            Assert.AreEqual("2026-11-29T02:54:00Z INFO    Wave 1 starts.", lines[0]);
            Assert.AreEqual("2026-11-29T02:54:00Z ERROR   Claude's usage limit was reached.", lines[1]);
            CollectionAssert.Contains(File.ReadAllLines(Path.Combine(root, ".sdlc", "logs", ".gitignore")).ToList(), "*", "The folder ignores itself.");
            Assert.AreEqual(2, heard.Count, "Each event also reaches whoever else listens.");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static AgentExit Exited(string said) => new(1, false, "claude exited 1 and said nothing.") { Said = said };

    private sealed class Heard(List<RunEvent> heard) : IProgress<RunEvent>
    {
        public void Report(RunEvent value) => heard.Add(value);
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
