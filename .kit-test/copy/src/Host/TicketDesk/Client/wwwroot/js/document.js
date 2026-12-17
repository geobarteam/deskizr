// The browser's document as the client reads and writes it (Shared/BrowserDocument.cs): its cookies, for the _culture cookie of
// the language choice (roadmap item P-002), and its Referer, where the language address goes back to.
export function getCookies() {
  return document.cookie;
}

export function setCookie(cookie) {
  document.cookie = cookie;
}

export function getReferrer() {
  return document.referrer;
}
