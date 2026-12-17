// Walk the kit's commit history from a ref (loose objects only; packed ones reported) to find a commit prefix.
import fs from 'node:fs';
import zlib from 'node:zlib';
const gitDir = process.argv[2];
let sha = process.argv[3];
const want = process.argv[4];
const limit = Number(process.argv[5] || 200);
function readLoose(s) {
  const p = `${gitDir}/objects/${s.slice(0, 2)}/${s.slice(2)}`;
  if (!fs.existsSync(p)) return null;
  return zlib.inflateSync(fs.readFileSync(p)).toString('utf8');
}
// packed: use idx v2 + pack
const packDir = `${gitDir}/objects/pack`;
const packs = fs.existsSync(packDir) ? fs.readdirSync(packDir).filter(f => f.endsWith('.idx')) : [];
function findPacked(s) {
  for (const idxName of packs) {
    const idx = fs.readFileSync(`${packDir}/${idxName}`);
    const n = idx.readUInt32BE(8 + 255 * 4);
    const target = Buffer.from(s, 'hex');
    let lo = 0, hi = n - 1;
    while (lo <= hi) {
      const mid = (lo + hi) >> 1;
      const c = Buffer.compare(idx.subarray(8 + 1024 + mid * 20, 8 + 1024 + mid * 20 + 20), target);
      if (c === 0) {
        const offBase = 8 + 1024 + n * 24;
        let off = idx.readUInt32BE(offBase + mid * 4);
        if (off & 0x80000000) {
          const big = 8 + 1024 + n * 28 + (off & 0x7fffffff) * 8;
          off = Number(idx.readBigUInt64BE(big));
        }
        return readPackObj(`${packDir}/${idxName.replace('.idx', '.pack')}`, off);
      }
      if (c < 0) lo = mid + 1; else hi = mid - 1;
    }
  }
  return null;
}
function readPackObj(packPath, off) {
  const fd = fs.openSync(packPath, 'r');
  const head = Buffer.alloc(32);
  fs.readSync(fd, head, 0, 32, off);
  let i = 0; let b = head[i++]; const type = (b >> 4) & 7; let size = b & 15; let shift = 4;
  while (b & 0x80) { b = head[i++]; size |= (b & 0x7f) << shift; shift += 7; }
  if (type !== 1) { fs.closeSync(fd); return `DELTA(type ${type})`; }
  const buf = Buffer.alloc(Math.max(size * 2 + 1024, 65536));
  fs.readSync(fd, buf, 0, buf.length, off + i);
  fs.closeSync(fd);
  return zlib.inflateSync(buf, { finishFlush: zlib.constants.Z_SYNC_FLUSH }).toString('utf8');
}
for (let k = 0; k < limit && sha; k++) {
  let body = readLoose(sha);
  if (body) body = body.slice(body.indexOf('\0') + 1);
  else body = findPacked(sha);
  if (!body) { console.log(`${sha.slice(0, 7)} not found`); break; }
  if (body.startsWith('DELTA')) { console.log(`${sha.slice(0, 7)} ${body}`); break; }
  const parent = (body.match(/^parent (\w+)/m) || [])[1];
  const msg = body.split('\n\n')[1]?.split('\n')[0];
  console.log(`${sha.slice(0, 7)} ${msg}`);
  if (want && sha.startsWith(want)) { console.log('FOUND'); break; }
  sha = parent;
}
