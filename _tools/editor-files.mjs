// Fetches the formatted text editor's files (spec DesignSystem, slice 12): summernote's build that needs no Bootstrap, from the official
// npm registry only. The package is checked against the SHA-512 the registry published for it, pinned below, before any file is written.
// Run with: node _tools/editor-files.mjs

import { createHash } from 'node:crypto';
import { existsSync, readFileSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { gunzipSync } from 'node:zlib';

const registry = 'https://registry.npmjs.org/';
const version = '0.9.1';
const licence = 'MIT';
const integrity = 'sha512-5Hfuey6+N0XIbk8ZpkGEVDmrkRVRHZWKBhw/072i9/TJLaWUKboB+KOyyd6AzDP2CQs1O6or4zRTU8HY30kt4w==';

/** Written always; then those the client has already, replaced only when the registry's differ. */
const files = ['summernote-lite.min.js', 'summernote-lite.min.css'];
const kept = ['font/summernote.eot', 'font/summernote.ttf', 'font/summernote.woff', 'font/summernote.woff2', 'lang/summernote-pt-BR.min.js'];

const target = join(dirname(fileURLToPath(import.meta.url)), '..', 'src', 'Host', 'TicketDesk', 'Client', 'wwwroot', 'lib', 'summernote');

function stop(reason) {
  console.error(`editor files: ${reason}; nothing written`);
  process.exit(1);
}

async function get(address) {
  const answer = await fetch(address, { redirect: 'error' });
  return answer.ok ? answer : stop(`${address} answered ${answer.status}`);
}

/** The files of a tar archive by their name; npm's packages hold plain entries, a long name split over the prefix field. */
function entries(tar) {
  const found = new Map();
  const text = (from, length) => tar.toString('utf8', from, from + length).replace(/\0.*$/s, '');
  for (let at = 0; at + 512 <= tar.length && tar[at] !== 0;) {
    const size = parseInt(text(at + 124, 12), 8);
    const prefix = text(at + 345, 155);
    found.set((prefix ? `${prefix}/` : '') + text(at, 100), tar.subarray(at + 512, at + 512 + size));
    at += 512 + Math.ceil(size / 512) * 512;
  }
  return found;
}

const published = await (await get(`${registry}summernote/${version}`)).json();
if (published.version !== version || published.license !== licence) {
  stop(`the registry names version ${published.version} under ${published.license}, not ${version} under ${licence}`);
}
if (published.dist.integrity !== integrity) {
  stop(`the registry's integrity value is ${published.dist.integrity}, not the pinned one`);
}
if (!published.dist.tarball.startsWith(registry)) {
  stop(`the package stands outside the registry: ${published.dist.tarball}`);
}

const tarball = Buffer.from(await (await get(published.dist.tarball)).arrayBuffer());
const computed = `sha512-${createHash('sha512').update(tarball).digest('base64')}`;
if (computed !== integrity) {
  stop(`the download's SHA-512 is ${computed}, not the pinned one`);
}

const content = entries(gunzipSync(tarball));
const missing = [...files, ...kept].filter((file) => !content.has(`package/dist/${file}`));
if (missing.length > 0) {
  stop(`the package has no ${missing.join(', ')}`);
}

console.log(`editor files: summernote ${version}, ${licence}, ${published.dist.tarball}, ${computed}`);
for (const file of [...files, ...kept]) {
  const path = join(target, file);
  const bytes = content.get(`package/dist/${file}`);
  // Git on Windows checks a text file out with other line ends than the registry's.
  const text = (buffer) => buffer.toString('latin1').replaceAll('\r\n', '\n');
  const same = existsSync(path) && text(readFileSync(path)) === text(bytes);
  if (!same) {
    writeFileSync(path, bytes);
  }
  console.log(`editor files: ${file} ${same ? 'is the registry\'s already' : 'written'}`);
}
