// Run from the repository root with Node 24. Without --integration the checkout must be complete.
import { createHash } from 'node:crypto';
import { execFileSync, spawnSync } from 'node:child_process';
import { appendFileSync, copyFileSync, existsSync, lstatSync, mkdirSync, mkdtempDisposableSync, readdirSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';

const sources = [
  ['pack.js', '9b2fcab01a8316cbffdaa5e4dbaa01b4c907b7f3', '9963f644089fa60b5853b6827c11853e826907a1d824f373debee7a5c2ea4f0d'],
  ['predlohy.json', '6daca7fe71e548cfd8c382130887f45cc07ceda6', '915210a9c3ec564861d82c30baab470b2d8458399b1e159c7e72c9ff2134f841']
];

const missing = sources.filter(([name]) => !existsSync('web/public/classroom/' + name));
let root = 'web';
const summary = text => {
  console.log(text);
  if (process.env.GITHUB_STEP_SUMMARY) appendFileSync(process.env.GITHUB_STEP_SUMMARY, text + '\n\n');
};

if (missing.length) {
  const names = missing.map(([name]) => name).join(', ');
  if (!process.argv.includes('--integration')) throw new Error('Vo vetve chýba ' + names);
  // Only for the split classroom submission. Never replace an existing file or
  // substitute dependencies for a different version of the classroom service.
  const worker = execFileSync('git', ['rev-parse', 'HEAD:web/worker/classroom.mjs'], {encoding: 'utf8'}).trim();
  if (worker !== '2f4b4ec2e8484674dd44b7fc18474f31cb694382')
    throw new Error('Triedna služba sa zmenila. Doplň do vetvy ' + names);

  console.log('::warning::Samostatná vetva nemá ' + names + '. Testovanie webu pokračuje v integračnej kópii.');
  summary('### Integračná skúška webu\nSamostatnej vetve chýba ' + names + '. Len v dočasnej kópii používame tieto verejné súbory z odovzdania 0.66.0.');
  const scratch = mkdtempDisposableSync(join(tmpdir(), 'numerion-web-'));
  process.once('exit', () => scratch.remove());
  root = scratch.path;
  // Do not copy untracked databases, keys or other machine-local files.
  const tracked = execFileSync('git', ['ls-files', '-z', '--', 'web'], {encoding:'utf8'}).split('\0');
  for (const file of tracked.filter(Boolean)) {
    if (!file.startsWith('web/') || !lstatSync(file).isFile()) throw new Error('Neplatná cesta vo webe.');
    const output = join(root, file.slice(4));
    mkdirSync(dirname(output), {recursive:true});
    copyFileSync(file, output);
  }
  const dest = join(root, 'public', 'classroom');
  mkdirSync(dest, {recursive:true});
  for (const [name, commit, digest] of missing) {
    const file = 'web/public/classroom/' + name;
    const url = 'https://raw.githubusercontent.com/UCM-MS/Amogus67-Numerion/' + commit + '/' + file;
    const response = await fetch(url, {redirect:'error', signal:AbortSignal.timeout(30000)});
    if (!response.ok) throw new Error(name + ' HTTP ' + response.status);
    const bytes = Buffer.from(await response.arrayBuffer());
    if (createHash('sha256').update(bytes).digest('hex') !== digest) throw new Error('Neplatný SHA-256 pre ' + name);
    writeFileSync(join(dest, name), bytes, {flag:'wx'});
    summary('- [' + file + ' @ ' + commit.slice(0,7) + '](https://github.com/UCM-MS/Amogus67-Numerion/blob/' + commit + '/' + file + ')');
  }
} else summary('### Web zo samotnej vetvy\nObe súčasti triedy sú priamo v kontrolovanej verzii.');

const files = readdirSync(join(root, 'tests')).filter(n => n.endsWith('.test.mjs')).sort();
if (!files.length) throw new Error('Chýbajú testy servera.');
const result = spawnSync(process.execPath, ['--test', '--test-concurrency=2', ...files.map(n => 'tests/' + n)], {
  cwd:root, stdio:'inherit'
});
if (result.error) throw result.error;
process.exitCode = result.status ?? 1;
