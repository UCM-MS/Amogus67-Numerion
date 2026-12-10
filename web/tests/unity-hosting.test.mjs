import assert from 'node:assert/strict';
import {createHash} from 'node:crypto';
import {gzipSync,gunzipSync} from 'node:zlib';
import {mkdtempSync,mkdirSync,writeFileSync,readFileSync,existsSync,rmSync} from 'node:fs';
import {tmpdir} from 'node:os';
import {resolve,join,dirname,basename} from 'node:path';
import {fileURLToPath} from 'node:url';
import {spawnSync} from 'node:child_process';
import {splitUnityData} from '../scripts/prepare-unity-hosting.mjs';
import {validateDataManifest,prepareNumerionData} from '../public/unity-data.js';

globalThis.location={href:'https://numerion.test/'};
const original=gzipSync(Buffer.from(Array.from({length:3000},(_,i)=>'Numerion '+i+'\n').join('')));
const split=splitUnityData(original,1024), urls=[];
assert.ok(split.files.length>1); assert.deepEqual(Buffer.concat(split.files.map(f=>f.data)),original);
for(const part of split.manifest.parts){const file=split.files.find(f=>f.file===part.file);assert.equal(part.integrity,'sha256-'+createHash('sha256').update(file.data).digest('base64'));}
validateDataManifest(split.manifest);
assert.throws(()=>validateDataManifest({...split.manifest,bytes:1}));
assert.throws(()=>validateDataManifest({...split.manifest,parts:[{...split.manifest.parts[0],file:'https://evil.test/data'}]}));
assert.throws(()=>validateDataManifest({...split.manifest,parts:[split.manifest.parts[0],split.manifest.parts[0]]}));
const firstResponse=Promise.withResolvers(), completed=[];
let pending=0, peakPending=0;
const loader=async(url,options)=>{
  urls.push(String(url));
  if(String(url).includes('data-manifest'))return Response.json(split.manifest);
  const index=split.files.findIndex(f=>String(url).endsWith(f.file));assert.ok(index>=0);
  const file=split.files[index];assert.equal(options.integrity,split.manifest.parts[index].integrity);
  peakPending=Math.max(peakPending,++pending);
  if(index===0)await firstResponse.promise;
  if(index===1)firstResponse.resolve();
  completed.push(file.file);pending--;
  return new Response(file.data);
};
const steps=[],prepared=await prepareNumerionData('/unity/Build/WebGL.data.unityweb?v=0.8.0',p=>steps.push(p),loader);
const loaded=Buffer.from(await (await fetch(prepared.url)).arrayBuffer());
assert.deepEqual(loaded,original);assert.deepEqual(gunzipSync(loaded),gunzipSync(original));assert.equal(steps.at(-1),1);prepared.release();
assert.ok(steps.every((value,index)=>index===0||value>steps[index-1]));
assert.equal(peakPending,2);assert.equal(completed[0],split.files[1].file);
assert.equal(urls.length,split.files.length+1);assert.equal(new Set(urls).size,urls.length);
assert.equal(urls[0],'https://numerion.test/unity/Build/data-manifest.json?v=0.8.0');
const fallback=await prepareNumerionData('/unity/Build/WebGL.data.unityweb',null,async()=>new Response('',{status:404}));assert.match(fallback.url,/WebGL.data.unityweb$/);
await assert.rejects(()=>prepareNumerionData('/unity/Build/WebGL.data.unityweb',null,async url=>String(url).includes('manifest')?Response.json(split.manifest):new Response('short')));

// Exercise the actual student rebuild/preparation entry point, starting from a
// previous pinned release rather than testing only an identity-shaped object.
const temporaryBase=resolve(tmpdir()), prefix='numerion-hosting-rebuild-';
const fixture=mkdtempSync(join(temporaryBase,prefix));
try {
  const build=join(fixture,'public','unity','Build');mkdirSync(build,{recursive:true});
  const previous=splitUnityData(Buffer.from('older Numerion player data'));
  writeFileSync(join(build,'data-manifest.json'),JSON.stringify(previous.manifest));
  for(const item of previous.files)writeFileSync(join(build,item.file),item.data);
  writeFileSync(join(fixture,'public','numerion-release.json'),JSON.stringify({schema:1,version:'0.12.0',dataSha256:previous.manifest.sha256}));
  writeFileSync(join(fixture,'public','unity','index.html'),"<script>const buildVersion='0.13.1';const config={productVersion:'0.13.1-web'};</script>");
  writeFileSync(join(build,'WebGL.data.unityweb'),original);
  const prepared=spawnSync(process.execPath,[fileURLToPath(new URL('../scripts/prepare-unity-hosting.mjs',import.meta.url))],{cwd:fixture,encoding:'utf8'});
  assert.equal(prepared.status,0,prepared.stderr||prepared.stdout);
  const release=JSON.parse(readFileSync(join(fixture,'public','numerion-release.json'),'utf8'));
  const manifest=JSON.parse(readFileSync(join(build,'data-manifest.json'),'utf8'));
  assert.deepEqual(release,{schema:1,version:'0.13.1',dataBytes:original.length,dataParts:manifest.parts.length,
    dataSha256:createHash('sha256').update(original).digest('hex'),dataManifest:'/unity/Build/data-manifest.json',originalGame:'/classic'});
  assert.notEqual(release.dataSha256,previous.manifest.sha256);
  assert.equal(manifest.sha256,release.dataSha256);
  assert.equal(existsSync(join(build,previous.files[0].file)),false);
  assert.equal(JSON.parse(prepared.stdout.trim()).status,'UNITY_HOSTING_READY');
} finally {
  if(dirname(fixture)!==temporaryBase||!basename(fixture).startsWith(prefix))throw new Error('Unsafe hosting test cleanup path.');
  rmSync(fixture,{recursive:true,force:true});
}
console.log('UNITY_HOSTING_PASS: exact gzip reconstruction with out-of-order responses, bounded downloads, integrity metadata, progress, missing/truncated data, original fallback.');
console.log('UNITY_RELEASE_IDENTITY_PASS: actual rebuild replaces the old pinned version/hash with current entry/manifest identity and safely removes the old chunk.');
