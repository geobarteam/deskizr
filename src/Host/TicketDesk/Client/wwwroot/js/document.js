// The browser's document as the client reads and writes it (Shared/BrowserDocument.cs): its cookies, for the _culture cookie of
// the language choice (roadmap item P-002), its Referer, where the language address goes back to, and its language.
export function getCookies() {
  return document.cookie;
}

export function setCookie(cookie) {
  document.cookie = cookie;
}

export function getReferrer() {
  return document.referrer;
}

export function setLanguage(language) {
  document.documentElement.lang = language;
}
