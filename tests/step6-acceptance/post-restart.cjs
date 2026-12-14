// Synthetic fixtures; fixed localhost endpoints. Never point this suite at production.
const output=process.env.STEP6_EVIDENCE_DIR;
if(!output) throw Error('Run through scripts/Invoke-Step6Acceptance.ps1');
require('node:fs').mkdirSync(output,{recursive:true});
const fs=require('fs'),assert=require('node:assert/strict');
const {chromium}=require('playwright');
const records=JSON.parse(fs.readFileSync(output+'/browser-records.json'));
const state=JSON.parse(process.env.STEP6_BROWSER_STATE),base='http://localhost:5002',results=[];
let browser,page;
async function search(name){const input=page.locator('app-admin-list-controls input[type=search]');if(await input.count()){const response=page.waitForResponse(r=>new URL(r.url()).searchParams.get('search')===name);await input.fill(name);await response;}}
async function check(name,fn){try{await fn();results.push({name,result:'PASS'});console.log('PASS '+name)}catch(e){results.push({name,result:'FAIL',error:e.message});console.log('FAIL '+name+': '+e.message)}finally{fs.writeFileSync(output+'/post-restart-results.json',JSON.stringify(results,null,2))}}
(async()=>{
 browser=await chromium.launch({channel:'chrome',headless:true});const context=await browser.newContext({storageState:state,viewport:{width:1440,height:1000}});page=await context.newPage();page.on('dialog',d=>d.accept());page.setDefaultTimeout(12000);
 const token=JSON.parse(state.origins.find(x=>x.origin==='http://localhost:4200').localStorage.find(x=>x.name==='auth_token').value);
 const get=path=>page.request.get(base+path,{headers:{Authorization:'Bearer '+token}});
 await check('Stable JWT and SQL session survive backend and LocalDB restart',async()=>assert.equal((await get('/api/auth/me')).status(),200));
 for(const lang of ['ar','en']){
  const s=records[lang];
  await check(lang+' SQL records retain fields and publication flags',async()=>{let r=await get('/api/admin/categories/'+s.category.id);assert.equal(r.status(),200);assert.equal((await r.json()).nameEn,s.name+' updated');r=await get('/api/admin/products/'+s.product.id);let product=await r.json();assert.equal(product.descriptionEn,'Updated persisted description');assert.equal(product.isActive,false);r=await get('/api/admin/news/'+s.news.id);assert.equal((await r.json()).isPublished,false);r=await get('/api/admin/pdfs/'+s.pdf.id);assert.equal((await r.json()).isActive,false)});
  await check(lang+' uploaded image persists byte-for-byte',async()=>{let r=await page.request.get(base+s.category.imageUrl);assert.equal(r.status(),200);assert.deepEqual(await r.body(),Buffer.from('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR4nGNgaGD4DwAChAGA+gVWHQAAAABJRU5ErkJggg==','base64'))});
  await page.goto('http://localhost:4200/admin/categories',{waitUntil:'networkidle'});await page.evaluate(l=>localStorage.setItem('zytonaa_language',l),lang);await page.reload({waitUntil:'networkidle'});await search(s.name);
  await check(lang+' browser reads persisted SQL category after restart',async()=>{assert.ok(!page.url().includes('/login'));await page.getByText(lang==='ar'?s.ar:s.name+' updated',{exact:true}).first().waitFor()});
  await check(lang+' saved Live Editor change remains public after restart',async()=>{await page.goto('http://localhost:4200/products',{waitUntil:'networkidle'});await page.getByText('Step6 live '+lang,{exact:true}).first().waitFor()});
  await check(lang+' inactive PDF remains inaccessible after restart',async()=>assert.equal((await page.request.get(base+s.pdf.fileUrl)).status(),404));
  await check(lang+' PDF reactivation reads persisted uploaded bytes',async()=>{const r=await get('/api/admin/pdfs/'+s.pdf.id),item=await r.json();await page.goto('http://localhost:4200/admin/pdfs',{waitUntil:'networkidle'});await search(s.name);await page.locator('.pdf-card').filter({hasText:s.name}).locator('.edit-btn').click();await page.locator('[name=isActive]').check();const response=page.waitForResponse(r=>r.url().includes('/api/admin/pdfs/'+item.id)&&r.request().method()==='PUT');await page.locator('.save-btn').click();assert.equal((await response).status(),200);const download=await page.request.get(base+s.pdf.fileUrl);assert.equal(download.status(),200);assert.deepEqual(await download.body(),Buffer.from('%PDF-1.4\n1 0 obj<</Type/Catalog/Pages 2 0 R>>endobj\n2 0 obj<</Type/Pages/Count 0/Kids[]>>endobj\ntrailer<</Root 1 0 R>>\n%%EOF'))});
  for(const [kind,item]of [['products',s.product],['news',s.news],['pdfs',s.pdf],['categories',s.category]])await check(lang+' '+kind+' browser delete persists',async()=>{await page.goto('http://localhost:4200/admin/'+kind,{waitUntil:'networkidle'});await search(s.name);const response=page.waitForResponse(r=>r.url().includes('/api/admin/'+kind+'/'+item.id)&&r.request().method()==='DELETE');await page.locator('.product-card,.news-card,.pdf-card,.category-card').filter({hasText:s.name}).locator('.delete-btn').click();assert.equal((await response).status(),204);assert.equal((await get('/api/admin/'+kind+'/'+item.id)).status(),404)});
 }
 // Exercise the actual multipart pipeline with a SQL-backed identity.
 async function upload(name,mime,buffer,kind='Image'){const data=new FormData();data.append('File',new Blob([buffer],{type:mime}),name);data.append('Kind',kind);return fetch(base+'/api/admin/media',{method:'POST',headers:{Authorization:'Bearer '+token},body:data})}
 await check('Empty upload rejected by actual API',async()=>assert.equal((await upload('empty.png','image/png',Buffer.alloc(0))).status,400));
 await check('SVG upload rejected by actual API',async()=>assert.equal((await upload('test.svg','image/svg+xml',Buffer.from('<svg/>'))).status,400));
 await check('Spoofed image signature rejected by actual API',async()=>assert.equal((await upload('test.png','image/png',Buffer.from('not-a-png'))).status,400));
 await check('PDF MIME mismatch rejected by actual API',async()=>assert.equal((await upload('test.pdf','text/plain',Buffer.from('%PDF-1.4'),'Pdf')).status,400));
 await check('Oversize 21 MiB PDF rejected by actual API',async()=>{const b=Buffer.alloc(21*1024*1024);b.write('%PDF-1.4');assert.equal((await upload('oversize.pdf','application/pdf',b,'Pdf')).status,400)});
 await check('Oversize PNG dimensions rejected by actual API',async()=>{const b=Buffer.alloc(24);Buffer.from('89504e470d0a1a0a','hex').copy(b);b.writeUInt32BE(9000,16);b.writeUInt32BE(9000,20);assert.equal((await upload('wide.png','image/png',b)).status,400)});
 await check('Browser logout revokes persisted session',async()=>{const response=await context.request.post(base+'/api/auth/logout',{headers:{'X-Zytonaa-Request':'1'}});assert.equal(response.status(),204);assert.equal((await get('/api/auth/me')).status(),401)});
 await browser.close();process.exitCode=results.some(x=>x.result==='FAIL')?1:0;
})().catch(async e=>{console.log('HARNESS FAIL '+e.message);await browser?.close();process.exitCode=1});
