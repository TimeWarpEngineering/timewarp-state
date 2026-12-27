#region Purpose
// SutHost: starts the published test app or a Release sample, waits for its listening announcement, stops it, and prints its logs.
#endregion

#region Design
// scripts/e2e.cs and scripts/sample-smoke.cs include this file. The server runs through Amuru StreamCombinedAsync on a background
// pump task that writes each line to sut_output.log or sut_error.log. The host owns the cancellation source, the
// pump, and both writers. DisposeAsync cancels the token, which makes CliWrap kill the process tree. It then waits a
// bounded time for the pump and closes the writers only once the pump has finished. It never throws, so callers can
// dispose from a finally block, and it is idempotent. HasExited is the pump being complete, so WaitUntilReadyAsync
// stops early when the server dies. Another process can take the selected port before Kestrel binds it.
// Only this child's announcement for the requested URL establishes readiness.

// A pump that is still running would write into a closed writer; leave the writers to the process exit then.
// Yield first so the constructor returns before the server starts streaming.
// The stop request: CliWrap has killed the process tree.
#endregion

sealed class E2eStepFailedException(string message) : Exception(message);

sealed class SutHost : IAsyncDisposable
{
  static readonly TimeSpan StopTimeout = TimeSpan.FromSeconds(15);

  readonly CancellationTokenSource StoppingCancellationTokenSource = new();
  readonly StreamWriter OutputWriterStreamWriter;
  readonly StreamWriter ErrorWriterStreamWriter;
  readonly CommandResult ServerCommandResult;
  readonly TaskCompletionSource ListeningTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
  readonly Task Pump;
  bool Disposed;

  SutHost(string executablePath, string workingDirectory, string url, string logPrefix, string environment, params string[] arguments)
  {
    Url = url;
    OutputLogPath = Path.Combine(workingDirectory, $"{logPrefix}_output.log");
    ErrorLogPath = Path.Combine(workingDirectory, $"{logPrefix}_error.log");
    OutputWriterStreamWriter = new StreamWriter(OutputLogPath) { AutoFlush = true };
    ErrorWriterStreamWriter = new StreamWriter(ErrorLogPath) { AutoFlush = true };
    ServerCommandResult = Shell.Builder(executablePath)
      .WithArguments(arguments)
      .WithWorkingDirectory(workingDirectory)
      .WithEnvironmentVariable("ASPNETCORE_ENVIRONMENT", environment)
      .WithEnvironmentVariable("DOTNET_ENVIRONMENT", environment)
      .Build();
    Pump = PumpAsync(StoppingCancellationTokenSource.Token);
  }

  public string Url { get; }

  public string OutputLogPath { get; }

  public string ErrorLogPath { get; }

  public bool HasExited => Pump.IsCompleted;

  public static SutHost Start(string outputPath, string url)
  {
    string workingDirectory = Path.GetFullPath(outputPath);
    string executableName = OperatingSystem.IsWindows() ? "Test.App.Server.exe" : "Test.App.Server";
    string executablePath = Path.Combine(workingDirectory, executableName);
    if (!File.Exists(executablePath))
    {
      throw new E2eStepFailedException($"SUT executable not found at {executablePath}.");
    }

    WriteLine($"Starting SUT: {executablePath} --urls {url}");
    SutHost sutHost = new(executablePath, workingDirectory, url, "sut", "Development", "--urls", url);
    WriteLine($"Output log: {sutHost.OutputLogPath}");
    WriteLine($"Error log: {sutHost.ErrorLogPath}");
    return sutHost;
  }

  public static SutHost StartSample(string outputPath, string projectPath, string url, string environment = "Development", string logPrefix = "render-control") =>
    new("dotnet", Path.GetFullPath(outputPath), url, logPrefix, environment,
      "run", "--project", Path.GetFullPath(projectPath), "--no-build", "--configuration", "Release", "--no-launch-profile", "--", "--urls", url);

  public void ThrowIfExited()
  {
    if (HasExited)
    {
      throw new E2eStepFailedException($"SUT exited unexpectedly ({DescribeExit()}). See {ErrorLogPath}.");
    }
  }

  public async Task WaitUntilReadyAsync(TimeSpan timeout)
  {
    try
    {
      await Task.WhenAny(ListeningTaskCompletionSource.Task, Pump).WaitAsync(timeout);
    }
    catch (TimeoutException)
    {
      throw new E2eStepFailedException($"SUT did not announce that it was listening at {Url} within {timeout}.");
    }

    ThrowIfExited();
    WriteLine($"SUT is ready at {Url}.");
  }

  public async Task DisplayLogsAsync()
  {
    WriteLine("Displaying SUT logs:");
    await DisplayLogAsync("SUT Output", OutputLogPath);
    await DisplayLogAsync("SUT Error Output", ErrorLogPath);
  }

  public async ValueTask DisposeAsync()
  {
    if (Disposed)
    {
      return;
    }

    Disposed = true;
    if (!Pump.IsCompleted)
    {
      WriteLine("Stopping SUT...");
      await StoppingCancellationTokenSource.CancelAsync();
    }

    try
    {
      await Pump.WaitAsync(StopTimeout);
      WriteLine($"SUT stopped ({DescribeExit()}).");
    }
    catch (TimeoutException)
    {
      WriteLine($"Warning: SUT output did not close within {StopTimeout.TotalSeconds:0}s of the stop request.");
    }
    catch (Exception exception)
    {
      WriteLine($"Warning: SUT run failed: {exception.Message}");
    }

    if (Pump.IsCompleted)
    {
      await OutputWriterStreamWriter.DisposeAsync();
      await ErrorWriterStreamWriter.DisposeAsync();
      StoppingCancellationTokenSource.Dispose();
    }
  }

  async Task PumpAsync(CancellationToken cancellationToken)
  {
    await Task.Yield();
    try
    {
      await foreach (OutputLine outputLine in ServerCommandResult.StreamCombinedAsync(cancellationToken))
      {
        (outputLine.IsError ? ErrorWriterStreamWriter : OutputWriterStreamWriter).WriteLine(outputLine.Text);
        if (!outputLine.IsError && outputLine.Text.Trim().Equals($"Now listening on: {Url}", StringComparison.Ordinal))
        {
          ListeningTaskCompletionSource.TrySetResult();
        }
      }
    }
    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
    {
    }
  }

  string DescribeExit() =>
    StoppingCancellationTokenSource.IsCancellationRequested ? "stopped by the e2e run"
    : ServerCommandResult.LastOutput is { } commandOutput ? $"exit code {commandOutput.ExitCode}"
    : "exit code unknown";

  static async Task DisplayLogAsync(string title, string path)
  {
    if (File.Exists(path))
    {
      WriteLine($"{title}:");
      WriteLine(await File.ReadAllTextAsync(path));
    }
    else
    {
      WriteLine($"{title} log file not found at: {path}");
    }
  }
}
