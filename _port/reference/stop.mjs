// Stop: end the IIS Express process the Start script began (its pid in the copy's state folder).
// The porting-dotnet guideline (kit 3.25.0 and 3.25.2): Stop ends the recorded pid only when its process is iisexpress and
// its command line names the run copy; a pid that now belongs to another program is left running and its pid file
// removed, as is the pid file of a process that is gone. When it cannot read the process list, it says so, leaves the pid
// file and exits 1 (Reset, which imports this script, then stops before it drops the database).
import { existsSync, readFileSync, rmSync } from 'node:fs';
import { join } from 'node:path';
import { spawnSync } from 'node:child_process';
import { RUN, STATE } from './env.mjs';

/** The process with this pid: { name, commandLine }, { gone: true }, or { unknown: <why> } when the list cannot be read. */
function processOf(pid) {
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

const normal = (path) => path.split('\\').join('/').toLowerCase();
const pidFile = join(STATE, 'iisexpress.pid');
if (existsSync(pidFile)) {
  const pid = Number(readFileSync(pidFile, 'utf8'));
  const found = pid > 0 ? processOf(pid) : { gone: true };
  if (found.unknown) {
    console.log(`stop: could not check the process of pid ${pid} (${found.unknown}); the pid file left: end it by hand if it is the IIS Express Start began`);
    process.exit(1);
  }
  if (found.gone) console.log(`stop: pid ${pid} had ended; its pid file removed`);
  else if (found.name !== 'iisexpress') console.log(`stop: pid ${pid} is ${found.name}, not the IIS Express Start began; left running, its pid file removed`);
  else if (!normal(found.commandLine).includes(`${normal(RUN)}/`)) console.log(`stop: pid ${pid} is an IIS Express whose command line does not name ${RUN}; left running, its pid file removed`);
  else {
    spawnSync('taskkill', ['/PID', String(pid), '/T', '/F'], { stdio: 'ignore', windowsHide: true });
    console.log(`stop: ended ${pid}`);
  }
  rmSync(pidFile, { force: true });
} else {
  console.log('stop: nothing started');
}
