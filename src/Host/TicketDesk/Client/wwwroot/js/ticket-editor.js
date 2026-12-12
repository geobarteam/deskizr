// The new ticket form's editors (roadmap item P-011, DEV-27): the original's scripts and their settings, kept through JavaScript
// interop. The libraries are the original's own files (TicketDesk.Web.Client/Scripts/, Content/), loaded once, in the order of its
// bundles (App_Start/Startup.Bundles.cs): jQuery, Bootstrap, the date picker, summernote or pagedown, select2 with jQuery UI's sortable.
// What each does on the form is the original's: Scripts/ticketdesk/ticket-details.js (the details' editor), ticket-tags.js (the tag
// picker), Views/Ticket/New.cshtml:59-61 (the date pickers). The tag picker asks its suggestions of the client, which asks the API with
// the session, in place of its own Ajax call to /auto-complete/tag-list.

const loaded = new Map();

function script(src) {
  if (!loaded.has(src)) {
    loaded.set(src, new Promise((resolve, reject) => {
      const element = document.createElement('script');
      element.src = src;
      element.async = false;
      element.onload = () => resolve();
      element.onerror = () => reject(new Error(`${src} did not load.`));
      document.head.appendChild(element);
    }));
  }
  return loaded.get(src);
}

function style(href) {
  if (!document.querySelector(`link[data-ticket-editor="${href}"]`)) {
    const element = document.createElement('link');
    element.rel = 'stylesheet';
    element.href = href;
    element.dataset.ticketEditor = href;
    document.head.appendChild(element);
  }
}

let current = null;

async function libraries(isHtml, allowTags, culture) {
  style('lib/bootstrap-datepicker/bootstrap-datepicker.css');
  await script('lib/jquery/jquery-2.2.2.min.js');
  const first = !window.jQuery.fn.modal;
  await script('lib/bootstrap/bootstrap.min.js');
  if (first) {
    // The client's pages handle their own dialogs (the ticket center's reset): Bootstrap's modal and collapse do nothing on a click
    // of theirs. Its dropdowns (summernote's toolbar), tooltips and tabs (the Markdown editor's preview) stay.
    window.jQuery(document).off('.bs.modal.data-api').off('.bs.collapse.data-api');
  }
  await script('lib/bootstrap-datepicker/bootstrap-datepicker.js');
  if (isHtml) {
    style('lib/summernote/summernote.css');
    await script('lib/summernote/summernote.min.js');
    if (culture === 'pt-BR') {
      await script('lib/summernote/summernote-pt-BR.js');
    }
  } else {
    await script('lib/pagedown/Markdown.Converter.js');
    await script('lib/pagedown/Markdown.Sanitizer.js');
    await script('lib/pagedown/Markdown.Editor.js');
  }
  if (allowTags) {
    style('lib/select2/select2.css');
    style('lib/select2/select2-bootstrap.css');
    await script('lib/select2/select2.min.js');
    if (culture === 'pt-BR') {
      await script('lib/select2/select2_locale_pt-BR.js');
    }
    await script('lib/jquery-ui/jquery-ui-custom.js');
  }
}

/** ticket-details.js: summernote with the original's toolbar, or the Markdown editor with the original's converter hooks. */
function details($, isHtml, culture) {
  if (isHtml) {
    $('#wmd-input-ticketDetails').summernote({
      height: 200,
      lang: culture,
      toolbar: [
        ['style', ['style']],
        ['font', ['bold', 'italic']],
        ['fontname', ['fontname']],
        ['fontsize', ['fontsize']],
        ['color', ['color']],
        ['para', ['ul', 'ol', 'paragraph']],
        ['insert', ['link', 'hr']],
        ['view', ['fullscreen']],
        ['help', ['help']],
      ],
    });
    return;
  }

  const converter = window.Markdown.getSanitizingConverter();
  converter.hooks.chain('preBlockGamut', (text, rbg) =>
    text.replace(/^ {0,3}""" *\n((?:.*?\n)+?) {0,3}""" *$/gm, (whole, inner) => `<blockquote>${rbg(inner)}</blockquote>\n`));
  converter.hooks.chain('postSpanGamut', (text) => text.replace(/\n/g, ' <br>\n'));
  new window.Markdown.Editor(converter, '-ticketDetails').run();
}

/** ticket-tags.js: select2 with the original's options; the suggestions of the client in place of its Ajax call. */
function tags($, suggestions) {
  $('#ticketTags').select2({
    tags: [],
    multiple: true,
    minimumInputLength: 2,
    tokenSeparators: [',', ' '],
    width: 'resolve',
    initSelection: (element, callback) => {
      callback($(element.val().split(',')).map(function () { return { id: this, text: this }; }).get());
    },
    query: (options) => {
      suggestions.invokeMethodAsync('SuggestTagsAsync', options.term)
        .then((data) => options.callback({ results: data }))
        .catch(() => options.callback({ results: [] }));
    },
    createSearchChoice: (term, data) =>
      $(data).filter(function () { return this.text.localeCompare(term) === 0; }).length === 0 ? { id: term, text: term } : null,
  });
  $('#ticketTags').select2('container').find('ul.select2-choices').sortable({
    containment: 'parent',
    start: () => $('#ticketTags').select2('onSortStart'),
    update: () => $('#ticketTags').select2('onSortEnd'),
  });
}

/** Starts the editors on the form's elements: the details' editor, the tag picker when the form shows tags, the three date pickers. */
export async function start(isHtml, allowTags, culture, suggestions) {
  await libraries(isHtml, allowTags, culture);
  const $ = window.jQuery;
  window.currentCulture = culture;
  details($, isHtml, culture);
  if (allowTags) {
    tags($, suggestions);
  }
  for (const id of ['#DueDateAsString', '#TargetDateAsString', '#ResolutionDateAsString']) {
    $(id).datepicker({ autoclose: true, clearBtn: true, todayBtn: 'linked' });
  }
  current = { isHtml, allowTags };
}

/** The values the form sends: the details as the editor holds them, the tags as the picker joins them, the dates as typed. */
export function read() {
  const $ = window.jQuery;
  const isHtml = current?.isHtml ?? false;
  return {
    details: isHtml ? $('#wmd-input-ticketDetails').code() : $('#wmd-input-ticketDetails').val(),
    tagList: current?.allowTags ? ($('#ticketTags').val() ?? '') : '',
    dueDate: $('#DueDateAsString').val() ?? '',
    targetDate: $('#TargetDateAsString').val() ?? '',
    resolutionDate: $('#ResolutionDateAsString').val() ?? '',
  };
}

/** Takes the editors off the page's elements, which the page then removes. */
export function stop() {
  const $ = window.jQuery;
  if (!$ || !current) {
    return;
  }
  if (current.isHtml && $('#wmd-input-ticketDetails').length) {
    $('#wmd-input-ticketDetails').destroy();
  }
  if (current.allowTags && $('#ticketTags').length) {
    $('#ticketTags').select2('destroy');
  }
  for (const id of ['#DueDateAsString', '#TargetDateAsString', '#ResolutionDateAsString']) {
    $(id).datepicker('remove');
  }
  $('.datepicker.dropdown-menu, .select2-drop, .select2-drop-mask').remove();
  current = null;
}
