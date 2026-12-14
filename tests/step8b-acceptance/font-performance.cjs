// Real browser checks against preserved/final optimized builds and the isolated API.
const fs = require('node:fs'), path = require('node:path'), assert = require('node:assert/strict');
const { chromium } = require('node:module').createRequire(path.resolve(__dirname, '../step6-acceptance/package.json'))('playwright');
const output = process.env.STEP8B_EVIDENCE_DIR;
if (!output) throw Error('Set STEP8B_EVIDENCE_DIR to the private evidence directory.');
const results = [];
const selectors = ['.hero-title', '.hero-subtitle', '#home', '#about', '#products', '#news', '#contact', '.login-card', '.stage-card', '.custom-navbar'];
(async () => {
  const browser = await chromium.launch({ channel: 'chrome', headless: true });
  try {
    for (const lang of ['ar', 'en']) for (const width of [412, 1350]) for (const route of ['/', '/products', '/admin/login']) {
      const name = `${lang} ${width} ${route}: exact font delivery and preserved layout`;
      try {
        const snapshots = [];
        for (const port of [4200, 4202]) {
          const context = await browser.newContext({ viewport: { width, height: width === 412 ? 823 : 940 }, reducedMotion: 'reduce' });
          try {
            await context.addInitScript(l => localStorage.setItem('zytonaa_language', l), lang);
            const page = await context.newPage(), fonts = [], localSubsets = new Set(), errors = [];
            page.on('request', r => {
              if (/fonts\.(?:gstatic|googleapis)\.com/.test(r.url())) fonts.push(r.url());
              const subset = r.url().match(/\/assets\/fonts\/tajawal\/tajawal-(400|500|700|800)-(arabic|latin)-[a-f0-9]{12}\.woff2$/);
              if (subset) localSubsets.add(`${subset[1]}-${subset[2]}`);
            });
            page.on('pageerror', e => errors.push(e.name));
            await page.goto(`http://localhost:${port}${route}`, { waitUntil: 'networkidle' });
            // Critical CSS can duplicate a matching face declaration. Verify
            // successful faces plus the actual eight distinct subset requests.
            await page.evaluate(async () => { for (const weight of [400, 500, 700, 800]) { const faces = await document.fonts.load(`${weight} 16px Tajawal`, 'أبجد English'); if (faces.length < 2 || faces.some(f => f.status !== 'loaded')) throw Error('Missing Arabic/Latin Tajawal subset'); } await document.fonts.ready; });
            await page.waitForTimeout(1200);
            assert.deepEqual(errors, []);
            assert.equal(await page.locator('html').getAttribute('dir'), lang === 'ar' ? 'rtl' : 'ltr');
            snapshots.push(await page.evaluate(selectors => selectors.flatMap(selector => [...document.querySelectorAll(selector)].map(el => { const r = el.getBoundingClientRect(); const css = getComputedStyle(el); return { selector, text: el.textContent, width: r.width, height: r.height, font: css.fontFamily, size: css.fontSize, weight: css.fontWeight }; })), selectors));
            if (port === 4202) {
              assert.deepEqual(fonts, [], 'Font loading must stay on the local origin');
              assert.deepEqual([...localSubsets].sort(), [400, 500, 700, 800].flatMap(weight => [`${weight}-arabic`, `${weight}-latin`]).sort(), 'All eight exact weight/subset assets must be requested');
            }
          } finally { await context.close(); }
        }
        assert.equal(snapshots[0].length, snapshots[1].length, 'All original targets must remain');
        snapshots[0].forEach((before, i) => { const after = snapshots[1][i]; for (const key of ['selector', 'text', 'font', 'size', 'weight']) assert.equal(after[key], before[key], key); for (const key of ['width', 'height']) assert.ok(Math.abs(after[key] - before[key]) <= 1, `${before.selector} ${key}: ${before[key]} → ${after[key]}`); });
        results.push({ name, result: 'PASS' }); console.log('PASS ' + name);
      } catch (e) { results.push({ name, result: 'FAIL', error: e.message }); console.log('FAIL ' + name + ': ' + e.message); }
      fs.writeFileSync(path.join(output, 'font-performance-results.json'), JSON.stringify(results, null, 2));
    }
  } finally { await browser.close(); }
  process.exitCode = results.some(r => r.result === 'FAIL') ? 1 : 0;
})().catch(e => { console.error(e.name); process.exitCode = 1; });
