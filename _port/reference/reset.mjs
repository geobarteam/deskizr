// Reset: put the copy's data back in its first state (N-6, N-7, N-11): the original stopped, the LocalDB database
// whose files lie in the copy's App_Data dropped, App_Data emptied (database, Lucene index, attachment filestore).
// The first state is the empty database, on which the original shows its first-run setup (Q-3 decides the first
// data the parity tests use). Only the disposable copy is touched; nothing in the original.
import { existsSync, mkdirSync, rmSync } from 'node:fs';
import { execFileSync } from 'node:child_process';
import { APP_DATA, LOCALDB, RUN } from './env.mjs';
import './stop.mjs';

if (!existsSync(RUN)) throw new Error(`no copy at ${RUN}: run the Build command first`);

const like = APP_DATA.replace(/\//g, '\\').replace(/'/g, "''");
const sql = `SET NOCOUNT ON; DECLARE @n sysname, @s nvarchar(max);
DECLARE c CURSOR FOR SELECT DISTINCT DB_NAME(database_id) FROM sys.master_files WHERE physical_name LIKE N'${like}\\%';
OPEN c; FETCH NEXT FROM c INTO @n;
WHILE @@FETCH_STATUS = 0 BEGIN
  SET @s = N'ALTER DATABASE ' + QUOTENAME(@n) + N' SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE ' + QUOTENAME(@n) + N';';
  EXEC (@s); PRINT N'dropped ' + @n; FETCH NEXT FROM c INTO @n;
END; CLOSE c; DEALLOCATE c;`;
execFileSync('sqllocaldb', ['start', 'MSSQLLocalDB'], { stdio: 'ignore' });
execFileSync('sqlcmd', ['-S', LOCALDB, '-E', '-b', '-Q', sql], { stdio: 'inherit' });

rmSync(APP_DATA, { recursive: true, force: true });
mkdirSync(APP_DATA, { recursive: true });
console.log('reset: empty database, first-run setup');
