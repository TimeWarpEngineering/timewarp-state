#region Purpose
// Turns finished slots into the generated clone source.
#endregion

#region Design
// EmitHeader, EmitExtensionMethods, EmitCloneMethods, EmitInitializers, and EmitHolders each append to one builder.
// Method names carry a stable FNV-1a hash so they never collide across builds. ICloneable states are rooted for trimming and registered with TryAddTransient.

// Depth is computed for sorting when the dispatch is materialized, from the named type's base-chain length.
// An ICloneable subtype goes to the ICloneable case, which casts its Clone() result to this slot's type.
// TimeWarp.Fixie discovers every public method. Clone has parameters, so each one shows up as a skipped test.
// The attribute type is TimeWarp.Fixie.NotTest (no Attribute suffix).
// A public extension cannot name an internal or nested non-public type (CS0050/CS0051).
// The generated factory's new expression names the state constructor directly. ICloneable states keep
// their own Clone(). The interface call still needs the public methods rooted for the trimmer.
// File-local types, private, protected, and private protected types, internals from another assembly, and type
// arguments of those shapes cannot appear in the generated file. CanNameDeep is the same check the field cloner uses.
// FNV-1a over the fully qualified name: stable across builds and machines, unlike string.GetHashCode.
#endregion

namespace TimeWarp.State.SourceGenerator;

internal sealed partial class StateClonePlanner
{

  private void MaterializeDispatches()
  {
    foreach (Slot slot in Slots.Values)
    {
      if (!slot.IsDispatch || slot.KindSlotKind != SlotKind.Clone)
      {
        continue;
      }

      string name = slot.FullyQualified;
      List<string> lines =
      [
        $"if (map.TryGet(source, out {name}? existing))",
        "{",
        "  return existing;",
        "}"
      ];

      if (slot.ExactSlot is not null && !slot.ExactIsFallback)
      {
        lines.Add($"if (source.GetType() == typeof({name}))");
        lines.Add("{");
        lines.Add($"  return {slot.ExactSlot.MethodName}(source, map);");
        lines.Add("}");
      }

      lines.Add("switch (source)");
      lines.Add("{");
      HashSet<string> seen = new(StringComparer.Ordinal);
      List<CaseRequest> ordered = [];
      int typedIndex = 0;
      bool cloneableCase = !slot.ExactIsFallback;
      foreach (CaseRequest caseRequest in slot.Cases)
      {
        ITypeSymbol typeSymbol = Normalize(caseRequest.TypeSymbol);
        if (!Slots.TryGetValue(typeSymbol, out Slot? targetSlot) || targetSlot.KindSlotKind is not (SlotKind.Clone or SlotKind.Share))
        {
          continue;
        }

        if (targetSlot.IsCloneable)
        {
          cloneableCase = true;
          continue;
        }

        if (!seen.Add(typeSymbol.ToDisplayString(FormatSymbolDisplayFormat)))
        {
          continue;
        }

        string variable = caseRequest.Variable == "typed" ? $"typed{typedIndex++}" : caseRequest.Variable;
        ordered.Add(new CaseRequest(typeSymbol, variable, caseRequest.Guard));
      }

      foreach (CaseRequest caseRequest in ordered
        .OrderByDescending(caseRequest => caseRequest.TypeSymbol is INamedTypeSymbol namedTypeSymbol ? Depth(namedTypeSymbol) : 1)
        .ThenBy(caseRequest => caseRequest.Variable, StringComparer.Ordinal))
      {
        Slot target2Slot = Slots[Normalize(caseRequest.TypeSymbol)];
        string display = caseRequest.TypeSymbol.ToDisplayString(FormatSymbolDisplayFormat);
        string guard = caseRequest.Guard ? $" when {caseRequest.Variable}.GetType() == typeof({display})" : string.Empty;
        lines.Add($"  case {display} {caseRequest.Variable}{guard}:");
        lines.Add(target2Slot.KindSlotKind == SlotKind.Share
          ? "    return source;"
          : $"    return {target2Slot.MethodName}({caseRequest.Variable}, map);");
      }

      if (cloneableCase)
      {
        lines.Add("  case global::System.ICloneable cloneable:");
        lines.Add("  {");
        lines.Add("    object? cloned = cloneable.Clone();");
        lines.Add("    if (cloned is null)");
        lines.Add("    {");
        lines.Add("      return null!;");
        lines.Add("    }");
        lines.Add($"    {name} typedClone = ({name})cloned;");
        lines.Add("    map.Add(source, typedClone);");
        lines.Add("    return typedClone;");
        lines.Add("  }");
      }

      if (slot.ExactSlot is not null && slot.ExactIsFallback)
      {
        lines.Add("  default:");
        lines.Add($"    return {slot.ExactSlot.MethodName}(source, map);");
        lines.Add("}");
        slot.Statements = lines;
        continue;
      }

      lines.Add("  default:");
      if (slot.Fallback is not null)
      {
        lines.AddRange(slot.Fallback.Select(line => "  " + line));
      }
      else
      {
        string message = $"Cannot clone \" + source.GetType().FullName + \" as {slot.TypeSymbol.ToDisplayString().Replace("\"", "\\\"")}: " +
          "the clone source generator did not see that type at build time (it is declared in an assembly this project " +
          "does not reference, or in a framework assembly). Implement ICloneable on it.";
        lines.Add($"    throw new global::System.InvalidOperationException(\"{message}\");");
      }

