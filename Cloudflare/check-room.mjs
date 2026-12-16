import assert from "node:assert/strict";
const origin="https://clubhub-gamehub.merku.workers.dev";
const {code}=await (await fetch(origin+"/api/rooms",{method:"POST",headers:{origin}})).json();
assert.match(code,/^\d{4}$/);
function next(w,type){
 return new Promise((ok,fail)=>{
 const t=setTimeout(()=>fail(Error(type+' timeout')),5000);
 function listen(e){const data=JSON.parse(e.data);if(data.type===type){clearTimeout(t);w.removeEventListener("message",listen);ok(data)}}
 w.addEventListener("message",listen);
 });
}
async function connect(){
 const w=new WebSocket(origin.replace("https","wss")+"/api/rooms/"+code+"/socket",{headers:{origin}});
 const welcome=await next(w,'welcome');assert(welcome.avatarV1);return w;
}
const a=await connect(), b=await connect();
const pose={type:'pose',scene:'NeonLanes',label:'QUEST_TEST',x:0,y:1.55,z:0,pitch:1,roll:2,yaw:25,look:"00000000000001",left:[0,1,0,0,0,0],right:[1,1,0,0,0,0],prop:[1,1,1,0,0,0,0,0,0,0,1],best:[1,0,3,7,10]};
async function relay(a,b,p){
 const wait=next(b,"pose");a.send(JSON.stringify(p));return (await wait).pose;
}
const r=await relay(a,b,pose);
for(const k of ['scene','label','look','left','right','prop','best'])assert.deepEqual(r[k],pose[k]);
console.log("name, look, controllers, grab and lane bests PASS");
let denied=await relay(b,a,{...pose,label:'<bad>',right:[21,1,0,0,0,0]});
assert(!denied.prop && !denied.label && !denied.right);
await new Promise(r=>setTimeout(r,90));
pose.prop[10]=0;pose.prop[9]=7;
assert.deepEqual((await relay(a,b,pose)).prop,pose.prop);
console.log("conflicting grab rejected, validation and release PASS");
assert.equal((await relay(b,a,{type:'pose',scene:'ClubCenter',x:0,y:1,z:0,yaw:10})).scene,'ClubCenter');
await new Promise(r=>setTimeout(r,90));
assert.equal((await relay(a,b,{...pose,scene:'CoralCove'})).scene,'CoralCove');
await new Promise(r=>setTimeout(r,90));
assert.deepEqual((await relay(a,b,{...pose,scene:'ShootingRange',best:[42]})).best,[42]);
console.log("legacy pose and map changes PASS");
const left=next(a,'left');b.close();assert.equal((await left).count,1);a.close();
console.log('disconnect PASS');process.exit(0);
