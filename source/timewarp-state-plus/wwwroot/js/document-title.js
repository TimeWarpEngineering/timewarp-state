// #region Purpose
// Capture the address and title together before another navigation can intervene.
// #endregion

export function getDocumentRoute() {
  return { url: location.href, pageTitle: document.title };
}
