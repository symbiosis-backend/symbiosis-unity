# Силуэты снаряжения — 2026-09-08

Созданы встроенным imagegen. Мужской и женский PNG подключены в BuildBodySilhouette.
Генератор вернул непрозрачный фон; исходные одобренные картинки сохранены без редактирования.
EquipmentHologram.shader использует additive UI blending, чтобы чёрный фон не закрывал панель.
Для владельца выбирается явный Gender профиля; если пол не задан, используется female_ в portraitId.
Для online NPC без поля пола используется female_ в portraitId. Отсутствующие данные дают мужской вариант.
Типы пустых слотов рисуются общими кодовыми пиктограммами equip-*; занятые показывают sprite предмета.

## Промпты

Use case: stylized-concept. Asset type: transparent PNG sprite for a sci-fi RPG equipment screen. Create a refined front-facing full-body human mannequin silhouette, neutral adult proportions, head torso hands fingers legs feet anatomically recognizable, standing symmetrical with arms slightly separated from body and legs slightly apart. Sleek subtle fitted spacesuit contour, no armor equipment, no face details, no logos. Monochrome muted teal blue holographic silhouette with fine cyan edge light and restrained internal anatomical contour lines, low contrast interior. Elegant minimalist premium UI illustration, clearly human not a stick figure or rounded blocks. Full figure centered, portrait canvas, small transparent margins. True alpha transparent background, no backdrop, no checkerboard, no UI buttons, no text, no floor, no cast shadow.

Female:
Use case: stylized-concept. Asset type: transparent PNG sprite for a sci-fi RPG equipment screen. Create a refined front-facing full-body FEMALE human mannequin silhouette, adult woman with natural realistic proportions, recognizable feminine shoulders waist hips, head torso hands fingers legs feet anatomically recognizable, standing symmetrical with arms slightly separated from body and legs slightly apart. Sleek subtle fitted spacesuit contour, fully covered neutral mannequin, no armor equipment, no face details, no logos. Monochrome muted teal blue holographic silhouette with fine cyan edge light and restrained internal anatomical contour lines, low contrast interior. Elegant minimalist premium UI illustration, clearly human not a stick figure or rounded blocks. Full figure centered, portrait canvas, small transparent margins. True alpha transparent background, no backdrop, no checkerboard, no UI buttons, no text, no floor, no cast shadow. Match masculine companion silhouette in neutral front view, teal hue and scale.
