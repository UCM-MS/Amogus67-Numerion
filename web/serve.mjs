import http from 'node:http';
import {stat,mkdir} from 'node:fs/promises';
import {createReadStream,existsSync} from 'node:fs';
import {randomBytes} from 'node:crypto';
import path from 'node:path';
const classroom=process.argv.includes('--lan');
const root=path.resolve(process.env.NUMERION_PUBLIC_DIR || 'public');
const stateDir=path.resolve(process.env.NUMERION_STATE_DIR || '.sites-runtime');
let api,unityApi,DB,classroomCreateLimit=196608;
if(existsSync('worker/multiplayer.mjs')&&existsSync('drizzle/meta/_journal.json')){
  const {createMultiplayerApi}=await import('./worker/multiplayer.mjs');
  const {createTestD1}=await import('./tests/d1-adapter.mjs');
  const {AcademyEngine}=await import('./public/academy-engine.js');
  await mkdir(stateDir,{recursive:true});
  DB=createTestD1({file:path.join(stateDir,classroom?'classroom.sqlite':'lumen.sqlite')});
  api=createMultiplayerApi({questions:new AcademyEngine(null).getDefinitions().questions});
  if(existsSync('worker/unity-online.mjs')&&existsSync('worker/unity-curriculum.mjs')){
    const {createUnityOnlineApi}=await import('./worker/unity-online.mjs');
    ({classroomCreateLimit}=await import('./worker/classroom.mjs'));
    const {default:questions}=await import('./worker/unity-curriculum.mjs');
    unityApi=createUnityOnlineApi({questions});
  }
  if(existsSync('worker/explore.mjs')){
    const {createExploreApi}=await import('./worker/explore.mjs');const explore=createExploreApi(),match=api;
    api=async(request,env)=>await explore(request,env)||await match(request,env);
  }
}
const mime={'.html':'text/html; charset=utf-8','.css':'text/css; charset=utf-8','.js':'text/javascript; charset=utf-8','.mjs':'text/javascript; charset=utf-8','.json':'application/json','.png':'image/png','.jpg':'image/jpeg','.ttf':'font/ttf','.vtt':'text/vtt; charset=utf-8','.svg':'image/svg+xml','.wasm':'application/wasm','.data':'application/octet-stream','.unityweb':'application/octet-stream','.mp4':'video/mp4','.zip':'application/zip'};
const environment={DB,NUMERION_LOCAL:'1',NUMERION_REALTIME_URL:process.env.NUMERION_REALTIME_URL,
  NUMERION_REALTIME_SECRET:process.env.NUMERION_REALTIME_SECRET};