      lines.Add("}");
      slot.Statements = lines;
    }
  }

  private string? Emit()
  {
    PlanningCancellationCancellationToken.ThrowIfCancellationRequested();
    List<Slot> methods = Slots.Values
      .Where(slot => slot.KindSlotKind == SlotKind.Clone && slot.Statements is not null)
      .SelectMany(slot => slot.ExactSlot is null ? [slot] : new[] { slot, slot.ExactSlot })
      .OrderBy(slot => slot.MethodName, StringComparer.Ordinal)
      .ToList();
    List<Slot> roots = Roots.Where(slot => slot.KindSlotKind == SlotKind.Clone).Distinct().ToList();
    List<INamedTypeSymbol> iCloneableStates = NamedICloneableStates();
    if (methods.Count == 0 && roots.Count == 0 && iCloneableStates.Count == 0)
    {
      return null;
    }

    const string Host = "global::TimeWarp.State.Cloning.Generated.TimeWarpStateClones";
    StringBuilder stringBuilder = new();
    EmitHeader(stringBuilder);
    EmitExtensionMethods(stringBuilder, roots, Host);
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("namespace TimeWarp.State.Cloning.Generated");
    stringBuilder.AppendLine("{");
    stringBuilder.AppendLine("  file static class TimeWarpStateClones");
    stringBuilder.AppendLine("  {");
    EmitCloneMethods(stringBuilder, methods);
    EmitInitializers(stringBuilder, roots, iCloneableStates);
    stringBuilder.AppendLine("  }");
    EmitHolders(stringBuilder);
    stringBuilder.AppendLine("}");
    if (roots.Any(slot => slot.RegisterState && !slot.IsValueType) || iCloneableStates.Count > 0)
    {
      stringBuilder.AppendLine();
      stringBuilder.AppendLine($"namespace {CatalogEmitter.GetNamespace(Compilation.AssemblyName)}");
      stringBuilder.AppendLine("{");
      if (CatalogStateCloneTypeCatalog.NotTestNamedTypeSymbol is not null || CatalogStateCloneTypeCatalog.NotTestAttributeNamedTypeSymbol is not null)
      {
        stringBuilder.AppendLine("  [global::TimeWarp.Fixie.NotTest]");
      }
      stringBuilder.AppendLine("  public static class GeneratedStateRegistration");
      stringBuilder.AppendLine("  {");
      stringBuilder.AppendLine("    public static void Register(global::Microsoft.Extensions.DependencyInjection.IServiceCollection services)");
      stringBuilder.AppendLine("    {");
      if (roots.Any(slot => slot.RegisterState && !slot.IsValueType))
      {
        stringBuilder.AppendLine($"      {Host}.Register();");
      }
      stringBuilder.AppendLine($"      {Host}.AddServices(services);");
      stringBuilder.AppendLine("    }");
      stringBuilder.AppendLine("  }");
      stringBuilder.AppendLine("}");
    }
    return stringBuilder.ToString();
  }

  private static void EmitHeader(StringBuilder stringBuilder)
  {
    stringBuilder.AppendLine("// <auto-generated/>");
    stringBuilder.AppendLine("#nullable enable");
    stringBuilder.AppendLine("#pragma warning disable CS1591");
    stringBuilder.AppendLine("#pragma warning disable CS8600");
    stringBuilder.AppendLine("#pragma warning disable CS8601");
    stringBuilder.AppendLine("#pragma warning disable CS8602");
    stringBuilder.AppendLine("#pragma warning disable CS8603");
    stringBuilder.AppendLine("#pragma warning disable CS8604");
    stringBuilder.AppendLine("#pragma warning disable CS8625");
    stringBuilder.AppendLine();
  }

  private void EmitExtensionMethods(StringBuilder stringBuilder, List<Slot> roots, string host)
  {
    stringBuilder.AppendLine("namespace TimeWarp.Features.Cloning");
    stringBuilder.AppendLine("{");
    if (CatalogStateCloneTypeCatalog.NotTestNamedTypeSymbol is not null || CatalogStateCloneTypeCatalog.NotTestAttributeNamedTypeSymbol is not null)
    {
      stringBuilder.AppendLine("  [global::TimeWarp.Fixie.NotTest]");
    }

    stringBuilder.AppendLine("  public static class GeneratedCloneExtensions");
    stringBuilder.AppendLine("  {");
    foreach (Slot slot in roots)
    {
      string visibility = IsPubliclyVisible(slot.TypeSymbol) ? "public" : "internal";
      if (slot.IsValueType)
      {
        stringBuilder.AppendLine($"    {visibility} static {slot.FullyQualified} Clone(this {slot.FullyQualified} source) =>");
        stringBuilder.AppendLine($"      {host}.{slot.MethodName}(source, new global::TimeWarp.Features.Cloning.CloneMap());");
      }
      else
      {
        stringBuilder.AppendLine($"    {visibility} static {slot.FullyQualified}? Clone(this {slot.FullyQualified}? source) =>");
        stringBuilder.AppendLine($"      source is null ? null : {host}.{slot.MethodName}(source, new global::TimeWarp.Features.Cloning.CloneMap());");
      }

      stringBuilder.AppendLine();
    }

    stringBuilder.AppendLine("  }");
    stringBuilder.AppendLine("}");
  }

  private void EmitCloneMethods(StringBuilder stringBuilder, List<Slot> methods)
  {
    foreach (Slot slot in methods)
    {
      PlanningCancellationCancellationToken.ThrowIfCancellationRequested();
      string parameters = $"{slot.FullyQualified} source, global::TimeWarp.Features.Cloning.CloneMap map";
      stringBuilder.AppendLine($"    public static {slot.FullyQualified} {slot.MethodName}({parameters})");
      stringBuilder.AppendLine("    {");
      foreach (string statement in slot.Statements!)
      {
        stringBuilder.Append("      ");
        stringBuilder.AppendLine(statement);
      }

      stringBuilder.AppendLine("    }");
      stringBuilder.AppendLine();
    }
  }

  private void EmitInitializers(StringBuilder stringBuilder, List<Slot> roots, List<INamedTypeSymbol> iCloneableStates)
  {
    List<Slot> registrations = roots.Where(slot => slot.RegisterState && !slot.IsValueType).ToList();
    if (registrations.Count > 0)
    {
      stringBuilder.AppendLine("    [global::System.Runtime.CompilerServices.ModuleInitializer]");
      stringBuilder.AppendLine("    internal static void Register()");
      stringBuilder.AppendLine("    {");
      foreach (Slot slot in registrations)
      {
        stringBuilder.AppendLine($"      global::TimeWarp.Features.Cloning.StateCloneRegistry.Register<{slot.FullyQualified}>(static state => {slot.MethodName}(state, new global::TimeWarp.Features.Cloning.CloneMap()));");
      }

      stringBuilder.AppendLine("    }");
    }

    List<INamedTypeSymbol> serviceTypes = ServiceTypes(registrations, iCloneableStates);
    if (iCloneableStates.Count > 0)
    {
      stringBuilder.AppendLine();
      stringBuilder.AppendLine("    [global::System.Runtime.CompilerServices.ModuleInitializer]");
      stringBuilder.AppendLine("    internal static void RootICloneableStates()");
      stringBuilder.AppendLine("    {");
      foreach (INamedTypeSymbol namedTypeSymbol in iCloneableStates)
      {
        PlanningCancellationCancellationToken.ThrowIfCancellationRequested();
        stringBuilder.AppendLine($"      RootStateForTrim<{namedTypeSymbol.ToDisplayString(FormatSymbolDisplayFormat)}>();");
      }

      stringBuilder.AppendLine("    }");
      stringBuilder.AppendLine();
      stringBuilder.AppendLine("    private static void RootStateForTrim<");
      stringBuilder.AppendLine("      [global::System.Diagnostics.CodeAnalysis.DynamicallyAccessedMembers(");
      stringBuilder.AppendLine("        global::System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes.PublicConstructors");
      stringBuilder.AppendLine("        | global::System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes.PublicMethods)] T>()");
      stringBuilder.AppendLine("      where T : class");
      stringBuilder.AppendLine("    {");
      stringBuilder.AppendLine("    }");
    }

    if (serviceTypes.Count > 0)
    {
      stringBuilder.AppendLine();
      stringBuilder.AppendLine("    [global::System.Runtime.CompilerServices.ModuleInitializer]");
      stringBuilder.AppendLine("    internal static void RegisterServices()");
      stringBuilder.AppendLine("    {");
      stringBuilder.AppendLine("      global::TimeWarp.State.StateRegistrationRegistry.Register");
      stringBuilder.AppendLine("      (");
      stringBuilder.AppendLine("        typeof(RegistrationAnchor).Assembly,");
      stringBuilder.AppendLine("        AddServices");
      stringBuilder.AppendLine("      );");
      stringBuilder.AppendLine("    }");
      stringBuilder.AppendLine();
      stringBuilder.AppendLine("    internal static void AddServices(global::Microsoft.Extensions.DependencyInjection.IServiceCollection services)");
      stringBuilder.AppendLine("    {");
      foreach (INamedTypeSymbol serviceNamedTypeSymbol in serviceTypes)
      {
        EmitFactory(stringBuilder, serviceNamedTypeSymbol);
      }
      stringBuilder.AppendLine("    }");
      stringBuilder.AppendLine();
      stringBuilder.AppendLine("    private sealed class RegistrationAnchor;");
    }
  }

  private void EmitHolders(StringBuilder stringBuilder)
  {
    foreach (Holder holder in Holders.Values
      .Where(holder => holder.Problem is null && holder.Members.Count > 0)
      .OrderBy(holder => holder.Name, StringComparer.Ordinal))
    {
      stringBuilder.AppendLine();
      stringBuilder.AppendLine($"  file static class {holder.Name}{holder.TypeParameters}");
      foreach (string constraint in holder.Constraints)
      {
        stringBuilder.AppendLine($"    {constraint}");
      }

      stringBuilder.AppendLine("  {");
      foreach (string member in holder.Members)
      {
        stringBuilder.AppendLine($"    {member}");
      }

      stringBuilder.AppendLine("  }");
    }
  }

  private List<INamedTypeSymbol> ServiceTypes(List<Slot> registrations, List<INamedTypeSymbol> iCloneableStates)
  {
    List<INamedTypeSymbol> serviceTypes = [];
    foreach (Slot slot in registrations)
    {
      if (slot.TypeSymbol is not INamedTypeSymbol namedTypeSymbol || !CanNameDeep(namedTypeSymbol))
      {
        continue;
      }

      serviceTypes.Add(namedTypeSymbol);
    }

    foreach (INamedTypeSymbol typeNamedTypeSymbol in iCloneableStates)
    {
      serviceTypes.Add(typeNamedTypeSymbol);
    }

    return serviceTypes;
  }

  private static bool IsPubliclyVisible(ITypeSymbol typeSymbol)
  {
    switch (typeSymbol)
    {
      case IArrayTypeSymbol arrayTypeSymbol:
        return IsPubliclyVisible(arrayTypeSymbol.ElementType);
      case IPointerTypeSymbol pointerTypeSymbol:
        return IsPubliclyVisible(pointerTypeSymbol.PointedAtType);
      case INamedTypeSymbol namedTypeSymbol:
        foreach (ITypeSymbol argumentTypeSymbol in namedTypeSymbol.TypeArguments)
        {
          if (!IsPubliclyVisible(argumentTypeSymbol))
          {
            return false;
          }
        }

        break;
    }

    for (ISymbol? symbol = typeSymbol; symbol is not null and not INamespaceSymbol; symbol = symbol.ContainingSymbol)
    {
      if (symbol is INamedTypeSymbol { IsFileLocal: true })
      {
        return false;
      }

      if (symbol.DeclaredAccessibility != Accessibility.Public)
      {
        return false;
      }
    }

    return true;
  }

  private void RememberICloneableState(INamedTypeSymbol namedTypeSymbol)
  {
    if (namedTypeSymbol.IsGenericType && namedTypeSymbol.IsDefinition)
    {
      return;
    }

    if (!CanNameDeep(namedTypeSymbol))
    {
      return;
    }

    if (!ICloneableStateSet.Add(namedTypeSymbol))
    {
      return;
    }

    ICloneableStates.Add(namedTypeSymbol);
  }

  private List<INamedTypeSymbol> NamedICloneableStates() =>
    ICloneableStates
      .OrderBy(namedTypeSymbol => namedTypeSymbol.ToDisplayString(FormatSymbolDisplayFormat), StringComparer.Ordinal)
      .ToList();

  private string UniqueName(string prefix, string identity)
  {
    string trimmed = prefix.Length > 80 ? prefix.Substring(0, 80) : prefix;
    string name = $"{trimmed}_{StableHash(identity)}";
    string candidate = name;
    int suffix = 1;
    while (!UsedNames.Add(candidate))
    {
      candidate = $"{name}_{suffix++}";
    }

    return candidate;
  }

  private static string StableHash(string text)
  {
    uint hash = 2166136261;
    foreach (char character in text)
    {
      hash ^= character;
      hash *= 16777619;
    }

    return hash.ToString("x8");
  }

  private static string Sanitize(string name)
  {
    StringBuilder stringBuilder = new(name.Length);
    foreach (char character in name)
    {
      stringBuilder.Append(char.IsLetterOrDigit(character) ? character : '_');
    }

    return stringBuilder.ToString();
  }
}

