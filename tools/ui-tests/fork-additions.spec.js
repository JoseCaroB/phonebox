// This fork's own additions: the command widget's "run only when tapped" with a second tap, and Settings › Action history.
const { test, expect } = require('@playwright/test');

async function panel(page, options) {
  await page.addInitScript((config) => {
    localStorage.setItem('cfg', config);
    localStorage.setItem('pb-demo-config', config);
    sessionStorage.setItem('pb-wv-dismissed', '1');
  }, JSON.stringify({
    night: { enabled: false }, rules: [], shortcuts: [],
    pages: [{ id: 'cmd', title: 'Commands', widgets: [{ id: 'w0', type: 'command', x: 0, y: 0, w: 6, h: 4, options }] }],
  }));
  await page.goto('/panel/');
  await expect(page.locator('.w-command')).toBeVisible();
}

test('a command that asks first is armed by one tap and runs on the second', async ({ page }) => {
  await panel(page, { title: 'Deploy', manual: true, confirm: true });
  const box = page.locator('.w-command');
  await expect(box).toHaveClass(/manual/);
  await expect(box).not.toHaveClass(/armed/);
  await box.click();
  await expect(box).toHaveClass(/armed/);
  await expect(box.locator('.cmd-o')).toHaveText('Tap again to run');
  await box.click();
  await expect(box).not.toHaveClass(/armed/);
  await expect(box.locator('.cmd-o')).not.toHaveText('Tap again to run');
});

test('an armed command that is not tapped again goes back by itself', async ({ page }) => {
  await page.clock.install();
  await panel(page, { title: 'Deploy', confirm: true });
  const box = page.locator('.w-command');
  await box.click();
  await expect(box).toHaveClass(/armed/);
  await page.clock.fastForward(4500);
  await expect(box).not.toHaveClass(/armed/);
});

test('a command without the second tap runs at once, and a long output scrolls', async ({ page }) => {
  await panel(page, { title: 'Uptime' });
  const box = page.locator('.w-command');
  await box.click();
  await expect(box).not.toHaveClass(/armed/);
  expect(await box.locator('.cmd-o').evaluate((el) => { el.classList.remove('big'); return getComputedStyle(el).overflowY; })).toBe('auto');
});

test('Settings › Action history lists what the phone did, filters by kind and clears', async ({ page }) => {
  await page.goto('/settings/#history');
  const rows = page.locator('#histItems tr');
  await expect(rows).toHaveCount(5);
  await expect(rows.first()).toContainText('npm test');
  await expect(rows.first()).toContainText('AI prompt');
  await page.locator('#histFilter button', { hasText: 'Process ended' }).click();
  await expect(rows).toHaveCount(1);
  await expect(rows.first()).toContainText('node');
  await page.locator('#histFilter button', { hasText: 'All' }).click();
  await expect(rows).toHaveCount(5);
  page.once('dialog', (d) => d.accept());
  await page.locator('#histClear').click();
  await expect(rows).toHaveCount(1);
  await expect(rows.first()).toContainText('Nothing yet.');
  // and the list has its entry in the settings index
  await expect(page.locator('#idxList a[href="#history"]')).toHaveText(/Action history/);
});

test('the whole output opens on the full screen, runs from there and closes', async ({ page }) => {
  await panel(page, { title: 'Docker', manual: true, confirm: true });
  const box = page.locator('.w-command');
  await box.locator('.cmd-x').click();
  // opening it is not a tap on the widget: nothing is armed and nothing ran
  await expect(box).not.toHaveClass(/armed/);
  const full = page.locator('.cmd-full');
  await expect(full).toBeVisible();
  await expect(full.locator('.cmdf-h b')).toHaveText('Docker');
  expect(await full.locator('.cmdf-o').evaluate((el) => getComputedStyle(el).overflowX)).toBe('auto');
  await full.getByRole('button', { name: 'Run' }).click();
  await expect(full.locator('.cmdf-o')).toHaveText(/^\d+$/); // the demo's made-up output
  await full.getByRole('button', { name: 'Close' }).click();
  await expect(full).toHaveCount(0);
});

async function palette(page, options) {
  await page.addInitScript((config) => {
    localStorage.setItem('cfg', config);
    localStorage.setItem('pb-demo-config', config);
    sessionStorage.setItem('pb-wv-dismissed', '1');
  }, JSON.stringify({
    night: { enabled: false }, rules: [], shortcuts: [],
    pages: [{ id: 'cmd', title: 'Commands', widgets: [{ id: 'p0', type: 'palette', x: 0, y: 0, w: 6, h: 5, options }] }],
  }));
  await page.goto('/panel/');
  await expect(page.locator('.w-palette')).toBeVisible();
}

