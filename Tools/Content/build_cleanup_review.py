"""Build an offline visual review package from the verified cleanup archives."""
from pathlib import Path
from html import escape
from urllib.parse import quote
import hashlib, json, shutil, re

root=Path(__file__).resolve().parents[2]
output=root/'output/cleanup-review-2026-11-28'
output.mkdir(parents=True,exist_ok=True)
all_rows=[];groups=[]
for suffix in ['', '-ui']:
 archive=root/('Archive/legacy-resources-2026-11-28'+suffix)
 manifest=json.loads((archive/'manifest.json').read_text(encoding='utf-8'))
 for row in manifest['files']:
  src=archive/row['path'];dst=output/row['path']
  assert hashlib.sha256(src.read_bytes()).hexdigest()==row['sha256']
  dst.parent.mkdir(parents=True,exist_ok=True)
  if dst.exists():assert hashlib.sha256(dst.read_bytes()).hexdigest()==row['sha256']
  else:shutil.copy2(src,dst)
  assert hashlib.sha256(dst.read_bytes()).hexdigest()==row['sha256']
  all_rows.append(row)
 groups.extend(manifest['roots'])
(output/'manifest.json').write_text(json.dumps(dict(date='2026-11-28',files=all_rows,sourceBytes=sum(r['bytes'] for r in all_rows)),indent=2),encoding='utf-8')
descriptions={
 '3D':'Экспериментальные модели Сот и таверны. С 24 октября отключены; сейчас станции используют 2D/векторный арт. Исходники сохранены.',
 'Concepts':'Концепты без ссылок из игрового кода и сцен.',
 'CopperTowerV157':'Предыдущий набор слоёв. Активное оформление — CopperTowerV186; действующие focus-маски v157 сохранены в игре.',
 'Hive02VectorV38':'Старый набор векторных слоёв без игровых или сериализованных ссылок.',
 'PlayerCapsuleV23':'Прежний вариант капсулы. Действующий загрузчик использует PlayerCapsuleV45.',
 'PlayerCapsuleV26':'Промежуточный вариант капсулы. Действующий загрузчик использует PlayerCapsuleV45.',
 'WideLogoV04':'Старый логотип, заменён на V05.',
 'MainMenuSettingsV01':'Прежний вариант оформления настроек, заменён на V02.',
 'WarmSeamWindowV01':'Неиспользуемый ранний вариант оконной рамки.',
}
cards=[]
for group in groups:
 rows=[r for r in all_rows if r['path']==group or r['path'].startswith(group+'/')]
 images=[]
 for row in rows:
  path=Path(row['path'])
  if path.suffix=='.meta':continue
  preview=None;caption=''
  if path.suffix.lower() in ['.png','.jpg','.jpeg','.svg','.webp']:
   preview=row['path']
  elif path.suffix.lower()=='.fbx':
   candidates=sorted((root/'Assets/Art/DynastyLegacy/3D/Sector12').rglob(path.stem+'_Preview.png'))
   if not candidates:candidates=sorted((root/'Assets/Art/DynastyLegacy/3D/Sector12').rglob(path.stem+'_Top.png'))
   if candidates:
    dst=output/'ModelPreviews'/candidates[0].name;dst.parent.mkdir(exist_ok=True)
    shutil.copy2(candidates[0],dst);preview=dst.relative_to(output).as_posix();caption='Справочный рендер модели; не отдельный удалённый файл.'
  link=quote(row['path'],safe='/')
  visual=f'<img loading="lazy" src="{quote(preview,safe="/")}" alt="{escape(path.name)}">' if preview else '<div class="file">3D / файл</div>'
  images.append(f'<a class="tile" href="{link}"><div class="image">{visual}</div><b>{escape(path.name)}</b><small>{row["bytes"]/1024:.1f} КБ · открыть оригинал</small><small>{escape(caption)}</small></a>')
 name=Path(group).name
 reason=descriptions.get(name,'Устаревший вариант, заменён актуальной версией: интерьер v186, focus v2 или плашка V05. Все действующие варианты сохранены.')
 cards.append(f'<section><h2>{escape(name)}</h2><p>{escape(reason)}</p><code>{escape(group)}</code><div class="grid">'+''.join(images)+'</div></section>')
count=sum(not r['path'].endswith('.meta') for r in all_rows)
html='''<!doctype html><html lang="ru"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Проверка очистки Symbiosis — 28.11.2026</title>
<style>body{margin:0;background:#171c1f;color:#ece4d5;font:16px system-ui}main{max-width:1500px;margin:auto;padding:32px}h1{color:#efc477}h2{margin-bottom:6px}p{line-height:1.6;max-width:1000px}code,small{color:#acb6b9}section{border-top:1px solid #58615c;margin-top:32px;padding-top:20px}.grid{display:grid;grid-template-columns:repeat(auto-fill,minmax(230px,1fr));gap:14px;margin-top:18px}.tile{background:#272f31;border:1px solid #525c58;border-radius:8px;overflow:hidden;color:inherit;text-decoration:none;display:flex;flex-direction:column}.tile b,.tile small{padding:6px 12px;overflow-wrap:anywhere}.tile:hover{border-color:#efc477}.image{height:190px;background:repeating-conic-gradient(#333c3e 0% 25%,#252d2f 0% 50%) 50%/24px 24px;display:grid;place-items:center}img{max-width:100%;max-height:190px;object-fit:contain}.file{color:#a5b4b8}.notice{border:1px solid #8b7046;background:#312d23;padding:18px;border-radius:8px}</style><main>'''
html+=f'<h1>Что вынесено из сборки</h1><p>{count} файлов ресурсов + метаданные, всего {sum(r["bytes"] for r in all_rows)/1048576:.1f} МиБ исходников. Ни один файл не уничтожен.</p>'
html+='<div class="notice">Это копия всех убранных файлов для вашей проверки. Оригиналы архива также сохранены внутри проекта вне Assets. Нажмите на картинку, чтобы открыть исходный файл. Для возврата скажите название файла или папки. Иконки карты, текущие интерьеры, локализации и игровые конфигурации не удалялись.</div>'
html+=''.join(cards)+'</main></html>'
(output/'ОТКРЫТЬ_ОТЧЕТ.html').write_text(html,encoding='utf-8')
(output/'README.txt').write_text('Проверка очистки Symbiosis, 2026-11-28.\nОткройте ОТКРЫТЬ_ОТЧЕТ.html для просмотра картинок.\nВсе оригиналы и .meta находятся в Assets по прежним путям. manifest.json содержит размеры и SHA256.\nВнутри проекта архивы сохранены в Archive/legacy-resources-2026-11-28 и одноимённой папке с суффиксом -ui.\nДля полного возврата: python Tools/Content/archive_legacy_resources.py --restore; затем python Tools/Content/archive_legacy_resources.py --batch ui --restore. Скрипт не заменяет существующие файлы.\nПапка ModelPreviews содержит справочные рендеры моделей, а не дополнительные удалённые файлы.\n',encoding='utf-8')
print('Review package:',output)
print('Resources:',count,'all files:',len(all_rows))
