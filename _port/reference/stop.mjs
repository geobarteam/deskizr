// Stop: end the IIS Express process the Start script began (its pid in the copy's state folder).
import { existsSync, readFileSync, rmSync } from 'node:fs';
import { join } from 'node:path';
import { execFileSync } from 'node:child_process';
import { STATE } from './env.mjs';

const pidFile = join(STATE, 'iisexpress.pid');
if (existsSync(pidFile)) {
  const pid = readFileSync(pidFile, 'utf8').trim();
  try { execFileSync('taskkill', ['/PID', pid, '/T', '/F'], { stdio: 'ignore' }); } catch { /* already ended */ }
  rmSync(pidFile, { force: true });
  console.log(`stop: ended ${pid}`);
} else {
  console.log('stop: nothing started');
}
