#region Purpose
// Decides whether a type from another assembly can be cloned field by field.
#endregion

#region Design
// Inspect private fields using MetadataImportOptions.All. For project and package references use the
// corresponding implementation image when available. Only the two state bases have a tested field inventory.
// Hidden fields must be ignored or represented by visible auto-properties. CloneShared requires visibility.
// Keep the reference-only shape check for framework types and synthesized record members.
#endregion

namespace TimeWarp.State.SourceGenerator;

internal sealed partial class StateClonePlanner
{

  private bool IsFromSource(INamedTypeSymbol namedTypeSymbol) =>
    SymbolEqualityComparer.Default.Equals(namedTypeSymbol.OriginalDefinition.ContainingAssembly, Compilation.Assembly);

  private string? MetadataProblem(INamedTypeSymbol namedTypeSymbol)
  {
    INamedTypeSymbol definitionNamedTypeSymbol = namedTypeSymbol.OriginalDefinition;
    if (MetadataProblems.TryGetValue(definitionNamedTypeSymbol, out string? cached))
    {
      return cached;
    }

    string? problem = FindMetadataProblem(definitionNamedTypeSymbol);
    MetadataProblems.Add(definitionNamedTypeSymbol, problem);
    return problem;
  }

  private string? FindMetadataProblem(INamedTypeSymbol namedTypeSymbol)
  {
    IAssemblySymbol assemblySymbol = namedTypeSymbol.ContainingAssembly;
    if (IsTimeWarpStateAssembly(assemblySymbol))
    {
      return null;
    }

    bool reference = StateCloneTypeCatalog.HasReferenceAssemblyAttribute(assemblySymbol);
    INamedTypeSymbol? fullNamedTypeSymbol = reference
      ? ImplementationView(namedTypeSymbol)
      : FullView(namedTypeSymbol);
    if (fullNamedTypeSymbol is null)
    {
      if (reference)
      {
        return ReferenceAssemblyProblem(namedTypeSymbol, assemblySymbol);
      }

      return $"the fields of '{namedTypeSymbol.ToDisplayString()}' in '{assemblySymbol.Name}' could not be inspected";
    }

    HashSet<string> visibleFields = new(
      namedTypeSymbol.GetMembers().OfType<IFieldSymbol>().Select(fieldSymbol => fieldSymbol.Name),
      StringComparer.Ordinal);
    HashSet<string> events = new(fullNamedTypeSymbol.GetMembers().OfType<IEventSymbol>().Select(eventSymbol => eventSymbol.Name), StringComparer.Ordinal);
    foreach (IFieldSymbol fieldSymbol in fullNamedTypeSymbol.GetMembers().OfType<IFieldSymbol>())
    {
      if (fieldSymbol.IsStatic || fieldSymbol.IsConst || visibleFields.Contains(fieldSymbol.Name) || events.Contains(fieldSymbol.Name))
      {
        continue;
      }

      string propertyName = DisplayMemberName(fieldSymbol.Name);
      IPropertySymbol? propertySymbol = propertyName != fieldSymbol.Name
        ? fullNamedTypeSymbol.GetMembers(propertyName).OfType<IPropertySymbol>().FirstOrDefault()
        : null;

      if (HasCloneSharedAttribute(fieldSymbol) || (propertySymbol is not null && HasCloneSharedAttribute(propertySymbol)))
      {
        return $"'{namedTypeSymbol.ToDisplayString()}' has private member '{propertyName}' marked [CloneShared] that generated code cannot see";
      }

      if (HasIgnoreAttribute(fieldSymbol))
      {
        continue;
      }

      if (propertyName != fieldSymbol.Name)
      {
        IPropertySymbol? propertyPropertySymbol = namedTypeSymbol.GetMembers(propertyName).OfType<IPropertySymbol>().FirstOrDefault();
        if (propertyPropertySymbol is not null && IsAutoProperty(propertyPropertySymbol))
        {
          continue;
        }

        if (propertySymbol is not null && HasIgnoreAttribute(propertySymbol))
        {
          continue;
        }
      }

      return $"'{namedTypeSymbol.ToDisplayString()}' has private field '{fieldSymbol.Name}' that generated code cannot see";
    }

    return null;
  }

  internal static readonly ImmutableHashSet<string> TimeWarpStateAssemblies =
    ImmutableHashSet.Create(StringComparer.Ordinal, "TimeWarp.State", "timewarp-state-plus");

  private static bool IsTimeWarpStateAssembly(IAssemblySymbol assemblySymbol) => TimeWarpStateAssemblies.Contains(assemblySymbol.Name);

