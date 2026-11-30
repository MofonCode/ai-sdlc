using FluentResults;
using Sdlc.Core.Solutions;

namespace Sdlc.Tests;

/// <summary>
/// The <c>suite_command</c> key in <c>solution.md</c>: the one command line that runs the whole suite when a merge into a
/// run's branch is checked, in place of the native build and runner (D-242).
/// </summary>
/// <remarks>
/// The binary starts it without a shell, so what matters is that a line a person would read as one command reaches the
/// process as that command and its words; what the merge does with it is held in <see cref="RunMergeTests"/>.
/// </remarks>
[TestClass]
public sealed class SuiteCommandTests
{
    [TestMethod]
    public void An_absent_key_reads_as_none_and_is_left_out_of_the_block()
    {
        Result<SolutionDocument> read = SolutionDocument.Read("---\norigin: adopted\n---\n", "solution.md");

        Assert.IsTrue(read.IsSuccess);
        Assert.IsNull(read.Value.SuiteCommand, "None named is the native build and runner, as every merge was before the key.");
        Assert.IsFalse(
            SolutionDocument.Keys(SolutionOrigin.Adopted, SolutionStandard.Existing, Sdlc.Core.Init.Platform.GitHub)
                .Any(key => key.StartsWith("suite_command", StringComparison.Ordinal)));
    }

    [TestMethod]
    public void A_command_line_is_read_with_its_spacing_made_single_and_written_back_the_same()
    {
        Result<SolutionDocument> read = SolutionDocument.Read(
            "---\norigin: adopted\nsuite_command: pwsh   eng/suite.ps1 -Image agent:latest\n---\n",
            "solution.md");

        Assert.IsTrue(read.IsSuccess, string.Join("; ", read.Errors.Select(error => error.Message)));
        Assert.AreEqual("pwsh eng/suite.ps1 -Image agent:latest", read.Value.SuiteCommand);
        CollectionAssert.Contains(
            SolutionDocument.Keys(SolutionOrigin.Adopted, SolutionStandard.Existing, Sdlc.Core.Init.Platform.GitHub, suiteCommand: read.Value.SuiteCommand),
            "suite_command: pwsh eng/suite.ps1 -Image agent:latest");
    }

    [TestMethod]
    [DataRow("docker *")]
    [DataRow("C:/tools/suite.exe")]
    [DataRow("./suite.sh")]
    [DataRow("pwsh -c $env:X")]
    [DataRow("pwsh -File ../suite.ps1")]
    [DataRow("make test > out")]
    [DataRow("make && make test")]
    public void A_line_that_is_not_one_command_fails_when_the_document_is_read(string line)
    {
        Result<SolutionDocument> read = SolutionDocument.Read("---\norigin: adopted\nsuite_command: " + line + "\n---\n", "solution.md");

        Assert.IsTrue(read.IsFailed);
        StringAssert.Contains(read.Errors.Single().Message, "suite_command is");
    }
}
