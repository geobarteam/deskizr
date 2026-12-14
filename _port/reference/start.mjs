// Start: run the original from its copy on IIS Express (N-8), http://localhost:44771/ (roadmap Q-7), and wait until it answers.
// /path mode: no applicationhost.config of the original is used or changed; HTTP, not the csproj's HTTPS IISUrl (Q-4).
// The porting-dotnet guideline (kit 3.25.0): the log is written fresh per start; Start fails as soon as IIS Express ends,
// prints the end of its log, and names the excluded-range check when the log shows 0x80070020. The port, 44771, lies below
// 49152, outside the range where Windows reserves excluded port ranges at start-up.
import { mkdirSync, openSync, readFileSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { spawn } from 'node:child_process';
import { BASE_URL, IIS_EXPRESS, PORT, STATE, WEB } from './env.mjs';

if (!IIS_EXPRESS) throw new Error('IIS Express is not installed');
// Refuse to start when something already answers there (P-001): an IIS Express left running from an earlier start would
// answer in place of this one, on its own database and build, and every check after it would read the wrong original.
try {
  await fetch(BASE_URL, { redirect: 'manual', signal: AbortSignal.timeout(5_000) });
  console.error(`start: ${BASE_URL} already answers; run node _port/reference/stop.mjs, or end the IIS Express that serves it`);
  process.exit(1);
} catch { /* nothing answers: start */ }
// --register (roadmap item P-006): the copy's Web.config gets ticketdesk:RegisterEnabled=true before IIS Express starts, so the
// original offers self-registration. Only the copy changes; the next Reset puts its Web.config back to the recorded commit.
if (process.argv.includes('--register')) {
  const webConfig = join(WEB, 'Web.config');
  const re = /(<add key="ticketdesk:RegisterEnabled" value=")[^"]*(")/;
  const xml = readFileSync(webConfig, 'utf8');
  if (!re.test(xml)) throw new Error("the copy's Web.config has no ticketdesk:RegisterEnabled");
  writeFileSync(webConfig, xml.replace(re, '$1true$2'));
  console.log('start: Web.config RegisterEnabled=true');
}
// --no-demo (roadmap item P-015): the copy's Web.config gets ticketdesk:DemoModeEnabled=false after Reset --demo seeded the demo data,
// so the original accepts uploads (FileController.cs:34-38). Only the copy changes; the next Reset writes its own value again.
if (process.argv.includes('--no-demo')) {
  const webConfig = join(WEB, 'Web.config');
  const re = /(<add key="ticketdesk:DemoModeEnabled" value=")[^"]*(")/;
  const xml = readFileSync(webConfig, 'utf8');
  if (!re.test(xml)) throw new Error("the copy's Web.config has no ticketdesk:DemoModeEnabled");
  writeFileSync(webConfig, xml.replace(re, '$1false$2'));
  console.log('start: Web.config DemoModeEnabled=false');
}
mkdirSync(STATE, { recursive: true });
const logFile = join(STATE, 'iisexpress.log');
const log = openSync(logFile, 'w');
const child = spawn(IIS_EXPRESS, [`/path:${WEB}`, `/port:${PORT}`, '/clr:v4.0', '/systray:false'],
  { detached: true, stdio: ['ignore', log, log], windowsHide: true });
let ended = null;
child.on('exit', (code) => { ended = `exit code ${code}`; });
child.on('error', (error) => { ended = error.message; });
writeFileSync(join(STATE, 'iisexpress.pid'), String(child.pid ?? ''));
child.unref();

/** Prints the end of the log; names the excluded-range check when IIS Express could not register its address. */
function failed(why) {
  const text = (() => { try { return readFileSync(logFile, 'utf8'); } catch { return ''; } })();
  console.error(`start: ${why}; the end of ${logFile}:`);
  console.error(text.split(/\r?\n/).slice(-20).join('\n'));
  if (/0x80070020/i.test(text)) {
    console.error(`start: 0x80070020: port ${PORT} could not be registered; check whether it lies in an excluded range: netsh interface ipv4 show excludedportrange protocol=tcp`);
  }
  process.exit(1);
}

const deadline = Date.now() + 180_000;               // the first request compiles the site and runs EF6
while (Date.now() < deadline) {
  if (ended) failed(`IIS Express ended before it answered (${ended})`);
  try {
    const res = await fetch(BASE_URL, { redirect: 'manual', signal: AbortSignal.timeout(60_000) });
    console.log(`start: answering at ${BASE_URL} (${res.status})`);
    process.exit(0);
  } catch { await new Promise((r) => setTimeout(r, 2000)); }
}
failed(`no answer at ${BASE_URL} within 180 s`);
