// Captures the picture, clip, block and form pages into docs/assets. Run from the repository root after
// `dotnet run --project docs/showcase`. Needs Playwright with Chromium, and ffmpeg with libvpx-vp9 and libwebp.
import { execFileSync } from 'node:child_process';
import { mkdtempSync, rmSync } from 'node:fs';
import { createRequire } from 'node:module';
import { tmpdir } from 'node:os';
import { join, resolve } from 'node:path';
import { pathToFileURL } from 'node:url';

const { chromium } = createRequire(import.meta.url)('playwright');
const output = resolve('docs/showcase/output');
const assets = resolve('docs/assets');
const frames = 48;
const rate = 12;
const ffmpeg = (...args) => execFileSync('ffmpeg', ['-hide_banner', '-loglevel', 'error', '-y', ...args], { stdio: 'inherit' });

ffmpeg('-framerate', `${rate}`, '-i', join(output, 'clip', '%02d.bmp'), '-c:v', 'libvpx-vp9', '-crf', '20', '-b:v', '0',
  '-g', '1', '-pix_fmt', 'yuv420p', join(output, 'harbour.webm'));

const scratch = mkdtempSync(join(tmpdir(), 'showcase-'));
const browser = await chromium.launch();
try {
  const open = async (name, scale) => {
    const page = await browser.newPage({ viewport: { width: 1200, height: 675 }, deviceScaleFactor: scale, colorScheme: 'dark' });
    await page.goto(pathToFileURL(join(output, name)).href);
    const height = await page.evaluate(() => document.body.offsetHeight + 36);
    await page.setViewportSize({ width: 1200, height });
    return page;
  };

  for (const name of ['pictures', 'blocks', 'form']) {
    const page = await open(`${name}.html`, 2);
    const shot = join(scratch, `${name}.png`);
    await page.screenshot({ path: shot, omitBackground: true });
    ffmpeg('-i', shot, '-c:v', 'libwebp', '-quality', '90', join(assets, `showcase-${name}.webp`));
    await page.close();
  }

  const page = await open('video.html', 1);
  for (let i = 0; i < frames; i++) {
    await page.evaluate(frame => window.showFrame(frame), i);
    await page.screenshot({ path: join(scratch, `${String(i).padStart(2, '0')}.png`), omitBackground: true });
  }
  ffmpeg('-framerate', `${rate}`, '-i', join(scratch, '%02d.png'), '-c:v', 'libwebp_anim', '-quality', '82', '-loop', '0',
    join(assets, 'showcase-video.webp'));
} finally {
  await browser.close();
  rmSync(scratch, { recursive: true });
}
