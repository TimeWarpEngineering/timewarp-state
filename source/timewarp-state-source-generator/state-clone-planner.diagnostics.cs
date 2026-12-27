#region Purpose
// Propagates clone failures and reports one TWSG002 per source location.
#endregion

#region Design
// A type-level failure is reported through the source member that reaches it, unless the type is a root.
// Reachability is computed only for roots that already produced a diagnostic, and skipped when that set is empty.

// One diagnostic per primary failure that has a source location: the member (or type) the author can change.
// Failures inside BCL or referenced types surface through the source member that reaches them. A failed root with
// no reported cause still gets one diagnostic at its declaration.
// A type-level failure (no implementation, no constructor, ...) is reported through the member that reaches
// it, unless the type is itself a root. A member failure caused by a deeper source member is left to that one.
#endregion

namespace TimeWarp.State.SourceGenerator;

internal sealed partial class StateClonePlanner
{

  private static void Fail(Slot slot, string detail, Location? location, Slot? causeSlot = null, bool member = false)
  {
    if (slot.PrimaryFailure)
    {
      return;
    }

    slot.KindSlotKind = SlotKind.Error;
    slot.Detail ??= detail;
    slot.DiagnosticLocation ??= location ?? Location.None;
    slot.PrimaryFailure = true;
    slot.CauseSlot = causeSlot;
    slot.MemberFailure = member;
  }

  private static Location? LocationOf(ITypeSymbol typeSymbol) =>
    typeSymbol.Locations.FirstOrDefault(location => location.IsInSource) ?? typeSymbol.Locations.FirstOrDefault();

  private static Location? SourceLocation(ITypeSymbol typeSymbol) =>
    typeSymbol.OriginalDefinition.Locations.FirstOrDefault(location => location.IsInSource);

  private static Location? FieldLocation(IFieldSymbol fieldSymbol) =>
    fieldSymbol.Locations.FirstOrDefault(location => location.IsInSource)
    ?? fieldSymbol.AssociatedSymbol?.Locations.FirstOrDefault(location => location.IsInSource);

  private void PropagateErrors()
  {
    bool changed = true;
    while (changed)
    {
      changed = false;
      foreach (Slot slot in Slots.Values)
      {
        if (slot.KindSlotKind is SlotKind.Error or SlotKind.Share)
        {
          continue;
        }

        foreach (Slot dependencySlot in slot.Dependencies)
        {
          if (dependencySlot.KindSlotKind != SlotKind.Error)
          {
            continue;
          }

          slot.KindSlotKind = SlotKind.Error;
          slot.Detail ??= $"it depends on '{dependencySlot.TypeSymbol.ToDisplayString()}', which cannot be cloned";
          changed = true;
          break;
        }
      }
    }
  }

  private void Report(List<GeneratorDiagnosticInfo> diagnostics)
  {
    PlanningCancellationCancellationToken.ThrowIfCancellationRequested();
    Dictionary<Slot, Slot> rootOf = [];
    foreach (Slot rootSlot in Roots)
    {
      Mark(rootSlot, rootSlot, rootOf);
    }

    HashSet<string> reported = new(StringComparer.Ordinal);
    HashSet<Slot> reportedRoots = [];

    foreach (KeyValuePair<Slot, Slot> keyValuePair in rootOf)
    {
      PlanningCancellationCancellationToken.ThrowIfCancellationRequested();
      Slot slot = keyValuePair.Key;
      if (slot.KindSlotKind != SlotKind.Error || !slot.PrimaryFailure || slot.DiagnosticLocation is not { IsInSource: true } location)
      {
        continue;
      }

      if (!slot.MemberFailure && !slot.IsRoot || HasDeeperMemberFailure(slot))
      {
        continue;
      }

      if (!reported.Add(slot.FullyQualified + "|" + slot.Detail + "|" + location.GetLineSpan()))
      {
        continue;
      }

      reportedRoots.Add(keyValuePair.Value);
      diagnostics.Add(CloneDiagnostic(slot, location, RootSuffix(slot, keyValuePair.Value)));
    }

    if (reportedRoots.Count == 0)
    {
      ReportUncoveredRoots(diagnostics, rootOf, reportedRoots, reachableFromRoot: null);
      return;
    }

    ReportUncoveredRoots(diagnostics, rootOf, reportedRoots, []);
  }

