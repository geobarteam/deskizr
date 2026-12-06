// Build: make the disposable copy at the recorded commit (a clone made from outside the original, never a worktree)
// and build TicketDesk in it with MSBuild. Nothing is written into the original (BR-7).
// Needs: N-1 (copy), N-2 (MSBuild), N-3 (.NET Framework 4.6.2 reference assemblies), N-4 (packages from nuget.org).
import { existsSync, mkdirSync, readdirSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { homedir } from 'node:os';
import { execFileSync } from 'node:child_process';
import { ORIGINAL, COMMIT, RUN, SOLUTION, STATE, msbuild, run } from './env.mjs';

// N-1: the copy. git clone only reads the original's repository.
if (!existsSync(join(RUN, '.git'))) run('git', ['clone', '--no-checkout', '--quiet', ORIGINAL, RUN]);
run('git', ['-C', RUN, 'checkout', '--quiet', '--detach', '--force', COMMIT]);
run('git', ['-C', RUN, 'clean', '-fdxq', '-e', 'TicketDesk/packages/']);
const head = execFileSync('git', ['-C', RUN, 'rev-parse', 'HEAD'], { encoding: 'utf8' }).trim();
if (head !== COMMIT) throw new Error(`the copy is at ${head}, not at ${COMMIT}`);
mkdirSync(STATE, { recursive: true });

// N-3: the .NET Framework 4.6.2 reference assemblies. When the Developer Pack is not installed on the machine
// (Q-2), take them from the NuGet package Microsoft.NETFramework.ReferenceAssemblies.net462, restored by an
// SDK project in the copy's state folder, and point MSBuild at them; nothing is installed on the machine.
const installed = 'C:/Program Files (x86)/Reference Assemblies/Microsoft/Framework/.NETFramework/v4.6.2';
const extra = [];
if (!existsSync(installed)) {
  const probe = join(STATE, 'refasm');
  mkdirSync(probe, { recursive: true });
  writeFileSync(join(probe, 'refasm.csproj'),
    '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net462</TargetFramework></PropertyGroup>' +
    '<ItemGroup><PackageReference Include="Microsoft.NETFramework.ReferenceAssemblies.net462" Version="1.0.3" /></ItemGroup></Project>');
  run('dotnet', ['restore', join(probe, 'refasm.csproj'), '-v', 'q', '--nologo']);
  const pkg = join(homedir(), '.nuget', 'packages', 'microsoft.netframework.referenceassemblies.net462');
  const version = readdirSync(pkg).sort().pop();
  extra.push(`-p:TargetFrameworkRootPath=${join(pkg, version, 'build')}\\`);
}

// N-2, N-4: restore the packages.config packages from nuget.org into the copy, then build.
const ms = msbuild();
run(ms, [SOLUTION, '-t:restore', '-p:RestorePackagesConfig=true', '-v:q', '-nologo']);
run(ms, [SOLUTION, '-t:Build', '-p:Configuration=Debug', '-m', '-v:q', '-nologo', ...extra]);
console.log('build: done');
