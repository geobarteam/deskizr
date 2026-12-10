// Reset: put the copy's data back in its first state (N-6, N-7, N-11): the original stopped, its database on the local
// SQL Server dropped (reference run Q-6), App_Data emptied (Lucene index, attachment filestore).
// Without an option the first state is the empty database, on which the original shows its first-run setup, with
// the copy's Web.config as the original has it but for its connection string. With --demo (the parity tests' data, reference run Q-3 and roadmap
// Q-4) the copy's Web.config gets ticketdesk:SetupEnabled=false and ticketdesk:DemoModeEnabled=true, and Reset
// lets the original seed its own demo data, as its code does it (nothing written by us into the database):
//   1. Start on the empty database: the domain migrations and the demo tickets (App_Start/DatabaseConfig.cs:46-58,
//      TicketDesk.Domain/Migrations/Configuration.cs:31-42). The Identity and push notification initializers are
//      set only when the database was ready at start (App_Start/Startup.Database.cs:30-34), so no users yet.
//   2. Stop, Start again: the database is ready now, the two initializers are set.
//   3. A sign-in as a user that does not exist (no demo account, no lockout count changes): the first use of the
//      Identity context runs the Identity migrations and the demo users' seed
//      (TicketDesk.Web.Identity/Migrations/Configuration.cs:41-46).
//   4. Stop. The original is left stopped, its database holding the whole demo data.
// Only the disposable copy is touched.
//
// The demo backup (2026-12-10, perf/fast-gates): after the seeding above, Reset takes a SQL Server BACKUP of the database
// into the copy's state folder (.reference/demo.bak, in the reference run folder, never in the project) and a copy of
// App_Data (the Lucene index the seeding built), with a stamp: the commit, the demo settings written into Web.config, the
// seeding's version and the local date. A later `--demo` whose stamp matches RESTOREs the backup WITH REPLACE and puts
// App_Data back, after the same Web.config steps, in place of the start, stop, start, sign-in and stop. The date is in the
// stamp because the original's demo tickets take their dates from the clock at seeding (DemoDataManager.cs:54, :60, :92):
// a backup serves the day it was taken, so dates stay as close to "now" as a fresh seeding gives. A stamp that does not
// match seeds again and replaces the backup. `--seed` always seeds (and replaces the backup). Without --demo nothing changes.
import { createHash } from 'node:crypto';
import { cpSync, existsSync, mkdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { execFileSync } from 'node:child_process';
import { APP_DATA, COMMIT, CONNECTION_STRING, DATABASE, RUN, SQLCMD, STATE, WEB, signInUnknownUser } from './env.mjs';
import './stop.mjs';

if (!existsSync(RUN)) throw new Error(`no copy at ${RUN}: run the Build command first`);

// The database is dropped, not created: the original's EF6 initializers create it on start, as they create the file
// database in App_Data when the original runs as committed. It stands on the server, not in the copy, so Build's
// git clean cannot take its files away.
const sql = `SET NOCOUNT ON; IF DB_ID(N'${DATABASE}') IS NOT NULL BEGIN
  ALTER DATABASE [${DATABASE}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [${DATABASE}]; PRINT N'dropped ${DATABASE}'; END;`;
execFileSync('sqlcmd', [...SQLCMD, '-Q', sql], { stdio: 'inherit' });

rmSync(APP_DATA, { recursive: true, force: true });
mkdirSync(APP_DATA, { recursive: true });
// The copy's Web.config: back to the recorded commit, then the connection string to the local SQL Server in place of
// LocalDB (reference run Q-6), then the two demo settings when asked for. Only the copy's Web.config changes.
const demo = process.argv.includes('--demo');
const webConfig = join(WEB, 'Web.config');
execFileSync('git', ['-C', RUN, 'checkout', '--', 'TicketDesk/TicketDesk.Web.Client/Web.config'], { stdio: 'inherit' });
{
  const xml = readFileSync(webConfig, 'utf8');
  const re = /(<add name="TicketDesk" connectionString=")[^"]*(")/;
  if (!re.test(xml)) throw new Error("the copy's Web.config has no TicketDesk connection string");
  writeFileSync(webConfig, xml.replace(re, `$1${CONNECTION_STRING}$2`));
}
if (demo) {
  const settings = [['ticketdesk:SetupEnabled', 'false'], ['ticketdesk:DemoModeEnabled', 'true']];
  let xml = readFileSync(webConfig, 'utf8');
  for (const [key, value] of settings) {
    const re = new RegExp(`(<add key="${key}" value=")[^"]*(")`);
    if (!re.test(xml)) throw new Error(`the copy's Web.config has no ${key}`);
    xml = xml.replace(re, `$1${value}$2`);
  }
  writeFileSync(webConfig, xml);
  console.log('reset: empty database, Web.config SetupEnabled=false DemoModeEnabled=true');

  const backup = resolve(STATE, 'demo.bak');
  const appDataCopy = join(STATE, 'demo-app_data');
  const stampFile = join(STATE, 'demo.stamp');
  const today = new Date().toLocaleDateString('sv-SE'); // the local date, yyyy-mm-dd
  const stamp = createHash('sha256').update(JSON.stringify({ commit: COMMIT, settings, connection: CONNECTION_STRING, seeding: 1, today })).digest('hex');
  const sqlString = (s) => s.replace(/'/g, "''");
  const fresh = !process.argv.includes('--seed') && existsSync(backup) && existsSync(appDataCopy)
    && existsSync(stampFile) && readFileSync(stampFile, 'utf8').trim() === stamp;
  if (fresh) {
    execFileSync('sqlcmd', [...SQLCMD, '-Q', `SET NOCOUNT ON; RESTORE DATABASE [${DATABASE}] FROM DISK = N'${sqlString(backup)}' WITH REPLACE, RECOVERY;`], { stdio: 'inherit' });
    cpSync(appDataCopy, APP_DATA, { recursive: true });
    console.log(`reset: demo data restored from ${backup} (stamp ${stamp.slice(0, 12)}), App_Data restored, original stopped`);
  } else {
    rmSync(stampFile, { force: true });
    const step = (script) => execFileSync(process.execPath, [join('_port', 'reference', script)], { stdio: 'inherit' });
    step('start.mjs');
    step('stop.mjs');
    step('start.mjs');
    const status = await signInUnknownUser();
    step('stop.mjs');
    if (status !== 200) throw new Error(`reset: the sign-in that seeds the demo users answered ${status}, not 200`);
    console.log('reset: demo data seeded by the original, original stopped');
    mkdirSync(STATE, { recursive: true });
    execFileSync('sqlcmd', [...SQLCMD, '-Q', `SET NOCOUNT ON; BACKUP DATABASE [${DATABASE}] TO DISK = N'${sqlString(backup)}' WITH INIT, FORMAT, COPY_ONLY;`], { stdio: 'inherit' });
    rmSync(appDataCopy, { recursive: true, force: true });
    cpSync(APP_DATA, appDataCopy, { recursive: true });
    writeFileSync(stampFile, stamp);
    console.log(`reset: demo backup written to ${backup} (stamp ${stamp.slice(0, 12)})`);
  }
} else {
  console.log(`reset: no database ${DATABASE}, first-run setup`);
}
