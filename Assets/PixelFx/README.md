# PixelFx

Pixel art effects (sparks, poofs, explosions, lightning, status loops, heals...) for any of the OurBrick designs.
The effects come from [pixelfx](https://github.com/patch-gg/pixelfx) (MIT, see `LICENSE-pixelfx.txt`): 266 small
code-drawn effects. This folder turns the ones a game needs into sprite sheets and plays them in the world.

It has no dependency on any game code, so the same folder can be copied into each design's branch.

## Play an effect

```csharp
using PixelFx;

PixelFxStage.Play("hit-spark", position);                       // at its own size
PixelFxStage.Play("poof", position, 0.7f);                       // scaled

PixelFxOptions o = PixelFxOptions.Default;
o.Width = 2f;                // as wide as 2 world units, whatever the sheet's size
o.Tint = brickColor;         // multiplies the sheet's colours
o.Rotation = 35f;
o.MaxSeconds = 0.8f;         // cut short, with a fade
PixelFxStage.Play("explosion", position, o);

// A looping effect on something that moves: it follows, and ends when the target is switched off.
o = PixelFxOptions.Default;
o.Follow = brick.transform;
PixelFxHandle burn = PixelFxStage.Play("burning", position, o);
burn.Stop();                 // or leave it; safe to call after it has ended
```

The stage creates itself, pools its sprites and holds at most 72 effects (a new one-shot over that is dropped).
`PixelFxStage.StopAll()` clears everything for a new run. `PixelFxLibrary.Preload(names)` reads sheets ahead of time.

## Effects in this folder

`Resources/PixelFx/<name>.png + .json`, listed in `effects.json`:

| name | from pixelfx | for |
|---|---|---|
| hit-spark | impacts/hit-spark | a hit that does not kill |
| poof | spawn/poof | something breaking (tint it) |
| explosion | explosions/small-explosion | bombs, big kills |
| zap | lightning/zap-hit | a lightning strike (the bolt arrives from the left) |
| burning, infected | fire/spirit-flame, recoloured orange and toxic green | loops on a burning or infected target |
| heal | holy/heal-aoe | a heal (a green ring on the ground) |
| collect | pickups/collect-burst | a pickup |
| level-up | arcane/mana-burst | levelling up (`ui/level-up` also draws a glowing figure, so it is not used) |
| frost-nova | ice/frost-nova | a freeze |

## Add or change an effect

1. Find one in pixelfx (`docs/CATALOG.md`, or `src/fx/<category>/<name>.js` in a checkout).
2. Add a line to `effects.json`: `name`, `id` (`category/name`), and if it needs it `seconds` (trim a long tail),
   `fps` (a lower frame rate means a smaller sheet), `opts` (e.g. `{"palette": ["#102","#215","#43a","#8cf","#fff"]}`).
3. With a pixelfx checkout somewhere (`git clone https://github.com/patch-gg/pixelfx`):
   `node Tools~/export.mjs <path to the checkout>` (Node 18+, no packages). It rewrites every sheet.

The exporter keeps the first `seconds`, crops every frame to the box all the effect's pixels fit in, and writes the
sheet and an Aseprite-style JSON with the frame rate, loop flag and pivot (the point the effect happens at).

Notes on the effects:
- They are drawn side-on, standing on a ground line, with smoke that rises. Round ones (sparks, poofs, bursts) suit a
  top-down field; ones that rise or fall look wrong when rotated, so check them in the game.
- The `status/*` effects are drawn onto a character's body (a poisoned one draws a little standing figure), so they do not suit objects. Use a plain flame or cloud with a palette instead.
- Some include game UI in the picture (pixelfx's `ui/coin-collect` draws a counter). Look at an effect before using it.
- Sheets are loaded as uncompressed point-filtered textures (`Editor/PixelFxTextureSettings.cs`), so mind the sheet
  size on phones: `explosion` and `level-up` are about 4 MB each in memory.
