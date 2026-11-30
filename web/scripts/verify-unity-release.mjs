import { createReadStream } from 'node:fs';
import { readFile, stat } from 'node:fs/promises';
import { createHash } from 'node:crypto';
import { resolve, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { isDeepStrictEqual } from 'node:util';
import { validateDataManifest } from '../public/unity-data.js';

const projectDirectory = fileURLToPath(new URL('../', import.meta.url));
const manifestRoute = '/unity/Build/data-manifest.json';
const runtimeAssets = ['unity-data.js', 'unity/Build/WebGL.loader.js',
  'unity/Build/WebGL.framework.js.unityweb', 'unity/Build/WebGL.wasm.unityweb'];

async function bytes(path, label) {
  try { return await readFile(path); }
  catch (error) {
    if (error.code === 'ENOENT') throw new Error(`Missing Unity release asset: ${label}.`);
    throw error;
  }
}

async function json(path, label) {
  const value = await bytes(path, label);
  try { return JSON.parse(value.toString('utf8')); }
  catch { throw new Error(`Invalid JSON in Unity release asset: ${label}.`); }
}

function requireRelease(release) {
  if (release?.schema !== 1 || !/^\d+\.\d+\.\d+(?:[-+][A-Za-z0-9.-]+)?$/.test(release.version ?? '') ||
      (release.engine !== undefined && (typeof release.engine !== 'string' || !release.engine.startsWith('Unity '))) ||
      !Number.isSafeInteger(release.dataBytes) || release.dataBytes < 1 ||
      !Number.isSafeInteger(release.dataParts) || release.dataParts < 1 || release.dataParts > 32 ||
      !/^[a-f0-9]{64}$/.test(release.dataSha256 ?? '') || release.dataManifest !== manifestRoute)
    throw new Error('Invalid source public/numerion-release.json; expected an explicit Unity release and data fingerprint.');
}

function entryVersion(html, field, expected, label) {
  const pattern = field === 'buildVersion' ? /\bbuildVersion\s*=\s*(['"])([^'"]+)\1/g
    : /\bproductVersion\s*:\s*(['"])([^'"]+)\1/g;
  const values = [...html.toString('utf8').matchAll(pattern)];
  if (values.length !== 1 || values[0][2] !== expected)
    throw new Error(`${label} has a missing or stale ${field}; expected ${expected}.`);
}

async function fingerprint(path, label, aggregate) {
  let metadata;
  try { metadata = await stat(path); }
  catch (error) {
    if (error.code === 'ENOENT') throw new Error(`Missing Unity release asset: ${label}.`);
    throw error;
  }
  if (!metadata.isFile()) throw new Error(`Unity release asset is not a file: ${label}.`);
  const hash = createHash('sha256');
  let length = 0;
  for await (const block of createReadStream(path)) {
    length += block.length; hash.update(block); aggregate?.update(block);
  }
  if (length !== metadata.size) throw new Error(`Unity release asset changed while reading: ${label}.`);
  const digest = hash.digest();
  return { bytes: length, hex: digest.toString('hex'), integrity: 'sha256-' + digest.toString('base64') };
}

async function verifyParts(directory, label, manifest) {
  const aggregate = createHash('sha256');
  let total = 0;
  for (let index = 0; index < manifest.parts.length; index++) {
    const part = manifest.parts[index];
    const expectedName = `numerion-data-${manifest.sha256.slice(0, 16)}-${String(index).padStart(2, '0')}.bin`;
    if (part.file !== expectedName) throw new Error(`${label} data manifest has an unexpected chunk name/order at part ${index}.`);
    const actual = await fingerprint(join(directory, part.file), `${label}/${part.file}`, aggregate);
    if (actual.bytes !== part.bytes) throw new Error(`Unity chunk length mismatch: ${label}/${part.file}.`);
    if (actual.integrity !== part.integrity) throw new Error(`Unity chunk integrity mismatch: ${label}/${part.file}.`);
    total += actual.bytes;
  }
  if (total !== manifest.bytes || aggregate.digest('hex') !== manifest.sha256)
    throw new Error(`${label} reconstructed Unity data does not match the release SHA-256/length.`);
}

/** Read-only release gate: the built client must contain the exact current public Unity payload. */
export async function verifyUnityRelease({ projectRoot = projectDirectory, clientDirectory } = {}) {
  const root = resolve(projectRoot), source = join(root, 'public');
  const client = clientDirectory ? resolve(clientDirectory) : join(root, 'dist', 'client');
  const release = await json(join(source, 'numerion-release.json'), 'public/numerion-release.json');
  requireRelease(release);
  const builtRelease = await json(join(client, 'numerion-release.json'), 'dist/client/numerion-release.json');
  if (!isDeepStrictEqual(builtRelease, release))
    throw new Error('Built release differs from public/numerion-release.json (cached or stale dist/client output).');

  const sourceEntry = await bytes(join(source, 'index.html'), 'public/index.html');
  const sourceUnityEntry = await bytes(join(source, 'unity', 'index.html'), 'public/unity/index.html');
  if (!sourceEntry.equals(sourceUnityEntry)) throw new Error('Source Unity entry points differ; prepare the hosted Unity assets first.');
  for (const path of ['index.html', 'unity/index.html']) {
    entryVersion(sourceEntry, 'buildVersion', release.version, `public/${path}`);
    entryVersion(sourceEntry, 'productVersion', release.version + '-web', `public/${path}`);
    const actual = await bytes(join(client, path), `dist/client/${path}`);
    if (!actual.equals(sourceEntry)) throw new Error(`Built dist/client/${path} does not match the current public Unity entry (stale output).`);
  }

  const sourceManifest = await json(join(source, 'unity', 'Build', 'data-manifest.json'), 'public' + manifestRoute);
  validateDataManifest(sourceManifest);
  if (sourceManifest.sha256 !== release.dataSha256 || sourceManifest.bytes !== release.dataBytes ||
      sourceManifest.parts.length !== release.dataParts)
    throw new Error('Source Unity data manifest does not match public/numerion-release.json.');
  const builtManifest = await json(join(client, 'unity', 'Build', 'data-manifest.json'), 'dist/client' + manifestRoute);
  if (!isDeepStrictEqual(builtManifest, sourceManifest))
    throw new Error('Built Unity data manifest does not match the current public manifest (stale output).');
  await verifyParts(join(source, 'unity', 'Build'), 'public/unity/Build', sourceManifest);
  await verifyParts(join(client, 'unity', 'Build'), 'dist/client/unity/Build', builtManifest);

  for (const path of runtimeAssets) {
    const expected = await fingerprint(join(source, path), 'public/' + path);
    const actual = await fingerprint(join(client, path), 'dist/client/' + path);
    if (actual.bytes !== expected.bytes || actual.hex !== expected.hex)
      throw new Error(`Built Unity runtime asset differs from current source: dist/client/${path}.`);
  }
  return { status: 'NUMERION_UNITY_RELEASE_VERIFIED', version: release.version,
    dataBytes: release.dataBytes, dataParts: release.dataParts, dataSha256: release.dataSha256,
    checked: 'source/built release, both entries, ordered manifest, every chunk length/SRI/aggregate SHA and runtime assets' };
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  try { console.log(JSON.stringify(await verifyUnityRelease())); }
  catch (error) { console.error('UNITY_RELEASE_GUARD_FAILED: ' + error.message); process.exitCode = 1; }
}
