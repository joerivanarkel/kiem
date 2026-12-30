// Uses the published website like a person would, in a real browser.
// node e2e.js <published wwwroot> [folder for screenshots]
// BROWSER_CHANNEL=msedge uses an installed browser instead of Playwright's own.
import assert from 'node:assert/strict';
import fs from 'node:fs';
import http from 'node:http';
import path from 'node:path';
import { chromium } from 'playwright';

const root = path.resolve(process.argv[2] ?? '../../out/wwwroot');
const shots = process.argv[3];
const base = '/kiem/'; // like GitHub Pages
const types = { '.html': 'text/html', '.js': 'text/javascript', '.css': 'text/css', '.svg': 'image/svg+xml', '.json': 'application/json', '.wasm': 'application/wasm', '.webmanifest': 'application/manifest+json', '.png': 'image/png' };
if (shots) fs.mkdirSync(shots, { recursive: true });

const server = http.createServer((req, res) => {
  const name = decodeURIComponent(new URL(req.url, 'http://x').pathname);
  let file = path.join(root, name.startsWith(base) ? name.slice(base.length) : '404');
  if (!file.startsWith(root) || !fs.existsSync(file) || fs.statSync(file).isDirectory()) {
    if (path.extname(name)) { res.writeHead(404).end(); return; }
    file = path.join(root, 'index.html');
  }
  const body = file.endsWith('index.html') ? fs.readFileSync(file, 'utf8').replace(/<base href="[^"]*" \/>/, `<base href="${base}" />`) : fs.readFileSync(file);
  res.writeHead(200, { 'content-type': types[path.extname(file)] ?? 'application/octet-stream' }).end(body);
}).listen(0);
await new Promise(r => server.once('listening', r));
const url = `http://localhost:${server.address().port}${base}`;

const browser = await chromium.launch({ channel: process.env.BROWSER_CHANNEL || undefined });
let failed = 0;

/** Pass "at" in the options to start at that moment, in Dutch time. */
async function test(name, { at, ...options }, run) {
  const context = await browser.newContext({ viewport: { width: 390, height: 844 }, locale: 'en-GB', timezoneId: 'Europe/Amsterdam', acceptDownloads: true, serviceWorkers: 'block', ...options });
  const page = await context.newPage();
  page.setDefaultTimeout(20000);
  const errors = [];
  if (at) await page.clock.setFixedTime(new Date(`${at}+01:00`));
  page.on('console', m => { if (m.type() === 'error') errors.push(m.text()); });
  page.on('pageerror', e => errors.push(e.message));
  const ui = {
    page, context, errors,
    press: (text, exact = true) => page.getByRole('button', { name: text, exact }).click(),
    sees: text => page.getByText(text).first().waitFor(),
    shot: n => shots ? page.screenshot({ path: path.join(shots, `${n}.png`) }) : null,
    /** Nothing may stick out sideways. */
    fits: async () => assert.equal(await page.evaluate(() => [...document.querySelectorAll('.app, .scroll')].filter(e => e.scrollWidth > e.clientWidth + 1).length), 0, 'content is wider than the screen'),
    /** The garden picture fills the width in its own proportions, so the sun stays round. */
    garden: async () => {
      const s = await page.locator('.scene').evaluate(e => ({ ratio: e.clientWidth / e.clientHeight, full: e.clientWidth === e.parentElement.clientWidth, size: getComputedStyle(e).backgroundSize }));
      assert.ok(s.full && s.size === 'cover' && Math.abs(s.ratio - 360 / 170) < .03, `garden picture: ${JSON.stringify(s)}`);
    },
    /** Moves the clock and shows the page again, like picking up the phone later. */
    later: async at => { await page.clock.setFixedTime(new Date(`${at}+01:00`)); await page.evaluate(() => document.dispatchEvent(new Event('visibilitychange'))); },
    /** Stages of the plants in the garden, such as "1_wilted". Which plants they are is a surprise. */
    drawn: async (...names) => {
      const now = () => page.locator('.bed img').evaluateAll(all => all.map(i => i.src.match(/plant_[a-z]+_(.+)\.svg/)[1]).join());
      for (const until = Date.now() + 10000; await now() !== names.join() && Date.now() < until;) await page.waitForTimeout(50);
      assert.equal(await now(), names.join());
    },
    plant: async n => { await page.getByRole('button', { name: /Add habit|Plant your first habit/ }).first().click(); await page.getByRole('textbox', { name: 'Name' }).fill(n); await ui.press('Plant the seed'); await page.locator('.habit', { hasText: n }).waitFor(); },
  };
  try {
    await page.goto(url);
    await page.locator('nav').waitFor({ timeout: 60000 });
    await run(ui);
    assert.deepEqual(errors, [], 'errors in the browser console');
    console.log(`ok    ${name}`);
  } catch (e) {
    failed++;
    console.log(`FAIL  ${name}\n${e.stack}\nconsole: ${errors.join('\n')}`);
    if (shots) await page.screenshot({ path: path.join(shots, `FAIL-${name.replace(/\W+/g, '-')}.png`) }).catch(() => {});
  } finally { await context.close(); }
}

