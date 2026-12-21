#region Purpose
// TWS0002: state action handlers must not dispatch actions; TWS0003 marks AllowActionSend exemptions.
#endregion

#region Design
// Symbol-based (IInvocationOperation), not name matching: a type is a handler if its base chain
// includes StateActionHandler<> / TimeWarp.Mediator.ActionHandler<> / the legacy TimeWarp.State.ActionHandler<>
// or it implements IActionHandler<>. That covers app bases (BaseHandler, DefaultApiHandler) without
// looking up those names.
// Two dispatch shapes: ISender/IMediator.Send of IAction, and ActionSet entry methods on IState
// (XState.FetchX). Architecture has no literal Send in handlers — generated instance methods are
// the hits. Identify those by a nested {MethodName}ActionSet on the containing IState type, which
// is user source, so the generator does not have to run for the rule to fire. Generators still run
// before analyzers in the same compilation, so calls to generated wrappers resolve.
// IAction is TimeWarp.Mediator.IAction in 12.0.0-beta.3+ and TimeWarp.State.IAction on older packages.
// GeneratedCodeAnalysisFlags.None: Sender.Send inside the generated wrapper is not a handler body
// and is not flagged. Publish/INotification, own-state mutation, and NavigationManager are ignored.
#endregion

namespace TimeWarp.State.Analyzer;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class HandlerMustNotSendActionAnalyzer : DiagnosticAnalyzer
{
  public const string HandlerMustNotSendActionDiagnosticId = "TWS0002";
  public const string AllowActionSendDiagnosticId = "TWS0003";

  private const string Category = "Design";

  private const string StateActionHandlerMetadataName = "TimeWarp.State.StateActionHandler`1";
  private const string LegacyStateActionHandlerMetadataName = "TimeWarp.State.ActionHandler`1";
  private const string MediatorActionHandlerMetadataName = "TimeWarp.Mediator.ActionHandler`1";
  private const string IActionHandlerMetadataName = "TimeWarp.Mediator.IActionHandler`1";
  private const string IActionMetadataName = "TimeWarp.Mediator.IAction";
  private const string LegacyIActionMetadataName = "TimeWarp.State.IAction";
  private const string IStateMetadataName = "TimeWarp.State.IState";
  private const string ISenderMetadataName = "TimeWarp.Mediator.ISender";
  private const string ISenderGenericMetadataName = "TimeWarp.Mediator.ISender`1";
  private const string IMediatorMetadataName = "TimeWarp.Mediator.IMediator";
  private const string AllowActionSendMetadataName = "TimeWarp.State.AllowActionSendAttribute";

  private static readonly SymbolDisplayFormat ActionDisplayFormatSymbolDisplayFormat =
    new
    (
      typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameAndContainingTypes,
      genericsOptions: SymbolDisplayGenericsOptions.IncludeTypeParameters
    );

  private static readonly LocalizableString SendTitleLocalizableString = "Action handler must not send an action";
  private static readonly LocalizableString SendMessageFormatLocalizableString =
    "Action handler '{0}' sends action '{1}'. Handlers must not dispatch actions; publish a notification or sequence the action from the caller.";
  private static readonly LocalizableString SendDescriptionLocalizableString =
    "A State is an isolated feature boundary. Its action handlers do their own work and may publish a notification; they never send an action. Orchestration lives outside the state. Default severity is Warning; promote to Error with dotnet_diagnostic.TWS0002.severity = error in .editorconfig.";

  private static readonly DiagnosticDescriptor SendRuleDiagnosticDescriptor =
    new
    (
      HandlerMustNotSendActionDiagnosticId,
      SendTitleLocalizableString,
      SendMessageFormatLocalizableString,
      Category,
      DiagnosticSeverity.Warning,
      isEnabledByDefault: true,
      description: SendDescriptionLocalizableString
    );

  private static readonly LocalizableString AllowTitleLocalizableString = "AllowActionSend exemption is present";
  private static readonly LocalizableString AllowMessageFormatLocalizableString =
    "Action handler '{0}' is exempt from TWS0002 ({1}). Convert the dispatch to a notification and remove AllowActionSend.";
  private static readonly LocalizableString AllowDescriptionLocalizableString =
    "AllowActionSend is a temporary escape hatch. TWS0003 keeps the exemption visible as an info diagnostic until the handler publishes a notification instead of sending an action.";

