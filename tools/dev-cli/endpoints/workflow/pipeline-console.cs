#region Purpose
// Shared pipeline primitives for `dev workflow`: the returned result, the banner, and the step runner.
#endregion

#region Design
// Pipelines return a PipelineResult; only WorkflowCommand.Handler turns it into Environment.ExitCode.
// The step endpoints (clean, build, test, e2e, verify-samples, check-version) still report failure through
// Environment.ExitCode, so RunStepAsync resets it before the step and reads it straight after. A step that
// throws or is cancelled also fails the pipeline with its reason instead of escaping past the banner.
// RunStepAsync returns a StepOutcome so a caller can tell a finished non-zero step from a cancel or a throw
// (the release pipeline names a different abort reason for each; review round 1 M1).
#endregion

namespace DevCli.Commands;

internal sealed record PipelineResult(bool Succeeded, string? FailureReason)
{
  public static PipelineResult SuccessPipelineResult { get; } = new(true, null);

  public static PipelineResult Failed(string reason) => new(false, reason);
}

internal enum StepOutcome
{
  Succeeded,
  Failed,
  Cancelled,
  Threw
}

internal sealed class PipelineConsole
{
  private const string Rule = "===============================================================================";

  public PipelineConsole(ITerminal terminal)
  {
    Terminal = terminal;
  }

  public ITerminal Terminal { get; }

  public void Banner(string text)
  {
    Terminal.WriteLine("");
    Terminal.WriteLine(Rule);
    Terminal.WriteLine($"  {text}");
    Terminal.WriteLine(Rule);
  }

  public PipelineResult Abort(string reason)
  {
    Banner($"Pipeline ABORTED — {reason}");
    return PipelineResult.Failed(reason);
  }

  public PipelineResult AbortUnhandled(string checkName, Enum statusEnum)
  {
    Terminal.WriteErrorLine($"Release gate failed: unhandled {checkName} status '{statusEnum}'.");
    return Abort($"unhandled {checkName} status");
  }

  public async Task<StepOutcome> RunStepAsync(string stepName, Func<Task> step, CancellationToken cancellationToken)
  {
    Environment.ExitCode = 0;

    try
    {
      await step();
    }
    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
    {
      Terminal.WriteErrorLine($"\nPipeline FAILED — {stepName} cancelled".Red());
      return StepOutcome.Cancelled;
    }
    catch (Exception exception)
    {
      Terminal.WriteErrorLine($"\nPipeline FAILED — {stepName} threw: {exception.Message}".Red());
      return StepOutcome.Threw;
    }

    int stepExitCode = Environment.ExitCode;
    Environment.ExitCode = 0;

    if (stepExitCode != 0)
    {
      Terminal.WriteErrorLine($"\nPipeline FAILED — {stepName} failed".Red());
      return StepOutcome.Failed;
    }

    return StepOutcome.Succeeded;
  }
}