  private void ReportUncoveredRoots(
    List<GeneratorDiagnosticInfo> diagnostics,
    Dictionary<Slot, Slot> rootOf,
    HashSet<Slot> reportedRoots,
    Dictionary<Slot, HashSet<Slot>>? reachableFromRoot)
  {
    foreach (Slot slot in Roots)
    {
      PlanningCancellationCancellationToken.ThrowIfCancellationRequested();
      if (slot.KindSlotKind != SlotKind.Error || reportedRoots.Contains(slot))
      {
        continue;
      }

      if (reachableFromRoot is not null && ReachedByReportedRoot(slot, reachableFromRoot, reportedRoots))
      {
        continue;
      }

      if (!AnyReportedBelow(slot, rootOf, reportedRoots))
      {
        diagnostics.Add(CloneDiagnostic(slot, SourceLocation(slot.TypeSymbol), string.Empty));
      }
    }
  }

  private static GeneratorDiagnosticInfo CloneDiagnostic(Slot slot, Location? location, string rootSuffix) =>
    new
    (
      StateGeneratorDiagnostics.CloneUnsupportedId,
      LocationInfo.From(location),
      new EquatableArray<string>([slot.TypeSymbol.ToDisplayString(), slot.Detail ?? "a member cannot be cloned", rootSuffix])
    );

  private static bool HasDeeperMemberFailure(Slot slot)
  {
    HashSet<Slot> seen = [slot];
    for (Slot? causeSlot = slot.CauseSlot; causeSlot is not null && seen.Add(causeSlot); causeSlot = causeSlot.CauseSlot)
    {
      if (causeSlot.PrimaryFailure && causeSlot.MemberFailure && causeSlot.DiagnosticLocation is { IsInSource: true })
      {
        return true;
      }
    }

    return false;
  }

  private static bool AnyReportedBelow(Slot slot, Dictionary<Slot, Slot> rootOf, HashSet<Slot> reportedRoots)
  {
    if (reportedRoots.Count == 0)
    {
      return false;
    }

    HashSet<Slot> seen = [];
    Stack<Slot> pending = new();
    pending.Push(slot);
    while (pending.Count > 0)
    {
      Slot currentSlot = pending.Pop();
      if (!seen.Add(currentSlot))
      {
        continue;
      }

      if (currentSlot.KindSlotKind == SlotKind.Error && currentSlot.PrimaryFailure && currentSlot.DiagnosticLocation is { IsInSource: true }
          && rootOf.TryGetValue(currentSlot, out Slot? ownerSlot) && reportedRoots.Contains(ownerSlot))
      {
        return true;
      }

      foreach (Slot dependencySlot in currentSlot.Dependencies)
      {
        pending.Push(dependencySlot);
      }
    }

    return false;
  }

  private static bool ReachedByReportedRoot(Slot slot, Dictionary<Slot, HashSet<Slot>> reachableFromRoot, HashSet<Slot> reportedRoots)
  {
    foreach (Slot reportedSlot in reportedRoots)
    {
      if (reportedSlot == slot)
      {
        continue;
      }

      if (!reachableFromRoot.TryGetValue(reportedSlot, out HashSet<Slot>? reachable))
      {
        reachable = Reachable(reportedSlot);
        reachableFromRoot.Add(reportedSlot, reachable);
      }

      if (reachable.Contains(slot))
      {
        return true;
      }
    }

    return false;
  }

  private static HashSet<Slot> Reachable(Slot slot)
  {
    HashSet<Slot> seen = [];
    Stack<Slot> pending = new();
    pending.Push(slot);
    while (pending.Count > 0)
    {
      Slot currentSlot = pending.Pop();
      if (!seen.Add(currentSlot))
      {
        continue;
      }

      foreach (Slot dependencySlot in currentSlot.Dependencies)
      {
        pending.Push(dependencySlot);
      }
    }

    return seen;
  }

  private static string RootSuffix(Slot slot, Slot rootSlot) =>
    slot == rootSlot ? string.Empty : $" (reached from '{rootSlot.TypeSymbol.ToDisplayString()}')";

  private static void Mark(Slot slot, Slot rootSlot, Dictionary<Slot, Slot> rootOf)
  {
    Stack<Slot> pending = new();
    pending.Push(slot);
    while (pending.Count > 0)
    {
      Slot currentSlot = pending.Pop();
      if (rootOf.ContainsKey(currentSlot))
      {
        continue;
      }

      rootOf.Add(currentSlot, rootSlot);
      foreach (Slot dependencySlot in currentSlot.Dependencies)
      {
        pending.Push(dependencySlot);
      }
    }
  }

}