test('a palette lists the names only; a tap runs the entry and shows its output live, and Stop ends it', async ({ page }) => {
  await palette(page, { title: 'Ops', commands: ['Restart spooler = Restart-Service spooler', 'broken line', 'Logs = Get-Content app.log -Wait'] });
  const buttons = page.locator('.w-palette .pal-b');
  await expect(buttons).toHaveCount(2);
  await expect(buttons.first()).toHaveText('Restart spooler');
  // the commands themselves never reach the phone
  expect(await page.evaluate(() => localStorage.getItem('cfg') && document.body.innerHTML.includes('Restart-Service'))).toBe(false);
  await buttons.nth(1).click();
  const full = page.locator('.cmd-full');
  await expect(full).toBeVisible();
  await expect(full.locator('.cmdf-h b')).toHaveText('Logs');
  await expect(full).toHaveClass(/running/);
  await expect(full.locator('.cmdf-o')).toContainText('step 2', { timeout: 8000 }); // it grows while it runs
  await expect(full.getByRole('button', { name: 'Run' })).toBeHidden();
  await full.getByRole('button', { name: 'Stop' }).click();
  await expect(full).not.toHaveClass(/running/);
  await expect(full.locator('.cmdf-o')).toContainText('— stopped');
  await expect(full.getByRole('button', { name: 'Run' })).toBeVisible();
  await full.getByRole('button', { name: 'Close' }).click();
  await expect(full).toHaveCount(0);
  await expect(buttons.nth(1)).toHaveClass(/bad/);
});

test('an entry that reads PB_ARG asks for the text first, and a finished long run says so', async ({ page }) => {
  await palette(page, { commands: ['Ping = ping -n 2 $env:PB_ARG'], confirm: true });
  const button = page.locator('.w-palette .pal-b');
  await button.click();
  await expect(button).toHaveClass(/armed/); // "ask for a second tap"
  await expect(page.locator('.pal-ask')).toBeHidden();
  await button.click();
  await expect(page.locator('.pal-ask')).toBeVisible();
  await page.locator('.pal-in').fill('192.168.1.1');
  await page.locator('.pal-in').press('Enter');
  const full = page.locator('.cmd-full');
  await expect(full.locator('.cmdf-o')).toContainText('(192.168.1.1)');
  await expect(full.locator('.cmdf-o')).toContainText('done', { timeout: 12000 });
  await expect(page.locator('#toast')).toHaveClass(/on/);
  await expect(page.locator('#toast')).toContainText('Ping');
  await expect(page.locator('#toast')).toContainText('Finished');
});

test('Settings tests a command before it is saved', async ({ page }) => {
  await page.addInitScript((config) => localStorage.setItem('pb-demo-config', config), JSON.stringify({
    pages: [{ id: 'cmd', title: 'Commands', widgets: [{ id: 'w0', type: 'command', x: 0, y: 0, w: 6, h: 4, options: { title: 'Uptime', command: 'uptime' } }] }],
  }));
  await page.goto('/settings/#pages');
  await page.locator('#canvas [title="Command"]').click();
  const tester = page.locator('.cmd-tester').first();
  await expect(tester).toBeVisible();
  await expect(tester.locator('.cmd-test')).toBeHidden();
  await tester.locator('.cmd-test-btn').click();
  await expect(tester.locator('.cmd-test')).toContainText('made-up output');
});

test('Settings › Diagnostics shows the link, the phones seen with their WebView and the hooks', async ({ page }) => {
  await page.goto('/settings/#diagnostics');
  const rows = page.locator('#diagItems tr');
  await expect(rows).toHaveCount(6);
  await expect(rows.nth(1)).toContainText('usb');
  await expect(rows.nth(4)).toContainText('SM-G610M');
  await expect(rows.nth(4)).toContainText('WebView 101 (old: some effects are simplified)');
  await expect(rows.nth(5)).toContainText('Claude Code ✓');
  await expect(page.locator('#idxList a[href="#diagnostics"]')).toHaveText(/Diagnostics/);
});

async function terminal(page, options) {
  await page.addInitScript((config) => {
    localStorage.setItem('cfg', config);
    localStorage.setItem('pb-demo-config', config);
    sessionStorage.setItem('pb-wv-dismissed', '1');
  }, JSON.stringify({
    night: { enabled: false }, rules: [], shortcuts: [],
    pages: [{ id: 'cmd', title: 'Commands', widgets: [{ id: 't0', type: 'terminal', x: 0, y: 0, w: 6, h: 5, options }] }],
  }));
  await page.goto('/panel/');
  await expect(page.locator('.w-terminal')).toBeVisible();
}

test('a terminal without a PIN is off: a tap opens nothing', async ({ page }) => {
  await terminal(page, { title: 'Shell' });
  await expect(page.locator('.w-terminal .term-s')).toHaveText('Set a PIN for this terminal in Settings on the computer.');
  await page.locator('.w-terminal').click();
  await expect(page.locator('.term-full')).toHaveCount(0);
});

