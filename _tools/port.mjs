#!/usr/bin/env node
// The port, run locally: the Human check of CLAUDE.md and the port's side of the parity tests (roadmap item P-000).
// Run from the project's root, after `dotnet build`:
//
//   node _tools/port.mjs reset   the port's own data in its first state: the local database Deskizr dropped,
//                                created again and brought to the current schema by the migration runner
//   node _tools/port.mjs start   the API on https://localhost:7028/ and the client on https://localhost:7070/ (their launch
//                                profile "https", which also listens on http://localhost:5037/ and http://localhost:5178/),
//                                started from the build output, and waits until both answer
//   node _tools/port.mjs stop    ends both
//
// The SQL Server is the one TEST_SQLSERVER names, else the local instance `.` with Windows sign-in, as the integration
// tests take it. Logs and process ids stand in artifacts/port-run/ (not committed). No secret stands here.
import { existsSync, mkdirSync, openSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { execFileSync, spawn } from 'node:child_process';

export const API_URL = 'https://localhost:7028/';
export const CLIENT_URL = 'https://localhost:7070/';
// Node's fetch does not trust the ASP.NET Core development certificate, so readiness is probed on the http listeners.
const API_PROBE = 'http://localhost:5037/health/live';
const CLIENT_PROBE = 'http://localhost:5178/';
const STATE = join('artifacts', 'port-run');
const SERVER = process.env.TEST_SQLSERVER || '.';
const DATABASE = 'Deskizr';
const apps = [
  { name: 'api', project: 'src/Host/TicketDesk/Api', probe: new URL(API_PROBE) },
  { name: 'client', project: 'src/Host/TicketDesk/Client', probe: new URL(CLIENT_PROBE) },
];

async function answers(url) {
  try {
    await fetch(url, { redirect: 'manual', signal: AbortSignal.timeout(5_000) });
    return true;
  } catch {
    return false;
  }
}

function reset() {
  stop();
  const sql = `IF DB_ID(N'${DATABASE}') IS NOT NULL BEGIN ALTER DATABASE [${DATABASE}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [${DATABASE}]; END; CREATE DATABASE [${DATABASE}];`;
  execFileSync('sqlcmd', ['-S', SERVER, '-E', '-C', '-b', '-Q', sql], { stdio: 'inherit' });
  const connection = `Server=${SERVER};Database=${DATABASE};Integrated Security=True;TrustServerCertificate=True`;
  execFileSync('dotnet', ['run', '--project', 'src/Migrations', '--no-build', '--', connection], { stdio: 'inherit' });
  console.log(`port reset: ${DATABASE} on ${SERVER} at the current schema`);
}

async function start() {
  for (const app of apps) {
    if (await answers(app.probe)) throw new Error(`port start: ${app.probe} already answers; stop what runs there first`);
  }
  mkdirSync(STATE, { recursive: true });
  for (const app of apps) {
    const log = openSync(join(STATE, `${app.name}.log`), 'w');
    const child = spawn('dotnet', ['run', '--project', app.project, '--no-build', '--launch-profile', 'https'],
      { detached: true, stdio: ['ignore', log, log], windowsHide: true });
    writeFileSync(join(STATE, `${app.name}.pid`), String(child.pid));
    child.unref();
  }
  const deadline = Date.now() + 120_000;
  for (const app of apps) {
    while (!(await answers(app.probe))) {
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
    try { execFileSync('taskkill', ['/PID', pid, '/T', '/F'], { stdio: 'ignore' }); } catch { /* already ended */ }
    rmSync(pidFile, { force: true });
    console.log(`port stop: ended the ${app.name} (${pid})`);
  }
}

const command = process.argv[2];
if (command === 'reset') reset();
else if (command === 'start') await start();
else if (command === 'stop') stop();
else {
  console.error('Usage: node _tools/port.mjs reset|start|stop');
  process.exit(2);
}
