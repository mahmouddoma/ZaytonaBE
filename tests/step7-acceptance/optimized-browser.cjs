const fs=require('node:fs'),assert=require('node:assert/strict');
const {chromium}=require('node:module').createRequire(require('node:path').resolve(__dirname,'../step6-acceptance/package.json'))('playwright');
const output=process.env.STEP7_EVIDENCE_DIR;if(!output||!process.env.STEP7_CURRENT_PASSWORD)throw Error('Use Invoke-Step7Security.ps1 -Suite Optimized');
const results=[];
(async()=>{
 const browser=await chromium.launch({channel:'chrome',headless:true});
 try{
  const context=await browser.newContext();
  await context.addInitScript(()=>{window.__csp=[];document.addEventListener('securitypolicyviolation',e=>window.__csp.push({directive:e.violatedDirective,disposition:e.disposition}));});
  const page=await context.newPage();
  async function check(name,fn){try{await fn();results.push({name,result:'PASS'});console.log('PASS '+name)}catch(e){results.push({name,result:'FAIL',error:e.name});console.log('FAIL '+name+' ('+e.name+')')}finally{fs.writeFileSync(output+'/optimized-browser-results.json',JSON.stringify(results,null,2));}}
  for(const lang of ['ar','en'])for(const route of ['/','/about','/products','/news','/contact'])await check('Optimized '+lang+' '+route+' loads under CSP',async()=>{
   await page.goto('http://localhost:4202/admin/login',{waitUntil:'networkidle'});
   await page.evaluate(lang=>localStorage.setItem('zytonaa_language',lang),lang);
   const response=await page.goto('http://localhost:4202'+route,{waitUntil:'networkidle'});assert.equal(response.status(),200);
   assert.ok(await page.locator('app-root').innerText());assert.deepEqual(await page.evaluate(()=>window.__csp),[]);
   assert.equal(await page.locator('html').getAttribute('lang'),lang);
  });
  await check('Optimized login and Bootstrap navigation work under enforced CSP',async()=>{
   await page.goto('http://localhost:4202/admin/login',{waitUntil:'networkidle'});
   await page.locator('input[name=username]').fill('step6-local-admin');await page.locator('input[name=password]').fill(process.env.STEP7_CURRENT_PASSWORD);
   await page.locator('button[type=submit]').click();await page.waitForURL('**/admin/overview');assert.deepEqual(await page.evaluate(()=>window.__csp),[]);
  });
  await check('Optimized Live Editor permits its same-origin preview',async()=>{
   await page.goto('http://localhost:4202/admin/live-editor',{waitUntil:'networkidle'});
   const frame=page.locator('iframe');await frame.waitFor();assert.equal(await frame.evaluate(f=>!!f.contentDocument?.querySelector('app-root')),true);
   assert.deepEqual(await page.evaluate(()=>window.__csp),[]);
  });
  await check('Optimized fonts and animated content work under CSP',async()=>{
   await page.goto('http://localhost:4202/',{waitUntil:'networkidle'});
   await page.evaluate(()=>document.fonts.ready);assert.equal(await page.evaluate(()=>document.fonts.check('16px Tajawal')),true);
   assert.equal(await page.locator('h1').first().isVisible(),true);assert.deepEqual(await page.evaluate(()=>window.__csp),[]);
  });
  await check('Optimized PDF modal embeds exact public upload bytes under CSP',async()=>{
   const token=await page.evaluate(()=>JSON.parse(localStorage.getItem('auth_token')));
   const objects=['<</Type/Catalog/Pages 2 0 R>>','<</Type/Pages/Kids[3 0 R]/Count 1>>','<</Type/Page/Parent 2 0 R/MediaBox[0 0 200 200]/Contents 4 0 R>>','<</Length 0>>\nstream\n\nendstream'];
   let text='%PDF-1.4\n',offsets=[0];for(let n=0;n<objects.length;n++){offsets.push(Buffer.byteLength(text));text+=`${n+1} 0 obj\n${objects[n]}\nendobj\n`;}
   const start=Buffer.byteLength(text);text+='xref\n0 5\n0000000000 65535 f \n'+offsets.slice(1).map(n=>String(n).padStart(10,'0')+' 00000 n \n').join('')+`trailer\n<</Size 5/Root 1 0 R>>\nstartxref\n${start}\n%%EOF\n`;
   const pdf=Buffer.from(text),api='http://localhost:5002';let id;
   try{
    const r=await context.request.post(api+'/api/admin/pdfs',{headers:{Authorization:'Bearer '+token},multipart:{NameAr:'Step7 CSP PDF',NameEn:'Step7 CSP PDF',File:{name:'step7-csp.pdf',mimeType:'application/pdf',buffer:pdf}}});assert.equal(r.status(),201);const item=await r.json();id=item.id;
    await page.goto('http://localhost:4202/about',{waitUntil:'networkidle'});
    const loaded=page.waitForResponse(r=>r.url()===api+item.fileUrl&&r.status()===200);
    await page.locator('.brochure-card').filter({hasText:'Step7 CSP PDF'}).click();await loaded;
    await page.locator('#pdfModal iframe').waitFor({state:'visible'});
    assert.deepEqual(await (await context.request.get(api+item.fileUrl)).body(),pdf);
    assert.deepEqual(await page.evaluate(()=>window.__csp),[]);
   }finally{if(id)assert.equal((await context.request.delete(api+'/api/admin/pdfs/'+id,{headers:{Authorization:'Bearer '+token}})).status(),204);}
  });
  await check('Inline script injection is blocked by enforced CSP',async()=>{
   await page.goto('http://localhost:4202/__step7_csp_probe',{waitUntil:'networkidle'});
   assert.notEqual(await page.evaluate(()=>window.__injected),true);
   assert.equal(await page.evaluate(()=>window.__csp.some(e=>e.directive==='script-src-elem'&&e.disposition==='enforce')),true);
  });
 }finally{await browser.close();}
 process.exitCode=results.some(x=>x.result==='FAIL')?1:0;
})().catch(e=>{console.error('Optimized browser harness failed ('+e.name+')');process.exitCode=1});
