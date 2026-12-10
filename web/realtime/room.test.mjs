import assert from 'node:assert/strict';
import test from 'node:test';
import {setTimeout as wait} from 'node:timers/promises';
import {arenaSpawn} from '../worker/unity-arena-layout.mjs';
import {raceGateSpawn, raceTracks} from '../worker/unity-race-tracks.mjs';
import {wildArrivalPose} from '../worker/unity-wild.mjs';
import {createRealtimeRoom, SNAPSHOT_HZ} from './room.mjs';
import {signRealtimeTicket, REALTIME_TICKET_LIFETIME_MS} from './ticket.mjs';

const secret = 'local-room-relay-test-secret-with-32-bytes';
const code = 'AB234Z';
const initialTime = 1_800_000_000_000;

class TestSocket extends EventTarget {
  readyState = 1;
  received = [];
  send(frame) { this.received.push(JSON.parse(frame)); }
  close(status) {
    if (this.readyState !== 1) return;
    this.readyState = 3;
    this.status = status;
    this.dispatchEvent(new Event('close'));
  }
  deliver(message) {
    this.dispatchEvent(new MessageEvent('message',{data:JSON.stringify(message)}));
  }
}

async function waitFor(condition) {
  for (let attempt = 0; attempt < 100; attempt++) {
    const result = condition();
    if (result) return result;
    await wait(5);
  }
  assert.fail('Expected relay event did not arrive');
}

function setup() {
  let now = initialTime;
  const sockets = [];
  const room = createRealtimeRoom({code,secret,clock:() => now});
  const open = () => {
    const socket = new TestSocket();
    sockets.push(socket);
    room.attach(socket);
    return socket;
  };
  const advance = (ms = 45) => { now += ms; };
  const ticket = (scope,playerId,overrides = {}) => signRealtimeTicket(secret,{
    code,playerId,name:'Test',...scope,anchor:{...scope.anchor,poseAt:now},...overrides,
  },now);
  const connect = async (scope,playerId) => {
    const socket = open();
    socket.deliver({type:'hello',ticket:await ticket(scope,playerId)});
    const welcome = await waitFor(() => socket.received.find(frame => frame.type === 'welcome'));
    assert.equal(welcome.mode,scope.mode);
    assert.equal(welcome.activityId,scope.activityId);
    assert.equal(welcome.epoch,scope.epoch);
    assert.equal(welcome.sequence,0);
    assert.equal(welcome.expiresAt,now + REALTIME_TICKET_LIFETIME_MS);
    return socket;
  };
  const close = () => { for (const socket of sockets) socket.close(); };
  return { open, advance, ticket, connect, close };
}

test('only same room, mode and activity receive validated poses across all four regions',async () => {
  assert.equal(SNAPSHOT_HZ,60);
  const fixture = setup();
  try {
    const track = raceTracks[0];
    const arenaId = crypto.randomUUID();
    const scopes = [
      {mode:'academy',activityId:'',map:0,epoch:0,anchor:{x:0,y:.15,z:12,yaw:0}},
      {mode:'wild',activityId:'',map:0,epoch:0,anchor:wildArrivalPose()},
      {mode:'race',activityId:crypto.randomUUID(),map:0,epoch:2,anchor:raceGateSpawn(track.gates[0])},
      {mode:'arena',activityId:arenaId,map:0,epoch:3,anchor:arenaSpawn(0)},
      {mode:'arena',activityId:crypto.randomUUID(),map:0,epoch:4,anchor:arenaSpawn(0)},
      {mode:'arena',activityId:arenaId,map:1,epoch:3,anchor:arenaSpawn(0)},
    ];
    const pairs = [];
    for (const scope of scopes) {
      const senderId = crypto.randomUUID();
      const sender = await fixture.connect(scope,senderId);
      const peer = await fixture.connect(scope,crypto.randomUUID());
      pairs.push({scope,senderId,sender,peer});
    }
    for (const {scope,senderId,sender,peer} of pairs) {
      fixture.advance();
      const pose = {...scope.anchor,x:scope.anchor.x+.2};
      sender.deliver({type:'pose',sequence:1,...pose,epoch:999});
      const snapshot = await waitFor(() => peer.received.find(frame => frame.type === 'snapshot'
        && frame.players.some(p => p.id === senderId && p.x === pose.x)));
      const player = snapshot.players.find(p => p.id === senderId);
      assert.equal(snapshot.mode,scope.mode);
      assert.equal(snapshot.activityId,scope.activityId);
      assert.equal(snapshot.players.length,2);
      assert.equal(player.epoch,scope.epoch,'epoch comes from the signed ticket');
      assert.equal(player.poseAt,snapshot.serverTime);
      assert.ok(!Object.hasOwn(player,'name') && !Object.hasOwn(player,'ticket'));
      for (const other of pairs.filter(candidate => candidate.peer !== peer))
        assert.ok(!other.peer.received.some(frame => frame.players?.some(p => p.id === senderId)),
          'unrelated channels cannot observe this actor');

      fixture.advance();
      sender.deliver({type:'pose',sequence:1,...pose,x:pose.x+.1});
      sender.deliver({type:'pose',sequence:2,...pose,x:pose.x+45});
      sender.deliver({type:'command',action:'start'});
      await wait(22);
      assert.equal(peer.received.filter(frame => frame.players?.some(p => p.id === senderId && p.poseAt > player.poseAt)).length,0,
        'replayed, invalid and command frames cannot change a pose');
    }
  } finally { fixture.close(); }
});

test('short tickets renew only their own exact scope and expire or reject replay',async () => {
  const fixture = setup();
  try {
    const scope = {mode:'academy',activityId:'',map:0,epoch:0,anchor:{x:0,y:.15,z:12,yaw:0}};
    const player = crypto.randomUUID();
    const socket = fixture.open();
    const first = await fixture.ticket(scope,player);
    socket.deliver({type:'hello',ticket:first});
    await waitFor(() => socket.received.find(frame => frame.type === 'welcome'));
    const replay = fixture.open();
    replay.deliver({type:'hello',ticket:first});
    await waitFor(() => replay.status);
    assert.equal(replay.status,1008);
    assert.equal(socket.readyState,1);

    fixture.advance(8000);
    socket.deliver({type:'renew',ticket:await fixture.ticket(scope,player)});
    const renewed = await waitFor(() => socket.received.find(frame => frame.type === 'renewed'));
    assert.equal(renewed.expiresAt,initialTime + 8000 + REALTIME_TICKET_LIFETIME_MS);
    fixture.advance(8500);
    socket.deliver({type:'ping'});
    await waitFor(() => socket.received.find(frame => frame.type === 'pong'));
    assert.equal(socket.readyState,1);

    const otherPlayer = crypto.randomUUID();
    const other = await fixture.connect(scope,otherPlayer);
    fixture.advance(10);
    other.deliver({type:'renew',ticket:await fixture.ticket({ ...scope,mode:'wild',anchor:wildArrivalPose() },otherPlayer)});
    await waitFor(() => other.status);
    assert.equal(other.status,1008,'changing activity requires opening a fresh socket');

    fixture.advance(7000);
    socket.deliver({type:'ping'});
    assert.equal(socket.status,1008,'socket cannot continue after the renewed lease ends');
    const wrongRoom = fixture.open();
    wrongRoom.deliver({type:'hello',ticket:await fixture.ticket(scope,player,{code:'CD234Z'})});
    await waitFor(() => wrongRoom.status);
    assert.equal(wrongRoom.status,1008);
  } finally { fixture.close(); }
});
