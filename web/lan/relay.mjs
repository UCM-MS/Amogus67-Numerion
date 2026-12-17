import { networkInterfaces } from 'node:os';
import { WebSocketServer } from 'ws';
import { createRealtimeRoom } from '../realtime/room.mjs';

export function classroomAddresses() {
  const devices = Object.entries(networkInterfaces()).flatMap(([name,entries]) =>
    (entries ?? []).filter(entry => entry.family === 'IPv4' && !entry.internal &&
      /^(10\.|192\.168\.|172\.(1[6-9]|2\d|3[01])\.)/.test(entry.address))
      .map(entry => ({name, address:entry.address})));
  const priority = ({name}) => /wi-?fi|wireless|wlan/i.test(name) ? 0 :
    /virtual|veth|vethernet|docker|vpn|vmware|wsl/i.test(name) ? 2 : 1;
  return devices.sort((left,right)=>priority(left)-priority(right));
}

export function attachLanRelay(server, secret, acceptsHost) {
  const rooms = new Map();
  const websocket = new WebSocketServer({ noServer: true, maxPayload: 2048, perMessageDeflate: false });
  server.on('upgrade', (request, socket, head) => {
    const match = /^\/v1\/rooms\/([A-Z2-9]{6})$/.exec(request.url || '');
    const origin = request.headers.origin;
    if (!match || !acceptsHost(request.headers.host) || (origin && origin !== 'http://' + request.headers.host) ||
        websocket.clients.size >= 256) {
      socket.end('HTTP/1.1 403 Forbidden\r\nConnection: close\r\n\r\n');
      return;
    }
    websocket.handleUpgrade(request, socket, head, client => {
      const code = match[1];
      let entry = rooms.get(code);
      if (!entry) {
        entry = { room: createRealtimeRoom({ code, secret }), clients: 0, cleanup: null };
        rooms.set(code, entry);
      }
      clearTimeout(entry.cleanup);
      entry.clients++;
      entry.room.attach(client);
      client.once('close', () => {
        if (--entry.clients === 0) entry.cleanup = setTimeout(() => rooms.delete(code), 22000).unref();
      });
    });
  });
  return () => {
    for (const socket of websocket.clients) socket.terminate();
    for (const entry of rooms.values()) clearTimeout(entry.cleanup);
    rooms.clear();
    websocket.close();
  };
}
