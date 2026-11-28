"""Small local loading previews derived from existing approved game art; no recoloring."""
from pathlib import Path
from PIL import Image
import base64, hashlib, io, json, uuid

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'Assets/Resources/Content/LoadingPreview'
DOC = ROOT / 'Docs/optimization/full-content-2026-11-28'

def meta(path, folder=False):
    dest = Path(str(path) + '.meta')
    if not dest.exists():
        dest.write_text('fileFormatVersion: 2\nguid: ' + uuid.uuid4().hex + ('\nfolderAsset: yes\n' if folder else '\n'), encoding='utf-8')

def source(name):
    direct = ROOT / ('Assets/Resources/' + name + '.png')
    if direct.exists(): return direct
    moved = ROOT / 'Assets/RemoteContent/HomeInteriors' / (Path(name).name + '.png')
    if moved.exists(): return moved
    raise FileNotFoundError(name)

def main():
    OUT.mkdir(parents=True, exist_ok=True); DOC.mkdir(parents=True, exist_ok=True); meta(OUT, True)
    rows = [
        ('sector34', 'DynastyLegacy/dlw_slums_reputation_emblem_v7', ['Сектор 34 — Трущобы','Sector 34 — The Slums','Sektör 34 — Varoşlar','Sektor 34 — Die Slums']),
        ('warm-seam','DynastyLegacy/MobileRaster/SlumsHive01/dlw_slums_hive_01_sector_palette_art4_v01',['Улей «Тёплый Шов»','Warm Seam hive','Sıcak Dikiş kovanı','Wohnkolonie Warme Naht']),
        ('management','DynastyLegacy/UI/dlw_home_management_interior_v82',['Управление жильём','Home management','Konut yönetimi','Wohnungsverwaltung']),
        ('bedroom','DynastyLegacy/dlw_lastlight_rest_interior_v117',['Личная комната','Private room','Kişisel oda','Eigenes Zimmer']),
        ('hygiene','DynastyLegacy/dlw_slums_hygiene_interior_v173',['Комната гигиены','Hygiene room','Hijyen Odası','Hygieneraum']),
        ('personal-storage','DynastyLegacy/UI/dlw_personal_storage_interior_v71',['Личное хранилище','Personal storage','Kişisel depo','Persönliches Lager'])
    ]
    descriptions = [
        'Тем, кто строит дом там, где другие видят лишь металлолом.\nЗдесь умеют начинать заново. Ваша история начинается здесь.',
        'To those who build a home where others see only scrap.\nHere, people know how to start again. Your story begins here.',
        'Başkalarının yalnızca hurda gördüğü yerde yuva kuranlara.\nBurada yeniden başlamayı bilirler. Hikâyen burada başlıyor.',
        'Für jene, die ein Zuhause bauen, wo andere nur Schrott sehen.\nHier beginnt man neu. Deine Geschichte beginnt hier.'
    ]
    info={
        'warm-seam':[
            'Между старыми модулями горят жилые огни. В «Тёплом Шве» чужие голоса постепенно становятся знакомыми — а временное пристанище может стать домом.',
            'Lights glow between old modules. In Warm Seam, unfamiliar voices slowly become familiar — and a temporary shelter may begin to feel like home.',
            'Eski modüllerin arasında yaşam ışıkları yanar. Sıcak Dikiş’te yabancı sesler zamanla tanıdık gelir; geçici bir sığınak yuvaya dönüşebilir.',
            'Zwischen alten Modulen leuchten Fenster. In der Warmen Naht werden fremde Stimmen vertraut — und aus einer Bleibe kann ein Zuhause werden.'],
        'management':[
            'Здесь следят за состоянием комнат, хранят материалы и планируют улучшения. Дом восстанавливается с вашей помощью.',
            'Check the rooms, store materials and plan improvements. This home comes back to life with your help.',
            'Odaların durumunu kontrol et, malzemeleri sakla ve iyileştirmeleri planla. Bu ev senin yardımınla canlanır.',
            'Prüfe die Zimmer, lagere Material und plane Verbesserungen. Mit deiner Hilfe wird dieses Haus wieder lebendig.'],
        'bedroom':[
            'За стеной по-прежнему живёт большой космос. Но здесь можно закрыть дверь, раскрыть книгу и на время позволить звёздам подождать.',
            'Beyond the wall, the wide cosmos carries on. Here, you can close the door, open a book and let the stars wait for a little while.',
            'Duvarın ardında koca evren yaşamaya devam eder. Burada kapıyı kapatabilir, bir kitap açabilir ve yıldızları bir süre bekletebilirsin.',
            'Hinter der Wand geht das große Weltall seinen Gang. Hier kannst du die Tür schließen, ein Buch öffnen und die Sterne kurz warten lassen.'],
        'hygiene':[
            'Долгие перелёты оставляют следы. Здесь можно привести себя в порядок — прежде чем новый день снова позовёт вас на станции и чужие палубы.',
            'Long flights leave their mark. Freshen up here before another day calls you back to stations and unfamiliar decks.',
            'Uzun yolculuklar iz bırakır. Yeni bir gün seni yeniden istasyonlara ve yabancı güvertelere çağırmadan önce burada kendine çeki düzen verebilirsin.',
            'Lange Flüge hinterlassen Spuren. Mach dich hier frisch, bevor ein neuer Tag dich wieder zu Stationen und fremden Decks ruft.'],
        'personal-storage':[
            'Отдельное помещение для вещей, которым не обязательно путешествовать вместе с вами. У каждого дома есть свои запасы.',
            'A room for things that do not need to travel with you. Every home has supplies of its own.',
            'Seninle yolculuk etmesi gerekmeyen eşyalar için ayrı bir oda. Her evin kendine ait erzakı vardır.',
            'Ein Raum für Dinge, die nicht mitreisen müssen. Jedes Zuhause hat seine eigenen Vorräte.']
    }
    extra_meta={}
    faction_file=DOC/'faction-slides.json'
    if faction_file.exists():
        rows=[row for row in rows if row[0] not in ('management','personal-storage')]
        extras=json.loads(faction_file.read_text(encoding='utf-8'))['slides']
        insertion=[]
        for item in extras:
            extra_meta[item['id']]=item
            insertion.append((item['id'],item['sourceResourceKey'],[item['title'+lang] for lang in ('Ru','En','Tr','De')]))
            info[item['id']]=[item['description'+lang] for lang in ('Ru','En','Tr','De')]
        rows=rows[:2]+insertion+rows[2:]
    world_file=DOC/'world-slides.json'
    if world_file.exists():
        extras=json.loads(world_file.read_text(encoding='utf-8'))['slides']
        insertion=[]
        for item in extras:
            if item['id'] in {row[0] for row in rows}: raise ValueError('Duplicate world slide '+item['id'])
            extra_meta[item['id']]=item
            insertion.append((item['id'],item['sourceResourceKey'],[item['title'+lang] for lang in ('Ru','En','Tr','De')]))
            info[item['id']]=[item['description'+lang] for lang in ('Ru','En','Tr','De')]
        rows=rows[:-2]+insertion+rows[-2:]
    items, receipt = [], []
    for identifier, key, titles in rows:
        original = source(key)
        image = Image.open(original).convert('RGBA')
        if identifier=='warm-seam' and image.getbbox(): image=image.crop(image.getbbox())
        data = io.BytesIO()
        emblem=identifier in ('sector34','empire-solaris','eternal-shadows')
        extra=extra_meta.get(identifier,{})
        station=identifier in ('warm-seam','sector-4-military-complex') or extra.get('kind') in ('station','ship','gate')
        cutout=bool(extra.get('transparent'))
        if cutout and image.getextrema()[3][0] == 255: raise ValueError('Expected transparent art: '+key)
        if cutout and image.getbbox(): image=image.crop(image.getbbox())
        if emblem or station or cutout:
            image.thumbnail((512,512) if emblem else (720,540),Image.Resampling.LANCZOS)
            image.save(data,format='PNG',optimize=True)
        else:
            image.thumbnail((960,540),Image.Resampling.LANCZOS)
            background=Image.new('RGBA',image.size,(31,38,37,255)); background.alpha_composite(image)
            background.convert('RGB').save(data,format='JPEG',quality=83,optimize=True)
        output = OUT / (identifier + '.bytes'); output.write_bytes(data.getvalue()); meta(output)
        item={'id':identifier,'imageResource':'Content/LoadingPreview/'+identifier,'dedication':identifier=='sector34','emblem':emblem,'station':station,'cutout':cutout,'kind':extra.get('kind','')}
        for n,lang in enumerate(('Ru','En','Tr','De')):
            item['title'+lang]=titles[n]; item['description'+lang]=descriptions[n] if identifier=='sector34' else info[identifier][n]
        items.append(item)
        receipt.append({'id':identifier,'source':original.relative_to(ROOT).as_posix(),'sourceSha256':hashlib.sha256(original.read_bytes()).hexdigest(),'previewBytes':len(data.getvalue()),'previewSha256':hashlib.sha256(data.getvalue()).hexdigest()})
    manifest=ROOT/'Assets/Resources/Content/loading-gallery.json'
    manifest.write_text(json.dumps({'items':items},ensure_ascii=False,indent=2),encoding='utf-8');meta(manifest)
    (DOC/'loading-art-selection.json').write_text(json.dumps({'date':'2026-11-28','note':'Existing game art, original lighting/colors, thumbnail resize only. Sector34 first.','items':receipt},ensure_ascii=False,indent=2),encoding='utf-8')
    preview_items=[]
    for item in items:
        image=Image.open(ROOT/('Assets/Resources/'+item['imageResource']+'.bytes'))
        image.thumbnail((320,320) if item.get('emblem') else (560,320),Image.Resampling.LANCZOS)
        buffer=io.BytesIO()
        image.save(buffer,format='WEBP',quality=80,method=6);mime='image/webp'
        preview_items.append(dict(item)|{'image':'data:'+mime+';base64,'+base64.b64encode(buffer.getvalue()).decode(),'aspect':image.width/image.height})
    logos={}
    for key,name in [('compact','dls-compact'),('full','title-full'),('l','title-l'),('s','title-s')]:
        image=Image.open(ROOT/('Assets/Resources/DynastyLegacy/WideLogoV05/'+name+'.png'))
        image=image.resize((image.width//2,96),Image.Resampling.LANCZOS)
        buffer=io.BytesIO();image.save(buffer,format='PNG',optimize=True)
        logos[key]='data:image/png;base64,'+base64.b64encode(buffer.getvalue()).decode()
    template=(DOC/'loading-gallery-template.html').read_text(encoding='utf-8')
    frames={}
    for name,file in [('art','CharacterSelectionV01/card-shell'),('button','CharacterSelectionV01/row-shell')]:
        frames[name]='data:image/png;base64,'+base64.b64encode((ROOT/('Assets/Resources/DynastyLegacy/'+file+'.png')).read_bytes()).decode()
    template=template.replace('__DLW_BODY_FONT__','data:font/ttf;base64,'+base64.b64encode((ROOT/'Assets/Resources/Fonts/Philosopher-Regular.ttf').read_bytes()).decode())
    fragment=template.replace('__DLW_GALLERY_DATA__',json.dumps({'items':preview_items,'logo':logos,'frames':frames},ensure_ascii=False,separators=(',',':')))
    if len(fragment.encode('utf-8'))>1_000_000: raise ValueError('Inline preview exceeds 1 MB')
    (DOC/'loading-gallery-preview.html').write_text(fragment,encoding='utf-8')
    # Archive only our generated, superseded thumbnails. Original game art is unchanged.
    valid={item['id'] for item in items}
    archive=DOC/'retired-generated-previews'; archive.mkdir(exist_ok=True)
    for old in OUT.glob('*.bytes'):
        if old.stem in valid: continue
        for file in (old,Path(str(old)+'.meta')):
            if not file.exists(): continue
            destination=archive/file.name
            if destination.exists():
                if destination.read_bytes()!=file.read_bytes(): raise RuntimeError('Archive collision '+str(destination))
                file.unlink()
            else: file.rename(destination)
    print(json.dumps({'slides':len(items),'previewBytes':sum(r['previewBytes'] for r in receipt)},ensure_ascii=False))

if __name__ == '__main__': main()
