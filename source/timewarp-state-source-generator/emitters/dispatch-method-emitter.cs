#region Purpose
// Emits the dispatch method a state gets for each nested *ActionSet, for example CounterState.IncrementCount(amount),
// which builds the Action and sends it.
#endregion

#region Design
// A pure function of one ActionSetMethodModel (ActionFactExtractor builds it).
// Unlike the pre-142 generator, dispatch signatures keep the ? on nullable reference parameters (task 192).
// The method takes an optional CancellationToken linked with the state's own token.
// Required members are set with an object initializer. The containing-type chain
// and namespace come from the model, so nested, generic and global-namespace states get a partial that merges.
// A declared action (task 160) is emitted by another generator, so its constructor is unknown here. Its model has
// one parameter, the Action itself, and SendsActionParameter: the method sends that instance instead of building one.
#endregion

namespace TimeWarp.State.SourceGenerator;

internal static class DispatchMethodEmitter
{
  public static void Emit(ActionSetMethodModel actionSetMethodModel, SourceProductionContext sourceProductionContext) =>
    sourceProductionContext.AddSource(actionSetMethodModel.HintName, GenerateMethodCode(actionSetMethodModel));

  internal static string GenerateMethodCode(ActionSetMethodModel actionSetMethodModel)
  {
    string parameterList = string.Join
    (
      separator: ", ",
      actionSetMethodModel.ParametersEquatableArray.Select(actionParameterModel =>
        $"{actionParameterModel.Type} {actionParameterModel.Name}{(actionParameterModel.DefaultExpression is null ? "" : $" = {actionParameterModel.DefaultExpression}")}")
    );

    string argumentList = string.Join
    (
      separator: ", ",
      actionSetMethodModel.ParametersEquatableArray.Where(actionParameterModel => actionParameterModel.InitializerMember is null).Select(actionParameterModel => actionParameterModel.Name)
    );

    string initializer = string.Join
    (
      separator: ", ",
      actionSetMethodModel.ParametersEquatableArray.Where(actionParameterModel => actionParameterModel.InitializerMember is not null)
        .Select(actionParameterModel => $"{actionParameterModel.InitializerMember} = {actionParameterModel.Name}")
    );

    string construction = actionSetMethodModel.SendsActionParameter
      ? actionSetMethodModel.ParametersEquatableArray[0].Name
      : initializer.Length == 0
        ? $"new {actionSetMethodModel.ActionSetName}.Action({argumentList})"
        : $"new {actionSetMethodModel.ActionSetName}.Action({argumentList}) {{ {initializer} }}";

    string separator = actionSetMethodModel.ParametersEquatableArray.Count > 0 ? ", " : "";

    var stringBuilder = new StringBuilder();
    stringBuilder.AppendLine("#nullable enable");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("#pragma warning disable CS1591");
    if (actionSetMethodModel.NamespaceName is not null)
    {
      stringBuilder.AppendLine($"namespace {actionSetMethodModel.NamespaceName};");
      stringBuilder.AppendLine();
    }

    stringBuilder.AppendLine("using System.Threading;");
    stringBuilder.AppendLine("using System.Threading.Tasks;");
    stringBuilder.AppendLine();

    string indent = string.Empty;
    foreach (string header in actionSetMethodModel.TypeHeadersEquatableArray)
    {
      stringBuilder.AppendLine($"{indent}{header}");
      stringBuilder.AppendLine($"{indent}{{");
      indent += "    ";
    }

    stringBuilder.AppendLine($"{indent}{actionSetMethodModel.Accessibility} async Task {actionSetMethodModel.MethodName}({parameterList}{separator}CancellationToken? externalCancellationToken = null)");
    stringBuilder.AppendLine($"{indent}{{");
    stringBuilder.AppendLine($"{indent}    using CancellationTokenSource? linkedCts = externalCancellationToken.HasValue");
    stringBuilder.AppendLine($"{indent}        ? CancellationTokenSource.CreateLinkedTokenSource(externalCancellationToken.Value, CancellationToken)");
    stringBuilder.AppendLine($"{indent}        : null;");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine($"{indent}    await Sender.Send");
    stringBuilder.AppendLine($"{indent}    (");
    stringBuilder.AppendLine($"{indent}        {construction},");
    stringBuilder.AppendLine($"{indent}        linkedCts?.Token ?? CancellationToken");
    stringBuilder.AppendLine($"{indent}    );");
    stringBuilder.AppendLine($"{indent}}}");

    for (int depth = actionSetMethodModel.TypeHeadersEquatableArray.Count - 1; depth >= 0; depth--)
    {
      indent = indent.Substring(0, depth * 4);
      stringBuilder.AppendLine($"{indent}}}");
    }

    stringBuilder.AppendLine("#pragma warning restore CS1591");
    return stringBuilder.ToString();
  }
}

internal sealed record ActionSetMethodModel
(
  string? NamespaceName,
  EquatableArray<string> TypeHeadersEquatableArray,
  string ActionSetName,
  string MethodName,
  string Accessibility,
  EquatableArray<ActionParameterModel> ParametersEquatableArray,
  string HintName,
  bool SendsActionParameter = false
);