const tests = [
  ['every screen, and data survives a reload', {}, async ui => {
    const { page } = ui;
    await ui.sees('Your garden is still empty'); await ui.shot('empty');
    await ui.plant('Read');
    await page.locator('.check').click(); await ui.sees('All done');
    await page.locator('.add').click();
    await page.getByRole('textbox', { name: 'Name' }).fill('Water'); await ui.press('Count'); await ui.press('Weekdays'); await ui.fits(); await ui.shot('edit');
    await ui.press('Every day'); await ui.press('Plant the seed'); await ui.sees('0 of 8');
    await ui.garden(); await ui.fits(); await ui.shot('today');
    await page.reload(); await ui.sees('1 day streak');
    await page.locator('.open', { hasText: 'Water' }).click();
    await page.locator('.day.today').click(); await ui.press('Change amount');
    await page.getByRole('spinbutton').fill('8'); await ui.press('Save');
    await page.locator('.day.today.done').waitFor(); await ui.fits();
    const off = await page.locator('.day.today').evaluate(b => { const r = document.createRange(); r.selectNodeContents(b); const t = r.getBoundingClientRect(), o = b.getBoundingClientRect(); return Math.abs(t.x + t.width / 2 - o.x - o.width / 2); });
    assert.ok(off < 2, 'the day number is centred');
    await ui.shot('habit');
    await ui.press('Back'); await ui.press('Statistics'); await ui.sees('100%'); await ui.fits(); await ui.shot('stats');
    await ui.press('Settings'); await ui.press('Order and archive', false); await ui.press('Water: ↑'); await page.locator('.manage').first().getByText('Water').waitFor(); await ui.shot('manage');
    await ui.press('Back'); await ui.sees('Never exported.'); await ui.fits(); await ui.shot('settings');
    const broken = await page.evaluate(() => [...document.images].filter(i => i.complete && !i.naturalWidth).map(i => i.src));
    assert.deepEqual(broken, []);
    assert.ok(await page.evaluate(() => document.fonts.check('16px Figtree') && document.fonts.check('700 16px Gabarito')), 'fonts are loaded');
  }],
  ['back button and direct links', {}, async ui => {
    const { page } = ui;
    await ui.plant('Read');
    await page.locator('.open').click(); await ui.press('Edit'); await ui.press('Delete');
    await page.getByRole('dialog').waitFor(); await page.keyboard.press('Escape'); await page.getByRole('dialog').waitFor({ state: 'hidden' });
    await page.goBack(); await page.locator('.calendar').waitFor();
    await page.goBack(); await page.locator('.scene').waitFor();
    await ui.press('Statistics'); await ui.press('Settings'); await page.goBack(); await page.locator('.scene').waitFor();
    await page.goto(url + 'habit/1'); await page.locator('.calendar').waitFor();
    await ui.press('Back'); await page.locator('.scene').waitFor();
    await page.locator('.open').click(); await ui.press('Edit'); await ui.press('Delete');
    await page.getByRole('dialog').getByRole('button', { name: 'Delete' }).click(); await ui.sees('Your garden is still empty');
  }],
  ['backup goes out and comes back', {}, async ui => {
    const { page } = ui;
    await ui.plant('Read'); await page.locator('.check').click(); await ui.sees('All done'); await ui.press('Settings');
    const [file] = await Promise.all([page.waitForEvent('download'), ui.press('Export to a file')]);
    assert.match(file.suggestedFilename(), /^kiem-\d{4}-\d\d-\d\d\.json$/);
    const backup = fs.readFileSync(await file.path());
    await ui.press('OK'); await page.evaluate(() => localStorage.clear()); await page.reload(); await ui.sees('Never exported.');
    const give = body => page.locator('input[type=file]').setInputFiles({ name: 'kiem.json', mimeType: 'application/json', buffer: body });
    await give(Buffer.from('hello')); await ui.sees('not a usable Kiem backup'); await ui.press('OK');
    await give(backup); await ui.sees('holds 1 habits and 1 logged days'); await ui.press('Replace'); await ui.sees('Backup restored'); await ui.press('OK');
    await ui.press('Today'); await ui.sees('1 day streak');
  }],
  ['Dutch by default in a Dutch browser, and dark mode', { locale: 'nl-NL', colorScheme: 'dark' }, async ui => {
    const { page } = ui;
    await ui.sees('Je tuin is nog leeg');
    const month = new Date(Date.now() - 3 * 36e5).toLocaleDateString('nl-NL', { month: 'long' });
    assert.match(await page.locator('h1').innerText(), new RegExp(month));
    assert.equal(await page.evaluate(() => getComputedStyle(document.body).backgroundColor), 'rgb(15, 31, 24)');
    assert.equal(await page.evaluate(() => document.documentElement.lang), 'nl'); await ui.shot('dutch-dark');
    await ui.press('Instellingen'); await ui.press('English'); await ui.sees('Settings');
    await page.reload(); await ui.sees('Settings');
  }],
  ['two tabs stay in step', {}, async ui => {
    await ui.plant('Read');
    const other = await ui.context.newPage(); await other.goto(url); await other.locator('.check').click(); await other.getByText('All done').waitFor();
    await ui.page.bringToFront(); await ui.sees('All done');
  }],
  ['unreadable data is kept aside', {}, async ui => {
    await ui.page.evaluate(() => localStorage.setItem('kiem:garden', 'oops')); await ui.page.reload();
    await ui.sees('could not be read'); assert.equal(await ui.page.evaluate(() => localStorage.getItem('kiem:garden:damaged')), 'oops');
    await ui.press('OK'); await ui.plant('Again');
  }],
  ['wide screen', { viewport: { width: 1280, height: 720 } }, async ui => { await ui.plant('Read'); await ui.garden(); await ui.fits(); await ui.shot('desktop'); }],
  ['works offline once installed', { serviceWorkers: 'allow' }, async ui => {
    const { page, context } = ui;
    await ui.plant('Read');
    await page.evaluate(async () => { const r = await navigator.serviceWorker.ready; if (r.active.state !== 'activated') await new Promise(done => r.active.addEventListener('statechange', done)); });
    await context.setOffline(true);
    await page.goto(url + 'habit/1'); await page.locator('.calendar').waitFor(); await ui.press('Back'); await page.locator('.check').click(); await ui.sees('All done');
  }],

  ['a seed is a surprise, and in the end a tree', { at: '2026-12-30T12:00' }, async ui => {
    const { page } = ui;
    const saved = () => page.evaluate(() => JSON.parse(localStorage.getItem('kiem:garden')));
    for (const n of ['One', 'Two', 'Three']) await ui.plant(n);
    await ui.drawn('0', '0', '0');
    const labels = () => page.locator('.bed figcaption').allInnerTexts(); assert.deepEqual(await labels(), Array(3).fill('Mystery seed'));
    const kinds = (await saved()).habits.map(h => h.habit.plant); assert.equal(new Set(kinds).size, 3, 'three different plants');
    // The first has been kept up for 100 days and the second for 200.
    await page.evaluate(() => {
      const g = JSON.parse(localStorage.getItem('kiem:garden'));
      [100, 200].forEach((n, i) => { g.habits[i].entries = Array.from({ length: n }, (_, d) => ({ habitId: g.habits[i].habit.id, day: new Date(Date.UTC(2026, 11, 30 - d)).toISOString().slice(0, 10), amount: 1, skipped: false })); });
      localStorage.setItem('kiem:garden', JSON.stringify(g));
    });
    await page.reload(); await ui.drawn('16', '19', '0'); await ui.shot('trees');
    assert.deepEqual((await saved()).habits.map(h => h.habit.plant), kinds, 'a plant stays what it is');
    const [one, two, three] = await labels(); assert.equal(three, 'Mystery seed'); assert.ok(one !== two && ![one, two].includes('Mystery seed'), 'grown plants are labelled');
    await page.locator('.open', { hasText: 'One' }).click(); await ui.sees('15 growth points to the next stage'); await ui.press('Back');
    await page.locator('.open', { hasText: 'Two' }).click(); await ui.sees('A grand old tree'); assert.equal(await page.locator('.portrait figcaption').innerText(), two); await ui.shot('tree');
  }],
  ['every kind of plant, side by side', { at: '2026-12-30T12:00' }, async ui => {
    const { page } = ui;
    const kinds = ['fern', 'lavender', 'tulip', 'sunflower', 'poppy', 'daisy', 'star', 'lollipop', 'pinwheel', 'cloud', 'lantern', 'cactus', 'mushroom', 'flytrap', 'strawberry'];
    const show = async (some, name, language = 'en') => {
      await page.evaluate(([some, language]) => localStorage.setItem('kiem:garden', JSON.stringify({ lastId: some.length, snoozes: [], settings: { language }, habits: some.map((plant, i) => ({
        habit: { id: i + 1, name: plant, plant, kind: 'Check', unit: '', order: i, archived: false, created: '2026-01-01' }, schedules: [{ habitId: i + 1, validFrom: '2026-01-01', kind: 'Daily', days: 127, timesPerWeek: 3, goal: 1 }], reminders: [],
        entries: Array.from({ length: 50 + i % 3 * 65 }, (_, d) => ({ habitId: i + 1, day: new Date(Date.UTC(2026, 11, 30 - d)).toISOString().slice(0, 10), amount: 1, skipped: false })) })) })), [some, language]);
      await page.reload(); await page.locator('.bed img').nth(some.length - 1).waitFor(); await page.waitForLoadState('networkidle');
      assert.ok(await page.locator('.bed img').evaluateAll(all => all.every(i => i.complete && i.naturalWidth > 0)), 'every drawing loads');
      assert.equal(new Set(await page.locator('.bed figcaption').allInnerTexts()).size, some.length, 'every plant has its own label');
      assert.deepEqual(await page.locator('.bed figcaption').evaluateAll(all => all.filter(l => l.scrollWidth > l.clientWidth).map(l => l.textContent)), [], 'labels are readable');
      await page.locator('.bed img').last().scrollIntoViewIfNeeded(); await ui.fits(); await ui.garden(); await ui.shot(name);
    };
    await show(kinds.slice(5, 9), 'garden-four'); await show(kinds, 'garden-full'); await show(kinds, 'garden-dutch', 'nl');
  }],
  // Wednesday 30 December 2026 and the days after it.
  ['a miss wilts the plant and one check-off revives it', { at: '2026-12-30T12:00' }, async ui => {
    const { page } = ui;
    await ui.plant('Read'); await ui.drawn('0');
    await page.locator('.check').click(); await ui.drawn('1'); await ui.sees('1 day streak');
    await ui.later('2026-12-31T12:00'); await ui.sees('1 to go'); await ui.drawn('1');
    await page.locator('.check').click(); await ui.sees('2 day streak'); await ui.drawn('2');
    await ui.later('2027-01-02T12:00'); await ui.sees('Needs you today'); await ui.drawn('2_wilted');
    await page.locator('.check').click(); await ui.sees('1 day streak'); await ui.drawn('3');
    await page.locator('.open').click(); assert.deepEqual(await page.locator('.numbers b').allInnerTexts(), ['1', '2', '3']);
  }],
  ['a day lasts until 03:00', { at: '2026-12-30T23:00' }, async ui => {
    const { page } = ui;
    await ui.plant('Read'); await page.locator('.check').click(); await ui.sees('All done');
    await page.reload(); // so the page has to read the date again
    await ui.later('2026-12-31T02:59'); await ui.sees('Wednesday 30 December'); await ui.sees('All done');
    await ui.later('2026-12-31T03:00'); await ui.sees('Thursday 31 December'); await ui.sees('1 to go'); await ui.sees('1 day streak');
  }],
  ['a skipped day keeps the streak', { at: '2026-12-30T12:00' }, async ui => {
    const { page } = ui;
    await ui.plant('Read'); await page.locator('.check').click(); await ui.sees('All done');
    await ui.later('2026-12-31T12:00'); await ui.sees('1 to go');
    await page.locator('.open').click(); await ui.press('Skip today'); await page.locator('.day.today.skipped').waitFor();
    await ui.press('Back'); await ui.sees('Skipped today'); await ui.sees('All done');
    await ui.later('2027-01-01T12:00'); await ui.sees('1 day streak'); await ui.drawn('1');
  }],
  ['schedules decide what is asked today', { at: '2026-12-30T12:00' }, async ui => {
    const { page } = ui;
    const fill = async n => { await page.getByRole('button', { name: /Add habit|Plant your first habit/ }).first().click(); await page.getByRole('textbox', { name: 'Name' }).fill(n); };
    await fill('Sport'); await ui.press('Weekdays');
    for (const day of ['Monday', 'Tuesday', 'Wednesday', 'Friday', 'Saturday', 'Sunday']) await ui.press(day);
    await ui.press('Plant the seed'); await ui.sees('Nothing planned today');
    await fill('Run'); await ui.press('Per week'); await ui.press('Times a week: Less'); await ui.press('Plant the seed');
    await ui.sees('0 of 2 this week'); assert.equal(await page.locator('.habit').count(), 1);
    await page.locator('.check').click(); await ui.sees('1 of 2 this week');
    await ui.later('2026-12-31T12:00'); await page.locator('.habit', { hasText: 'Sport' }).waitFor(); await ui.sees('2 to go');
  }],
  ['correcting earlier days changes everything', { at: '2026-12-27T12:00' }, async ui => {
    const { page } = ui;
    const numbers = async (...n) => { await page.locator('.numbers', { hasText: new RegExp(`^${n[0]}\\D+${n[1]}\\D+${n[2]}\\D+$`) }).waitFor(); };
    const correct = async (day, what) => { await page.locator('.day').nth(day - 1).click(); await page.getByRole('dialog').getByRole('button', { name: what, exact: true }).click(); await page.getByRole('dialog').waitFor({ state: 'hidden' }); };
    await ui.plant('Read'); await ui.later('2026-12-30T12:00'); await ui.sees('Wednesday 30 December');
    await page.locator('.check').click(); await ui.sees('1 day streak'); await page.locator('.open').click();
    await numbers(1, 1, 1); assert.equal(await page.locator('.day.missed').count(), 3);
    await correct(29, 'Done'); await numbers(2, 2, 2);
    await correct(28, 'Done'); await numbers(3, 3, 3);
    await correct(29, 'Skipped'); await numbers(2, 2, 2);
    await correct(29, 'Not done'); await numbers(1, 1, 2); assert.equal(await page.locator('.day.missed').count(), 2);
    assert.ok(await page.locator('.day').nth(30).isDisabled(), 'tomorrow cannot be filled in');
    await page.reload(); await numbers(1, 1, 2);
  }],
  ['counting, and a goal that changes', { at: '2026-12-30T12:00' }, async ui => {
    const { page } = ui;
    await page.locator('.add').click(); await page.getByRole('textbox', { name: 'Name' }).fill('Water'); await ui.press('Count');
    for (let i = 0; i < 6; i++) await ui.press('Goal per day: Less');
    await page.getByRole('textbox', { name: 'Unit' }).fill('glasses'); await ui.press('Plant the seed');
    await ui.sees('0 of 2 glasses'); await page.locator('.check').click(); await ui.sees('1 of 2 glasses'); await ui.sees('1 to go');
    await page.locator('.check').click(); await ui.sees('2 of 2 glasses'); await ui.sees('All done');
    await page.locator('.open').click(); await page.locator('.day.today').click(); await ui.press('Change amount');
    await page.getByRole('spinbutton').fill('1'); await page.keyboard.press('Enter'); await page.locator('.day.today.partial').waitFor();
    await page.waitForTimeout(300); assert.ok(await page.getByRole('dialog').isHidden(), 'Enter saves without opening the next question');
    await ui.press('Edit'); await page.getByRole('textbox', { name: 'Name' }).fill('Tea'); await ui.press('Goal per day: Less'); await ui.press('Save');
    await page.locator('.day.today.done').waitFor(); await page.reload();
    await page.getByRole('heading', { name: 'Tea' }).waitFor(); await ui.press('Back'); await ui.sees('1 of 1 glasses');
  }],
  ['a habit needs a name and a day', {}, async ui => {
    const { page } = ui;
    await ui.press('Plant your first habit'); await ui.press('Plant the seed'); await ui.sees('Give the habit a name.'); await ui.press('OK');
    await page.getByRole('textbox', { name: 'Name' }).fill('Read'); await ui.press('Weekdays');
    for (const day of ['Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday', 'Sunday']) await ui.press(day);
    await ui.press('Plant the seed'); await ui.sees('Choose at least one weekday.'); await ui.press('OK');
    assert.equal(await page.evaluate(() => localStorage.getItem('kiem:garden')), null);
  }],
  ['the archive keeps the history', {}, async ui => {
    const { page } = ui;
    await ui.plant('Read'); await page.locator('.check').click(); await ui.sees('All done');
    await page.locator('.open').click(); await ui.press('Edit'); await ui.press('Archive'); await ui.sees('Your garden is still empty');
    await ui.press('Settings'); await ui.press('Order and archive', false); await ui.press('Restore'); await page.locator('.manage', { hasText: 'Read' }).waitFor();
    await ui.press('Back'); await ui.press('Today'); await ui.sees('1 day streak');
  }],
  ['statistics over different periods', { at: '2026-12-30T12:00' }, async ui => {
    const { page } = ui;
    await ui.press('Statistics'); await ui.sees('Numbers appear once'); await ui.press('Today');
    await ui.plant('Read'); await page.locator('.check').click(); await ui.sees('All done');
    await ui.later('2027-01-08T12:00'); await ui.sees('Needs you today'); await page.locator('.check').click(); await ui.sees('1 day streak');
    await ui.press('Statistics'); // done on 2 of 10 days, and on 1 of the last 7
    await page.locator('.huge', { hasText: /^20%$/ }).waitFor();
    await ui.press('7 days'); await page.locator('.huge', { hasText: /^14%$/ }).waitFor(); await ui.sees('the period before');
    await ui.press('All'); await page.locator('.huge', { hasText: /^20%$/ }).waitFor();
    await page.locator('.rate').click(); await page.locator('.calendar').waitFor();
  }],
  ['full storage is told and loses nothing', {}, async ui => {
    const { page } = ui;
    await ui.plant('Read');
    await page.evaluate(() => { let filler = ''; for (let n = 2 ** 23; n >= 1; n = Math.floor(n / 2)) try { localStorage.setItem('filler', filler + 'x'.repeat(n)); filler += 'x'.repeat(n); } catch { /* does not fit */ } });
    await page.locator('.check').click(); await ui.sees('could not be saved'); await ui.press('OK'); await ui.sees('1 to go');
    assert.ok(ui.errors.length > 0); ui.errors.length = 0; // this one is meant to be logged
    await page.evaluate(() => localStorage.removeItem('filler')); await page.reload(); await page.locator('.check').click(); await ui.sees('All done');
  }],
];
// A few at a time: each has its own browser profile.
const queue = [...tests];
await Promise.all([1, 2, 3].map(async () => { while (queue.length) await test(...queue.shift()); }));
await browser.close();
server.close();
console.log(failed ? `${failed} of ${tests.length} failed` : `all ${tests.length} passed`);
process.exit(failed ? 1 : 0);
