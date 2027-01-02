// The ticket forms' text editors (roadmap item P-011, DEV-27): the original's scripts and their settings, kept through JavaScript interop. The
// libraries are the latest stable versions (BR-30, P-011 Q-1): jQuery 3.8.0, summernote 0.9.1 in its build that needs no Bootstrap (written by
// _tools/editor-files.mjs), and the original's pagedown, which has no later release of its editor; each loaded once, and only where a form needs
// it. What the editor does on the form is the original's: Scripts/ticketdesk/ticket-details.js. The tags and the dates are the forms' own fields
// (DEV-60). The lists of the application settings and the roles of a user still take select2 4.2.0 and jQuery UI 1.14.2 from here.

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

async function libraries(isHtml, culture) {
  await script('lib/jquery/jquery-3.8.0.min.js');
  if (isHtml) {
    style('lib/summernote/summernote-lite.min.css');
    await script('lib/summernote/summernote-lite.min.js');
    if (culture === 'pt-BR') {
      await script('lib/summernote/lang/summernote-pt-BR.min.js');
    }
  } else {
    await script('lib/pagedown/Markdown.Converter.js');
    await script('lib/pagedown/Markdown.Sanitizer.js');
    await script('lib/pagedown/Markdown.Editor.js');
  }
}

/**
 * jQuery, select2 and jQuery UI's sortable alone, once, in the order of the original's bundles, for the application settings' lists
 * (roadmap item P-019).
 */
export async function loadSelect2(culture) {
  await script('lib/jquery/jquery-3.8.0.min.js');
  style('lib/select2/select2.min.css');
  await script('lib/select2/select2.min.js');
  if (culture === 'pt-BR') {
    await script('lib/select2/i18n/pt-BR.js');
  }
  await script('lib/jquery-ui/jquery-ui.min.js');
}

/**
 * ticket-details.js: summernote with the original's toolbar, or the Markdown editor with the original's converter hooks, on the text area
 * `id`.
 */
