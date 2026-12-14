// Fixed localhost and reserved synthetic accounts only. No target override.
const fs=require('node:fs'),assert=require('node:assert/strict'),crypto=require('node:crypto');
const {createRequire}=require('node:module');
const {chromium}=createRequire(require('node:path').resolve(__dirname,'../step6-acceptance/package.json'))('playwright');
const output=process.env.STEP7_EVIDENCE_DIR;if(!output||!process.env.STEP7_CURRENT_PASSWORD)throw Error('Use Invoke-Step7Security.ps1');
const base='http://localhost:5002/api',results=[];
async function request(path,method='GET',body,token,cookie,version){const headers={'X-Zytonaa-Request':'1'};if(body)headers['Content-Type']='application/json';if(token)headers.Authorization='Bearer '+token;if(cookie)headers.Cookie=cookie;if(version)headers['X-Account-Version']=version;const r=await fetch(base+path,{method,headers,body:body?JSON.stringify(body):undefined});let data;try{data=await r.json()}catch{}return{status:r.status,data,cookie:r.headers.get('set-cookie')?.split(';')[0]};}
const login=(username,password)=>request('/auth/login','POST',{username,password});
const refresh=s=>request('/auth/refresh-token','POST',undefined,undefined,s.cookie);
const me=s=>request('/auth/me','GET',undefined,s.data.accessToken);
async function accountVersion(id,token){const r=await request('/admin/users/'+id,'GET',undefined,token);assert.equal(r.status,200);return r.data.version;}
async function check(name,fn){try{await fn();results.push({name,result:'PASS'});console.log('PASS '+name)}catch(e){results.push({name,result:'FAIL',error:e.name});console.log('FAIL '+name+' ('+e.name+'): '+e.message)}finally{fs.writeFileSync(output+'/security-results.json',JSON.stringify(results,null,2));}}
(async()=>{
 const admin=await login('step6-local-admin',process.env.STEP7_CURRENT_PASSWORD);assert.equal(admin.status,200);
 const token=admin.data.accessToken,username='step7-'+crypto.randomBytes(6).toString('hex');
 const temporary='Synthetic-'+crypto.randomBytes(16).toString('hex');let password='Synthetic-'+crypto.randomBytes(16).toString('hex'),id;
 const change={email:'step7-races@example.invalid',username,displayName:'Step 7 synthetic race fixture',isActive:true};
 try{
  const existing=(await request('/admin/users','GET',undefined,token)).data.find(x=>x.email===change.email);
  if(existing){assert.equal(existing.username,null);id=existing.id;assert.equal((await request('/admin/users/'+id,'PUT',{...change,temporaryPassword:temporary},token,undefined,existing.version)).status,200);}
  else{const created=await request('/admin/users','POST',{...change,temporaryPassword:temporary},token);assert.equal(created.status,201);id=created.data.id;}
  let setup=await login(username,temporary),session;
  await check('Setup token cannot modify admin data',async()=>{
   const denied=await request('/admin/users/'+id,'PUT',{...change,displayName:'unauthorized-change'},setup.data.accessToken);
   assert.equal(denied.status,403);assert.equal((await request('/admin/users/'+id,'GET',undefined,token)).data.displayName,change.displayName);
  });
  session=await request('/auth/change-initial-password','POST',{currentPassword:temporary,newPassword:password},setup.data.accessToken);assert.equal(session.status,200);
  await check('SQL password hashes use the hardened PBKDF2 work factor',async()=>{
   const hash=require('node:child_process').execFileSync('sqlcmd',['-S','(localdb)\\ZytonaaStep6Fresh','-E','-I','-b','-d','ZytonaaStep6Fresh_Acceptance_20261210','-h','-1','-W','-Q',`SET NOCOUNT ON; SELECT PasswordHash FROM AdminUsers WHERE Id='${id}'`]).toString().trim();
   const bytes=Buffer.from(hash,'base64');assert.equal(bytes.readUInt32BE(1),2);assert.ok(bytes.readUInt32BE(5)>=220000);
  });
  await check('Concurrent HTTP refresh and logout cannot leave a live successor',async()=>{
   const [rotated,logout]=await Promise.all([refresh(session),request('/auth/logout','POST',undefined,undefined,session.cookie)]);
   assert.equal(logout.status,204);assert.ok([200,401].includes(rotated.status));assert.equal((await refresh(session)).status,401);
   if(rotated.status===200){assert.equal((await me(rotated)).status,401);assert.equal((await refresh(rotated)).status,401);}
  });
  session=await login(username,password);assert.equal(session.status,200);
  await check('Concurrent HTTP reset revokes every refresh successor',async()=>{
   const version=await accountVersion(id,token);
   const [rotated,reset]=await Promise.all([refresh(session),request('/admin/users/'+id,'PUT',{...change,temporaryPassword:temporary},token,undefined,version)]);
   assert.equal(reset.status,200);assert.ok([200,401].includes(rotated.status));assert.equal((await me(session)).status,401);
   if(rotated.status===200){assert.equal((await me(rotated)).status,401);assert.equal((await refresh(rotated)).status,401);}
  });
  setup=await login(username,temporary);session=await request('/auth/change-initial-password','POST',{currentPassword:temporary,newPassword:password},setup.data.accessToken);assert.equal(session.status,200);
  await check('Concurrent deactivation remains revoked after reactivation',async()=>{
   const version=await accountVersion(id,token);
   const [rotated,disabled]=await Promise.all([refresh(session),request('/admin/users/'+id,'PUT',{...change,isActive:false},token,undefined,version)]);
   assert.equal(disabled.status,200);assert.ok([200,401].includes(rotated.status));
   assert.equal((await request('/admin/users/'+id,'PUT',change,token,undefined,await accountVersion(id,token))).status,200);
   assert.equal((await me(session)).status,401);assert.equal((await refresh(session)).status,401);
   if(rotated.status===200){assert.equal((await me(rotated)).status,401);assert.equal((await refresh(rotated)).status,401);}
  });
  session=await login(username,password);assert.equal(session.status,200);
  await check('Concurrent password change revokes the old refresh lineage',async()=>{
   const next='Synthetic-'+crypto.randomBytes(16).toString('hex');
   const [rotated,changed]=await Promise.all([refresh(session),request('/auth/change-password','POST',{currentPassword:password,newPassword:next},session.data.accessToken)]);
   assert.ok([200,401].includes(rotated.status));assert.ok([200,401].includes(changed.status));
   const final=changed.status===200?changed:await request('/auth/change-password','POST',{currentPassword:password,newPassword:next},rotated.data.accessToken);
   assert.equal(final.status,200);password=next;
   assert.equal((await me(session)).status,401);assert.equal((await refresh(session)).status,401);
   if(rotated.status===200){assert.equal((await me(rotated)).status,401);assert.equal((await refresh(rotated)).status,401);}
   assert.equal((await me(final)).status,200);
  });
  await check('Anonymous and forged writes leave data unchanged',async()=>{
   for(const bearer of [undefined,'invalid.jwt.value'])assert.equal((await request('/admin/users/'+id,'PUT',{...change,displayName:'unauthorized-change'},bearer)).status,401);
   assert.equal((await request('/admin/users/'+id,'GET',undefined,token)).data.displayName,change.displayName);
  });
  await check('Upload followed by invalid JSON rolls back content and cleans the file',async()=>{
   const before=(await request('/admin/main-info','GET',undefined,token)).data;
   const count=()=>require('node:child_process').execFileSync('sqlcmd',['-S','(localdb)\\ZytonaaStep6Fresh','-E','-I','-b','-d','ZytonaaStep6Fresh_Acceptance_20261210','-h','-1','-W','-Q','SET NOCOUNT ON; SELECT COUNT(*) FROM MediaFiles']).toString().trim();
   const mediaBefore=count();
   const uploadRoot=require('node:path').resolve(__dirname,'../../.step6-local/wwwroot/uploads');
   const fileList=()=>fs.readdirSync(uploadRoot,{recursive:true}).filter(p=>fs.statSync(require('node:path').join(uploadRoot,p)).isFile()).sort();const filesBefore=fileList();
   const form=new FormData();form.set('CompanyNameAr','Step7 must roll back');form.set('AddressesJson','{');
   form.set('Logo',new Blob([Buffer.from('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR4nGNgaGD4DwAChAGA+gVWHQAAAABJRU5ErkJggg==','base64')],{type:'image/png'}),'valid.png');
   const r=await fetch(base+'/admin/main-info',{method:'PUT',headers:{Authorization:'Bearer '+token},body:form});assert.equal(r.status,400);
   assert.equal((await request('/admin/main-info','GET',undefined,token)).data.companyNameAr,before.companyNameAr);assert.equal(count(),mediaBefore);assert.deepEqual(fileList(),filesBefore);
  });
  for(const [name,filename,mime,bytes,kind] of [
   ['Old incomplete PNG fixture','bad.png','image/png',Buffer.from('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+jRZkAAAAASUVORK5CYII=','base64'),'Image'],
   ['Signature-only WebP','bad.webp','image/webp',Buffer.from('RIFF0000WEBP'),'Image'],
   ['Signature-only JPEG','bad.jpg','image/jpeg',Buffer.from([255,216,255,224]),'Image'],
   ['PDF without EOF','bad.pdf','application/pdf',Buffer.from('%PDF-1.4'),'Pdf'],
   ['PDF on an image upload','document.pdf','application/pdf',Buffer.from('%PDF-1.4\n%%EOF'),'Image'],
   ['PNG MIME mismatch','bad.png','image/jpeg',Buffer.from('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR4nGNgaGD4DwAChAGA+gVWHQAAAABJRU5ErkJggg==','base64'),'Image'],
   ['Executable extension','bad.html','text/html',Buffer.from('<script>alert(1)</script>'),'Image']]){
   await check(name+' rejected by real upload endpoint',async()=>{const form=new FormData();form.set('File',new Blob([bytes],{type:mime}),filename);form.set('Kind',kind);const r=await fetch(base+'/admin/media',{method:'POST',headers:{Authorization:'Bearer '+token},body:form});assert.equal(r.status,400);});
  }
  await check('Security headers cover API, unauthorized responses and liveness',async()=>{
   for(const path of ['/api/categories','/api/admin/users','/health/live','/health/ready']){const r=await fetch('http://localhost:5002'+path);assert.equal(r.headers.get('x-content-type-options'),'nosniff');assert.ok(r.headers.get('content-security-policy').includes("default-src 'none'"));assert.ok(r.headers.get('permissions-policy'));}
  });
  await check('CSP enforcement and cross-tab logout in real Chrome',async()=>{
   const browser=await chromium.launch({channel:'chrome',headless:true});
   try{
    const context=await browser.newContext();
    const signed=await context.request.post(base+'/auth/login',{data:{username,password}});assert.equal(signed.status(),200);const auth=await signed.json();
    await context.addInitScript(()=>{window.__csp=[];document.addEventListener('securitypolicyviolation',e=>window.__csp.push(e.violatedDirective));});
    const a=await context.newPage();await a.goto('http://localhost:4200/admin/login',{waitUntil:'networkidle'});
    await a.evaluate(auth=>{localStorage.setItem('auth_token',JSON.stringify(auth.accessToken));localStorage.setItem('auth_user',JSON.stringify(auth.user));localStorage.setItem('auth_role',JSON.stringify(auth.user.roleName));localStorage.setItem('auth_permissions',JSON.stringify(auth.user.permissions));},auth);
    await a.goto('http://localhost:4200/admin/overview',{waitUntil:'networkidle'});
    const b=await context.newPage();await b.goto('http://localhost:4200/admin/overview',{waitUntil:'networkidle'});
    const rotations=[];
    context.on('response',r=>{if(r.url()===base+'/auth/refresh-token')rotations.push(r.status());});
    await a.evaluate(()=>localStorage.setItem('auth_token',JSON.stringify('expired-synthetic-access')));
    await Promise.all([a.goto('http://localhost:4200/admin/overview',{waitUntil:'networkidle'}),b.goto('http://localhost:4200/admin/overview',{waitUntil:'networkidle'})]);
    assert.deepEqual(rotations,[]);
    assert.equal(await a.evaluate(()=>localStorage.getItem('auth_token')),null);
    assert.deepEqual(await a.evaluate(()=>window.__csp),[]);assert.deepEqual(await b.evaluate(()=>window.__csp),[]);
    await a.goto('http://localhost:4200/admin/login');await a.locator('#username').fill(username);await a.locator('#password').fill(password);await a.locator('.login-btn').click();await a.waitForURL('**/admin/overview');
    await b.goto('http://localhost:4200/admin/overview',{waitUntil:'networkidle'});await a.locator('.logout-btn').click();await b.waitForURL('**/admin/login');
    assert.equal(await b.evaluate(()=>localStorage.getItem('auth_token')),null);
   }finally{await browser.close();}
  });
  await check('Password login rate limiter rejects sustained failures',async()=>{
   let limited=false;for(let n=0;n<12;n++){const r=await login('step7-nonexistent','Synthetic-wrong-password');assert.ok([401,429].includes(r.status));if(r.status===429)limited=true;}assert.equal(limited,true);
  });
 }finally{if(id)assert.equal((await request('/admin/users/'+id,'DELETE',undefined,token,undefined,await accountVersion(id,token))).status,204);}
 process.exitCode=results.some(x=>x.result==='FAIL')?1:0;
})().catch(e=>{console.error('Security harness failed ('+e.name+')');process.exitCode=1});

