// The application settings' lists (roadmap item P-019, DEV-27): the original's Scripts/ticketdesk/application-settings.js in select2 4's
// terms, through JavaScript interop. The three select lists are free tags (its `tags` with `createSearchChoice`), two characters before
// a choice is offered, a comma or a space ends one, sortable by drag, their order the order saved; the default new user roles are a
// multiple choice of the roles, Pending Approval locked (its `locked` option: no remove, and it cannot be taken off).
import { loadSelect2 } from './ticket-editor.js';

const lists = ['tickettypes', 'categories', 'priorities'];
const pendingUsers = 'TdPendingUsers';

function option(value, text, selected) {
  const element = new Option(text, value, selected, selected);
  return element;
}

function tags($, id, values, culture) {
  const $select = $(`#${id}`);
  $select.empty().append(values.map((value) => option(value, value, true)));
  $select.select2({
    tags: true,
    minimumInputLength: 2,
    tokenSeparators: [',', ' '],
    width: '100%',
    language: culture === 'pt-BR' ? 'pt-BR' : 'en',
  });
  $select.next('.select2-container').find('ul.select2-selection__rendered').sortable({
    containment: 'parent',
    items: 'li.select2-selection__choice',
    update: function () {
      $(this).children('li.select2-selection__choice').each(function () {
        const text = $(this).attr('title');
        $select.children('option').filter(function () { return this.value === text; }).appendTo($select);
      });
    },
  });
}

function lockPending($select) {
  const text = $select.children('option').filter(function () { return this.value === pendingUsers; }).text();
  $select.next('.select2-container').find('li.select2-selection__choice').each(function () {
    const choice = $(this);
    if (choice.attr('title') === text) {
      choice.find('.select2-selection__choice__remove').remove();
    }
  });
}

function roles($, values, options, culture) {
  const $select = $('#defaultroles');
  $select.empty().append(options.map((role) => option(role.name, role.displayName ?? role.name, values.includes(role.name))));
  $select.select2({ width: '100%', language: culture === 'pt-BR' ? 'pt-BR' : 'en' });
  $select.on('select2:unselecting.settings', (event) => {
    if (event.params.args.data.id === pendingUsers) {
      event.preventDefault();
    }
  });
  $select.on('change.settings', () => lockPending($select));
  lockPending($select);
}

function stopAll($) {
  for (const id of [...lists, 'defaultroles']) {
    const $select = $(`#${id}`);
    if ($select.length && $select.hasClass('select2-hidden-accessible')) {
      $select.off('.settings').select2('destroy');
    }
  }
}

/** Starts, or starts again, the lists on their values and the roles. */
export async function start(values, options, culture) {
  await loadSelect2(culture);
  const $ = window.jQuery;
  stopAll($);
  tags($, 'tickettypes', values.ticketTypes, culture);
  tags($, 'categories', values.categories, culture);
  tags($, 'priorities', values.priorities, culture);
  roles($, values.defaultRoles, options, culture);
}

/** What the lists hold, each in its order. */
export function read() {
  const $ = window.jQuery;
  const value = (id) => $(`#${id}`).val() ?? [];
  return {
    ticketTypes: value('tickettypes'),
    categories: value('categories'),
    priorities: value('priorities'),
    defaultRoles: value('defaultroles'),
  };
}

/** Takes select2 off the page's selects, which the page then removes. */
export function stop() {
  if (window.jQuery) {
    stopAll(window.jQuery);
  }
}
