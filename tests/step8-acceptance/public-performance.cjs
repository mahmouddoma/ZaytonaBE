// Bounded optimized-browser regression. Fixed local SQL-backed endpoints only.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
const {chromium}=require('node:module').createRequire(path.resolve(__dirname,'../step6-acceptance/package.json'))('playwright');
const output=process.env.STEP8_EVIDENCE_DIR;if(!output)throw Error('Use Invoke-Step8Performance.ps1');
const results=[];
(async()=>{const browser=await chromium.launch({channel:'chrome',headless:true});try{
 async function check(name,fn){try{await fn();results.push({name,result:'PASS'});console.log('PASS '+name);}catch(e){results.push({name,result:'FAIL',error:e.name});console.log('FAIL '+name+' '+e.name);}fs.writeFileSync(path.join(output,'public-performance-results.json'),JSON.stringify(results,null,2));}
 const context=await browser.newContext();await context.addInitScript(()=>{localStorage.setItem('zytonaa_language','ar');window.__csp=[];document.addEventListener('securitypolicyviolation',e=>window.__csp.push(e.violatedDirective));});
 const page=await context.newPage(),requests=[],errors=[];
 page.on('request',r=>{if(new URL(r.url()).pathname==='/api/live-edits')requests.push(r.url());});page.on('pageerror',e=>errors.push(e.name));
 await check('Public startup issues exactly five Live Editor requests',async()=>{
  await page.goto('http://localhost:4202/',{waitUntil:'networkidle'});await page.waitForTimeout(1500);
  assert.equal(requests.length,5);assert.ok(requests.every(u=>new URL(u).searchParams.get('lang')==='ar'));
 });
 await check('Language switch fetches five fresh localized snapshots',async()=>{
  await page.locator('button.tool-btn').filter({has:page.locator('.bi-translate')}).click();await page.waitForTimeout(1800);
  assert.equal(requests.length,10);assert.ok(requests.slice(5).every(u=>new URL(u).searchParams.get('lang')==='en'));assert.equal(await page.locator('html').getAttribute('lang'),'en');
 });
 await check('Deferred section reveals remain visible at each existing navigation target',async()=>{
  for(const section of ['home','about','products','news','contact']){
   await page.locator('#'+section).scrollIntoViewIfNeeded();await page.waitForTimeout(2000);
   const hidden=await page.locator('#'+section+' .gsap-reveal').evaluateAll(elements=>elements.filter(el=>el.getBoundingClientRect().top<innerHeight&&el.getBoundingClientRect().bottom>0&&Number(getComputedStyle(el).opacity)<0.99).length);
   assert.equal(hidden,0,section);
  }
  assert.deepEqual(errors,[]);assert.deepEqual(await page.evaluate(()=>window.__csp),[]);
 });
 await check('Reduced-motion content stays visible without activating dormant features',async()=>{
  const reduced=await browser.newContext({reducedMotion:'reduce',viewport:{width:390,height:844}});const mobile=await reduced.newPage();
  try{await mobile.goto('http://localhost:4202/',{waitUntil:'networkidle'});assert.equal(await mobile.locator('h1').isVisible(),true);assert.equal(await mobile.locator('canvas,video').count(),0);assert.equal(await mobile.locator('h1').evaluate(el=>getComputedStyle(el).animationName),'none');}finally{await reduced.close();}
 });
}finally{await browser.close();}process.exitCode=results.some(r=>r.result==='FAIL')?1:0;})().catch(e=>{console.error('Public performance regression failed '+e.name);process.exitCode=1;});
