#!/usr/bin/env node
// The port, run locally: the Human check of CLAUDE.md and the port's side of the parity tests (roadmap item P-000).
// Run from the project's root, after `dotnet build`:
//
//   node _tools/port.mjs reset   the port's own data in its first state: the local database Deskizr dropped,
//                                created again and brought to the current schema by the migration runner; later runs
//                                restore a backup of that state while the scripts and the runner's build are unchanged;
//                                with --empty the database is only dropped: the first-run setup's first state (P-024)
//   node _tools/port.mjs start   the API on https://localhost:7028/ and the client on https://localhost:7070/ (their launch
//                                profile "https", which also listens on http://localhost:5037/ and http://localhost:5178/),
//                                started from the build output, and waits until both answer; with --demo the API runs in
//                                demo mode (TicketDesk:DemoModeEnabled), as the parity tests and the walk-through take it;
//                                with --register self-registration is on (roadmap item P-006); the API's attached
//                                files stand in artifacts/port-run/filestore (P-010), which reset empties
//   node _tools/port.mjs stop    ends both
//   node _tools/port.mjs check-free   starts nothing: tests every address of the original and the port; exit 1 on a busy one
//
// The walk's first check (LessonsLearnedDeskizr BR-12): check-free tests every address the original and the port use
// before a walk starts anything, and for each busy one names the process that holds it and the exact command to end it;
// exit 0 when all are free, 1 when one is busy. It writes nothing.
//
// The SQL Server is the one TEST_SQLSERVER names, else the local instance `.` with Windows sign-in, as the integration
// tests take it. Logs and process ids stand in artifacts/port-run/ (not committed). No secret stands here.
import { createHash } from 'node:crypto';
import { existsSync, mkdirSync, openSync, readdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { execFileSync, spawn, spawnSync } from 'node:child_process';
import { connect } from 'node:net';

export const API_URL = 'https://localhost:7028/';
export const CLIENT_URL = 'https://localhost:7070/';
// Node's fetch does not trust the ASP.NET Core development certificate, so readiness is probed on the http listeners.
const API_PROBE = 'http://localhost:5037/health/live';
const CLIENT_PROBE = 'http://localhost:5178/';
const STATE = join('artifacts', 'port-run');
const FILE_STORE = join(STATE, 'filestore');
const SEARCH_INDEX = join(STATE, 'searchindex');
const SERVER = process.env.TEST_SQLSERVER || '.';
const DATABASE = 'Deskizr';
const SQLCMD = ['-S', SERVER, '-d', 'master', '-E', '-C', '-b'];
/** The migration project: its scripts and the runner's build decide the migrated schema (the reset's stamp). */
const MIGRATIONS = join('src', 'Migrations');
const apps = [
  { name: 'api', project: 'src/Host/TicketDesk/Api', probe: new URL(API_PROBE), addresses: [API_URL, API_PROBE] },
  { name: 'client', project: 'src/Host/TicketDesk/Client', probe: new URL(CLIENT_PROBE), addresses: [CLIENT_URL, CLIENT_PROBE] },
];
/** The original's address, as the reference run's Start serves it: check-free tests it with the port's (BR-12). */
const ORIGINAL = { name: 'original', addresses: ['http://localhost:44771/'] };

/** True when the application answers an HTTP request below 500; a redirect to https is not followed and counts. */
async function answers(url) {
  try {
    const response = await fetch(url, { redirect: 'manual', signal: AbortSignal.timeout(5_000) });
    return response.status < 500;
  } catch {
    return false;
  }
}

/** True when something accepts a TCP connection on the address's port: a listener is there, whatever it is. */
function listening(address) {
  const { hostname, port } = new URL(address);
  return new Promise((resolve) => {
    const socket = connect({ host: hostname, port: Number(port) }, () => { socket.end(); resolve(true); });
    socket.on('error', () => resolve(false));
  });
}

/** The folder SQL Server writes its backups to by default (its own account can always write there), or null when it names none. */
function backupFolder() {
  const query = "SET NOCOUNT ON; SELECT CAST(SERVERPROPERTY('InstanceDefaultBackupPath') AS nvarchar(4000));";
  const result = spawnSync('sqlcmd', [...SQLCMD, '-h', '-1', '-W', '-Q', query], { encoding: 'utf8', windowsHide: true });
  const folder = result.status === 0 ? String(result.stdout ?? '').trim().split(/\r?\n/).pop().trim() : '';
  return folder && folder !== 'NULL' ? folder : null;
}

/** The hash of the migration project's files (its scripts and the runner's build, without obj/), the server and the database; null before the runner's first build. */
function migrationStamp() {
  if (!existsSync(join(MIGRATIONS, 'bin'))) return null;
  const files = [];
  const walk = (dir) => {
    for (const entry of readdirSync(dir, { withFileTypes: true })) {
      const path = join(dir, entry.name);
      if (entry.isDirectory()) {
        if (entry.name !== 'obj') walk(path);
      } else files.push(path);
    }
  };
  walk(MIGRATIONS);
  const hash = createHash('sha256');
  for (const file of files.sort()) hash.update(file.split('\\').join('/')).update('\0').update(readFileSync(file)).update('\0');
  return hash.update(`${SERVER}\0${DATABASE}`).digest('hex');
}

const sqlString = (text) => text.replace(/'/g, "''");

/** Runs one query with sqlcmd on master and gives its exit code. */
function sqlcmd(query) {
  return spawnSync('sqlcmd', [...SQLCMD, '-Q', query], { stdio: 'inherit', windowsHide: true }).status ?? 1;
}

function reset(empty) {
  if (!stop()) throw new Error('port reset: stopped before the drop: a process start began may still hold the database');
  rmSync(FILE_STORE, { recursive: true, force: true });
  drop();
  // --empty (roadmap item P-024): no database at all, as the reference run's Reset without --demo leaves the original; the
  // API then shows its first-run setup, whose create-database makes the database and its schema.
  if (empty) {
    rmSync(SEARCH_INDEX, { recursive: true, force: true });
    console.log(`port reset: no database ${DATABASE} on ${SERVER}, first-run setup`);
    return;
  }
  // The backup (kit 3.27.0, from Deskizr's fast gates): a freshly migrated database is backed up into SQL Server's default
  // backup folder (outside the project), stamped with the hash of the migration project. A matching stamp restores it in
  // place of the create and the migration run; any other stamp, or a failed restore, migrates as before and replaces it.
  // A backup that cannot be written leaves no stamp and does not fail the reset.
  const stamp = migrationStamp();
  const stampFile = join(STATE, 'reset.stamp');
  const recorded = existsSync(stampFile) ? readFileSync(stampFile, 'utf8').trim() : '';
  const at = recorded.indexOf(' ');
  if (stamp && at > 0 && recorded.slice(0, at) === stamp) {
    const backup = recorded.slice(at + 1);
    if (sqlcmd(`SET NOCOUNT ON; RESTORE DATABASE [${DATABASE}] FROM DISK = N'${sqlString(backup)}' WITH REPLACE, RECOVERY;`) === 0) {
      console.log(`port reset: ${DATABASE} on ${SERVER} restored at the current schema (stamp ${stamp.slice(0, 12)})`);
      return;
    }
    console.log('port reset: the restore failed; the database is migrated again');
    drop();
  }
  rmSync(stampFile, { force: true });
  migrate();
  if (!stamp) return;
  const folder = backupFolder();
  if (!folder) {
    console.log('port reset: no backup written (SQL Server names no default backup folder); the next reset migrates again');
    return;
  }
  const backup = `${folder}${/[\\/]$/.test(folder) ? '' : folder.includes('\\') ? '\\' : '/'}${DATABASE}-port-reset.bak`;
  if (sqlcmd(`SET NOCOUNT ON; BACKUP DATABASE [${DATABASE}] TO DISK = N'${sqlString(backup)}' WITH INIT, FORMAT, COPY_ONLY;`) !== 0) {
    console.log(`port reset: no backup written (the backup to ${backup} failed); the next reset migrates again`);
    return;
  }
  mkdirSync(STATE, { recursive: true });
  writeFileSync(stampFile, `${stamp} ${backup}`);
  console.log(`port reset: backup written to ${backup} (stamp ${stamp.slice(0, 12)})`);
}

function drop() {
  // A plain DROP first; single-user mode only when it fails (open connections), so a database whose files are gone
  // (ALTER fails with Msg 5120) still drops.
  const exists = `IF DB_ID(N'${DATABASE}') IS NOT NULL`;
  if (sqlcmd(`${exists} DROP DATABASE [${DATABASE}];`) !== 0) {
    console.log(`port reset: ${DATABASE} did not drop (open connections); single-user mode, then the drop`);
    execFileSync('sqlcmd', [...SQLCMD, '-Q', `${exists} BEGIN ALTER DATABASE [${DATABASE}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [${DATABASE}]; END;`], { stdio: 'inherit', windowsHide: true });
  }
}

function migrate() {
  execFileSync('sqlcmd', [...SQLCMD, '-Q', `CREATE DATABASE [${DATABASE}];`], { stdio: 'inherit', windowsHide: true });
  const connection = `Server=${SERVER};Database=${DATABASE};Integrated Security=True;TrustServerCertificate=True`;
  execFileSync('dotnet', ['run', '--project', 'src/Migrations', '--no-build', '--', connection], { stdio: 'inherit', windowsHide: true });
  console.log(`port reset: ${DATABASE} on ${SERVER} at the current schema`);
}

/**
 * Kit 3.31.0 (PortLessons BR-58): which process holds a busy address, and the exact command to end it, so that a run of
 * the owner's own (or one left from an earlier job) is named at the very start: the listening pid from
 * Get-NetTCPConnection on Windows, lsof elsewhere, then its name and command line (processOf). PID 4 is http.sys: never
 * ended by its pid. Where the platform does not tell, it says how to find the process by hand.
 */
function holderOf(address) {
  const { port } = new URL(address);
  let pid = 0;
  if (process.platform === 'win32') {
    const query = `(Get-NetTCPConnection -LocalPort ${port} -State Listen -ErrorAction SilentlyContinue | Select-Object -First 1).OwningProcess`;
    const result = spawnSync('powershell.exe', ['-NoProfile', '-NonInteractive', '-Command', query], { encoding: 'utf8', windowsHide: true });
    pid = Number(String(result.stdout ?? '').trim()) || 0;
  } else {
    const result = spawnSync('lsof', ['-nP', `-iTCP:${port}`, '-sTCP:LISTEN', '-t'], { encoding: 'utf8', windowsHide: true });
    pid = Number(String(result.stdout ?? '').trim().split(/\s+/)[0]) || 0;
  }
  const find = process.platform === 'win32' ? `netstat -ano | findstr :${port}` : `lsof -nP -iTCP:${port} -sTCP:LISTEN`;
  if (!pid) return `held by a process that could not be found here (port ${port}); find it with: ${find}`;
  if (pid === 4) return `held through http.sys (pid 4, System, port ${port}): find the program by its name and command line, never end pid 4`;
  const found = processOf(pid);
  const what = found.name ? `${found.name}: ${found.commandLine || 'no command line readable'}` : 'its name and command line not readable';
  const end = process.platform === 'win32' ? `taskkill /PID ${pid} /T /F` : `kill ${pid}`;
  return `held by pid ${pid} (${what}); end it with: ${end}`;
}

/**
 * LessonsLearnedDeskizr BR-12: every address of the original and the port tested before a walk starts anything; each busy
 * one named with its holder and the command to end it. Starts nothing, writes nothing. Returns true when all are free.
 */
async function checkFree() {
  let free = true;
  for (const app of [ORIGINAL, ...apps]) {
    for (const address of app.addresses) {
      if (await listening(address)) {
        console.error(`port: address ${address} is ${holderOf(address)} (the ${app.name}'s address)`);
        free = false;
      } else console.log(`port: address ${address} (${app.name}) is free`);
    }
  }
  if (free) console.log('port: every address of the original and the port is free');
  return free;
}

async function start(demo, register) {
  for (const app of apps) {
    for (const address of app.addresses) {
      if (await listening(address)) throw new Error(`port start: something already listens at ${address}; stop what runs there first; ${holderOf(address)}`);
    }
  }
  mkdirSync(STATE, { recursive: true });
  const ended = new Map();
  for (const app of apps) {
    const log = openSync(join(STATE, `${app.name}.log`), 'w');
    // --demo: the API in demo mode, as the reference run's Reset --demo puts the original (roadmap Q-4, item P-003).
    // --register (roadmap item P-006): registration on, as the reference run's Start --register puts the original: the API's
    // TicketDesk:RegisterEnabled, which the client asks the API for.
    // --demo also switches the first-run setup off, as the reference run's Reset --demo writes ticketdesk:SetupEnabled=false (roadmap Q-4, item P-024).
    const env = demo ? { ...process.env, TicketDesk__DemoModeEnabled: 'true', TicketDesk__SetupEnabled: 'false' } : { ...process.env };
    if (register) env.TicketDesk__RegisterEnabled = 'true';
    // The API's attached files (roadmap item P-010, roadmap Q-5) stand in artifacts/port-run/filestore, emptied by reset.
    env.TicketDesk__FileStorePath = resolve(FILE_STORE);
    // The API's search index (roadmap item P-016, roadmap Q-5) stands in artifacts/port-run/searchindex; the API rebuilds it at start (DEV-12).
    env.TicketDesk__SearchIndexPath = resolve(SEARCH_INDEX);
    const child = spawn('dotnet', ['run', '--project', app.project, '--no-build', '--launch-profile', 'https'],
      { detached: true, stdio: ['ignore', log, log], windowsHide: true, env });
    child.on('exit', (code) => ended.set(app.name, `exit code ${code}`));
    child.on('error', (error) => ended.set(app.name, error.message));
    writeFileSync(join(STATE, `${app.name}.pid`), String(child.pid));
    child.unref();
  }
  const deadline = Date.now() + 120_000;
  for (const app of apps) {
    while (!(await answers(app.probe))) {
      if (ended.has(app.name)) {
        stop();
        throw new Error(`port start: the ${app.name} ended before it answered (${ended.get(app.name)}); see ${join(STATE, `${app.name}.log`)}`);
      }
      if (Date.now() > deadline) {
        stop();
        throw new Error(`port start: no answer at ${app.probe} within 120 s; see ${join(STATE, `${app.name}.log`)}`);
      }
      await new Promise((r) => setTimeout(r, 1000));
    }
  }
  console.log(`port start: the API answers at ${API_URL}, the client at ${CLIENT_URL}`);
}

/**
 * The process that has this pid now: { name, commandLine } (the name lower case without .exe), { gone: true } when none
 * has it, or { unknown: <why> } when the process list could not be read: then nothing is known about the pid, and it is
 * neither ended nor called ended (kit 3.25.2, from .claude/templates/porting-dotnet/port-run.mjs.txt).
 */
function processOf(pid) {
  if (process.platform === 'win32') {
    // tasklist gives no command line; the CIM query gives both. No row (exit 0, no output) means no such process.
    const query = `Get-CimInstance Win32_Process -Filter "ProcessId=${pid}" | Select-Object Name,CommandLine | ConvertTo-Json -Compress`;
    const result = spawnSync('powershell.exe', ['-NoProfile', '-NonInteractive', '-Command', query], { encoding: 'utf8', windowsHide: true });
    if (result.error || result.status !== 0 || result.stderr?.trim()) return { unknown: result.error?.message ?? (result.stderr?.trim() || `exit code ${result.status}`) };
    if (!result.stdout.trim()) return { gone: true };
    try {
      const row = JSON.parse(result.stdout);
      return { name: String(row.Name ?? '').replace(/\.exe$/i, '').toLowerCase(), commandLine: String(row.CommandLine ?? '') };
    } catch (error) {
      return { unknown: `unreadable process list: ${error.message}` };
    }
  }
  // ps -p exits 1 with no output when no process has the pid; anything else that is not a row is a failure.
  const name = spawnSync('ps', ['-p', String(pid), '-o', 'comm='], { encoding: 'utf8', windowsHide: true });
  if (name.error || (name.status !== 0 && (name.status !== 1 || name.stdout.trim() || name.stderr.trim()))) return { unknown: name.error?.message ?? (name.stderr.trim() || `exit code ${name.status}`) };
  if (!name.stdout.trim()) return { gone: true };
  const args = spawnSync('ps', ['-p', String(pid), '-o', 'args='], { encoding: 'utf8', windowsHide: true });
  if (args.error || args.status !== 0) return { unknown: args.error?.message ?? (args.stderr.trim() || `exit code ${args.status}`) };
  return { name: name.stdout.trim().split('/').pop().toLowerCase(), commandLine: args.stdout.trim() };
}

/** True when the command line names the project start ran (slashes either way, any case). */
const namesProject = (commandLine, project) => commandLine.split('\\').join('/').toLowerCase().includes(project.split('\\').join('/').toLowerCase());

/**
 * Stop ends a recorded pid only when its process is dotnet and its command line names the project start ran
 * (`dotnet run --project <project>`); a recorded pid that now belongs to another program, or another dotnet, is left
 * running and its pid file removed, as is the pid file of a process that is gone. When it cannot check the process, it
 * says so and leaves the pid file. Returns false in that case.
 */
function stop() {
  let checked = true;
  for (const app of apps) {
    const file = join(STATE, `${app.name}.pid`);
    if (!existsSync(file)) continue;
    const pid = Number(readFileSync(file, 'utf8'));
    const found = pid > 0 ? processOf(pid) : { gone: true };
    if (found.unknown) {
      console.log(`port stop: could not check the process of pid ${pid} (${found.unknown}); the ${app.name} pid file left: end it by hand if it is the ${app.name} start began`);
      checked = false;
      continue;
    }
    if (found.gone) console.log(`port stop: the ${app.name} had ended (pid ${pid}); its pid file removed`);
    else if (found.name !== 'dotnet') console.log(`port stop: pid ${pid} is ${found.name}, not the ${app.name} start began; left running, its pid file removed`);
    else if (!namesProject(found.commandLine, app.project)) console.log(`port stop: pid ${pid} is dotnet, but its command line does not name ${app.project}, not the ${app.name} start began; left running, its pid file removed`);
    else {
      if (process.platform === 'win32') spawnSync('taskkill', ['/PID', String(pid), '/T', '/F'], { stdio: 'ignore', windowsHide: true });
      else try { process.kill(-pid, 'SIGTERM'); } catch { /* already ended */ }
      console.log(`port stop: ended the ${app.name} (${pid})`);
    }
    rmSync(file);
  }
  return checked;
}

const command = process.argv[2];
if (command === 'reset') reset(process.argv.includes('--empty'));
else if (command === 'start') await start(process.argv.includes('--demo'), process.argv.includes('--register'));
else if (command === 'stop') { if (!stop()) process.exit(1); }
else if (command === 'check-free') { if (!(await checkFree())) process.exit(1); }
else {
  console.error('Usage: node _tools/port.mjs reset|start|stop|check-free');
  process.exit(2);
}
