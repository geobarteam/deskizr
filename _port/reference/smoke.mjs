// Smoke check: one request to the started original. On the first state (empty database) the home page redirects
// to the first-run setup (DbSetupFilter); the check follows the redirect and prints the status and the page title.
// With --demo (after `reset.mjs --demo` and Start) it also reads, from the original's database (reference run Q-6), records only the
// original's demo seed writes: the ticket "Test Unassigned Ticket" (TicketDesk.Domain/Migrations/DemoDataManager.cs)
// and the demo user admin@example.com (TicketDesk.Web.Identity/Migrations/DemoIdentityDataManager.cs); an empty
// database or the first-run setup has neither.
import { execFileSync } from 'node:child_process';
import { BASE_URL, DATABASE, SQLCMD } from './env.mjs';

const first = await fetch(BASE_URL, { redirect: 'manual' });
const location = first.headers.get('location') ?? '';
console.log(`GET / -> ${first.status}${location ? ` ${location}` : ''}`);
const page = await fetch(new URL(location || '/', BASE_URL));
const title = /<title>\s*([^<]*?)\s*<\/title>/i.exec(await page.text())?.[1] ?? '(no title)';
const ok = page.status === 200;
console.log(`smoke: ${ok ? 'ok' : 'failed'} ${page.status} ${new URL(page.url).pathname} "${title}"`);
if (!ok || !process.argv.includes('--demo')) process.exit(ok ? 0 : 1);

const sql = `SET NOCOUNT ON; IF DB_ID(N'${DATABASE}') IS NULL BEGIN PRINT 'no-database'; RETURN; END;
SELECT (SELECT COUNT(*) FROM [${DATABASE}].dbo.Tickets), (SELECT COUNT(*) FROM [${DATABASE}].dbo.Tickets WHERE Title = N'Test Unassigned Ticket'),
  (SELECT COUNT(*) FROM [${DATABASE}].dbo.IdentityUsers WHERE UserName = N'admin@example.com');`;
const out = execFileSync('sqlcmd', [...SQLCMD, '-h', '-1', '-W', '-s', ',', '-Q', sql], { encoding: 'utf8' }).trim();
const [tickets, unassigned, admin] = out.split(',').map((v) => Number(v));
const seeded = unassigned === 1 && admin === 1;
console.log(`seeded: ${seeded ? 'ok' : 'failed'} ${tickets} tickets, "Test Unassigned Ticket" ${unassigned}, admin@example.com ${admin}${out.startsWith('no-') ? ` (${out})` : ''}`);
process.exit(seeded ? 0 : 1);
