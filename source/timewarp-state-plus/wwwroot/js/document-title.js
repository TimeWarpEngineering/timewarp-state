// #region Purpose
// Capture the address and title together after Blazor replaces the outgoing document.
// #endregion

let pendingNavigation;

export function afterWebStarted(blazor) {
  // A superseding navigation can cancel a fetch without sending its own end event.
  blazor.addEventListener("enhancednavigationstart", () => {
    pendingNavigation ??= Promise.withResolvers();
  });
  blazor.addEventListener("enhancednavigationend", () => {
    pendingNavigation?.resolve();
    pendingNavigation = undefined;
  });
}

export async function getDocumentRoute() {
  while (pendingNavigation) await pendingNavigation.promise;
  return { url: location.href, pageTitle: document.title };
}
