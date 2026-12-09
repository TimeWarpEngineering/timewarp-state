#region Purpose
// Advances the theme override: system, dark, light, then system again.
#endregion

#region Design
// The header button dispatches this with no argument, so the order lives here and not in the page.
// Applying the attribute is shared with SetTheme through ApplyThemeAsync.
#endregion

namespace TimeWarp.State.DevTools.Features.Inspector;

partial class InspectorState
{
  public static class CycleThemeActionSet
  {
    public sealed class Action : IAction;

    public sealed class Handler(IStore store, IJSRuntime jsRuntime) : StateActionHandler<Action>(store)
    {
      private InspectorState InspectorState => Store.GetState<InspectorState>();

      public override async ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        string next = NextTheme(InspectorState.Theme);
        InspectorState.Theme = next;
        await ApplyThemeAsync(jsRuntime, next);
      }
    }
  }

  public static string NextTheme(string theme) =>
    theme switch
    {
      ThemeDark => ThemeLight,
      ThemeLight => ThemeSystem,
      _ => ThemeDark
    };
}
