// Mirror the authored bends in Unity's CloudRaceCourse.cs. The authoritative
// gate planes use the same Catmull–Rom sample and central-difference tangent.
export const previousRaceLayoutVersion = 36;
export const previousCanyonRaceLayoutVersion = 37;
export const raceLayoutVersion = 48;
export const canyonRaceLayoutVersion = 49;

const definitions = [
  { island: [72, .55, -102], radius: 36.5, width: 3.1, scale: 1.60, gates: [0, 4, 8, 12], bends: [
    [0,-10.5],[8,-10.5],[14,-8.5],[17,-4.5],[17.4,.5],[14.5,5.5],[9,7.5],[4,10.1],
    [-3,10.8],[-8,8.1],[-13,5.8],[-16.5,2],[-17,-3],[-14,-7.7],[-8,-10],[-4,-10.5],
  ] },
  { island: [183, .65, -81], radius: 48.5, width: 3.5, scale: 1.95, gates: [0, 4, 8, 12], bends: [
    [0,-10.5],[10,-10.5],[17,-9],[20,-4],[19,2],[14,5],[8,4],[4,6],
    [1,11],[-7,13],[-16,10],[-20,4],[-20,-4],[-16,-10],[-8,-11],[-4,-10.5],
  ] },
  { island: [-164, 1.05, -97], radius: 46.5, width: 3.05, scale: 2.00, gates: [0, 4, 8, 13], bends: [
    [0,-14],[-7,-14],[-13,-11],[-16,-7],[-17,-2],[-15,1.5],[-12,4],[-11,7.5],[-10,11],
    [-4,15],[4,16],[11,13],[15,7],[18,1],[15,-5],[9,-8],[6,-12],
  ] },
  { island: [-180, 1.1, 110], radius: 56, width: 3.4, scale: 1.85, layoutVersion: canyonRaceLayoutVersion,
    gates: [0, 5, 11, 18], bends: [
      [0,-17],[9,-17],[18,-16],[24,-12],[24,-4],[21,2],[16,3],[13,0],[9,2],[9,8],[15,14],[16,20],
      [10,24],[1,24],[-6,20],[-9,15],[-16,15],[-23,11],[-26,5],[-25,-3],[-21,-11],[-14,-15],[-7,-17],
    ] },
];

const obstacles = [
  { sampleIndex: 67, offset: .76, width: 1.05, length: .42, clearance: .36, travel: 0, period: 0, phase: 0, slowMs: 650 },
  { sampleIndex: 42, offset: 0, width: .65, length: .54, clearance: .50, travel: 1.35, period: 4.4, phase: .4, slowMs: 850 },
  { sampleIndex: 75, offset: 0, width: .72, length: .45, clearance: .53, travel: .95, period: 3.8, phase: 1.9, slowMs: 950 },
  { sampleIndex: 96, offset: 0, width: .78, length: .42, clearance: .46, travel: 1.55, period: 3.1, phase: 2.3, slowMs: 1050 },
];

function sample(bends, t) {
  const i = Math.floor(t), n = bends.length;
  const a = bends[(i - 1 + n) % n], b = bends[(i + n) % n];
  const c = bends[(i + 1 + n) % n], d = bends[(i + 2 + n) % n];
  const x = t - i, x2 = x * x, x3 = x2 * x;
  return b.map((v, k) => .5 * (2 * v + (c[k] - a[k]) * x + (2 * a[k] - 5 * v + 4 * c[k] - d[k]) * x2
    + (-a[k] + 3 * v - 3 * c[k] + d[k]) * x3));
}

function mark(island, bends, scale, t) {
  const [x, z] = sample(bends, t);
  const before = sample(bends, t - .015), after = sample(bends, t + .015);
  const dx = after[0] - before[0], dz = after[1] - before[1];
  const length = Math.hypot(dx, dz);
  return { x: island[0] + x * scale, y: island[1], z: island[2] + z * scale, dx: dx / length, dz: dz / length };
}

export function raceCourseSample(index, sampleIndex) {
  const { island, bends, scale } = definitions[index];
  return mark(island, bends, scale, sampleIndex / 7);
}