  private static readonly DiagnosticDescriptor AllowRuleDiagnosticDescriptor =
    new
    (
      AllowActionSendDiagnosticId,
      AllowTitleLocalizableString,
      AllowMessageFormatLocalizableString,
      Category,
      DiagnosticSeverity.Info,
      isEnabledByDefault: true,
      description: AllowDescriptionLocalizableString
    );

  public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(SendRuleDiagnosticDescriptor, AllowRuleDiagnosticDescriptor);

  public override void Initialize(AnalysisContext context)
  {
    context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
    context.EnableConcurrentExecution();
    context.RegisterCompilationStartAction(static compilationStartAnalysisContext =>
    {
      Compilation compilation = compilationStartAnalysisContext.Compilation;
      INamedTypeSymbol? namedTypeSymbol = compilation.GetTypeByMetadataName(IStateMetadataName);
      if (namedTypeSymbol is null)
        return;

      INamedTypeSymbol? iActionNamedTypeSymbol = compilation.GetTypeByMetadataName(IActionMetadataName)
        ?? compilation.GetTypeByMetadataName(LegacyIActionMetadataName);

      HandlerSymbols handlerSymbols = new
      (
        iActionNamedTypeSymbol,
        namedTypeSymbol,
        compilation.GetTypeByMetadataName(StateActionHandlerMetadataName),
        compilation.GetTypeByMetadataName(LegacyStateActionHandlerMetadataName),
        compilation.GetTypeByMetadataName(MediatorActionHandlerMetadataName),
        compilation.GetTypeByMetadataName(IActionHandlerMetadataName),
        compilation.GetTypeByMetadataName(ISenderMetadataName),
        compilation.GetTypeByMetadataName(ISenderGenericMetadataName),
        compilation.GetTypeByMetadataName(IMediatorMetadataName),
        compilation.GetTypeByMetadataName(AllowActionSendMetadataName)
      );

      compilationStartAnalysisContext.RegisterSymbolAction(
        symbolAnalysisContext => AnalyzeNamedType(symbolAnalysisContext, handlerSymbols),
        SymbolKind.NamedType);
      compilationStartAnalysisContext.RegisterSymbolAction(
        symbolAnalysisContext => AnalyzeMethod(symbolAnalysisContext, handlerSymbols),
        SymbolKind.Method);
      compilationStartAnalysisContext.RegisterOperationAction(
        operationAnalysisContext => AnalyzeInvocation(operationAnalysisContext, handlerSymbols),
        OperationKind.Invocation);
    });
  }

  private static void AnalyzeNamedType(SymbolAnalysisContext symbolAnalysisContext, HandlerSymbols handlerSymbols)
  {
    INamedTypeSymbol namedTypeSymbol = (INamedTypeSymbol)symbolAnalysisContext.Symbol;
    if (!IsHandlerType(namedTypeSymbol, handlerSymbols))
      return;

    ReportAllowActionSendIfPresent(symbolAnalysisContext, namedTypeSymbol, namedTypeSymbol, handlerSymbols);
  }

  private static void AnalyzeMethod(SymbolAnalysisContext symbolAnalysisContext, HandlerSymbols handlerSymbols)
  {
    IMethodSymbol methodSymbol = (IMethodSymbol)symbolAnalysisContext.Symbol;
    INamedTypeSymbol? namedTypeSymbol = methodSymbol.ContainingType;
    if (namedTypeSymbol is null || !IsHandlerType(namedTypeSymbol, handlerSymbols))
      return;

    ReportAllowActionSendIfPresent(symbolAnalysisContext, methodSymbol, namedTypeSymbol, handlerSymbols);
  }