test('a terminal asks for its PIN, takes lines only after the right one, and Lock asks for it again', async ({ page }) => {
  await terminal(page, { title: 'Shell', pin: '2468' });
  // the PIN is not in what the phone holds
  expect(await page.evaluate(() => JSON.stringify(window.__pbConfig || '') + document.body.innerHTML)).not.toContain('2468');
  await page.locator('.w-terminal').click();
  const full = page.locator('.term-full');
  await expect(full.locator('.term-pin')).toBeVisible();
  await expect(full.locator('.term-line')).toHaveCount(0);
  await full.locator('.term-pin').fill('1111');
  await full.getByRole('button', { name: 'Unlock' }).click();
  await expect(full.locator('.term-msg')).toHaveText('Wrong PIN');
  await full.locator('.term-pin').fill('2468');
  await full.locator('.term-pin').press('Enter');
  const line = full.locator('.term-line');
  await expect(line).toBeVisible();
  await line.fill('whoami');
  await line.press('Enter');
  await expect(full.locator('.cmdf-o')).toContainText('> whoami');
  await expect(line).toHaveValue('');
  await line.press('ArrowUp');
  await expect(line).toHaveValue('whoami'); // the lines typed before come back with the up arrow
  await full.getByRole('button', { name: 'Lock', exact: true }).click();
  await expect(full.locator('.term-pin')).toBeVisible();
  await expect(full.locator('.term-line')).toHaveCount(0);
});

test('a headline with a summary opens to read on the phone, and a failed feed is said in the list', async ({ page }) => {
  await page.addInitScript((config) => {
    localStorage.setItem('cfg', config);
    localStorage.setItem('pb-demo-config', config);
    sessionStorage.setItem('pb-wv-dismissed', '1');
    // one of the demo's feeds "fails"
    window.__feedErrors = ['Wired: No such host'];
  }, JSON.stringify({
    night: { enabled: false }, rules: [], shortcuts: [],
    pages: [{ id: 'n', title: 'News', widgets: [{ id: 'f', type: 'feeds', x: 0, y: 0, w: 12, h: 6, options: { title: '', open: true } }] }],
  }));
  await page.goto('/panel/');
  const rows = page.locator('.w-feeds .fd-i');
  await expect(rows).toHaveCount(6);
  await expect(page.locator('.w-feeds .fd-err')).toHaveText('1 feeds could not be loaded');
  // a big widget lays the list out as cards, each source in its own colour
  expect(await rows.first().evaluate((el) => getComputedStyle(el).borderLeftWidth)).toBe('3px');
  await rows.nth(2).click();
  const reader = page.locator('.fd-read');
  await expect(reader.locator('.fdr-t')).toHaveText('Why old phones make great desk dashboards');
  await expect(reader.locator('.fdr-s')).toContainText('second display');
  await expect(rows.nth(2)).toHaveClass(/\bread\b/);
  await reader.getByRole('button', { name: 'Open on the PC' }).click();
  await expect(reader).toHaveCount(0);
  await expect(page.locator('#toast')).toContainText('Opening on the PC');
});

test('the terminal offers the lines typed before and the quick commands set on the computer', async ({ page }) => {
  await terminal(page, { title: 'Shell', pin: '2468', snippets: ['git status', 'docker ps'] });
  await page.locator('.w-terminal').click();
  const full = page.locator('.term-full');
  await full.locator('.term-pin').fill('2468');
  await full.locator('.term-pin').press('Enter');
  const line = full.locator('.term-line');
  await full.locator('.term-q', { hasText: 'docker ps' }).click();
  await expect(line).toHaveValue('docker ps'); // put in the line, not sent
  await expect(full.locator('.cmdf-o')).not.toContainText('docker ps');
  await line.press('Enter');
  await expect(full.locator('.cmdf-o')).toContainText('> docker ps');
  await full.getByRole('button', { name: '↑' }).click();
  await expect(line).toHaveValue('docker ps');
  await full.getByRole('button', { name: '↓' }).click();
  await expect(line).toHaveValue('');
});

test('the processes widget finds an app by name and keeps starred ones first', async ({ page }) => {
  await page.addInitScript((config) => {
    localStorage.setItem('cfg', config);
    localStorage.setItem('pb-demo-config', config);
    sessionStorage.setItem('pb-wv-dismissed', '1');
  }, JSON.stringify({
    night: { enabled: false }, rules: [], shortcuts: [],
    pages: [{ id: 'p', title: 'Processes', widgets: [{ id: 'pr', type: 'processes', x: 0, y: 0, w: 12, h: 6, options: {} }] }],
  }));
  await page.goto('/panel/');
  const rows = page.locator('.w-processes .proc');
  await expect(rows.first()).toBeVisible();
  const all = await rows.count();
  expect(all).toBeGreaterThan(2);
  const last = await rows.nth(all - 1).locator('.p-t').textContent();
  await rows.nth(all - 1).locator('.p-fav').click();
  // starring is not a tap on the row: no sheet opens, and the app moves to the top
  await expect(page.locator('#pSheet')).toBeHidden();
  await expect(rows.first().locator('.p-t')).toHaveText(last);
  await expect(rows.first()).toHaveClass(/fav/);
  await page.locator('.w-processes .p-findb').click();
  await page.locator('.w-processes .p-find').fill(last.slice(0, 4));
  await expect(rows.first().locator('.p-t')).toHaveText(last);
  expect(await rows.count()).toBeLessThan(all);
});