export const raceTracks = definitions.map(({ island, radius, width, gates, bends, scale = 1, layoutVersion = raceLayoutVersion }, index) => {
  const obstacle = obstacles[index];
  return {
    island, radius, width, layoutVersion,
    previousLayoutVersion: layoutVersion === canyonRaceLayoutVersion ? previousCanyonRaceLayoutVersion : previousRaceLayoutVersion,
    gates: gates.map(t => mark(island, bends, scale, t)),
    obstacle: { ...raceCourseSample(index, obstacle.sampleIndex), ...obstacle },
  };
});

export function raceObstacleCenter(obstacle, elapsedMs) {
  const travel = obstacle.period > 0
    ? obstacle.travel * Math.sin(elapsedMs * Math.PI * 2 / (obstacle.period * 1000) + obstacle.phase)
    : 0;
  const lateral = obstacle.offset + travel;
  return { x: obstacle.x + obstacle.dz * lateral, z: obstacle.z - obstacle.dx * lateral };
}

// Mirror RaceObstacle.Crossed: sweep the kart against the box at this race tick.
// A kart already in the box does not get hit repeatedly while steering clear.
export function raceObstacleCrossing(track, before, after, elapsedMs) {
  const obstacle = track.obstacle;
  const center = raceObstacleCenter(obstacle, elapsedMs);
  const project = position => {
    const x = position.x - center.x, z = position.z - center.z;
    return [x * obstacle.dz - z * obstacle.dx, x * obstacle.dx + z * obstacle.dz];
  };
  const from = project(before);
  if (Math.abs(from[0]) <= obstacle.width && Math.abs(from[1]) <= obstacle.length) return false;
  const to = project(after);
  let enter = 0, exit = 1;
  for (const [axis, extent] of [[0, obstacle.width], [1, obstacle.length]]) {
    const delta = to[axis] - from[axis];
    if (Math.abs(delta) < 1e-6) {
      if (Math.abs(from[axis]) > extent) return false;
      continue;
    }
    const a = (-extent - from[axis]) / delta, b = (extent - from[axis]) / delta;
    enter = Math.max(enter, Math.min(a, b));
    exit = Math.min(exit, Math.max(a, b));
    if (enter > exit) return false;
  }
  return before.y + (after.y - before.y) * enter - obstacle.y < obstacle.clearance;
}

export function raceGateSpawn(gate, grid = -1) {
  const sideways = grid < 0 ? 0 : (grid % 2 === 0 ? -1.5 : 1.5);
  const forward = .75 - (grid < 0 ? 0 : Math.floor(grid / 2) * 1.7);
  return { x: gate.x + gate.dx * forward + gate.dz * sideways, y: gate.y + .12,
    z: gate.z + gate.dz * forward - gate.dx * sideways,
    yaw: ((Math.atan2(gate.dx, gate.dz) * 180 / Math.PI) + 360) % 360 };
}

export function gateCrossing(track, index, before, after) {
  const gate = track.gates[index];
  const a = (before.x - gate.x) * gate.dx + (before.z - gate.z) * gate.dz;
  const b = (after.x - gate.x) * gate.dx + (after.z - gate.z) * gate.dz;
  if (a >= 0 || b < 0) return null;
  const fraction = -a / (b - a);
  const x = before.x + (after.x - before.x) * fraction - gate.x;
  const z = before.z + (after.z - before.z) * fraction - gate.z;
  const y = before.y + (after.y - before.y) * fraction - gate.y;
  return Math.abs(x * gate.dz - z * gate.dx) <= track.width + .08 && Math.abs(y) < 1.5 ? fraction : null;
}

export const raceItemBoxCount = 6;

// Three boxes on each of the two pickup gates, matching Unity's authored lanes.
export function raceItemBoxCrossing(track, gateIndex, before, after, fraction) {
  if (gateIndex !== 1 && gateIndex !== 2) return -1;
  const gate = track.gates[gateIndex];
  const x = before.x + (after.x - before.x) * fraction - gate.x;
  const z = before.z + (after.z - before.z) * fraction - gate.z;
  const lateral = x * gate.dz - z * gate.dx;
  const lane = Math.round(lateral / 1.4);
  return Math.abs(lane) <= 1 && Math.abs(lateral - lane * 1.4) <= .60 ? (gateIndex - 1) * 3 + lane + 1 : -1;
}
