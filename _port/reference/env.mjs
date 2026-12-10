// Shared values of the reference run scripts (_port/reference-run.md). Run every script from the project's root.
// The original and the run folder are read from CLAUDE.md § Pack values; nothing is written into the original (BR-7).
// No secret stands here or in any script (BR-24).
import { readFileSync, existsSync } from 'node:fs';
import { join } from 'node:path';
import { execFileSync } from 'node:child_process';

const settings = readFileSync('CLAUDE.md', 'utf8');
const value = (label) => {
  const m = new RegExp(`^- \\*\\*${label}\\*\\*: \`([^\`]+)\``, 'm').exec(settings);
  if (!m) throw new Error(`CLAUDE.md has no Pack value ${label}`);
  return m[1].trim();
};

const [originalDir, commit] = value('Reference source').split(' @ ').map((s) => s.trim());
export const ORIGINAL = originalDir;
export const COMMIT = commit;
export const RUN = value('Reference run folder').replace(/\/$/, '');
export const SOLUTION = join(RUN, 'TicketDesk', 'TicketDesk-2.5.sln');
export const WEB = join(RUN, 'TicketDesk', 'TicketDesk.Web.Client');
export const WEB_PROJECT = join(WEB, 'TicketDesk.Web.Client.csproj');
export const APP_DATA = join(WEB, 'App_Data');
export const STATE = join(RUN, '.reference');            // pid file and logs, inside the disposable copy only
// Not the csproj's DevelopmentServerPort 52771: Windows can reserve a range above 49152 at start-up that holds it
// (roadmap Q-7), so the original runs on a fixed port below the dynamic range.
export const PORT = 44771;
export const BASE_URL = `http://localhost:${PORT}/`;
// The original's database stands on the local SQL Server, not on the LocalDB its Web.config names (the owner's answer to
// reference run Q-6): Reset writes this connection string into the copy's Web.config. REFERENCE_SQLSERVER names another
// instance; Windows sign-in, so no credential stands anywhere (BR-24).
export const SQLSERVER = process.env.REFERENCE_SQLSERVER || 'localhost';
export const DATABASE = 'TicketDeskReference';
export const CONNECTION_STRING = `data source=${SQLSERVER};initial catalog=${DATABASE};Integrated Security=SSPI`;
/** sqlcmd on the reference run's SQL Server: Windows sign-in, the local server's certificate trusted. */
export const SQLCMD = ['-S', SQLSERVER, '-E', '-C', '-b'];
export const IIS_EXPRESS = ['C:/Program Files/IIS Express/iisexpress.exe', 'C:/Program Files (x86)/IIS Express/iisexpress.exe']
  .find((p) => existsSync(p));

/** MSBuild of the newest Visual Studio with the web application targets, found by vswhere. */
export function msbuild() {
  const vswhere = 'C:/Program Files (x86)/Microsoft Visual Studio/Installer/vswhere.exe';
  const out = execFileSync(vswhere, ['-latest', '-products', '*', '-requires', 'Microsoft.Component.MSBuild',
    '-find', 'MSBuild\\**\\Bin\\MSBuild.exe'], { encoding: 'utf8' }).trim().split(/\r?\n/)[0];
  if (!out) throw new Error('no MSBuild found by vswhere');
  return out;
}

export function run(file, args, options = {}) {
  console.log(`> ${file} ${args.join(' ')}`);
  execFileSync(file, args, { stdio: 'inherit', ...options });
}

/** Sign in, on the started original, as a user that does not exist: the original answers the sign-in page again
 *  (200), and the first use of its Identity context runs the Identity initializer. Returns the status. */
export async function signInUnknownUser() {
  const url = new URL('user/sign-in', BASE_URL);
  const form = await fetch(url);
  const cookie = form.headers.getSetCookie().map((c) => c.split(';')[0]).join('; ');
  const token = /name="__RequestVerificationToken"[^>]*value="([^"]+)"/.exec(await form.text())?.[1];
  if (!token) throw new Error('no anti-forgery token on /user/sign-in');
  const res = await fetch(url, {
    method: 'POST', redirect: 'manual',
    headers: { 'content-type': 'application/x-www-form-urlencoded', cookie },
    body: new URLSearchParams({ __RequestVerificationToken: token, UserNameOrEmail: 'smoke.check@invalid', Password: 'not-a-password' }),
  });
  console.log(`POST /user/sign-in (a user that does not exist) -> ${res.status}`);
  return res.status;
}
