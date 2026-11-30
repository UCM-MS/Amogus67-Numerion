import assert from 'node:assert/strict';
import { test } from 'node:test';
import { mkdtemp, mkdir, writeFile, readFile, copyFile, rm } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { join, resolve, dirname, basename } from 'node:path';
import { splitUnityData } from '../scripts/prepare-unity-hosting.mjs';
import { verifyUnityRelease } from '../scripts/verify-unity-release.mjs';

const temporaryBase = resolve(tmpdir());
const temporaryPrefix = 'numerion-release-guard-';
async function fixture(run) {
  const root = await mkdtemp(join(temporaryBase, temporaryPrefix));
  try { await run(root); }
  finally {
    if (dirname(root) !== temporaryBase || !basename(root).startsWith(temporaryPrefix))
      throw new Error('Refusing to remove a test directory outside its explicit temporary scope.');
    await rm(root, { recursive: true, force: true });
  }
}

async function tree(directory, version, content = 'Numerion current Unity data\n'.repeat(110)) {
  const split = splitUnityData(Buffer.from(content), 1024);
  const build = join(directory, 'unity', 'Build');
  await mkdir(build, { recursive: true });
  const release = { schema: 1, version, dataBytes: split.manifest.bytes,
    dataParts: split.files.length, dataSha256: split.manifest.sha256,
    dataManifest: '/unity/Build/data-manifest.json', originalGame: '/classic' };
  const entry = `<script>const buildVersion='${version}';const config={productVersion:'${version}-web'};</script>`;
  await writeFile(join(directory, 'numerion-release.json'), JSON.stringify(release));
  await writeFile(join(directory, 'index.html'), entry);
  await writeFile(join(directory, 'unity', 'index.html'), entry);
  await writeFile(join(build, 'data-manifest.json'), JSON.stringify(split.manifest));
  for (const item of split.files) await writeFile(join(build, item.file), item.data);
  for (const path of ['unity-data.js', 'unity/Build/WebGL.loader.js', 'unity/Build/WebGL.framework.js.unityweb', 'unity/Build/WebGL.wasm.unityweb'])
    await writeFile(join(directory, path), 'runtime ' + version + ' ' + path);
  return { release, parts: split.files, build };
}

test('a complete current source/build release passes byte-integrity verification', () => fixture(async root => {
  const source = await tree(join(root, 'public'), '0.13.0');
  await tree(join(root, 'dist', 'client'), '0.13.0');
  const result = await verifyUnityRelease({ projectRoot: root });
  assert.equal(result.status, 'NUMERION_UNITY_RELEASE_VERIFIED');
  assert.equal(result.version, '0.13.0'); assert.equal(result.dataSha256, source.release.dataSha256);
  assert.equal(result.dataBytes, source.release.dataBytes); assert.ok(result.dataParts > 1);
}));

test('cached 0.12 client output cannot be packaged as the 0.13 source release', () => fixture(async root => {
  await tree(join(root, 'public'), '0.13.0');
  await tree(join(root, 'dist', 'client'), '0.12.0', 'older Unity data\n'.repeat(100));
  await assert.rejects(verifyUnityRelease({ projectRoot: root }), /cached or stale dist\/client/);
  // A copied release marker alone cannot conceal the stale executable entry.
  await copyFile(join(root, 'public', 'numerion-release.json'), join(root, 'dist', 'client', 'numerion-release.json'));
  await assert.rejects(verifyUnityRelease({ projectRoot: root }), /index\.html.*stale output/);
}));

test('a missing emitted data part fails before publication', () => fixture(async root => {
  await tree(join(root, 'public'), '0.13.0');
  const built = await tree(join(root, 'dist', 'client'), '0.13.0');
  await rm(join(built.build, built.parts[0].file));
  await assert.rejects(verifyUnityRelease({ projectRoot: root }), /Missing Unity release asset: dist\/client\/unity\/Build\/numerion-data/);
}));

test('truncated and same-length corrupted chunks both fail verification', () => fixture(async root => {
  await tree(join(root, 'public'), '0.13.0');
  const built = await tree(join(root, 'dist', 'client'), '0.13.0');
  const path = join(built.build, built.parts[0].file), original = await readFile(path);
  await writeFile(path, original.subarray(0, original.length - 1));
  await assert.rejects(verifyUnityRelease({ projectRoot: root }), /chunk length mismatch/);
  const altered = Buffer.from(original); altered[0] ^= 1; await writeFile(path, altered);
  await assert.rejects(verifyUnityRelease({ projectRoot: root }), /chunk integrity mismatch/);
}));