  private static void ReportAllowActionSendIfPresent
  (
    SymbolAnalysisContext symbolAnalysisContext,
    ISymbol attributedSymbol,
    INamedTypeSymbol namedTypeSymbol,
    HandlerSymbols handlerSymbols
  )
  {
    if (handlerSymbols.AllowActionSendAttributeNamedTypeSymbol is null)
      return;

    if (!TryGetDeclaredAllowActionSend(attributedSymbol, handlerSymbols.AllowActionSendAttributeNamedTypeSymbol, out AttributeData attributeData, out string reason))
      return;

    Location? location = attributeData.ApplicationSyntaxReference?.GetSyntax(symbolAnalysisContext.CancellationToken).GetLocation()
      ?? attributedSymbol.Locations.FirstOrDefault(static location => location.IsInSource);
    if (location is null)
      return;

    Diagnostic diagnostic = Diagnostic.Create(
      AllowRuleDiagnosticDescriptor,
      location,
      namedTypeSymbol.Name,
      reason);
    symbolAnalysisContext.ReportDiagnostic(diagnostic);
  }

  private static void AnalyzeInvocation(OperationAnalysisContext operationAnalysisContext, HandlerSymbols handlerSymbols)
  {
    if (operationAnalysisContext.Operation is not IInvocationOperation invocationOperation)
      return;

    INamedTypeSymbol? namedTypeSymbol = GetContainingType(operationAnalysisContext.ContainingSymbol);
    if (namedTypeSymbol is null || !IsHandlerType(namedTypeSymbol, handlerSymbols))
      return;

    if (HasAllowActionSend(operationAnalysisContext.ContainingSymbol, namedTypeSymbol, handlerSymbols))
      return;

    IMethodSymbol methodSymbol = invocationOperation.TargetMethod;
    if (!TryGetDispatchedActionName(invocationOperation, methodSymbol, handlerSymbols, out string actionName))
      return;

    Diagnostic diagnostic = Diagnostic.Create(
      SendRuleDiagnosticDescriptor,
      GetInvocationLocation(invocationOperation),
      namedTypeSymbol.Name,
      actionName);
    operationAnalysisContext.ReportDiagnostic(diagnostic);
  }

  private static bool TryGetDispatchedActionName
  (
    IInvocationOperation invocationOperation,
    IMethodSymbol methodSymbol,
    HandlerSymbols handlerSymbols,
    out string actionName
  )
  {
    if (handlerSymbols.NamedTypeSymbol is not null
      && IsMediatorSend(methodSymbol, handlerSymbols)
      && TryGetSentActionType(invocationOperation, handlerSymbols, out ITypeSymbol typeSymbol))
    {
      actionName = typeSymbol.ToDisplayString(ActionDisplayFormatSymbolDisplayFormat);
      return true;
    }

    if (IsActionSetEntryMethod(methodSymbol, handlerSymbols.IStateNamedTypeSymbol))
    {
      actionName = methodSymbol.Name;
      return true;
    }

    actionName = string.Empty;
    return false;
  }

  private static bool IsMediatorSend(IMethodSymbol methodSymbol, HandlerSymbols handlerSymbols)
  {
    if (methodSymbol.Name != "Send")
      return false;

    INamedTypeSymbol namedTypeSymbol = methodSymbol.ContainingType;
    return IsOrImplements(namedTypeSymbol, handlerSymbols.ISenderNamedTypeSymbol)
      || IsOrImplements(namedTypeSymbol, handlerSymbols.ISenderGenericNamedTypeSymbol)
      || IsOrImplements(namedTypeSymbol, handlerSymbols.IMediatorNamedTypeSymbol);
  }

  private static bool TryGetSentActionType
  (
    IInvocationOperation invocationOperation,
    HandlerSymbols handlerSymbols,
    out ITypeSymbol typeSymbol
  )
  {
    foreach (IArgumentOperation argumentOperation in invocationOperation.Arguments)
    {
      ITypeSymbol? argumentTypeTypeSymbol = UnwrapConversion(argumentOperation.Value)?.Type;
      if (argumentTypeTypeSymbol is null)
        continue;

      if (Implements(argumentTypeTypeSymbol, handlerSymbols.NamedTypeSymbol))
      {
        typeSymbol = argumentTypeTypeSymbol;
        return true;
      }
    }

    typeSymbol = null!;
    return false;
  }

  private static IOperation? UnwrapConversion(IOperation operation)
  {
    IOperation currentOperation = operation;
    while (currentOperation is IConversionOperation conversionOperation)
    {
      currentOperation = conversionOperation.Operand;
    }

    return currentOperation;
  }

