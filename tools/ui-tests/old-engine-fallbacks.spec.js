// Safari before 16 (iOS 15) and Android WebViews before Chromium 105 have no container units, and Safari before 16.2
// and WebViews before Chromium 111 have no color-mix(). style.css carries `@supports not (…)` fallbacks for them. The
// Chromium these tests run in has both, so the tests take the fallback blocks out of style.css and apply them
// unconditionally, the way such an engine would.
const { test, expect } = require('@playwright/test');
const fs = require('fs');
const path = require('path');

const CSS = fs.readFileSync(path.join(__dirname, '../../android/app/src/main/assets/www/style.css'), 'utf8');

/** The body of the top-level `@supports not (…)` block whose condition contains `condition`. */
function fallback(condition) {
  const re = /@supports\s+not\s*\(/g;
  let m;
  while ((m = re.exec(CSS))) {
    const open = CSS.indexOf('{', m.index);
    if (!CSS.slice(m.index, open).includes(condition)) continue;
    let depth = 0, i = open;
    for (; i < CSS.length; i++) {
      if (CSS[i] === '{') depth++;
      else if (CSS[i] === '}' && --depth === 0) break;
    }
    return CSS.slice(open + 1, i);
  }
  throw new Error(`no @supports not block for ${condition}`);
}

const svg = '<svg xmlns="http://www.w3.org/2000/svg" width="256" height="256" viewBox="0 0 10 10"><rect width="10" height="10" fill="#2563eb"/></svg>';

async function open(page, widgets, shortcuts = []) {
  await page.route((url) => url.pathname.endsWith('/agent/api/shortcuts/icon'), (route) => route.fulfill({ contentType: 'image/svg+xml', body: svg }));
  await page.addInitScript((config) => {
    localStorage.setItem('cfg', config);
    localStorage.setItem('pb-demo-config', config);
  }, JSON.stringify({
    night: { enabled: false }, rules: [], shortcuts,
    pages: [{ id: 'old-engine', title: 'Old engine', widgets: widgets.map((w, i) => ({ id: 'w' + i, ...w })) }],
  }));
  await page.goto('/panel/');
}

/** The parts of a key's ::before that make up the toggle dot or the cover shade. */
const before = (key) => key.evaluate((el) => {
  const s = getComputedStyle(el, '::before');
  return {
    content: s.content, top: s.top, right: s.right, left: s.left, width: s.width, height: s.height,
    opacity: s.opacity, zIndex: s.zIndex, background: s.backgroundColor, image: s.backgroundImage,
    border: s.borderTopWidth, shadow: s.boxShadow,
  };
});

test('without color-mix() a plain key gets its colour layer, and toggle and cover keys keep their ::before', async ({ page }) => {
  await open(page, [
    { type: 'button', x: 0, y: 0, w: 4, h: 6, options: { id: 'plain' } },
    { type: 'button', x: 4, y: 0, w: 4, h: 6, options: { id: 'lamp' } },
    { type: 'button', x: 8, y: 0, w: 4, h: 6, options: { id: 'art', cover: true } },
  ], [
    { id: 'plain', label: 'Plain', icon: '💡', color: '#e11d48' },
    { id: 'lamp', label: 'Lamp', icon: '💡', color: '#e11d48', toggle: true },
    { id: 'art', label: 'Artwork', icon: '🎨', color: '#e11d48', iconRev: 1, iconUpload: true },
  ]);
  const keys = page.locator('[data-id="old-engine"] .w-button .key');
  const plain = keys.nth(0), toggle = keys.nth(1), cover = keys.nth(2);
  await expect(toggle).toHaveClass(/toggle/);
  await expect(cover).toHaveClass(/k-cover/);
  await expect(cover.locator('img.k-bg')).toBeVisible();

  const toggleBefore = await before(toggle), coverBefore = await before(cover);
  expect(toggleBefore.width).toBe('9px'); // the on/off dot

  await page.addStyleTag({ content: fallback('color-mix') });

  // the toggle's dot and the cover's shade are untouched (#723 review: the layer had moved the dot and covered the picture)
  expect(await before(toggle)).toEqual(toggleBefore);
  expect(await before(cover)).toEqual(coverBefore);
  // both still have a frame
  await expect(toggle).toHaveCSS('border-top-width', '1px');
  await expect(cover).toHaveCSS('border-top-width', '1px');
  // a plain key gets its colour from --k on a faded layer behind its content
  const layer = await before(plain);
  expect(layer.content).toBe('""');
  expect(layer.opacity).toBe('0.3');
  expect(layer.zIndex).toBe('-1');
  expect(layer.border).toBe('1px');
  await expect(plain).toHaveCSS('isolation', 'isolate');
});

test('without container units the Now Playing cover keeps a size', async ({ page }) => {
  await open(page, [{ type: 'media', x: 0, y: 0, w: 12, h: 6 }]);
  const art = page.locator('[data-id="old-engine"] .w-media .art-wrap');
  await expect(art).toBeVisible();

  // An engine without container units drops `height: min(58cqh, 34cqw)`: the cover has no height of its own then.
  await page.addStyleTag({ content: '.art-wrap { height: auto; }' });
  expect((await art.boundingBox()).height).toBe(0);

  await page.addStyleTag({ content: fallback('cqh') });
  const box = await art.boundingBox();
  expect(box.height).toBeGreaterThanOrEqual(56);
  expect(box.height).toBeLessThanOrEqual(160);
  expect(box.width).toBeCloseTo(box.height, 0); // still square
});

test('without the inert attribute a Smart Stack still keeps taps out of the cards it is not showing', async ({ page }) => {
  // Chromium before 102: the property does not exist, so compat.js has to supply it
  await page.addInitScript(() => { delete HTMLElement.prototype.inert; });
  await open(page, [{
    type: 'stack', x: 0, y: 0, w: 6, h: 6,
    options: { interval: 0, widgets: [
      { id: 'a', type: 'note', enabled: true, options: { text: 'First' } },
      { id: 'b', type: 'note', enabled: true, options: { text: 'Second' } },
    ] },
  }]);
  const items = page.locator('.stack-item');
  await expect(items).toHaveCount(2);
  await expect(page.locator('style[data-compat-inert]')).toBeAttached();
  await expect(items.nth(0)).not.toHaveAttribute('inert', /.*/);
  await expect(items.nth(1)).toHaveAttribute('inert', '');
  expect(await items.nth(1).locator('.w').evaluate((el) => getComputedStyle(el).pointerEvents)).toBe('none');
  expect(await items.nth(0).locator('.w').evaluate((el) => getComputedStyle(el).pointerEvents)).not.toBe('none');
});

test('the later color-mix() fallbacks give the quota card, the note and the page bar a plain colour', async ({ page }) => {
  const css = CSS.slice(CSS.lastIndexOf('@supports not (color: color-mix'));
  const body = css.slice(css.indexOf('{') + 1, css.lastIndexOf('}'));
  await open(page, [{ type: 'note', x: 0, y: 0, w: 6, h: 6, options: { text: 'Plain', color: '#e11d48' } }]);
  // as such an engine computes the rules above: every color-mix() declaration is invalid
  await page.addStyleTag({ content: '.w-note { background: initial; border: initial; } .note-t { color: inherit; }' + body });
  const note = page.locator('.w-note');
  expect(await note.evaluate((el) => getComputedStyle(el).backgroundColor)).toBe('rgb(16, 19, 26)');
  expect(await note.evaluate((el) => getComputedStyle(el).borderTopStyle)).toBe('solid');
  expect(await note.locator('.note-t').evaluate((el) => getComputedStyle(el).color)).toBe('rgb(241, 245, 249)');
});

test('a button laid out as a column keeps its content stretched where the engine starts buttons at flex-start', async ({ page }) => {
  // Chromium before 109 has button { align-items: flex-start } in its own stylesheet. A rule ahead of the panel's
  // stands in for it: the panel's own rule for buttons has to put it back.
  await page.route('**/panel/style.css', async (route) => {
    const response = await route.fetch();
    await route.fulfill({ response, body: 'button{align-items:flex-start}\n' + await response.text() });
  });
  await open(page, [{ type: 'note', x: 0, y: 0, w: 6, h: 6, options: { text: 'Plain' } }]);
  await page.evaluate(() => window.openOverview());
  const map = page.locator('.ov-map').first();
  await expect(map).toBeVisible();
  // the page's map fills its tile instead of shrinking to the icons in it
  const [mapWidth, tileWidth] = await map.evaluate((el) => [el.offsetWidth, el.parentElement.clientWidth]);
  expect(mapWidth).toBeGreaterThan(tileWidth * 0.8);
});
