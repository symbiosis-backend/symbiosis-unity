# ARGUS PRIME — registry sprites

Created: 2026-09-07
Generator: built-in image_gen
Orientation: landscape. Text and icons remain Unity UI elements.

- `dlw_registry_window_v1.png`: outer window; RGBA 1672 × 941.
- `dlw_registry_card_v1.png`: reusable inset card; RGBA 1448 × 1086.
- Buttons reuse `../Buttons/dlw_button_smoked_glass_v1.png`.

Both PNGs retain generated transparency. DLWImperialResidencyStationRuntime trims transparent margins in sprite UVs and uses nine-slice borders; source pixels are unchanged. No manual Inspector assignment is needed.

## Window prompt

Use case: stylized-concept. Asset type: production Unity UI sprite, ONE empty LANDSCAPE modal window background for a space game Imperial Registry. Wide 16:9 rounded rectangle with modest corner radius, front orthographic flat view. Smoked midnight navy glass, dark nearly uniform opaque center suitable for readable text, exceptionally thin cool silver-blue rim, restrained soft metallic light along top edge strongest near center, soft inner edge shading. Same family as a minimalist smoked glass space-game button. Elegant understated, not neon, not thick bevel. Single continuous EMPTY surface, NO internal cards, NO buttons, NO words or icons, no symbols, no stars, no background scene. Actual transparent alpha outside the rounded rectangle, NOT a checkerboard pattern. Rectangle fills image with only 8 pixels safe margin, clean straight edges, crisp corners, designed for nine-slice scaling. Output one PNG sprite.

## Card prompt

Use case: stylized-concept. Asset type: production Unity UI sprite. Generate ONE empty inset information card background matching a space-game smoked glass window. LANDSCAPE 4:3 rounded rectangle, front orthographic UI view, modest rounded corners. Dark desaturated midnight blue-black glass with almost uniform dark opaque interior for readable text, exceptionally thin muted silver-blue outline, very subtle diffuse top edge sheen. Much quieter than a primary button, no bright glow, no thick metallic bevel. NO content, NO text, NO icons, NO internal divisions, NO buttons, no stars or scene. Actual transparent alpha outside card, never draw checkerboard. Only 8 pixels transparent margin. Single clean rectangular card intended for nine-slice scaling, smooth undistorted straight borders. Output PNG sprite.
