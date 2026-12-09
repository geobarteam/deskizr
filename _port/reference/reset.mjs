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
import { existsSync, mkdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { execFileSync } from 'node:child_process';
import { APP_DATA, CONNECTION_STRING, DATABASE, RUN, SQLCMD, WEB, signInUnknownUser } from './env.mjs';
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
  let xml = readFileSync(webConfig, 'utf8');
  for (const [key, value] of [['ticketdesk:SetupEnabled', 'false'], ['ticketdesk:DemoModeEnabled', 'true']]) {
    const re = new RegExp(`(<add key="${key}" value=")[^"]*(")`);
    if (!re.test(xml)) throw new Error(`the copy's Web.config has no ${key}`);
    xml = xml.replace(re, `$1${value}$2`);
  }
  writeFileSync(webConfig, xml);
  console.log('reset: empty database, Web.config SetupEnabled=false DemoModeEnabled=true');
  const step = (script) => execFileSync(process.execPath, [join('_port', 'reference', script)], { stdio: 'inherit' });
  step('start.mjs');
  step('stop.mjs');
  step('start.mjs');
  const status = await signInUnknownUser();
  step('stop.mjs');
  if (status !== 200) throw new Error(`reset: the sign-in that seeds the demo users answered ${status}, not 200`);
  console.log('reset: demo data seeded by the original, original stopped');
} else {
  console.log(`reset: no database ${DATABASE}, first-run setup`);
}
