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

// As the framework's FocusOnNavigate focuses it: a heading takes the focus only with a tabindex, and the page does not scroll.
export function focusMainHeading() {
  const heading = document.querySelector('h1');
  if (!heading) { return; }
  if (!heading.hasAttribute('tabindex')) { heading.tabIndex = -1; }
  heading.focus({ preventScroll: true });
}