  private static bool IsActionSetEntryMethod(IMethodSymbol methodSymbol, INamedTypeSymbol namedTypeSymbol)
  {
    INamedTypeSymbol containingTypeNamedTypeSymbol = methodSymbol.ContainingType;
    if (!Implements(containingTypeNamedTypeSymbol, namedTypeSymbol))
      return false;

    string actionSetName = methodSymbol.Name + "ActionSet";
    for (INamedTypeSymbol? currentNamedTypeSymbol = containingTypeNamedTypeSymbol; currentNamedTypeSymbol is not null; currentNamedTypeSymbol = currentNamedTypeSymbol.BaseType)
    {
      if (currentNamedTypeSymbol.GetTypeMembers(actionSetName).Length > 0)
        return true;
    }

    return false;
  }

  private static bool IsHandlerType(INamedTypeSymbol namedTypeSymbol, HandlerSymbols handlerSymbols)
  {
    for (INamedTypeSymbol? currentNamedTypeSymbol = namedTypeSymbol; currentNamedTypeSymbol is not null; currentNamedTypeSymbol = currentNamedTypeSymbol.BaseType)
    {
      INamedTypeSymbol originalDefinitionNamedTypeSymbol = currentNamedTypeSymbol.OriginalDefinition;
      if (SymbolEquals(originalDefinitionNamedTypeSymbol, handlerSymbols.StateActionHandlerNamedTypeSymbol)
        || SymbolEquals(originalDefinitionNamedTypeSymbol, handlerSymbols.LegacyStateActionHandlerNamedTypeSymbol)
        || SymbolEquals(originalDefinitionNamedTypeSymbol, handlerSymbols.MediatorActionHandlerNamedTypeSymbol))
      {
        return true;
      }
    }

    return Implements(namedTypeSymbol, handlerSymbols.IActionHandlerNamedTypeSymbol);
  }

  private static bool HasAllowActionSend
  (
    ISymbol containingSymbol,
    INamedTypeSymbol namedTypeSymbol,
    HandlerSymbols handlerSymbols
  )
  {
    INamedTypeSymbol? allowAttributeNamedTypeSymbol = handlerSymbols.AllowActionSendAttributeNamedTypeSymbol;
    if (allowAttributeNamedTypeSymbol is null)
      return false;

    for (ISymbol? symbol = containingSymbol; symbol is not null; symbol = GetOverriddenSymbol(symbol))
    {
      if (HasAttribute(symbol, allowAttributeNamedTypeSymbol))
        return true;
    }

    for (INamedTypeSymbol? currentNamedTypeSymbol = namedTypeSymbol; currentNamedTypeSymbol is not null; currentNamedTypeSymbol = currentNamedTypeSymbol.BaseType)
    {
      if (HasAttribute(currentNamedTypeSymbol, allowAttributeNamedTypeSymbol))
        return true;
    }

    return false;
  }

  private static ISymbol? GetOverriddenSymbol(ISymbol symbol) =>
    symbol switch
    {
      IMethodSymbol { OverriddenMethod: { } methodSymbol } => methodSymbol,
      IPropertySymbol { OverriddenProperty: { } propertySymbol } => propertySymbol,
      _ => null
    };

  private static bool TryGetDeclaredAllowActionSend
  (
    ISymbol symbol,
    INamedTypeSymbol namedTypeSymbol,
    out AttributeData attributeData,
    out string reason
  )
  {
    foreach (AttributeData candidateAttributeData in symbol.GetAttributes())
    {
      if (!SymbolEquals(candidateAttributeData.AttributeClass, namedTypeSymbol))
        continue;

      attributeData = candidateAttributeData;
      reason = candidateAttributeData.ConstructorArguments.Length > 0
        ? candidateAttributeData.ConstructorArguments[0].Value as string ?? string.Empty
        : string.Empty;
      return true;
    }

    attributeData = null!;
    reason = string.Empty;
    return false;
  }

  private static bool HasAttribute(ISymbol symbol, INamedTypeSymbol namedTypeSymbol)
  {
    foreach (AttributeData attributeData in symbol.GetAttributes())
    {
      if (SymbolEquals(attributeData.AttributeClass, namedTypeSymbol))
        return true;
    }

    return false;
  }

