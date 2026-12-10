import {createRealtimeRoom, SNAPSHOT_HZ} from './room.mjs';
import {REALTIME_MODES} from './ticket.mjs';

const roomPath = /^\/v1\/rooms\/([A-Z2-9]{6})$/;
const health = () => Response.json({service:'numerion-realtime',transport:'pose-relay',modes:REALTIME_MODES,snapshotHz:SNAPSHOT_HZ});
const no = (status,text) => new Response(text,{status,headers:{'Cache-Control':'no-store'}});

function authorizedOrigin(request,env) {
  const origin = request.headers.get('Origin');
  if (origin === null) return true;
  return String(env.NUMERION_ALLOWED_ORIGINS ?? '').split(',').some(value => value.trim() === origin);
}

export default {
  async fetch(request,env) {
    const path = new URL(request.url).pathname;
    if (path === '/health' && request.method === 'GET') return health();
    const match = roomPath.exec(path);
    if (!match) return no(404,'Unknown route');
    if (request.method !== 'GET' || request.headers.get('Upgrade')?.toLowerCase() !== 'websocket')
      return no(426,'WebSocket upgrade required');
    if (!authorizedOrigin(request,env)) return no(403,'Origin is not allowed');
    if (!env.NUMERION_ROOMS || typeof env.NUMERION_REALTIME_SECRET !== 'string' || new TextEncoder().encode(env.NUMERION_REALTIME_SECRET).length < 32)
      return no(503,'Room service unavailable');
    const namespace = env.NUMERION_LOCAL === '1' ? env.NUMERION_ROOMS : env.NUMERION_ROOMS.jurisdiction('eu');
    const id = namespace.idFromName(match[1]);
    return namespace.get(id,{locationHint:'eeur'}).fetch(request);
  },
};

export class NumerionRoom {
  constructor(_state,env) { this.env = env; }

  async fetch(request) {
    const code = roomPath.exec(new URL(request.url).pathname)?.[1];
    if (!code || request.headers.get('Upgrade')?.toLowerCase() !== 'websocket') return no(404,'Unknown room');
    if (!this.room) this.room = createRealtimeRoom({code,secret:this.env.NUMERION_REALTIME_SECRET});
    const pair = new WebSocketPair();
    pair[1].accept();
    this.room.attach(pair[1]);
    return new Response(null,{status:101,webSocket:pair[0]});
  }
}
