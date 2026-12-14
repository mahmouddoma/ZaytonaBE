// Synthetic fixtures; fixed localhost endpoints. Never point this suite at production.
const output=process.env.STEP6_EVIDENCE_DIR;
if(!output) throw Error('Run through scripts/Invoke-Step6Acceptance.ps1');
require('node:fs').mkdirSync(output,{recursive:true});
const fs = require('fs');
const assert = require('node:assert/strict');
const base = 'http://localhost:5002/api';
const results = [];
async function req(path, {method='GET', body, token, cookie, csrf=true, version}={}) {
  const headers = {};
  if(body) headers['Content-Type']='application/json';
  if(token) headers.Authorization='Bearer '+token;
  if(cookie) headers.Cookie=cookie;
  if(version) headers['X-Account-Version']=version;
  if(csrf) headers['X-Zytonaa-Request']='1';
  const r=await fetch(base+path,{method,headers,body:body?JSON.stringify(body):undefined});
  const text=await r.text(); let data;try{data=JSON.parse(text)}catch{}
  return {status:r.status,data,cookie:r.headers.get('set-cookie')?.split(';')[0]};
}
async function check(name,fn){try{await fn();results.push({name,result:'PASS'});console.log('PASS '+name)}catch(e){results.push({name,result:'FAIL',error:e.message});console.log('FAIL '+name+': '+e.message);throw e}finally{fs.writeFileSync(output+'/auth-acceptance-results.json',JSON.stringify(results,null,2))}}
(async()=>{
 const initial=process.env.STEP6_INITIAL_PASSWORD;
 const password='Step6-Changed!'+require('crypto').randomBytes(16).toString('hex');
 const next='Step6-Next!'+require('crypto').randomBytes(16).toString('hex');
 const login=p=>req('/auth/login',{method:'POST',body:{username:'step6-local-admin',password:p}});
 let setup,session,rotated,changed;
 await check('Anonymous protected route 401',async()=>assert.equal((await req('/auth/me')).status,401));
 await check('Invalid password 401',async()=>assert.equal((await login('incorrect')).status,401));
 await check('Initial provisioning requires password change',async()=>{setup=await login(initial);assert.equal(setup.status,200);assert.equal(setup.data.requiresPasswordChange,true);assert.ok(!setup.cookie)});
 await check('Setup JWT denied admin access with 403',async()=>assert.equal((await req('/auth/me',{token:setup.data.accessToken})).status,403));
 await check('Setup rejects short password',async()=>assert.equal((await req('/auth/change-initial-password',{method:'POST',token:setup.data.accessToken,body:{currentPassword:initial,newPassword:'short'}})).status,400));
 await check('Initial password change establishes SQL session',async()=>{session=await req('/auth/change-initial-password',{method:'POST',token:setup.data.accessToken,body:{currentPassword:initial,newPassword:password}});assert.equal(session.status,200);assert.ok(session.cookie);assert.equal(session.data.requiresPasswordChange,false)});
 await check('Setup JWT replay 401',async()=>assert.equal((await req('/auth/change-initial-password',{method:'POST',token:setup.data.accessToken,body:{currentPassword:initial,newPassword:password}})).status,401));
 await check('Authenticated identity from SQL',async()=>{const r=await req('/auth/me',{token:session.data.accessToken});assert.equal(r.status,200);assert.equal(r.data.email,'step6@example.invalid')});
 await check('Refresh without CSRF rejected',async()=>assert.equal((await req('/auth/refresh-token',{method:'POST',cookie:session.cookie,csrf:false})).status,401));
 await check('Eight concurrent refresh requests consume token exactly once',async()=>{const responses=await Promise.all(Array.from({length:8},()=>req('/auth/refresh-token',{method:'POST',cookie:session.cookie})));assert.deepEqual(responses.map(x=>x.status).sort(),[200,401,401,401,401,401,401,401]);rotated=responses.find(x=>x.status===200)});
 await check('Rotated JWT revoked immediately',async()=>assert.equal((await req('/auth/me',{token:session.data.accessToken})).status,401));
 await check('Refresh replay rejected',async()=>assert.equal((await req('/auth/refresh-token',{method:'POST',cookie:session.cookie})).status,401));
 await check('Replacement JWT accepted',async()=>assert.equal((await req('/auth/me',{token:rotated.data.accessToken})).status,200));
 await check('Wrong current password rejected',async()=>assert.equal((await req('/auth/change-password',{method:'POST',token:rotated.data.accessToken,body:{currentPassword:'incorrect',newPassword:next}})).status,401));
 await check('Regular password change succeeds',async()=>{changed=await req('/auth/change-password',{method:'POST',token:rotated.data.accessToken,body:{currentPassword:password,newPassword:next}});assert.equal(changed.status,200)});
 await check('Password change revokes prior JWT and refresh token',async()=>{assert.equal((await req('/auth/me',{token:rotated.data.accessToken})).status,401);assert.equal((await req('/auth/refresh-token',{method:'POST',cookie:rotated.cookie})).status,401)});
 await check('Old password rejected after change',async()=>assert.equal((await login(password)).status,401));
 await check('New password accepted',async()=>assert.equal((await login(next)).status,200));
 await check('Logout without CSRF rejected',async()=>assert.equal((await req('/auth/logout',{method:'POST',cookie:changed.cookie,csrf:false})).status,400));
 await check('Logout succeeds and revokes JWT and refresh',async()=>{assert.equal((await req('/auth/logout',{method:'POST',cookie:changed.cookie})).status,204);assert.equal((await req('/auth/me',{token:changed.data.accessToken})).status,401);assert.equal((await req('/auth/refresh-token',{method:'POST',cookie:changed.cookie})).status,401)});
 await check('OTP endpoints remain absent',async()=>{for(const path of ['/auth/request-otp','/auth/verify-otp'])assert.equal((await req(path,{method:'POST',body:{email:'step6@example.invalid',code:'123456'}})).status,404)});
 await check('Admin password reset revokes SQL sessions',async()=>{const active=await login(next);assert.equal(active.status,200);const user=active.data.user;const account=await req('/admin/users/'+user.id,{token:active.data.accessToken});assert.equal(account.status,200);assert.equal((await req('/admin/users/'+user.id,{method:'PUT',token:active.data.accessToken,version:account.data.version,body:{email:user.email,username:'step6-local-admin',displayName:user.displayName,isActive:true,temporaryPassword:initial}})).status,200);assert.equal((await req('/auth/me',{token:active.data.accessToken})).status,401);assert.equal((await req('/auth/refresh-token',{method:'POST',cookie:active.cookie})).status,401)});
 await check('Old setup JWT stays invalid after password reset',async()=>assert.equal((await req('/auth/change-initial-password',{method:'POST',token:setup.data.accessToken,body:{currentPassword:initial,newPassword:next}})).status,401));
 await check('Password reset requires setup again and recovers account',async()=>{const reset=await login(initial);assert.equal(reset.status,200);assert.equal(reset.data.requiresPasswordChange,true);assert.equal((await req('/auth/change-initial-password',{method:'POST',token:reset.data.accessToken,body:{currentPassword:initial,newPassword:next}})).status,200)});
 // Keep secrets only in child-process output consumed by DPAPI wrapper; never in results.
 process.stdout.write('STEP6_PASSWORD='+next+'\n');
})().catch(()=>process.exitCode=1);
