// Reset: put the copy's data back in its first state (N-6, N-7, N-11): the original stopped, the LocalDB database
// whose files lie in the copy's App_Data dropped, App_Data emptied (database, Lucene index, attachment filestore).
// Without an option the first state is the empty database, on which the original shows its first-run setup, with
// the copy's Web.config as the original has it. With --demo (the parity tests' data, reference run Q-3 and roadmap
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
import { APP_DATA, LOCALDB, RUN, WEB, signInUnknownUser } from './env.mjs';
import './stop.mjs';

if (!existsSync(RUN)) throw new Error(`no copy at ${RUN}: run the Build command first`);

const like = APP_DATA.replace(/\//g, '\\').replace(/'/g, "''");
const sql = `SET NOCOUNT ON; DECLARE @n sysname, @s nvarchar(max);
DECLARE c CURSOR FOR SELECT DISTINCT DB_NAME(database_id) FROM sys.master_files WHERE physical_name LIKE N'${like}\\%';
OPEN c; FETCH NEXT FROM c INTO @n;
WHILE @@FETCH_STATUS = 0 BEGIN
  SET @s = N'ALTER DATABASE ' + QUOTENAME(@n) + N' SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE ' + QUOTENAME(@n) + N';';
  BEGIN TRY EXEC (@s); END TRY
  -- Its files are gone (Build's git clean empties App_Data while LocalDB still knows the database: Msg 5120):
  -- the ALTER cannot open it, a DROP alone takes it off the instance.
  BEGIN CATCH SET @s = N'DROP DATABASE ' + QUOTENAME(@n) + N';'; EXEC (@s); END CATCH;
  PRINT N'dropped ' + @n; FETCH NEXT FROM c INTO @n;
END; CLOSE c; DEALLOCATE c;`;
execFileSync('sqllocaldb', ['start', 'MSSQLLocalDB'], { stdio: 'ignore' });
execFileSync('sqlcmd', ['-S', LOCALDB, '-E', '-b', '-Q', sql], { stdio: 'inherit' });

rmSync(APP_DATA, { recursive: true, force: true });
mkdirSync(APP_DATA, { recursive: true });
// The copy's Web.config: back to the recorded commit, then the two demo settings when asked for.
const demo = process.argv.includes('--demo');
const webConfig = join(WEB, 'Web.config');
execFileSync('git', ['-C', RUN, 'checkout', '--', 'TicketDesk/TicketDesk.Web.Client/Web.config'], { stdio: 'inherit' });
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
  console.log('reset: empty database, first-run setup');
}
