// Synthetic fixtures; fixed localhost endpoints. Never point this suite at production.
const output=process.env.STEP6_EVIDENCE_DIR;
if(!output) throw Error('Run through scripts/Invoke-Step6Acceptance.ps1');
require('node:fs').mkdirSync(output,{recursive:true});
const fs=require('fs'), assert=require('node:assert/strict'), cp=require('child_process');
const {chromium}=require('playwright');
const root='http://localhost:4200', api='http://localhost:5002/api';
const results=[], saved={};
const png=Buffer.from('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR4nGNgaGD4DwAChAGA+gVWHQAAAABJRU5ErkJggg==','base64');
const pdf=Buffer.from('%PDF-1.4\n1 0 obj<</Type/Catalog/Pages 2 0 R>>endobj\n2 0 obj<</Type/Pages/Count 0/Kids[]>>endobj\ntrailer<</Root 1 0 R>>\n%%EOF');
let browser,page,context;
async function check(name,fn){try{await fn();results.push({name,result:'PASS'});console.log('PASS '+name)}catch(e){results.push({name,result:'FAIL',error:e.message});console.log('FAIL '+name+': '+e.message);await page.screenshot({path:output+'/failure-'+results.length+'.png'}).catch(()=>{})}finally{fs.writeFileSync(output+'/browser-acceptance-results.json',JSON.stringify(results,null,2))}}
const navigate=path=>page.goto(root+path,{waitUntil:'networkidle'});
async function search(name){const input=page.locator('app-admin-list-controls input[type=search]');if(await input.count()){const response=page.waitForResponse(r=>new URL(r.url()).searchParams.get('search')===name);await input.fill(name);await response;}}
async function write(method,path,action){const pending=page.waitForResponse(r=>r.url().includes('/api'+path)&&(method==='UPSERT'?['POST','PUT'].includes(r.request().method()):r.request().method()===method),{timeout:15000});await action();const r=await pending;assert.ok(r.ok(),method+' '+path+' status '+r.status()+' '+(await r.text()).slice(0,120));return r.status()===204?null:r.json()}
async function fill(fields){for(const [key,value]of Object.entries(fields))await page.locator('[name="'+key+'"]').fill(value)}
async function publicJson(path){return page.evaluate(async url=>{const r=await fetch(url);if(!r.ok)throw Error('HTTP '+r.status);return r.json()},api+path)}
async function create(kind,fields,file){await navigate('/admin/'+kind);await page.locator('.add-btn').click();await fill(fields);if(file)await page.locator('input[type=file]').setInputFiles(file);const item=await write('POST','/admin/'+kind,()=>page.locator('.save-btn').click());await page.locator('.modal-overlay').waitFor({state:'hidden'});return item}
async function update(kind,id,fields,toggle){await navigate('/admin/'+kind);await search(fields.lookup.replace('اختبار ',''));const row=page.locator('.category-card,.product-card,.news-card,.pdf-card').filter({hasText:fields.lookup.replace('اختبار ','')});await row.locator('.edit-btn').click();await fill(fields.values||{});if(toggle)await page.locator('[name="'+toggle+'"]').uncheck();return write('PUT','/admin/'+kind+'/'+id,()=>page.locator('.save-btn').click())}
(async()=>{
 browser=await chromium.launch({channel:'chrome',headless:true});context=await browser.newContext({viewport:{width:1440,height:1000}});page=await context.newPage();page.setDefaultTimeout(12000);
 page.on('dialog',d=>d.accept());
 await check('Anonymous admin guard and native login validation',async()=>{await navigate('/admin/products');assert.ok(page.url().includes('/admin/login'));await page.locator('button[type=submit]').click();assert.equal(await page.locator('#username').evaluate(e=>e.validity.valueMissing),true)});
 await check('Browser signs in through real SQL API',async()=>{await fill({username:'step6-local-admin',password:process.env.STEP6_CURRENT_PASSWORD});await page.locator('button[type=submit]').click();await page.waitForURL('**/admin/overview');await page.locator('.admin-layout, .admin-shell, app-admin-sidebar').first().waitFor().catch(()=>{});assert.ok(!page.url().includes('/login'))});
 for(const lang of ['ar','en']){
  await page.evaluate(l=>localStorage.setItem('zytonaa_language',l),lang);await page.reload({waitUntil:'networkidle'});
  const name='Step6 '+lang+' '+Date.now(), ar='اختبار '+name;
  saved[lang]={name,ar};const s=saved[lang];
  await check(lang+' category UI create and image upload',async()=>{s.category=await create('categories',{nameAr:ar,nameEn:name},{name:'step6.png',mimeType:'image/png',buffer:png});assert.ok(s.category.imageUrl);const r=await page.request.get('http://localhost:5002'+s.category.imageUrl);assert.equal(r.status(),200);assert.deepEqual(await r.body(),png)});
  await check(lang+' product UI create with bilingual fields',async()=>{s.product=await create('products',{nameAr:ar,nameEn:name,descriptionAr:'وصف المنتج للاختبار',descriptionEn:'Acceptance product description'},{name:'step6.png',mimeType:'image/png',buffer:png});assert.ok(s.product.id)});
  await check(lang+' news UI create and publish',async()=>{s.news=await create('news',{titleAr:ar,titleEn:name,contentAr:'محتوى الخبر للاختبار',contentEn:'Acceptance news content'},{name:'step6.png',mimeType:'image/png',buffer:png});assert.equal(s.news.isPublished,true)});
  await check(lang+' PDF UI create and download exact bytes',async()=>{s.pdf=await create('pdfs',{name:ar,nameEn:name},{name:'step6.pdf',mimeType:'application/pdf',buffer:pdf});const r=await page.request.get('http://localhost:5002'+s.pdf.fileUrl);assert.equal(r.status(),200);assert.deepEqual(await r.body(),pdf)});
  await check(lang+' public products/news display localized SQL records',async()=>{await navigate('/products');await page.getByText(lang==='ar'?ar:name,{exact:true}).first().waitFor();await navigate('/news');await page.getByText(lang==='ar'?ar:name,{exact:true}).first().waitFor()});
  await check(lang+' product edit and inactive public visibility',async()=>{await update('products',s.product.id,{lookup:ar,values:{descriptionEn:'Updated persisted description'}},'isActive');const list=await publicJson('/products?lang='+lang+'&activeOnly=false');assert.ok(!JSON.stringify(list).includes(s.product.id))});
  await check(lang+' unpublished news stays private',async()=>{await update('news',s.news.id,{lookup:ar},'isPublished');const list=await publicJson('/news?lang='+lang+'&publishedOnly=false');assert.ok(!JSON.stringify(list).includes(s.news.id))});
  await check(lang+' inactive PDF download denied',async()=>{await update('pdfs',s.pdf.id,{lookup:ar},'isActive');assert.equal((await page.request.get('http://localhost:5002'+s.pdf.fileUrl)).status(),404)});
  await check(lang+' contact UI submission and admin inbox',async()=>{await navigate('/contact');await fill({name:'Acceptance '+lang,email:'visitor@example.invalid',message:'Step6 real browser message '+name});await write('POST','/contact-messages',()=>page.locator('form button[type=submit]').click());await navigate('/admin/contact-messages');await page.getByText('Acceptance '+lang,{exact:true}).first().waitFor()});
  await check(lang+' Live Editor selects preview text and saves to SQL',async()=>{await navigate('/admin/live-editor');await page.locator('#route').selectOption('/products');const frame=page.frameLocator('iframe');await frame.locator('#products h2').first().click();await page.locator('[name=value]').fill('Step6 live '+lang);s.edit=await write('UPSERT','/admin/live-edits',()=>page.locator('.edit-form button[type=submit]').click());await navigate('/products');await page.getByText('Step6 live '+lang,{exact:true}).first().waitFor()});
  await check(lang+' invalid category form cannot create empty record',async()=>{await navigate('/admin/categories');await page.locator('.add-btn').click();await page.locator('.save-btn').click();assert.equal(await page.locator('[name=nameAr]').evaluate(e=>e.validity.valueMissing),true);await page.locator('.cancel-btn').click()});
  await check(lang+' category UI update persists',async()=>{await update('categories',s.category.id,{lookup:ar,values:{nameEn:name+' updated'}});await page.reload({waitUntil:'networkidle'});await search(name);assert.ok((await page.locator('body').innerText()).includes(lang==='ar'?ar:name+' updated'))});
 }
 await check('Browser close and reopen retains SQL login and locale',async()=>{const state=await context.storageState();await context.close();context=await browser.newContext({storageState:state});page=await context.newPage();page.on('dialog',d=>d.accept());await navigate('/admin/categories');assert.ok(!page.url().includes('/login'));assert.equal(await page.evaluate(()=>localStorage.getItem('zytonaa_language')),'en')});
 fs.writeFileSync(output+'/browser-records.json',JSON.stringify(saved,null,2));
 const storage=JSON.stringify(await context.storageState());
 const protect=cp.spawnSync('powershell',['-NoProfile','-Command',"$s=[Console]::In.ReadToEnd(); ConvertTo-SecureString $s -AsPlainText -Force | Export-Clixml (Join-Path $env:STEP6_STATE_DIR browser-state.xml)"],{input:storage,encoding:'utf8'});assert.equal(protect.status,0);
 await browser.close();process.exitCode=results.some(x=>x.result==='FAIL')?1:0;
})().catch(async e=>{console.log('HARNESS FAIL '+e.message);fs.writeFileSync(output+'/browser-records.json',JSON.stringify(saved,null,2));await browser?.close();process.exitCode=1});
