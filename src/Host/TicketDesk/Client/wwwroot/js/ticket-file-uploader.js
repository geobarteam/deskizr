// A form's upload area (roadmap item P-015, DEV-27): the original's Scripts/ticketdesk/ticket-file-uploader.js kept through JavaScript
// interop, on dropzone 6.3.5, the latest stable release (BR-30; the original ships 4.2.0), without jQuery. The original's options stay:
// the previews in #dz-preview, remove links, image thumbnails, the attached files shown first, a default thumbnail for a file that is no
// image. Only the sending changes: dropzone posts nothing itself; each file added is read and handed to the client, which sends it to the
// API as JSON with the session (DEV-7), and each pending file removed is deleted there the same way. An attached file removed is only
// remembered, sent with the form as its removed files, as the original's hidden deleteFiles is.

const loaded = new Map();

function script(src) {
  if (!loaded.has(src)) {
    loaded.set(src, new Promise((resolve, reject) => {
      const element = document.createElement('script');
      element.src = src;
      element.onload = () => resolve();
      element.onerror = () => reject(new Error(`${src} did not load.`));
      document.head.appendChild(element);
    }));
  }
  return loaded.get(src);
}

function style(href) {
  if (!document.querySelector(`link[data-ticket-file-uploader="${href}"]`)) {
    const element = document.createElement('link');
    element.rel = 'stylesheet';
    element.href = href;
    element.dataset.ticketFileUploader = href;
    document.head.appendChild(element);
  }
}

let zone = null;
let removedNames = [];

function isImage(type) {
  return /image.*/.test(type ?? '');
}

/** The preview's element taken off the page (the original's killPreview). */
function killPreview(file) {
  file.previewElement?.parentNode?.removeChild(file.previewElement);
}

/** Starts the area on the form's #attachmentsDropZone: the attached files shown, each file added sent through `uploads`. */
export async function start(uploads, attached, defaultThumbnailUrl) {
  stop();
  style('lib/dropzone/dropzone.css');
  await script('lib/dropzone/dropzone-min.js');
  const Dropzone = window.Dropzone;
  Dropzone.autoDiscover = false;
  removedNames = [];
  const element = document.querySelector('div#attachmentsDropZone');
  if (!element) {
    return;
  }

  zone = new Dropzone(element, {
    url: '/',
    autoProcessQueue: false,
    addRemoveLinks: true,
    createImageThumbnails: true,
    previewsContainer: '#dz-preview',
    removedfile(file) {
      if (file.isAttached) {
        removedNames.push(file.name);
        killPreview(file);
        return;
      }
      uploads.invokeMethodAsync('DeleteAsync', file.name).then((deleted) => {
        if (deleted) {
          killPreview(file);
        }
      });
    },
  });

  for (const file of attached) {
    const existing = { name: file.name, size: file.size, isAttached: file.isAttached, type: file.type };
    zone.emit('addedfile', existing);
    zone.emit('thumbnail', existing, isImage(file.type) ? file.url : defaultThumbnailUrl);
  }

  const current = zone;
  current.on('addedfile', async (file) => {
    if (file.isAttached) {
      return;
    }
    if (!isImage(file.type)) {
      current.emit('thumbnail', file, defaultThumbnailUrl);
    }
    const content = new Uint8Array(await file.arrayBuffer());
    const sent = await uploads.invokeMethodAsync('UploadAsync', file.name, content);
    if (sent) {
      file.status = Dropzone.SUCCESS;
      current.emit('success', file, { message: '' });
    } else {
      file.status = Dropzone.ERROR;
      current.emit('error', file, 'The file was not uploaded.');
    }
    current.emit('complete', file);
  });
}

/** The attached files removed, their names joined by commas. */
export function removed() {
  return removedNames.join(',');
}

/** Takes the area off the form's element, which the page then removes. */
export function stop() {
  if (zone) {
    zone.destroy();
    zone = null;
  }
}
