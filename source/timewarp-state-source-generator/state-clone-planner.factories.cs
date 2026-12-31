#region Purpose
// Emit closed state activation factories for reflection-free hosts.
#endregion

#region Design
// Probe service availability before resolving overloaded constructors so unused transient
// dependencies are never created. A sole constructor needs no service availability probe.
#endregion

namespace TimeWarp.State.SourceGenerator;

internal sealed partial class StateClonePlanner
{
  private static void EmitFactory(StringBuilder stringBuilder, INamedTypeSymbol namedTypeSymbol)
  {
    const string Di = "global::Microsoft.Extensions.DependencyInjection";
    string type = namedTypeSymbol.ToDisplayString(FormatSymbolDisplayFormat);
    IMethodSymbol[] constructors = namedTypeSymbol.InstanceConstructors
      .Where(methodSymbol => methodSymbol.DeclaredAccessibility == Accessibility.Public &&
        methodSymbol.Parameters.All(parameterSymbol => parameterSymbol.RefKind == RefKind.None && !parameterSymbol.Type.IsRefLikeType))
      .OrderByDescending(methodSymbol => methodSymbol.Parameters.Length)
      .ToArray();
    stringBuilder.AppendLine($"      {Di}.Extensions.ServiceCollectionDescriptorExtensions.TryAddTransient<{type}>(services, static provider =>");
    stringBuilder.AppendLine("      {");
    if (constructors.Length > 1)
    {
      stringBuilder.AppendLine($"        {Di}.IServiceProviderIsService? available = provider.GetService(typeof({Di}.IServiceProviderIsService)) as {Di}.IServiceProviderIsService;");
    }

    foreach (IMethodSymbol methodSymbol in constructors)
    {
      string[] checks = methodSymbol.Parameters.Where(parameterSymbol => !parameterSymbol.HasExplicitDefaultValue)
        .Select(parameterSymbol => $"available?.IsService(typeof({parameterSymbol.Type.ToDisplayString(FormatSymbolDisplayFormat)})) == true")
        .ToArray();
      string arguments = string.Join(", ", methodSymbol.Parameters.Select(ResolveParameter));
      string create = $"return new {type}({arguments});";
      if (constructors.Length == 1 || checks.Length == 0)
      {
        stringBuilder.AppendLine($"        {create}");
        stringBuilder.AppendLine("      });");
        return;
      }
      stringBuilder.AppendLine($"        if ({string.Join(" && ", checks)}) {create}");
    }
    stringBuilder.AppendLine($"        throw new global::System.InvalidOperationException(\"No public constructor can be resolved for {type}.\");");
    stringBuilder.AppendLine("      });");
  }

  private static string ResolveParameter(IParameterSymbol parameterSymbol)
  {
    string type = parameterSymbol.Type.ToDisplayString(FormatSymbolDisplayFormat);
    if (!parameterSymbol.HasExplicitDefaultValue)
    {
      return $"global::Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions.GetRequiredService<{type}>(provider)";
    }

    string fallback = parameterSymbol.ExplicitDefaultValue is null
      ? $"default({type})"
      : $"({type}){SymbolDisplay.FormatPrimitive(parameterSymbol.ExplicitDefaultValue, true, false)}";
    return $"({type})(provider.GetService(typeof({type})) ?? {fallback})";
  }
}
