#!/usr/bin/env node
// Exports pixelfx effects as Unity-ready sprite sheets.
//
//   node Tools~/export.mjs <path to a pixelfx checkout> [effects.json] [out dir]
//
// For every entry in effects.json it renders the effect with pixelfx's own code, keeps the first `seconds`
// (the long tails of smoke are mostly empty), crops every frame to the box that holds all the pixels the
// effect ever draws (so the sheet is much smaller), and writes <name>.png + <name>.json. The JSON is
// Aseprite style, with the effect's frame rate, loop flag and pivot under meta.pixelfx.
//
// pixelfx: https://github.com/patch-gg/pixelfx (MIT). Needs Node 18 or newer, no packages.

import { readFileSync, mkdirSync, writeFileSync } from "node:fs";
import { join, resolve, dirname } from "node:path";
import { pathToFileURL, fileURLToPath } from "node:url";

const [repoArg, manifestArg, outArg] = process.argv.slice(2);
if (!repoArg) {
  console.error("usage: node export.mjs <pixelfx checkout> [effects.json] [out dir]");
  process.exit(1);
}
const here = dirname(fileURLToPath(import.meta.url));
const repo = resolve(repoArg);
const manifestPath = resolve(manifestArg ?? join(here, "..", "effects.json"));
const outDir = resolve(outArg ?? join(here, "..", "Resources", "PixelFx"));
const load = (rel) => import(pathToFileURL(join(repo, rel)).href);

const { loadEffect, renderFrames } = await load("tools/lib/fxlib.mjs");
const { encodePNG } = await load("tools/lib/png.mjs");
const manifest = JSON.parse(readFileSync(manifestPath, "utf8"));

const names = new Set();
let failed = 0;
mkdirSync(outDir, { recursive: true });

for (const entry of manifest.effects) {
  try {
    if (names.has(entry.name)) throw new Error("duplicate name " + entry.name);
    names.add(entry.name);

    const fx = await loadEffect(entry.id);
    const r = renderFrames(fx, { actor: false, fps: entry.fps, options: entry.opts, bg: "none" });
    const keep = entry.seconds ? Math.min(r.n, Math.round(entry.seconds * r.fps) + 1) : r.n;
    const frames = r.frames.slice(0, keep);

    // The box that holds every pixel the effect draws in any kept frame.
    let x0 = r.w, y0 = r.h, x1 = -1, y1 = -1;
    for (const f of frames) {
      const px = f.clear;
      for (let y = 0; y < r.h; y++) {
        for (let x = 0; x < r.w; x++) {
          if (px[(y * r.w + x) * 4 + 3] > 3) {
            if (x < x0) x0 = x;
            if (x > x1) x1 = x;
            if (y < y0) y0 = y;
            if (y > y1) y1 = y;
          }
        }
      }
    }
    if (x1 < 0) throw new Error("the effect draws nothing");
    x0 = Math.max(0, x0 - 1); y0 = Math.max(0, y0 - 1);
    x1 = Math.min(r.w - 1, x1 + 1); y1 = Math.min(r.h - 1, y1 + 1);
    const w = x1 - x0 + 1, h = y1 - y0 + 1;

    // A grid no wider than 4096 pixels and as square as it can be.
    const n = frames.length;
    const cols = Math.max(1, Math.min(n, Math.floor(4096 / w), Math.ceil(Math.sqrt((n * h) / w))));
    const rows = Math.ceil(n / cols);
    const sheet = new Uint8ClampedArray(cols * w * rows * h * 4);
    const json = { frames: [], meta: {} };
    frames.forEach((f, i) => {
      const gx = (i % cols) * w, gy = Math.floor(i / cols) * h;
      for (let y = 0; y < h; y++) {
        const src = ((y0 + y) * r.w + x0) * 4, dst = ((gy + y) * cols * w + gx) * 4;
        sheet.set(f.clear.subarray(src, src + w * 4), dst);
      }
      json.frames.push({
        filename: `${entry.name} ${i}`, frame: { x: gx, y: gy, w, h }, rotated: false, trimmed: false,
        spriteSourceSize: { x: 0, y: 0, w, h }, sourceSize: { w, h }, duration: Math.round(1000 / r.fps),
      });
    });

    const origin = fx.meta.origin;
    json.meta = {
      app: "https://github.com/patch-gg/pixelfx", image: `${entry.name}.png`, format: "RGBA8888",
      size: { w: cols * w, h: rows * h }, scale: "1",
      frameTags: [{ name: entry.name, from: 0, to: n - 1, direction: "forward" }],
      pixelfx: {
        id: entry.id, name: fx.meta.name, fps: r.fps, loop: !!fx.meta.loop, frames: n,
        frameSize: [w, h], pivot: [origin[0] - x0, origin[1] - y0], columns: cols,
      },
    };

    writeFileSync(join(outDir, `${entry.name}.png`), encodePNG(cols * w, rows * h, sheet));
    writeFileSync(join(outDir, `${entry.name}.json`), JSON.stringify(json));
    console.log(`${entry.name.padEnd(12)} ${entry.id.padEnd(28)} ${n} frames at ${r.fps} fps, ${w}x${h}, sheet ${cols * w}x${rows * h}`);
  } catch (e) {
    failed++;
    console.error(`${entry.name ?? entry.id}  FAILED: ${e.stack ?? e}`);
  }
}
process.exit(failed ? 1 : 0);
