// Wild poses are separate from canonical academy presence. Mirror Divočina's authored island.
const arrival = Object.freeze({x:-72,y:.15,z:-8.6,yaw:0});
const resetMs = 900;
const finite = pose => pose && ['x','y','z','yaw'].every(field => Number.isFinite(pose[field]));
const changed = result => Number(result?.meta?.changes || 0);
// Match AcademyWorld.WildFrontier.cs. The same predicate also controls relay peers.
const forest = Object.freeze({x:-122,z:-14,radius:16});
const basin = Object.freeze({x:-117,z:27,radius:17});
function frontierSpan(from, to, width) {
  const dx=to.x-from.x, dz=to.z-from.z, distance=Math.hypot(dx,dz);
  const ux=dx/distance, uz=dz/distance, start=from.radius-.95, end=distance-to.radius+.95;
  return {x:from.x+ux*start,z:from.z+uz*start,ux,uz,length:end-start,halfWidth:width*.5+.35};
}
const frontierSpans = Object.freeze([
  frontierSpan({x:-95.3,z:0,radius:8.5},forest,5.2),
  frontierSpan(forest,basin,5.8),
  frontierSpan({x:-72,z:30,radius:13},basin,5.4)
]);
function crossesFrontier(x,z,span) {
  const dx=x-span.x, dz=z-span.z;
  const along=dx*span.ux+dz*span.uz, across=dx*span.uz-dz*span.ux;
  return along>=0 && along<=span.length && Math.abs(across)<=span.halfWidth;
}
const inWildArea = ({x,z}) => Math.hypot(x+72,z) <= 14.1 || Math.hypot(x+95.3,z) <= 10
  || Math.hypot(x+72,z-30) <= 14.5
  || (x >= -88.5 && x <= -82 && Math.abs(z) <= 2.4)
  || (Math.abs(x+72) <= 2.55 && z >= 11.4 && z <= 18.3)
  || Math.hypot(x-forest.x,z-forest.z) <= forest.radius+1.5
  || Math.hypot(x-basin.x,z-basin.z) <= basin.radius+1.5
  || frontierSpans.some(span=>crossesFrontier(x,z,span));

export const wildArrivalPose = () => ({...arrival});
export const isValidWildPose = pose => !!finite(pose) && inWildArea(pose) && pose.y >= -12.2 && pose.y <= 2.1;

export function publicWildPose(wild) {
  if (!finite(wild)) return undefined;
  const {x,y,z,yaw} = wild;
  return {x,y,z,yaw};
}

export function updateWildPose(previous, pose, now, elapsed, realtime = false) {
  if (!finite(previous) || !pose) return previous;
  if (pose.reset === true && now-(previous.resetAt||0)>=resetMs) return {...arrival,resetAt:now};
  if (!isValidWildPose(pose)) return previous;
  const dt = Math.min(.75,Math.max(realtime ? .012 : .08,elapsed));
  const horizontalAllowance = realtime ? 12*dt : 8.2*dt+.48;
  const verticalAllowance = realtime ? 24*dt : 20*dt+.36;
  if (Math.hypot(pose.x-previous.x,pose.z-previous.z)>horizontalAllowance || Math.abs(pose.y-previous.y)>verticalAllowance) return previous;
  return {x:pose.x,y:pose.y,z:pose.z,yaw:(pose.yaw%360+360)%360,resetAt:previous.resetAt||0};
}

export async function changeWildLocation(path,db,code,playerId,now,fail) {
  if (path === 'wild/leave') {
    await db.prepare(`UPDATE unity_room_members SET presence_json=json_remove(presence_json,'$.wild'),last_seen=?
      WHERE room_code=? AND player_id=? AND json_type(presence_json,'$.wild')='object'`)
      .bind(now,code,playerId).run();
    return;
  }
  const result = await db.prepare(`UPDATE unity_room_members
    SET presence_json=json_set(presence_json,'$.wild',json(?)),last_seen=?
    WHERE room_code=? AND player_id=? AND json_type(presence_json,'$.wild') IS NOT 'object'
    AND NOT EXISTS (
      SELECT 1 FROM unity_battles WHERE room_code=? AND status IN ('challenge','active') AND ? IN (left_id,right_id)
    ) AND NOT EXISTS (
      SELECT 1 FROM unity_battles AS activity, json_each(activity.state_json,'$.players') AS enrolled
      WHERE activity.room_code=? AND activity.status IN ('arena_lobby','arena_running','race_lobby','race_running')
        AND json_extract(activity.state_json,'$.deadline')>? AND json_extract(enrolled.value,'$.id')=?
        AND COALESCE(json_extract(enrolled.value,'$.abandoned'),0)=0
        AND COALESCE(json_extract(enrolled.value,'$.finishedAt'),0)=0
    )`).bind(JSON.stringify({...arrival,resetAt:now}),now,code,playerId,code,playerId,code,now,playerId).run();
  if (changed(result)) return;
  const alreadyThere = await db.prepare(`SELECT 1 FROM unity_room_members WHERE room_code=? AND player_id=?
    AND json_type(presence_json,'$.wild')='object'`).bind(code,playerId).first();
  if (!alreadyThere) fail(409,'wild_player_busy','Pred vstupom do Divočiny ukonči preteky alebo zápas.');
}
