import { createHash, randomUUID } from 'node:crypto';
import { readFile, writeFile, mkdir, rename, stat, cp } from 'node:fs/promises';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

if (Number(process.versions.node.split('.')[0]) < 24) throw Error('Numerion potrebuje Node.js 24 alebo novší.');
const root = fileURLToPath(new URL('../', import.meta.url));
process.chdir(root);
const release = JSON.parse(await readFile(new URL('./release.json', import.meta.url), 'utf8'));
const hash = data => createHash('sha256').update(data).digest('hex');
const base = process.env.NUMERION_ORIGIN || 'http://127.0.0.1:4174/';
const cache = path.join(root,'.sites-runtime','game-'+release.dataSha256);
await mkdir(cache,{recursive:true});
await cp(path.join(root,'public'),cache,{recursive:true});
async function matches(file) {
  const target=path.join(cache,file.path);
  try {
    if ((await stat(target)).size !== file.bytes) return false;
    return hash(await readFile(target)) === file.sha256;
  } catch (error) { if (error.code === 'ENOENT') return false; throw error; }
}
for (const file of release.files) {
  if (await matches(file)) continue;
  console.log('Sťahujem '+file.path+'…');
  const url=new URL(file.path,base);
  url.searchParams.set('v',release.version);
  const response = await fetch(url,{ signal: AbortSignal.timeout(100000) });
  if (!response.ok) throw Error('Súbor chýba na verejnom webe. Stiahni aktuálny balík na '+base+'lan.html');
  const bytes = Buffer.from(await response.arrayBuffer());
  if (bytes.length !== file.bytes || hash(bytes) !== file.sha256)
    throw Error('Verzia hry na webe sa zmenila alebo je súbor neúplný. Stiahni aktuálny balík na '+base+'lan.html');
  const target = path.join(cache,file.path);
  await mkdir(path.dirname(target), {recursive:true});
  const tmp = target+'.'+randomUUID()+'.part';
  await writeFile(tmp,bytes);
  await rename(tmp,target);
}
process.env.NUMERION_PUBLIC_DIR=cache;
process.argv.push('--lan');
console.log('Numerion '+release.version+' · miestna sieť');
await import('../serve.mjs');
