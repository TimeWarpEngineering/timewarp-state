#region Purpose
// Run persistence cases against the real State attribute, with or without the Plus request.
#endregion

#region Design
// Keep the request in a separate tree so adding another state does not duplicate its declaration.
#endregion

namespace TimeWarp.State.SourceGenerator.Tests;

internal static class PersistenceGeneratorTestDriver
{
  public static SyntaxTree Request() => GeneratorTestHost.Parse(
    """
    namespace TimeWarp.State.Plus.PersistentState;
    public sealed class LoadPersistentStateRequest(System.Type stateType) : TimeWarp.Mediator.IRequest
    {
      public System.Type StateType { get; } = stateType;
    }
    """, "Request.cs");

  public static GeneratorDriverRunResult Run(string source, bool includeRequest = true)
  {
    CSharpCompilation compilationCSharpCompilation = GeneratorTestHost.CreateCompilation(source);
    if (includeRequest) compilationCSharpCompilation = compilationCSharpCompilation.AddSyntaxTrees(Request());

    (GeneratorDriver generatorDriver, Compilation outputCompilation, _) = GeneratorTestHost.Run(compilationCSharpCompilation, new TimeWarpStateGenerator());
    GeneratorTestHost.ShouldCompile(outputCompilation);
    return generatorDriver.GetRunResult();
  }

  public static IEnumerable<GeneratedSourceResult> Loads(GeneratorDriverRunResult generatorDriverRunResult) =>
    generatorDriverRunResult.Results[0].GeneratedSources.Where(generatedSourceResult => generatedSourceResult.HintName.EndsWith("_Persistence.g.cs", StringComparison.Ordinal));
}
