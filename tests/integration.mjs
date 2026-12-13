import assert from 'node:assert/strict'
import {createHmac,randomUUID} from 'node:crypto'
const origin=process.env.FENNEC_TEST_ORIGIN
const secret=process.env.Auth__Jwt__SecretKey
assert.ok(origin && secret,'test environment required')
assert.match(origin,/^http:\/\/127\.0\.0\.1:\d+$/)
const enc=x=>Buffer.from(JSON.stringify(x)).toString('base64url')
function token(sub,scope){
 const head=enc({alg:'HS256',typ:'JWT'})
 const body=enc({iss:process.env.Auth__Jwt__Issuer,aud:process.env.Auth__Jwt__Audience,sub,scope,exp:Math.floor(Date.now()/1000)+300})
 return head+'.'+body+'.'+createHmac('sha256',secret).update(head+'.'+body).digest('base64url')
}
async function call(path,{jwt,method='GET',body,status=200}={}){
 const response=await fetch(origin+'/api/fennec'+path,{method,headers:{...(jwt?{Authorization:'Bearer '+jwt}:{}),'Content-Type':'application/json'},...(body?{body:JSON.stringify(body)}:{})})
 assert.equal(response.status,status,method+' '+path+' '+await response.clone().text())
 return response.headers.get('content-type')?.includes('application/json')?response.json():null
}
const requester=token('synthetic-user-a','fennec.support.tickets.create fennec.support.tickets.view-own')
const other=token('synthetic-user-b','fennec.support.tickets.view-own')
const admin=token('synthetic-tech','fennec.support.tickets.view fennec.support.tickets.edit-status fennec.monitoring.targets.view')
await call('/tickets/mine',{status:401})
await call('/tickets',{jwt:requester,status:403})
await call('/monitoring/targets',{jwt:requester,status:403})
const body={subject:'Integration test ticket',description:'Synthetic evidence',system:'Dhole',operationId:randomUUID()}
const first=await call('/tickets',{jwt:requester,method:'POST',body})
assert.equal(first.created,true)
const retry=await call('/tickets',{jwt:requester,method:'POST',body})
assert.equal(retry.created,false);assert.equal(first.id,retry.id)
await call('/tickets',{jwt:requester,method:'POST',body:{...body,subject:'Changed payload'},status:409})
const mine=await call('/tickets/mine',{jwt:requester});assert.equal(mine.items.length,1);assert.equal(mine.items[0].id,first.id)
assert.equal((await call('/tickets/mine',{jwt:other})).items.length,0)
assert.equal((await call('/tickets',{jwt:admin})).items.length,1)
await call('/tickets/'+first.id+'/status',{jwt:requester,method:'PATCH',body:{status:'Assigned',revision:1},status:403})
await call('/tickets/'+first.id+'/status',{jwt:admin,method:'PATCH',body:{status:'Closed',revision:1},status:400})
const changed=await call('/tickets/'+first.id+'/status',{jwt:admin,method:'PATCH',body:{status:'Assigned',revision:1}})
assert.equal(changed.revision,2)
await call('/tickets/'+first.id+'/status',{jwt:admin,method:'PATCH',body:{status:'InProgress',revision:1},status:409})
assert.equal((await call('/monitoring/targets',{jwt:admin})).items.length,0)
console.log('Fennec API integration assertions passed.')
