// Build: make the disposable copy at the recorded commit (a clone made from outside the original, never a worktree)
// and build TicketDesk in it with MSBuild. Nothing is written into the original (BR-7).
// Needs: N-1 (copy), N-2 (MSBuild), N-3 (.NET Framework 4.8 reference assemblies, Q-2), N-4 (packages from nuget.org).
//
// The build cache (run-reference § 4, with the kit's scripts/reference-cache.mjs): a successful build writes a stamp,
// .reference/build.stamp in the copy, the hash of the commit and the build's own options. When the copy is at the recorded commit, its tracked files other than the
// Web.config Reset writes are unchanged, the web application's assembly is there and the stamp matches, the clean and
// MSBuild are skipped ("build: up to date"). `--force` rebuilds as before. A build that fails leaves no stamp: the stamp is
// removed before MSBuild starts and written only after it ended well.
import { existsSync, mkdirSync } from 'node:fs';
import { dirname, join, sep } from 'node:path';
import { execFileSync } from 'node:child_process';
import { cached, forget, record, stampOf } from '../../scripts/reference-cache.mjs';
import { ORIGINAL, COMMIT, RUN, SOLUTION, STATE, WEB, WEB_PROJECT, msbuild, run } from './env.mjs';

// N-3: the target framework (see below); part of the stamp, so a change of the build's options rebuilds.
const extra = ['-p:TargetFrameworkVersion=v4.8'];
const stampFile = join(STATE, 'build.stamp');
const stamp = stampOf({ commit: COMMIT, configuration: 'Debug', options: extra, entry: 'TicketDesk.Web.Client.csproj' });
const force = process.argv.includes('--force');

/** True when the copy holds a successful build of the recorded commit with these options. */
function upToDate() {
  if (!existsSync(join(RUN, '.git'))) return false;
  const { fresh, why } = cached(stampFile, stamp, { force, needs: [join(WEB, 'bin', 'TicketDesk.Web.Client.dll')] });
  if (!fresh) {
    console.log(`build: ${why}`);
    return false;
  }
  const head = execFileSync('git', ['-C', RUN, 'rev-parse', 'HEAD'], { encoding: 'utf8' }).trim();
  if (head !== COMMIT) return false;
  // Tracked files changed in the copy (other than the Web.config Reset writes) mean the build no longer matches the commit.
  const changed = execFileSync('git', ['-C', RUN, 'status', '--porcelain', '--untracked-files=no'], { encoding: 'utf8' })
    .split(/\r?\n/).filter(Boolean).filter((l) => !l.endsWith('TicketDesk/TicketDesk.Web.Client/Web.config'));
  return changed.length === 0;
}

if (upToDate()) {
  console.log(`build: up to date (${COMMIT.slice(0, 12)}, stamp ${stampFile}); --force rebuilds`);
  process.exit(0);
}
forget(stampFile);

// N-1: the copy. git clone only reads the original's repository.
if (!existsSync(join(RUN, '.git'))) run('git', ['clone', '--no-checkout', '--quiet', ORIGINAL, RUN]);
run('git', ['-C', RUN, 'checkout', '--quiet', '--detach', '--force', COMMIT]);
// The state folder (the Start's pid file and the IIS Express log) survives the clean, so Stop can still end an IIS
// Express started before this Build (P-001: a clean that removed the pid file left the original running unseen).
run('git', ['-C', RUN, 'clean', '-fdxq', '-e', 'TicketDesk/packages/', '-e', '.reference/']);
const head = execFileSync('git', ['-C', RUN, 'rev-parse', 'HEAD'], { encoding: 'utf8' }).trim();
if (head !== COMMIT) throw new Error(`the copy is at ${head}, not at ${COMMIT}`);
mkdirSync(STATE, { recursive: true });

// N-3: the target framework. On the owner's answer to Q-2 every project is compiled against the .NET Framework
// 4.8 reference assemblies installed on this machine (a global MSBuild property; no file of the copy changes),
// in place of the v4.6.2 and v4.5.2 the projects name. The original runs on the installed 4.8 runtime either way.
const refasm = 'C:/Program Files (x86)/Reference Assemblies/Microsoft/Framework/.NETFramework/v4.8';
if (!existsSync(refasm)) throw new Error(`no .NET Framework 4.8 reference assemblies at ${refasm}`);

// N-2, N-4: restore the packages.config packages from nuget.org into the copy, then build. The entry point is the
// web project and its project references, not the solution: at the recorded commit the solution cannot be loaded,
// because TicketDesk.PushNotifications.Job.csproj (an Azure WebJob the web application does not reference) is not
// well-formed XML (N-13). SolutionDir keeps the packages in TicketDesk/packages/, where the HintPaths point.
const ms = msbuild();
const solutionDir = `-p:SolutionDir=${dirname(SOLUTION)}${sep}`;
run(ms, [WEB_PROJECT, '-t:restore', '-p:RestorePackagesConfig=true', solutionDir, '-v:q', '-nologo']);
run(ms, [WEB_PROJECT, '-t:Build', '-p:Configuration=Debug', solutionDir, '-m', '-v:q', '-nologo', ...extra]);
record(stampFile, stamp);
console.log('build: done');
