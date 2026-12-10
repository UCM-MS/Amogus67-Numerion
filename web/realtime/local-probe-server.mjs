import {spawn} from 'node:child_process';
import {randomBytes} from 'node:crypto';
import {resolve} from 'node:path';
import {createInterface} from 'node:readline';
import {fileURLToPath,pathToFileURL} from 'node:url';

const port = Number(process.argv[2] ?? 8788);
if (!Number.isInteger(port) || port < 1024 || port > 65535) throw new Error('Invalid test port.');
const dependency = process.argv[3];
const {Miniflare} = await import(dependency ? pathToFileURL(resolve(dependency)).href : 'miniflare');
const secret = randomBytes(48).toString('base64url');
const local = 'http://127.0.0.1:' + port;
const worker = new Miniflare({
  host:'127.0.0.1',port,
  modules:true,
  modulesRoot:fileURLToPath(new URL('../',import.meta.url)),
  scriptPath:fileURLToPath(new URL('./worker.mjs',import.meta.url)),
  compatibilityDate:'2026-05-15',
  durableObjects:{NUMERION_ROOMS:'NumerionRoom'},
  bindings:{NUMERION_LOCAL:'1',NUMERION_REALTIME_SECRET:secret},
});
const input = createInterface({input:process.stdin,terminal:false});
const maxLife = setTimeout(() => input.close(), 8*60*1000);
try {
  await worker.ready;
  const response = await fetch(local+'/health');
  if (!response.ok || (await response.json()).service !== 'numerion-realtime') throw new Error('Test server is not ready.');
  console.log('REALTIME_TEST_READY '+local);
  for await (const line of input) {
    const [origin,seconds='12',mode='both'] = line.trim().split(/\s+/);
    if (origin === 'stop') break;
    if (origin !== local.replace('http:','ws:') && !/^wss:\/\/[a-z0-9-]+\.trycloudflare\.com$/.test(origin)) {
      console.error('Provide the isolated local origin or its Cloudflare Quick Tunnel origin.');
      continue;
    }
    const probe = fileURLToPath(new URL('./probe.mjs',import.meta.url));
    const child = spawn(process.execPath,[probe,origin,seconds,mode],{
      env:{...process.env,NUMERION_REALTIME_SECRET:secret},
      stdio:['ignore','inherit','inherit'],
    });
    const code = await new Promise((accept,reject) => { child.once('exit',accept); child.once('error',reject); });
    console.log('REALTIME_PROBE_EXIT '+code);
  }
} finally {
  clearTimeout(maxLife);
  input.close();
  await worker.dispose();
}
