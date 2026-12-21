#region Purpose
// Decides whether a type from another assembly can be cloned field by field.
#endregion

#region Design
// TimeWarp.State assemblies are trusted. An implementation assembly is re-imported with MetadataImportOptions.All. A reference assembly is accepted only when every instance property is an auto-property and every instance method is a constructor, an accessor, or compiler-generated.

// A type from another assembly is cloned field by field only when its full field list is known. TimeWarp.State's
// own bases are trusted. An implementation assembly is re-imported with private members to check for hidden state.
// A reference assembly strips private class fields, and only keeps placeholders for struct fields, so its classes
// and managed structs are accepted only when nothing visible could hold hidden state (ReferenceAssemblyProblem:
// auto-properties, constructors, accessors and compiler-generated record members); the rest are TWSG002.
// The generated clone never enumerates a hidden field, so CloneShared on it cannot be honored. Report that
// instead of dropping it silently (CloneShared wins over an ignore attribute) or advising CloneShared again.
// TimeWarp.State's own bases (State<T>, TimeWarpCacheableState<T>, ...) keep only ignored private state.
// A reference assembly (a project reference, or a framework reference pack) hides private class fields. A type is
// accepted only when nothing visible could hold or use hidden state: every instance property is an auto-property and
// every instance method is a constructor, an accessor, or compiler-generated (records).
// Synthesized record EqualityContract has a compiler-generated getter and no backing field.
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

    if (StateCloneTypeCatalog.HasReferenceAssemblyAttribute(assemblySymbol))
    {
      return ReferenceAssemblyProblem(namedTypeSymbol, assemblySymbol);
    }

    INamedTypeSymbol? fullNamedTypeSymbol = FullView(namedTypeSymbol);
    if (fullNamedTypeSymbol is null)
    {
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

  private static readonly HashSet<string> TimeWarpStateAssemblies = new(StringComparer.Ordinal)
  {
    "TimeWarp.State",
    "TimeWarp.State.Blazor",
    "TimeWarp.State.Plus",
    "TimeWarp.State.Policies",
    "TimeWarp.State.Telemetry",
    "timewarp-state-plus"
  };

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
