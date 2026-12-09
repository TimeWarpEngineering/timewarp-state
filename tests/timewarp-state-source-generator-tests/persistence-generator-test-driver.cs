#region Purpose
// Runs TimeWarpStateGenerator against in-memory syntax for generator tests.
#endregion

#region Design
// References only System.Private.CoreLib, so the generator runs on bare syntax with no TimeWarp.State reference; tests
// assert on diagnostics and hint names rather than compiling the output.
#endregion

namespace TimeWarp.State.SourceGenerator.Tests;

internal static class PersistenceGeneratorTestDriver
{
  public static GeneratorDriverRunResult Run(string source)
  {
    SyntaxTree syntaxTree = CSharpSyntaxTree.ParseText(source);
    CSharpCompilation compilationCSharpCompilation = CSharpCompilation.Create(
      assemblyName: "PersistenceGeneratorTests",
      syntaxTrees: [syntaxTree],
      references: [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)],
      options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

    GeneratorDriver generatorDriver = CSharpGeneratorDriver.Create(new TimeWarpStateGenerator());
    generatorDriver = generatorDriver.RunGenerators(compilationCSharpCompilation);
    return generatorDriver.GetRunResult();
  }
}
