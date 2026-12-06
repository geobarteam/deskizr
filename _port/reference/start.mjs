// Start: run the original from its copy on IIS Express (N-8), http://localhost:52771/, and wait until it answers.
// /path mode: no applicationhost.config of the original is used or changed; HTTP, not the csproj's HTTPS IISUrl (Q-4).
import { mkdirSync, openSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { spawn } from 'node:child_process';
import { BASE_URL, IIS_EXPRESS, PORT, STATE, WEB } from './env.mjs';

if (!IIS_EXPRESS) throw new Error('IIS Express is not installed');
mkdirSync(STATE, { recursive: true });
const log = openSync(join(STATE, 'iisexpress.log'), 'a');
const child = spawn(IIS_EXPRESS, [`/path:${WEB}`, `/port:${PORT}`, '/clr:v4.0', '/systray:false'],
  { detached: true, stdio: ['ignore', log, log], windowsHide: true });
writeFileSync(join(STATE, 'iisexpress.pid'), String(child.pid));
child.unref();

const deadline = Date.now() + 180_000;               // the first request compiles the site and runs EF6
while (Date.now() < deadline) {
  try {
    const res = await fetch(BASE_URL, { redirect: 'manual', signal: AbortSignal.timeout(60_000) });
    console.log(`start: answering at ${BASE_URL} (${res.status})`);
    process.exit(0);
  } catch { await new Promise((r) => setTimeout(r, 2000)); }
}
console.error(`start: no answer at ${BASE_URL} within 180 s; see ${join(STATE, 'iisexpress.log')}`);
process.exit(1);
