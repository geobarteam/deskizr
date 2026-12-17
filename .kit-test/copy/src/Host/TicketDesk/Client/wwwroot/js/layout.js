// The shared layout's part in the browser: an open menu closes on a click anywhere outside it, as Bootstrap 3.3.6's dropdown
// does in the original (TicketDesk.Web.Client/Scripts/bootstrap.js:781-800, 903-905, its document-wide click handler
// clearMenus). A click on a menu's own toggle is the layout's (it opens or closes that menu), a click inside a dropdown's form
// (the quick search) leaves the menus as they are, and so does a click into a text field inside a menu.
export function closeMenusOnOutsideClick(layout) {
  document.addEventListener('click', (event) => {
    const target = event.target instanceof Element ? event.target : null;
    if (target && target.closest('.dropdown-toggle')) return;
    if (target && target.closest('.dropdown form')) return;
    if (target && /^(input|textarea)$/i.test(target.tagName) && target.closest('.dropdown')) return;
    layout.invokeMethodAsync('CloseMenusAsync');
  });
}
