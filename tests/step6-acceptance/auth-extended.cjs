// Synthetic fixtures; fixed localhost endpoints. Never point this suite at production.
const output=process.env.STEP6_EVIDENCE_DIR;
if(!output) throw Error('Run through scripts/Invoke-Step6Acceptance.ps1');
require('node:fs').mkdirSync(output,{recursive:true});
const fs=require('fs'),assert=require('node:assert/strict'),cp=require('child_process'),crypto=require('crypto');
const base='http://localhost:5002/api',results=[];
async function req(path,method='GET',body,token,cookie,version){const headers={'X-Zytonaa-Request':'1'};if(body)headers['Content-Type']='application/json';if(token)headers.Authorization='Bearer '+token;if(cookie)headers.Cookie=cookie;if(version)headers['X-Account-Version']=version;const r=await fetch(base+path,{method,headers,body:body?JSON.stringify(body):undefined});let data;try{data=await r.json()}catch{}return{status:r.status,data,cookie:r.headers.get('set-cookie')?.split(';')[0]}}
async function check(name,fn){try{await fn();results.push({name,result:'PASS'});console.log('PASS '+name)}catch(e){results.push({name,result:'FAIL',error:e.message});console.log('FAIL '+name+': '+e.message)}finally{fs.writeFileSync(output+'/auth-extended-results.json',JSON.stringify(results,null,2))}}
const login=()=>req('/auth/login','POST',{username:'step6-local-admin',password:process.env.STEP6_CURRENT_PASSWORD});
const sqlInstance='(localdb)'+String.fromCharCode(92)+'ZytonaaStep6Fresh';
(async()=>{
 let session=await login();assert.equal(session.status,200);const token=session.data.accessToken;
 await check('Ten rounds of eight concurrent SQL refresh requests',async()=>{for(let i=0;i<10;i++){let all=await Promise.all(Array.from({length:8},()=>req('/auth/refresh-token','POST',undefined,undefined,session.cookie)));assert.deepEqual(all.map(x=>x.status).sort(),[200,401,401,401,401,401,401,401]);session=all.find(x=>x.status===200)}});
 await check('JWT expired beyond configured clock skew rejected',async()=>{let [header,payload]=session.data.accessToken.split('.');let p=JSON.parse(Buffer.from(payload,'base64url'));p.exp=Math.floor(Date.now()/1000)-180;p.nbf=p.exp-60;payload=Buffer.from(JSON.stringify(p)).toString('base64url');const signature=crypto.createHmac('sha256',process.env.STEP6_SIGNING_KEY).update(header+'.'+payload).digest('base64url');assert.equal((await req('/auth/me','GET',undefined,header+'.'+payload+'.'+signature)).status,401)});
 await check('Tampered JWT rejected',async()=>{assert.equal((await req('/auth/me','GET',undefined,token.slice(0,-8)+'tampered')).status,401)});
 const keeper=await req('/admin/users','POST',{email:'step7-races@example.invalid',username:'step7-extended-'+crypto.randomBytes(6).toString('hex'),displayName:'Extended acceptance keeper',isActive:true,temporaryPassword:'Synthetic-'+crypto.randomBytes(16).toString('hex')},session.data.accessToken);assert.equal(keeper.status,201);
 try {
 const user=(await req('/auth/me','GET',undefined,session.data.accessToken)).data;
 const change={email:user.email,username:'step6-local-admin',displayName:user.displayName,isActive:false};
 await check('Disabled account rejects JWT refresh and login',async()=>{try{const account=await req('/admin/users/'+user.id,'GET',undefined,session.data.accessToken);assert.equal(account.status,200);assert.equal((await req('/admin/users/'+user.id,'PUT',change,session.data.accessToken,undefined,account.data.version)).status,200);assert.equal((await req('/auth/me','GET',undefined,session.data.accessToken)).status,401);assert.equal((await req('/auth/refresh-token','POST',undefined,undefined,session.cookie)).status,401);assert.equal((await login()).status,401)}finally{cp.execFileSync('sqlcmd',['-S',sqlInstance,'-E','-I','-b','-d','ZytonaaStep6Fresh_Acceptance_20261210','-Q',"UPDATE AdminUsers SET IsActive=1 WHERE Username='step6-local-admin'"])} });
 await check('Re-enabling account never revives revoked sessions',async()=>{assert.equal((await req('/auth/me','GET',undefined,session.data.accessToken)).status,401);assert.equal((await req('/auth/refresh-token','POST',undefined,undefined,session.cookie)).status,401)});
 } finally { const restored=await login();assert.equal(restored.status,200);const account=await req('/admin/users/'+keeper.data.id,'GET',undefined,restored.data.accessToken);assert.equal(account.status,200);assert.equal((await req('/admin/users/'+keeper.data.id,'DELETE',undefined,restored.data.accessToken,undefined,account.data.version)).status,204); }
 process.exitCode=results.some(x=>x.result==='FAIL')?1:0;
})().catch(e=>{console.log('HARNESS FAIL '+e.message);process.exitCode=1});
