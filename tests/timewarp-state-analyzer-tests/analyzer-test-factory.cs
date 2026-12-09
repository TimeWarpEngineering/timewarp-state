#region Purpose
// Shared in-memory compilation setup for TimeWarp.State analyzer tests.
#endregion

#region Design
// Microsoft.CodeAnalysis.Analyzer.Testing has no net11 ReferenceAssemblies yet, so Net110 pins the
// Microsoft.NETCore.App.Ref 11.0.0 pack, which must stay in step with Directory.Packages.props.
// AddLibraryReferences adds TimeWarp.State.dll and TimeWarp.Mediator.dll from the test output folder.

// Microsoft.CodeAnalysis.Analyzer.Testing 1.1.4 has no ReferenceAssemblies.Net.Net110 yet, so pin the
// net11 targeting pack explicitly. Keep the version in step with the Microsoft.* 11.0.x entries in
// Directory.Packages.props (re-pin to 11.0.0 at GA).
// Multi-source overload: each tuple becomes one named file in the compilation (a ".g.cs" name makes it generated code).
// Use net11 reference assemblies so the in-memory compilation's System.Runtime matches the
// net11 TimeWarp.State (and TimeWarp.Mediator) assemblies referenced below (otherwise CS1705).
#endregion

namespace TimeWarp.State.Analyzer.Tests;

internal static class AnalyzerTestFactory
{
  internal static readonly ReferenceAssemblies Net110ReferenceAssemblies = new
  (
    targetFramework: "net11.0",
    referenceAssemblyPackage: new PackageIdentity("Microsoft.NETCore.App.Ref", "11.0.0"),
    referenceAssemblyPath: System.IO.Path.Combine("ref", "net11.0")
  );

  public static CSharpAnalyzerTest<TAnalyzer, FixieVerifier> Create<TAnalyzer>(string testCode)
    where TAnalyzer : DiagnosticAnalyzer, new()
  {
    CSharpAnalyzerTest<TAnalyzer, FixieVerifier> analyzerTestCSharpAnalyzerTest = new()
    {
      TestCode = testCode,
      ReferenceAssemblies = Net110ReferenceAssemblies
    };

    AddLibraryReferences(analyzerTestCSharpAnalyzerTest);
    return analyzerTestCSharpAnalyzerTest;
  }

  public static CSharpAnalyzerTest<TAnalyzer, FixieVerifier> Create<TAnalyzer>(params (string FileName, string Source)[] sources)
    where TAnalyzer : DiagnosticAnalyzer, new()
  {
    CSharpAnalyzerTest<TAnalyzer, FixieVerifier> analyzerTestCSharpAnalyzerTest = new()
    {
      ReferenceAssemblies = Net110ReferenceAssemblies
    };

    foreach ((string fileName, string source) in sources)
    {
      analyzerTestCSharpAnalyzerTest.TestState.Sources.Add((fileName, source));
    }

    AddLibraryReferences(analyzerTestCSharpAnalyzerTest);
    return analyzerTestCSharpAnalyzerTest;
  }

  public static void AddLibraryReferences<TAnalyzer>(CSharpAnalyzerTest<TAnalyzer, FixieVerifier> analyzerTestCSharpAnalyzerTest)
    where TAnalyzer : DiagnosticAnalyzer, new()
  {
    analyzerTestCSharpAnalyzerTest.ReferenceAssemblies = Net110ReferenceAssemblies;

    const string TimeWarpStateAssemblyPath = @"TimeWarp.State.dll";
    analyzerTestCSharpAnalyzerTest.TestState.AdditionalReferences.Add(MetadataReference.CreateFromFile(TimeWarpStateAssemblyPath));

    const string MediatorAssemblyPath = @"TimeWarp.Mediator.dll";
    analyzerTestCSharpAnalyzerTest.TestState.AdditionalReferences.Add(MetadataReference.CreateFromFile(MediatorAssemblyPath));
  }
}
