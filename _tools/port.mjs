#!/usr/bin/env node
// The port, run locally: the Human check of CLAUDE.md and the port's side of the parity tests (roadmap item P-000).
// Run from the project's root, after `dotnet build`:
//
//   node _tools/port.mjs reset   the port's own data in its first state: the local database Deskizr dropped,
//                                created again and brought to the current schema by the migration runner; later runs
//                                restore a backup of that state while the scripts and the runner's build are unchanged
//   node _tools/port.mjs start   the API on https://localhost:7028/ and the client on https://localhost:7070/ (their launch
//                                profile "https", which also listens on http://localhost:5037/ and http://localhost:5178/),
//                                started from the build output, and waits until both answer; with --demo the API runs in
//                                demo mode (TicketDesk:DemoModeEnabled), as the parity tests and the walk-through take it
//   node _tools/port.mjs stop    ends both
//
// The SQL Server is the one TEST_SQLSERVER names, else the local instance `.` with Windows sign-in, as the integration
// tests take it. Logs and process ids stand in artifacts/port-run/ (not committed). No secret stands here.
import { createHash } from 'node:crypto';
import { existsSync, mkdirSync, openSync, readdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { execFileSync, spawn, spawnSync } from 'node:child_process';
import { connect } from 'node:net';

export const API_URL = 'https://localhost:7028/';
export const CLIENT_URL = 'https://localhost:7070/';
// Node's fetch does not trust the ASP.NET Core development certificate, so readiness is probed on the http listeners.
const API_PROBE = 'http://localhost:5037/health/live';
const CLIENT_PROBE = 'http://localhost:5178/';
const STATE = join('artifacts', 'port-run');
const SERVER = process.env.TEST_SQLSERVER || '.';
const DATABASE = 'Deskizr';
const SQLCMD = ['-S', SERVER, '-d', 'master', '-E', '-C', '-b'];
const MIGRATION_SCRIPTS = join('src', 'Migrations', 'Scripts');
const MIGRATION_RUNNER = join('src', 'Migrations', 'bin', 'Debug', 'net10.0', 'Deskizr.Migrations.dll');
const apps = [
  { name: 'api', project: 'src/Host/TicketDesk/Api', probe: new URL(API_PROBE), addresses: [API_URL, API_PROBE] },
  { name: 'client', project: 'src/Host/TicketDesk/Client', probe: new URL(CLIENT_PROBE), addresses: [CLIENT_URL, CLIENT_PROBE] },
];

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

/** The folder SQL Server writes its backups to by default: its own service account can always write there. */
function serverBackupFolder() {
  const out = execFileSync('sqlcmd', [...SQLCMD, '-h', '-1', '-W', '-Q', "SET NOCOUNT ON; SELECT CAST(SERVERPROPERTY('InstanceDefaultBackupPath') AS nvarchar(4000));"],
    { encoding: 'utf8', windowsHide: true }).trim().split(/\r?\n/).pop().trim();
  if (!out || out === 'NULL') throw new Error('port reset: SQL Server names no default backup folder');
  return out;
}

/** A hash of what decides the migrated schema: every migration script and the migration runner's build. */
function migrationStamp() {
  const hash = createHash('sha256');
  const files = [];
  const walk = (dir) => {
    for (const entry of readdirSync(dir, { withFileTypes: true })) {
      const path = join(dir, entry.name);
      if (entry.isDirectory()) walk(path);
      else files.push(path);
    }
  };
  walk(MIGRATION_SCRIPTS);
  files.push(MIGRATION_RUNNER);
  for (const file of files.sort()) {
    if (!existsSync(file)) return null; // no build yet: no backup can be trusted
    hash.update(file.split('\\').join('/')).update('\0').update(readFileSync(file)).update('\0');
  }
  hash.update(`${SERVER}\0${DATABASE}`);
  return hash.digest('hex');
}

function reset() {
  stop();
  drop();
  // The backup (2026-12-10, perf/fast-gates): a freshly migrated database is backed up into SQL Server's default backup
  // folder (outside the project), stamped with the hash of the scripts and of the runner's build. A matching stamp restores
  // it in place of the create and the migration run; any other stamp, or a failed restore, migrates as before and replaces it.
  const stamp = migrationStamp();
  const stampFile = join(STATE, 'reset.stamp');
  const backup = `${serverBackupFolder()}\\${DATABASE}-port-reset.bak`;
  const sqlString = (s) => s.replace(/'/g, "''");
  if (stamp && existsSync(stampFile) && readFileSync(stampFile, 'utf8').trim() === `${stamp} ${backup}`) {
    const restored = spawnSync('sqlcmd', [...SQLCMD, '-Q', `SET NOCOUNT ON; RESTORE DATABASE [${DATABASE}] FROM DISK = N'${sqlString(backup)}' WITH REPLACE, RECOVERY;`],
      { stdio: 'inherit', windowsHide: true });
    if (restored.status === 0) {
      console.log(`port reset: ${DATABASE} on ${SERVER} restored at the current schema (stamp ${stamp.slice(0, 12)})`);
      return;
    }
    console.log('port reset: the restore failed; the database is migrated again');
    drop();
  }
  rmSync(stampFile, { force: true });
  migrate();
  if (stamp) {
    execFileSync('sqlcmd', [...SQLCMD, '-Q', `SET NOCOUNT ON; BACKUP DATABASE [${DATABASE}] TO DISK = N'${sqlString(backup)}' WITH INIT, FORMAT, COPY_ONLY;`],
      { stdio: 'inherit', windowsHide: true });
    mkdirSync(STATE, { recursive: true });
    writeFileSync(stampFile, `${stamp} ${backup}`);
    console.log(`port reset: backup written to ${backup} (stamp ${stamp.slice(0, 12)})`);
  }
}

function drop() {
  // A plain DROP first; single-user mode only when it fails (open connections), so a database whose files are gone
  // (ALTER fails with Msg 5120) still drops.
  const exists = `IF DB_ID(N'${DATABASE}') IS NOT NULL`;
  const dropped = spawnSync('sqlcmd', [...SQLCMD, '-Q', `${exists} DROP DATABASE [${DATABASE}];`], { stdio: 'inherit', windowsHide: true });
  if (dropped.status !== 0) {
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

async function start(demo) {
  for (const app of apps) {
    for (const address of app.addresses) {
      if (await listening(address)) throw new Error(`port start: something already listens at ${address}; stop what runs there first`);
    }
  }
  mkdirSync(STATE, { recursive: true });
  const ended = new Map();
  for (const app of apps) {
    const log = openSync(join(STATE, `${app.name}.log`), 'w');
    // --demo: the API in demo mode, as the reference run's Reset --demo puts the original (roadmap Q-4, item P-003).
    const env = demo ? { ...process.env, TicketDesk__DemoModeEnabled: 'true' } : process.env;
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

function stop() {
  for (const app of apps) {
    const pidFile = join(STATE, `${app.name}.pid`);
    if (!existsSync(pidFile)) continue;
    const pid = readFileSync(pidFile, 'utf8').trim();
    try { execFileSync('taskkill', ['/PID', pid, '/T', '/F'], { stdio: 'ignore', windowsHide: true }); } catch { /* already ended */ }
    rmSync(pidFile, { force: true });
    console.log(`port stop: ended the ${app.name} (${pid})`);
  }
}

const command = process.argv[2];
if (command === 'reset') reset();
else if (command === 'start') await start(process.argv.includes('--demo'));
else if (command === 'stop') stop();
else {
  console.error('Usage: node _tools/port.mjs reset|start|stop');
  process.exit(2);
}
