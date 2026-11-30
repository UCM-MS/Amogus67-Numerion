import {readFileSync,writeFileSync,existsSync,unlinkSync,copyFileSync} from 'node:fs';
import {createHash} from 'node:crypto';
import {resolve,join,sep} from 'node:path';
import {fileURLToPath} from 'node:url';
import {validateDataManifest} from '../public/unity-data.js';

export function splitUnityData(bytes, chunkSize = 20 * 1024 * 1024) {
  if (!bytes.length || !Number.isSafeInteger(chunkSize) || chunkSize < 1 || chunkSize > 20 * 1024 * 1024)
    throw new Error('Invalid Unity data or chunk size.');
  const hash = createHash('sha256').update(bytes).digest('hex'), files = [], parts = [];
  for (let offset = 0, index = 0; offset < bytes.length; offset += chunkSize, index++) {
    const data = bytes.subarray(offset, offset + chunkSize), file = `numerion-data-${hash.slice(0,16)}-${String(index).padStart(2,'0')}.bin`;
    files.push({file,data}); parts.push({file,bytes:data.length,integrity:'sha256-'+createHash('sha256').update(data).digest('base64')});
  }
  return {files,manifest:{schema:1,filename:'WebGL.data.unityweb',bytes:bytes.length,sha256:hash,parts}};
}

export function unityReleaseIdentity(manifest, unityEntry) {
  validateDataManifest(manifest);
  const builds = [...String(unityEntry).matchAll(/\bbuildVersion\s*=\s*(['"])([^'"]+)\1/g)];
  const products = [...String(unityEntry).matchAll(/\bproductVersion\s*:\s*(['"])([^'"]+)\1/g)];
  const version = builds[0]?.[2];
  if (builds.length !== 1 || !/^\d+\.\d+\.\d+(?:[-+][A-Za-z0-9.-]+)?$/.test(version ?? '') ||
      products.length !== 1 || products[0][2] !== version + '-web' || !/^[a-f0-9]{64}$/.test(manifest.sha256 ?? ''))
    throw new Error('Unity entry version or data fingerprint is missing/inconsistent; cannot generate release identity.');
  // The entry proves the game version, not the installed Editor version. Do not
  // retain a previously pinned engine string when students rebuild the project.
  return {schema:1,version,dataBytes:manifest.bytes,dataParts:manifest.parts.length,
    dataSha256:manifest.sha256,dataManifest:'/unity/Build/data-manifest.json',originalGame:'/classic'};
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  const root = resolve('public/unity/Build'), original = join(root,'WebGL.data.unityweb');
  if (!existsSync(original)) throw new Error('Build the Unity Web player before preparing hosted assets.');
  const manifestPath=join(root,'data-manifest.json');
  const previous=existsSync(manifestPath)?JSON.parse(readFileSync(manifestPath,'utf8')):null;
  const result = splitUnityData(readFileSync(original));
  const release = unityReleaseIdentity(result.manifest,readFileSync(resolve('public/unity/index.html'),'utf8'));
  // Static hosting resolves /index.html before the application route. Keep both entry points identical.
  copyFileSync(resolve('public/unity/index.html'),resolve('public/index.html'));
  for (const item of result.files) writeFileSync(join(root,item.file),item.data);
  writeFileSync(manifestPath,JSON.stringify(result.manifest,null,2)+'\n');
  const current=new Set(result.files.map(item=>item.file));
  if(previous?.schema===1&&Array.isArray(previous.parts))for(const item of previous.parts){
    if(!/^numerion-data-[a-f0-9]{16}-\d{2}\.bin$/.test(item.file||'')||current.has(item.file))continue;
    const stale=resolve(root,item.file);
    if(!stale.startsWith(root+sep))throw new Error('Unsafe stale asset path.');
    if(existsSync(stale))unlinkSync(stale);
  }
  // Only the isolated publication checkout removes its oversized original; local previews keep it.
  if (process.argv.includes('--chunked-only')) unlinkSync(original);
  writeFileSync(resolve('public/numerion-release.json'),JSON.stringify(release,null,2)+'\n');
  console.log(JSON.stringify({status:'UNITY_HOSTING_READY',bytes:result.manifest.bytes,parts:result.files.length,sha256:result.manifest.sha256,originalRetained:existsSync(original)}));
}
