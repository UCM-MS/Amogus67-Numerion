// Mirror PulseArenaStage in AcademyWorld.PulseArena.cs. Only gameplay geometry is copied.
export const arenaLayoutVersion = 2;
export const arenaCenter = [115, .55, 88];
const [cx, floor, cz] = arenaCenter;
const halfWidth = 20, halfDepth = 18;
const maps = [
  [
    [0,0,5.8,2.3,2.5], [-10.5,-5.5,4.8,2.3,2.1], [10.5,5.5,4.8,2.3,2.1],
    [-9,5.8,2.1,4.2,2.25], [9,-5.8,2.1,4.2,2.25], [-15,0,2.5,3.5,1.2], [15,0,2.5,3.5,1.2],
  ],
  [
    [-7.8,-7,4.6,2.4,2.2], [7.8,7,4.6,2.4,2.2], [0,-3,2.3,4,2.45], [0,6,2.3,3.2,2.45],
    [-13,3,2.2,5,2.1], [13,-3,2.2,5,2.1], [-5,2.5,2.7,2.4,1.25], [5,-2.5,2.7,2.4,1.25],
  ],
  [
    [-10,-6,2.3,4.5,2.3], [10,6,2.3,4.5,2.3], [-5.5,6,5,2.2,2.1], [5.5,-6,5,2.2,2.1],
    [0,0,4,3,2.6], [-13,7.8,3,2,1.3], [13,-7.8,3,2,1.3], [-8.5,0,2,2,1.25], [8.5,0,2,2,1.25],
  ],
];
export const arenaMapCount = maps.length;
export const arenaWeapons = Object.freeze([
  {capacity:5,damage:1,cadence:290,reload:1120,range:38},
  {capacity:8,damage:1,cadence:190,reload:1400,range:26},
  {capacity:3,damage:2,cadence:600,reload:1580,range:40},
  {capacity:6,damage:1,cadence:265,reload:880,range:34},
  {capacity:4,damage:2,cadence:480,reload:1650,range:18},
].map(weapon => Object.freeze(weapon)));

const boxesByMap = maps.map(covers => covers.map(([x,z,w,d,h]) =>
  [[cx + x - w/2,floor,cz + z - d/2],[cx + x + w/2,floor + h,cz + z + d/2]]));
const boundary = [
  [[cx - 20.48,floor,cz - 18.48],[cx - 20,floor + 2.25,cz + 18.48]],
  [[cx + 20,floor,cz - 18.48],[cx + 20.48,floor + 2.25,cz + 18.48]],
  [[cx - 20,floor,cz - 18.48],[cx + 20,floor + 2.25,cz - 18]],
  [[cx - 20,floor,cz + 18],[cx + 20,floor + 2.25,cz + 18.48]],
  [[cx - 20.5,floor - .64,cz - 18.5],[cx + 20.5,floor,cz + 18.5]],
];
const sceneryByMap = boxesByMap.map(boxes => [...boxes,...boundary]);
const spawnOffsets = [[0,-13.3],[-15.5,12.3],[15.5,12.3],[0,13.3]];
const teamSpawnOffsets = [[-8,-14],[-8,14],[8,-14],[8,14]];
const rad = Math.PI / 180;
const addRay = (p, d, distance) => p.map((component, i) => component + d[i] * distance);

export function arenaSpawn(slot, teamMode = false) {
  const [x,z] = (teamMode ? teamSpawnOffsets : spawnOffsets)[slot];
  return { x: cx+x, y: floor+.12, z: cz+z, yaw: (Math.atan2(-x,-z)/rad+360)%360, pitch: 0 };
}

export function legalArenaPosition({x,y,z}) {
  return Math.abs(x-cx) <= halfWidth-.19 && Math.abs(z-cz) <= halfDepth-.19 && y >= floor-.08 && y <= floor+1.43;
}

function rayBox(origin, direction, [min,max], maximum, margin = 0) {
  let near = 0, far = maximum;
  for (let i = 0; i < 3; i++) {
    const padding = i === 1 ? 0 : margin;
    const a = min[i] - padding - origin[i], b = max[i] + padding - origin[i];
    if (Math.abs(direction[i]) < 1e-9) {
      if (a > 0 || b < 0) return maximum;
      continue;
    }
    const first = a / direction[i], second = b / direction[i];
    near = Math.max(near, Math.min(first, second));
    far = Math.min(far, Math.max(first, second));
    if (near > far) return maximum;
  }
  return near;
}

export function clearArenaWalk(from, to, map = 0) {
  const origin = [from.x,from.y+.14,from.z];
  const delta = [to.x-from.x,to.y-from.y,to.z-from.z];
  const length = Math.hypot(...delta);
  const direction = length > 1e-8 ? delta.map(v => v/length) : [0,0,0];
  return boxesByMap[map].every(box => rayBox(origin, direction, box, length + 1e-5, .24) > length);
}

function obstacleDistance(origin, direction, limit, map) {
  return sceneryByMap[map].reduce((closest, box) => rayBox(origin, direction, box, closest), limit);
}

function bodyDistance(origin, direction, player, maximum) {
  let nearest = maximum;
  for (const height of [.58,.96,1.34]) {
    const offset = [player.x-origin[0],player.y+height-origin[1],player.z-origin[2]];
    const along = offset.reduce((dot, v, i) => dot + v * direction[i], 0);
    const distanceSquared = offset.reduce((sum, v) => sum+v*v, 0) - along*along;
    if (along < 0 || distanceSquared > .43*.43) continue;
    nearest = Math.min(nearest, Math.max(0, along-Math.sqrt(.43*.43-distanceSquared)));
  }
  return nearest;
}

export function traceArenaPulse(shooter, candidates, map = 0, range = arenaWeapons[0].range) {
  const yaw = shooter.yaw*rad, pitch = shooter.pitch*rad;
  const direction = [Math.sin(yaw)*Math.cos(pitch),-Math.sin(pitch),Math.cos(yaw)*Math.cos(pitch)];
  const origin = [shooter.x,shooter.y+1.42,shooter.z];
  let distance = obstacleDistance(origin,direction,range,map), target = null;
  for (const candidate of candidates) {
    const hit = bodyDistance(origin,direction,candidate,distance);
    if (hit < distance) { distance = hit; target = candidate; }
  }
  let impact = addRay(origin,direction,distance);
  const muzzle = [shooter.x+Math.cos(yaw)*.35,shooter.y+1.16,shooter.z-Math.sin(yaw)*.35];
  const delta = impact.map((v,i) => v-muzzle[i]);
  const length = Math.hypot(...delta);
  if (length > 1e-8) {
    const muzzleDirection = delta.map(v => v/length);
    const clear = obstacleDistance(muzzle,muzzleDirection,length,map);
    if (clear + 1e-5 < length) {
      impact = addRay(muzzle,muzzleDirection,clear);
      target = null;
    }
  }
  return {target,impact};
}
