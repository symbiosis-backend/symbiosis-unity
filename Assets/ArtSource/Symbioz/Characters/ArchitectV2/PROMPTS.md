# Architect V2 — ImageGen manifest

Generation mode: built-in ImageGen with one isolated character frame per call.

## Project references

- `Assets/Resources/SymbiozTiles/architect-directions-v1-source.png`
- `Assets/Resources/SymbiozTiles/architect-walk-pack-v16.png`
- Runtime camera: orthographic isometric, pitch `60°`, yaw `45°`.

## Locked character design

Young adult male Architect with short dark chestnut hair, a cobalt-blue practical
work jacket, dark charcoal work trousers, a brown leather belt, one compact tool
pouch on his right hip, and sturdy brown work boots. No backpack, weapon, cape,
ground, cast shadow, text, UI, or extra prop.

Rendering: polished hand-painted 2D stylized realism, readable mobile-game
silhouette, soft upper-left lighting, consistent with the rustic isometric
Dynasty Legacy — Symbiosis world.

## Shared composition prompt

One character and one pose on a square canvas. Orthographic elevated isometric
view matching a `60°` pitch and `45°` world yaw. Full hair, hands, tools, boots,
heels, and soles visible. Generous padding. Centered x-axis. No crop, motion blur,
perspective distortion, sprite sheet, contact sheet, scenery, watermark, or logo.

Source backdrop: perfectly flat solid `#ff00ff` chroma key without gradients,
texture, floor plane, reflections, or shadows.

## Generated poses

- `idle-down`: neutral stance facing the viewer/down-screen.
- `idle-up`: neutral stance facing away/up-screen.
- `idle-left`: neutral clean left profile.
- `idle-right`: corrected neutral right profile; pouch shifted rearward and
  visible arm/hand kept completely separate in front of the thigh.
- `walk-down`: mid-stride toward viewer, left leg forward.
- `walk-up`: mid-stride away from viewer, left leg forward.
- `walk-left`: mid-stride left, left leg forward.
- `walk-right`: mid-stride right, right leg forward.
- `walk-down-b`: opposing stride toward viewer, image-left leg forward.
- `walk-up-b`: opposing stride away, image-left leg trailing in foreground.
- `walk-left-b`: passing phase left, moving boot lifted.
- `walk-right-b`: passing phase right, moving boot lifted.

For all B phases, reverse the leading leg and opposing arm motion from phase A.
For side views, prefer a readable passing pose with one planted supporting boot
and the other boot lifted forward. Never allow a hand or forearm to pass beneath,
behind, through, or merge with the tool pouch.

## Final sprite normalization

- Canvas: `1024 × 1024` RGBA PNG.
- Visible character height: `800 px`.
- Character centered horizontally.
- Top of visible silhouette: `y = 120`.
- Lowest visible boot sole: `y = 920`.
- Transparent bottom margin: `104 px`.

## Alpha extraction note

Do not use a wide soft-matte opaque threshold when skin tones become partially
transparent. For the corrected right-profile frames, use the hard chroma mask
with tolerance `30`, then erode only the alpha boundary by `1 px`. Preserve the
original RGB colors. This keeps faces, hands, hair, clothing, and tools fully
opaque while removing the magenta edge.

The original unsuffixed `walk-*` files are phase A. The `walk-*-b` files are
phase B. Use `idle -> A -> idle -> B` so both legs and opposing arm swings take
part in the loop. Additional phases should reuse the relevant idle, A, and B
images as identity references and preserve the same canvas alignment.

## Runtime atlas packaging

- Runtime atlases are `1024 × 2048` RGBA PNGs with a `4 × 8` grid of
  `256 × 256` cells.
- Each source frame is trimmed, resized to `168 px` visible height, centered,
  and placed on a shared foot baseline with an `18 px` bottom margin.
- Walk columns are `idle -> phase A -> idle -> phase B`.
- Runtime uses the four cardinal views. The unused diagonal rows contain the
  nearest left/right fallback so the existing eight-row UV layout remains valid.
- Final individual frames live in `Processed` outside `Resources`; only the two
  packed atlases are loaded at runtime.