  private static string? ReferenceAssemblyProblem(INamedTypeSymbol namedTypeSymbol, IAssemblySymbol assemblySymbol)
  {
    string? offending = null;
    foreach (ISymbol symbol in namedTypeSymbol.GetMembers())
    {
      if (symbol.IsStatic || symbol.IsImplicitlyDeclared)
      {
        continue;
      }

      if (symbol is IPropertySymbol propertySymbol && IsSynthesizedEqualityContract(propertySymbol))
      {
        continue;
      }

      if (symbol is IPropertySymbol propertyPropertySymbol && !IsAutoProperty(propertyPropertySymbol))
      {
        offending = $"property '{propertyPropertySymbol.Name}' is not an auto-property";
        break;
      }

      if (symbol is IMethodSymbol { MethodKind: MethodKind.Ordinary or MethodKind.ExplicitInterfaceImplementation or MethodKind.Destructor } methodSymbol
          && !HasCompilerGenerated(methodSymbol))
      {
        offending = $"method '{methodSymbol.Name}' may use them";
        break;
      }
    }

    if (offending is null && !namedTypeSymbol.IsRecord && !IsFrameworkAssembly(assemblySymbol))
    {
      offending = "its implementation assembly could not be inspected";
    }

    if (offending is null)
    {
      return null;
    }

    string problem = $"'{namedTypeSymbol.ToDisplayString()}' comes from reference assembly '{assemblySymbol.Name}', which hides private fields, " +
      $"and {offending}";
    return IsFrameworkAssembly(assemblySymbol)
      ? problem
      : problem + $" (build '{assemblySymbol.Name}' with ProduceReferenceAssembly=false so the generator can inspect its fields)";
  }

  private readonly Dictionary<IAssemblySymbol, IAssemblySymbol?> Implementations = new(SymbolEqualityComparer.Default);

  private INamedTypeSymbol? ImplementationView(INamedTypeSymbol namedTypeSymbol)
  {
    IAssemblySymbol referenceAssemblySymbol = namedTypeSymbol.ContainingAssembly;
    if (!Implementations.TryGetValue(referenceAssemblySymbol, out IAssemblySymbol? implementationAssemblySymbol))
    {
      implementationAssemblySymbol = ReadImplementation(referenceAssemblySymbol);
      Implementations.Add(referenceAssemblySymbol, implementationAssemblySymbol);
    }

    return implementationAssemblySymbol?.GetTypeByMetadataName(MetadataName(namedTypeSymbol));
  }

  private IAssemblySymbol? ReadImplementation(IAssemblySymbol referenceAssemblySymbol)
  {
    if (Compilation.GetMetadataReference(referenceAssemblySymbol) is not PortableExecutableReference { FilePath: { } path } portableExecutableReference)
    {
      return null;
    }

    if (!System.IO.Path.IsPathRooted(path))
    {
      return null;
    }

    string directory = System.IO.Path.GetDirectoryName(path);
    string parent = System.IO.Path.GetDirectoryName(directory);
    string file = System.IO.Path.GetFileName(path);
    string candidate;
    if (System.IO.Path.GetFileName(directory) is "ref" or "refint")
    {
      candidate = System.IO.Path.Combine(parent, file);
    }
    else if (System.IO.Path.GetFileName(parent) == "ref")
    {
      candidate = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(parent), "lib", System.IO.Path.GetFileName(directory), file);
    }
    else
    {
      return null;
    }

    try
    {
      PortableExecutableReference imagePortableExecutableReference = MetadataReference.CreateFromFile(candidate, portableExecutableReference.Properties);
      FullCompilation ??= Compilation.WithOptions(Compilation.Options.WithMetadataImportOptions(MetadataImportOptions.All));
      Compilation inspectionCompilation = FullCompilation.ReplaceReference(portableExecutableReference, imagePortableExecutableReference);
      return inspectionCompilation.GetAssemblyOrModuleSymbol(imagePortableExecutableReference) is IAssemblySymbol assemblySymbol
        && assemblySymbol.Identity.Equals(referenceAssemblySymbol.Identity)
        && !StateCloneTypeCatalog.HasReferenceAssemblyAttribute(assemblySymbol)
        ? assemblySymbol : null;
    }
    catch (Exception exception) when (exception is System.IO.IOException or UnauthorizedAccessException or BadImageFormatException)
    {
      return null;
    }
  }

  private INamedTypeSymbol? FullView(INamedTypeSymbol namedTypeSymbol)
  {
    if (Compilation.GetMetadataReference(namedTypeSymbol.ContainingAssembly) is not { } metadataReference)
    {
      return null;
    }

    FullCompilation ??= Compilation.WithOptions(Compilation.Options.WithMetadataImportOptions(MetadataImportOptions.All));
    if (FullCompilation.GetAssemblyOrModuleSymbol(metadataReference) is not IAssemblySymbol assemblySymbol)
    {
      return null;
    }

    return assemblySymbol.GetTypeByMetadataName(MetadataName(namedTypeSymbol));
  }

  private static string MetadataName(INamedTypeSymbol namedTypeSymbol)
  {
    if (namedTypeSymbol.ContainingType is { } containingNamedTypeSymbol)
    {
      return MetadataName(containingNamedTypeSymbol) + "+" + namedTypeSymbol.MetadataName;
    }

    return namedTypeSymbol.ContainingNamespace is null || namedTypeSymbol.ContainingNamespace.IsGlobalNamespace
      ? namedTypeSymbol.MetadataName
      : namedTypeSymbol.ContainingNamespace.ToDisplayString() + "." + namedTypeSymbol.MetadataName;
  }

}
