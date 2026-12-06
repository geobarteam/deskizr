// Smoke check: one request to the started original. On the first state (empty database) the home page redirects
// to the first-run setup (DbSetupFilter); the check follows the redirect and prints the status and the page title.
import { BASE_URL } from './env.mjs';

const first = await fetch(BASE_URL, { redirect: 'manual' });
const location = first.headers.get('location') ?? '';
console.log(`GET / -> ${first.status}${location ? ` ${location}` : ''}`);
const page = await fetch(new URL(location || '/', BASE_URL));
const title = /<title>\s*([^<]*?)\s*<\/title>/i.exec(await page.text())?.[1] ?? '(no title)';
const ok = page.status === 200;
console.log(`smoke: ${ok ? 'ok' : 'failed'} ${page.status} ${new URL(page.url).pathname} "${title}"`);
process.exit(ok ? 0 : 1);