function text($, isHtml, culture, id) {
  if (isHtml) {
    $(`#${id}`).summernote({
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
    reachable(id);
    return;
  }

  const converter = window.Markdown.getSanitizingConverter();
  converter.hooks.chain('preBlockGamut', (text, rbg) =>
    text.replace(/^ {0,3}""" *\n((?:.*?\n)+?) {0,3}""" *$/gm, (whole, inner) => `<blockquote>${rbg(inner)}</blockquote>\n`));
  converter.hooks.chain('postSpanGamut', (text) => text.replace(/\n/g, ' <br>\n'));
  const suffix = id.slice('wmd-input'.length);
  new window.Markdown.Editor(converter, suffix).run();
  const frame = document.getElementById(id).closest('[data-text-editor]');
  for (const icon of frame.querySelectorAll('[data-editor-icon]')) {
    const button = document.getElementById(`wmd-${icon.dataset.editorIcon}-button${suffix}`);
    button.setAttribute('aria-label', button.title);
    button.replaceChildren(icon.firstElementChild.cloneNode(true));
  }
}

/** What summernote leaves out for the keyboard and a screen reader: its buttons in the order of Tab, Escape out of a list and a dialog, the name of the text. */
function reachable(id) {
  const editor = document.getElementById(id).nextElementSibling;
  editor.querySelector('.note-editable').setAttribute('aria-label', document.querySelector(`label[for="${id}"]`)?.textContent.trim() ?? '');
  editor.querySelector('.note-resizebar').removeAttribute('aria-label'); // for the mouse alone, and no role a name could stand on
  for (const button of editor.querySelectorAll('.note-toolbar button')) {
    button.tabIndex = 0;
  }
  // These two show the font and the size in use, so their name holds it too, after what it is.
  for (const shown of editor.querySelectorAll('.note-current-fontname, .note-current-fontsize')) {
    const button = shown.closest('button');
    const name = document.createElement('span');
    name.hidden = true;
    name.textContent = button.getAttribute('aria-label');
    shown.id = `${id}-${shown.className}`;
    name.id = `${shown.id}-name`;
    button.append(name);
    button.setAttribute('aria-labelledby', `${name.id} ${shown.id}`);
    button.removeAttribute('aria-label');
  }
  editor.querySelector('.note-toolbar').addEventListener('keydown', (event) => {
    const open = event.key === 'Escape' && event.target.closest('.note-btn-group.open');
    if (open) {
      event.preventDefault();
      event.stopPropagation();
      open.classList.remove('open');
      open.querySelector('.note-btn').focus();
    }
  });
  for (const dialog of editor.querySelectorAll('.note-modal')) {
    const close = dialog.querySelector('.close');
    close.removeAttribute('aria-hidden');
    window.jQuery(dialog).on('note.modal.show', () => dialog.focus()); // a dialog with a field gives that the focus afterwards
    dialog.addEventListener('keydown', (event) => {
      if (event.key === 'Escape') {
        event.stopPropagation();
        close.click();
      }
    });
  }
  // The help puts the focus back into the text as soon as it is open, in a deferred call that takes it out of the dialog again, where Escape
  // no longer closes it. It does so once it is closed here, as the other dialogs do.
  const context = window.jQuery(`#${id}`).data('summernote');
  const help = context.modules.helpDialog;
  help.show = () => {
    help.ui.onDialogHidden(help.$dialog, () => context.invoke('editor.restoreRange'));
    help.showHelpDialog();
  };
}

/** Starts the details' editor on the text area `id`. */
export async function start(isHtml, culture, id) {
  await libraries(isHtml, culture);
  window.currentCulture = culture;
  text(window.jQuery, isHtml, culture, id);
  current = { id, isHtml };
}

/**
 * The HTML editor's text as the original's summernote 0.6.7 gave it. That version started on an empty editing area, so an untouched
 * editor was an empty text (the details' required message) and the first line typed was plain text; summernote 0.9 starts on an empty
 * paragraph, so its empty editor is `<p><br></p>` and its first line is wrapped in a paragraph: the empty editor reads as empty and that
 * first paragraph is unwrapped, the rest kept as the editor holds it.
 */
function html($, id) {
  const $editor = $(`#${id}`);
  if ($editor.summernote('isEmpty')) {
    return '';
  }
  const container = document.createElement('div');
  container.innerHTML = $editor.summernote('code');
  const first = container.firstChild;
  if (first && first.nodeName === 'P' && first.attributes.length === 0) {
    first.replaceWith(...first.childNodes);
  }
  return container.innerHTML;
}

/** The details as the editor holds them, for the form to send. */
export function read() {
  const $ = window.jQuery;
  return { details: current?.isHtml ? html($, current.id) : $(`#${current?.id}`).val() };
}

let comment = null;

/**
 * An activity's comment editor (roadmap item P-012): edit-ticket.js's configureCommentEditor, the same editors as the details', on the
 * text area `id`.
 */
export async function startComment(isHtml, culture, id) {
  await libraries(isHtml, culture);
  window.currentCulture = culture;
  text(window.jQuery, isHtml, culture, id);
  comment = { id, isHtml };
}

/** The comment as the editor holds it; summernote's empty editor reads as empty, as for the details. */
export function readComment() {
  const $ = window.jQuery;
  if (!comment) {
    return '';
  }
  return comment.isHtml ? html($, comment.id) : ($(`#${comment.id}`).val() ?? '');
}

/** Takes the comment editor off the form, which the page then removes. */
export function stopComment() {
  const $ = window.jQuery;
  if ($ && comment?.isHtml && $(`#${comment.id}`).length) {
    $(`#${comment.id}`).summernote('destroy');
  }
  comment = null;
}

/** Takes the details' editor off the form, which the page then removes. */
export function stop() {
  const $ = window.jQuery;
  if ($ && current?.isHtml && $(`#${current.id}`).length) {
    $(`#${current.id}`).summernote('destroy');
  }
  current = null;
}