  private static bool Implements(ITypeSymbol typeSymbol, INamedTypeSymbol? namedTypeSymbol)
  {
    if (namedTypeSymbol is null)
      return false;

    if (SymbolEquals(typeSymbol.OriginalDefinition, namedTypeSymbol))
      return true;

    foreach (INamedTypeSymbol implementedNamedTypeSymbol in typeSymbol.AllInterfaces)
    {
      if (SymbolEquals(implementedNamedTypeSymbol.OriginalDefinition, namedTypeSymbol))
        return true;
    }

    return false;
  }

  private static bool IsOrImplements(ITypeSymbol typeSymbol, INamedTypeSymbol? namedTypeSymbol)
  {
    if (namedTypeSymbol is null)
      return false;

    if (SymbolEquals(typeSymbol.OriginalDefinition, namedTypeSymbol))
      return true;

    return Implements(typeSymbol, namedTypeSymbol);
  }

  private static bool SymbolEquals(ISymbol? symbol, ISymbol? rightSymbol) =>
    symbol is not null
    && rightSymbol is not null
    && SymbolEqualityComparer.Default.Equals(symbol, rightSymbol);

  private static INamedTypeSymbol? GetContainingType(ISymbol? symbol)
  {
    ISymbol? currentSymbol = symbol;
    while (currentSymbol is not null)
    {
      if (currentSymbol is INamedTypeSymbol namedTypeSymbol)
        return namedTypeSymbol;

      currentSymbol = currentSymbol.ContainingType ?? currentSymbol.ContainingSymbol;
    }

    return null;
  }

  private static Location GetInvocationLocation(IInvocationOperation invocationOperation)
  {
    if (invocationOperation.Syntax is InvocationExpressionSyntax invocationExpressionSyntax)
    {
      if (invocationExpressionSyntax.Expression is MemberAccessExpressionSyntax memberAccessExpressionSyntax)
        return memberAccessExpressionSyntax.Name.GetLocation();

      return invocationExpressionSyntax.Expression.GetLocation();
    }

    return invocationOperation.Syntax.GetLocation();
  }

  private sealed class HandlerSymbols
  (
    INamedTypeSymbol? namedTypeSymbol,
    INamedTypeSymbol iStateNamedTypeSymbol,
    INamedTypeSymbol? stateActionHandlerNamedTypeSymbol,
    INamedTypeSymbol? legacyStateActionHandlerNamedTypeSymbol,
    INamedTypeSymbol? mediatorActionHandlerNamedTypeSymbol,
    INamedTypeSymbol? iActionHandlerNamedTypeSymbol,
    INamedTypeSymbol? iSenderNamedTypeSymbol,
    INamedTypeSymbol? iSenderGenericNamedTypeSymbol,
    INamedTypeSymbol? iMediatorNamedTypeSymbol,
    INamedTypeSymbol? allowActionSendAttributeNamedTypeSymbol
  )
  {
    public INamedTypeSymbol? NamedTypeSymbol { get; } = namedTypeSymbol;
    public INamedTypeSymbol IStateNamedTypeSymbol { get; } = iStateNamedTypeSymbol;
    public INamedTypeSymbol? StateActionHandlerNamedTypeSymbol { get; } = stateActionHandlerNamedTypeSymbol;
    public INamedTypeSymbol? LegacyStateActionHandlerNamedTypeSymbol { get; } = legacyStateActionHandlerNamedTypeSymbol;
    public INamedTypeSymbol? MediatorActionHandlerNamedTypeSymbol { get; } = mediatorActionHandlerNamedTypeSymbol;
    public INamedTypeSymbol? IActionHandlerNamedTypeSymbol { get; } = iActionHandlerNamedTypeSymbol;
    public INamedTypeSymbol? ISenderNamedTypeSymbol { get; } = iSenderNamedTypeSymbol;
    public INamedTypeSymbol? ISenderGenericNamedTypeSymbol { get; } = iSenderGenericNamedTypeSymbol;
    public INamedTypeSymbol? IMediatorNamedTypeSymbol { get; } = iMediatorNamedTypeSymbol;
    public INamedTypeSymbol? AllowActionSendAttributeNamedTypeSymbol { get; } = allowActionSendAttributeNamedTypeSymbol;
  }
}
