# PixelFx

Pixel art effects from [pixelfx](https://github.com/patch-gg/pixelfx) (MIT, by Patch and Hugo Duprez; licence in `LICENSE-pixelfx.txt`),
exported as sprite sheets and played in a Unity Canvas. Nothing here depends on a game, so the folder can be copied into any design branch.

## Use
Put a `PixelFxUi` on a RectTransform inside a Canvas. What it plays is drawn as its children, so where the layer sits among its siblings sets what is in front.

```csharp
PixelFxUiEffect fx = layer.Play("boom", new Vector2(0f, 70f), 7f, Color.white);   // name, position, UI units per effect pixel, tint
fx.Tint = new Color(1f, 1f, 1f, 0.5f);       // change colour or alpha while it plays
fx.Rect.localScale = Vector3.one * 1.3f;     // or scale it
fx.Stop();                                   // ends a loop with a short fade
layer.Speed = 6f;                            // the whole layer, e.g. a skipped animation
```
Time is unscaled, so effects keep playing while the game is paused. Use a whole number for the scale so the pixels stay square.

## Effects in `Resources/PixelFx`
| name | pixelfx id | used for |
|---|---|---|
| sunburst | holy/sunburst | loop: gold rays behind the chest |
| boom | arcane/mana-burst, recoloured gold | the chest bursting open |
| collect-burst | pickups/collect-burst | an upgrade landing in its slot |
| confetti | ui/confetti | the finale |

## Add or change an effect
1. Clone pixelfx and `npm install` there. 2. Add a line to `effects.json` (`name`, `id`, optional `seconds`, `fps`, `opts` such as a `palette`).
3. `node "Tools~/export.mjs" <path to the pixelfx checkout>` writes the PNG and JSON into `Resources/PixelFx`. The importer script sets point filtering and no compression.
Preview an effect first with `node tools/render.mjs <id> --no-actor --out <dir>` in the pixelfx checkout.

## Notes
- Many pixelfx effects draw a character, a floor or a prop (`holy/heal` a figure, `status/*` a body on whatever they cover, `ui/level-up` a hero, `pickups/chest-open` its own small chest). Preview each one and pick body-free effects.
- Effects are drawn side-on with a ground line; round bursts and glows suit a UI best.
- Sheets are uncompressed so the pixels stay sharp: about 4 MB for a big one. Trim with `seconds` and `fps` in `effects.json`.
