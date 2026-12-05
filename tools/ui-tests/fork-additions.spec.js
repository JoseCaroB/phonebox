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
