// A user's roles on the edit page (roadmap item P-020, DEV-27): the original's Scripts/ticketdesk/admin-edit-user.js in select2 4's terms,
// through JavaScript interop. select2 on the roles list; as soon as another role is chosen beside Pending Approval, Pending Approval is
// taken out of the choice.
import { loadSelect2 } from './ticket-editor.js';

function stopRoles($) {
  const $select = $('#userroles');
  if ($select.length && $select.hasClass('select2-hidden-accessible')) {
    $select.off('.adminEditUser').select2('destroy');
  }
}

/** Starts, or starts again, the roles list on every role, the user's chosen. */
export async function start(roles, selected, pendingRole, culture) {
  await loadSelect2(culture);
  const $ = window.jQuery;
  stopRoles($);
  const $select = $('#userroles');
  $select.empty().append(roles.map((role) => {
    const chosen = selected.includes(role.name);
    return new Option(role.displayName ?? role.name, role.name, chosen, chosen);
  }));
  $select.select2({ width: '100%', language: culture === 'pt-BR' ? 'pt-BR' : 'en' });
  $select.on('change.adminEditUser', () => {
    const values = $select.val() ?? [];
    if (values.length > 1 && values.includes(pendingRole)) {
      $select.children('option').filter(function () { return this.value === pendingRole; }).prop('selected', false);
      $select.trigger('change.select2');
    }
  });
}

/** The roles chosen, by name. */
export function read() {
  return window.jQuery('#userroles').val() ?? [];
}

/** Takes select2 off the roles list, which the page then removes. */
export function stop() {
  if (window.jQuery) {
    stopRoles(window.jQuery);
  }
}
