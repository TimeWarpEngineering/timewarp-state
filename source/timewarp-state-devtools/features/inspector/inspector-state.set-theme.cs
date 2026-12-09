#region Purpose
// Sets the DevTools colour theme and applies it on the document element.
#endregion

#region Design
// The choice is InspectorState so it survives re-render. The document attribute is applied here,
// not in the component, so the click handler only dispatches. System removes data-theme and lets
// prefers-color-scheme win. A missing circuit (prerender) leaves the attribute alone; CSS already
// paints the system theme before script runs. ApplyThemeAsync is shared with CycleTheme. The page
// dispatches SetTheme with the current theme after the first render, so a reconnected circuit
// re-applies its choice.

// Calls timeWarpDevToolsTheme.apply. A circuit that is not connected (prerender) or a
// missing script is ignored; CSS already paints the system theme.
// The circuit is not connected yet. The next successful toggle applies the attribute.
#endregion

namespace TimeWarp.State.DevTools.Features.Inspector;

partial class InspectorState
{
  public static class SetThemeActionSet
  {
    public sealed class Action : IAction
    {
      public Action(string theme)
      {
        Theme = theme ?? "";
      }

      public string Theme { get; }
    }

    public sealed class Handler(IStore store, IJSRuntime jsRuntime) : StateActionHandler<Action>(store)
    {
      private InspectorState InspectorState => Store.GetState<InspectorState>();

      public override async ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        if
        (
          action.Theme != ThemeSystem
          && action.Theme != ThemeDark
          && action.Theme != ThemeLight
        )
        {
          return;
        }

        InspectorState.Theme = action.Theme;
        await ApplyThemeAsync(jsRuntime, action.Theme);
      }
    }
  }

  internal static async ValueTask ApplyThemeAsync(IJSRuntime jsRuntime, string theme)
  {
    try
    {
      await jsRuntime.InvokeVoidAsync("timeWarpDevToolsTheme.apply", theme);
    }
    catch (Exception exception) when
    (
      exception is JSException
        or JSDisconnectedException
        or InvalidOperationException
        or ObjectDisposedException
    )
    {
    }
  }
}