const port=Number(process.env.PORT || (classroom?4174:4173));
const host=process.env.HOST || (classroom?'0.0.0.0':'127.0.0.1');
let closeRelay,allowedHosts;
const server=http.createServer(async(req,res)=>{try{
  if(classroom&&!allowedHosts.has(req.headers.host)){res.writeHead(403);res.end();return;}
  const url=new URL(req.url,`http://${req.headers.host||'127.0.0.1:4173'}`);
  if(url.pathname.startsWith('/api/multiplayer')||url.pathname.startsWith('/api/unity')){
    const handler=url.pathname.startsWith('/api/unity')?unityApi:api;
    if(!handler){res.writeHead(503,{'Content-Type':'application/json'});res.end(JSON.stringify({error:'Server arény sa pripravuje.'}));return;}
    const bodyLimit=url.pathname==='/api/unity/classroom/create'?classroomCreateLimit:196608;
    const chunks=[];let length=0;
    for await(const chunk of req){
      length+=chunk.length;
      if(length>bodyLimit){res.writeHead(413,{'Content-Type':'application/json'});res.end(JSON.stringify({ok:false,error:'Požiadavka je príliš veľká.',errorCode:'body_too_large',message:'Požiadavka je príliš veľká.'}));return;}
      chunks.push(chunk);
    }
    const body=Buffer.concat(chunks,length);
    const request=new Request(url,{method:req.method,headers:req.headers,...(body.length?{body}: {})});
    const env=classroom?{...environment,NUMERION_REALTIME_URL:'ws://'+url.host}:environment;
    const response=await handler(request,env)||new Response('Not found',{status:404});
    const headers=Object.fromEntries(response.headers);const cookies=response.headers.getSetCookie();if(cookies.length)headers['set-cookie']=cookies;
    res.writeHead(response.status,headers);res.end(Buffer.from(await response.arrayBuffer()));return;
  }
  const pathname=classroom&&url.pathname==='/favicon.ico'?'/favicon.svg':decodeURIComponent(url.pathname);
  if(classroom&&process.env.NUMERION_ORIGIN&&pathname==='/classic'&&!existsSync(path.join(root,'classic.html'))){res.writeHead(302,{Location:new URL('/classic',process.env.NUMERION_ORIGIN).href});res.end();return;}
  const entry=pathname==='/'&&existsSync(path.join(root,'unity/index.html'))?'/unity/index.html':pathname==='/classic'||pathname==='/classic/'?'/classic.html':pathname==='/'?'/index.html':pathname;
  const file=path.resolve(root,'.'+entry);if(!file.startsWith(root+path.sep)){res.writeHead(403);res.end();return;}const fileInfo=await stat(file);
  if(!fileInfo.isFile()){res.writeHead(404);res.end();return;}
  const ext=path.extname(file);
  const headers={'Content-Type':mime[ext]||'application/octet-stream','Content-Length':fileInfo.size,'Cache-Control':'no-cache'};
  let range;
  if(ext==='.mp4'){
    headers['Accept-Ranges']='bytes';
    const match=/^bytes=(\d*)-(\d*)$/.exec(req.headers.range||'');
    if(req.method==='GET'&&match&&(match[1]||match[2])){
      const size=fileInfo.size;
      const start=match[1]?Number(match[1]):Math.max(0,size-Number(match[2]));
      const end=match[1]&&match[2]?Math.min(size-1,Number(match[2])):size-1;
      if(!Number.isSafeInteger(start)||start>end){
        res.writeHead(416,{'Content-Range':'bytes */'+size});res.end();return;
      }
      range={start,end};
      headers['Content-Range']='bytes '+start+'-'+end+'/'+size;
      headers['Content-Length']=end-start+1;
    }
  }
  res.writeHead(range?206:200,headers);
  if(req.method==='HEAD'){res.end();return;}
  const stream=createReadStream(file,range);stream.on('error',()=>res.destroy());res.on('close',()=>stream.destroy());stream.pipe(res);
}catch(e){if(e.code==='ENOENT'){res.writeHead(404);res.end('Not found');return;}console.error(e.message);res.writeHead(500,{'Content-Type':'application/json'});res.end(JSON.stringify({error:'Server nedokázal dokončiť požiadavku.'}));}});
if(classroom){
  if(!unityApi)throw Error('Chýbajú súbory servera Numerionu.');
  const {classroomAddresses,attachLanRelay}=await import('./lan/relay.mjs');
  const addresses=classroomAddresses();
  allowedHosts=new Set(['localhost','127.0.0.1',...addresses.map(device=>device.address)].map(ip=>ip+':'+port));
  environment.NUMERION_REALTIME_SECRET=randomBytes(48).toString('base64url');
  closeRelay=attachLanRelay(server,environment.NUMERION_REALTIME_SECRET,value=>allowedHosts.has(value));
  server.once('listening',()=>{
    console.log('Spoluhráči na rovnakej Wi-Fi otvoria adresu svojho hostiteľa:');
    for(const device of addresses)console.log('  '+device.name+' → http://'+device.address+':'+port+'/');
    if(!addresses.length)console.log('Pripoj hostiteľa k miestnej sieti a spusti ho znova.');
    console.log('V hre vyber Hrať spolu a vytvor miestnosť. Kamarátovi pošli adresu aj kód. Ukončenie: Ctrl+C.');
  });
}
server.listen(port,host,()=>console.log(`Local: http://${host==='0.0.0.0'?'127.0.0.1':host}:${port}`));
function stop(){closeRelay?.();server.close(()=>{DB?.close();process.exit(0);});}
process.on('SIGTERM',stop);process.on('SIGINT',stop);
