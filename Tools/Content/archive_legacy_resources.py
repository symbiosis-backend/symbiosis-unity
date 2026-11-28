"""Archive a reviewed legacy-resource allowlist, preserving assets and GUID metadata.
Default is audit-only. --apply moves into Archive outside Assets; --restore restores it.
"""
from pathlib import Path
import argparse, hashlib, json, re, shutil

ROOTS = [
 'Assets/Resources/DynastyLegacy/3D',
 'Assets/Resources/DynastyLegacy/Concepts',
 'Assets/Resources/DynastyLegacy/CopperTowerV157',
 'Assets/Resources/DynastyLegacy/Hive02VectorV38',
 'Assets/Resources/DynastyLegacy/PlayerCapsuleV23',
 'Assets/Resources/DynastyLegacy/PlayerCapsuleV26',
 'Assets/Resources/DynastyLegacy/WideLogoV04',
 'Assets/Resources/DynastyLegacy/MainMenuSettingsV01',
 'Assets/Resources/DynastyLegacy/WarmSeamWindowV01',
] + [f'Assets/Resources/DynastyLegacy/UI/dlw_blind_beacon_market_focus_{key}_v166.png' for key in ['Contact','Market','Work']]
TEXT = {'.unity','.prefab','.asset','.mat','.controller','.anim','.json','.cs','.meta','.shader','.overridecontroller','.playable'}
UI_ROOTS = [f'Assets/Resources/DynastyLegacy/UI/dlw_copper_tower_lobby_interior_v{v}.png' for v in [154,157]] + [
 f'Assets/Resources/DynastyLegacy/UI/dlw_lastlight_entry_focus_{key}_v45.png'
 for key in ['Storage','DiningShop','DiningServices','Kitchen','Dining','DiningWork','Games','Reception']
] + [f'Assets/Resources/DynastyLegacy/UI/SlumsShipPlaqueV0{v}' for v in [1,2,3,4]]

def digest(path):
 return hashlib.sha256(path.read_bytes()).hexdigest()

def contained(path, parent):
 path.resolve().relative_to(parent.resolve())
 return path

def main():
 parser=argparse.ArgumentParser()
 parser.add_argument('--apply',action='store_true')
 parser.add_argument('--restore',action='store_true')
 parser.add_argument('--batch',choices=['core','ui'],default='core')
 args=parser.parse_args()
 assert not(args.apply and args.restore)
 root=Path(__file__).resolve().parents[2]
 roots=ROOTS if args.batch=='core' else UI_ROOTS
 suffix='' if args.batch=='core' else '-ui'
 assets=root/'Assets'; archive=root/('Archive/legacy-resources-2026-11-28'+suffix)
 report=root/('Docs/optimization/assets-2026-11-28/archive-plan'+suffix+'.json')
 if args.restore:
  manifest=json.loads((archive/'manifest.json').read_text(encoding='utf-8'))
  for row in manifest['files']:
   src=contained(archive/row['path'],archive);dst=contained(root/row['path'],assets)
   assert src.is_file() and digest(src)==row['sha256'],src
   assert not dst.exists(),dst
  for row in manifest['files']:
   src=archive/row['path'];dst=root/row['path'];dst.parent.mkdir(parents=True,exist_ok=True);shutil.move(str(src),str(dst))
  print('Restored',len(manifest['files']),'files without replacing existing files.')
  return
 paths=set()
 for name in roots:
  p=contained(root/name,assets)
  assert p.exists(),p
  if p.is_dir():paths.update(x for x in p.rglob('*') if x.is_file())
  else:paths.add(p)
  if Path(str(p)+'.meta').exists():paths.add(Path(str(p)+'.meta'))
 selected={p.relative_to(root).as_posix() for p in paths}
 guids={}
 for p in paths:
  if p.suffix=='.meta':
   m=re.search(r'^guid: ([0-9a-f]{32})$',p.read_text(encoding='utf-8',errors='replace'),re.M)
   if m:guids[m.group(1)]=p.relative_to(root).as_posix()[:-5]
 blockers=[]
 for p in assets.rglob('*'):
  if not p.is_file() or p.suffix.lower() not in TEXT or p.relative_to(root).as_posix() in selected:continue
  text=p.read_text(encoding='utf-8',errors='replace')
  hits=set(re.findall(r'\b[0-9a-f]{32}\b',text)) & guids.keys()
  if hits:blockers.append({'file':p.relative_to(root).as_posix(),'assets':[guids[g] for g in sorted(hits)]})
  if p.suffix=='.cs' and '/Editor/' not in p.as_posix():
   for name in roots:
    resource=name.split('/Resources/',1)[1]
    if Path(name).suffix:resource=resource.rsplit('.',1)[0]
    if resource in text:blockers.append({'file':p.relative_to(root).as_posix(),'runtimePath':resource})
 rows=[dict(path=p.relative_to(root).as_posix(),bytes=p.stat().st_size,sha256=digest(p)) for p in sorted(paths)]
 result=dict(date='2026-11-28',roots=roots,files=rows,sourceBytes=sum(r['bytes'] for r in rows),blockers=blockers,
             proof='Reviewed allowlist + runtime folder/path check + external GUID scan. Dynamic family decisions reviewed separately in cleanup report.')
 report.parent.mkdir(parents=True,exist_ok=True);report.write_text(json.dumps(result,indent=2),encoding='utf-8')
 print('Files:',len(rows),'source MiB:',round(result['sourceBytes']/1048576,2),'blockers:',len(blockers))
 if blockers:
  print(json.dumps(blockers[:15],indent=2));raise SystemExit(2)
 if not args.apply:return
 assert not archive.exists(),'Archive already exists; never overwrite.'
 archive.mkdir(parents=True)
 (archive/'manifest.json').write_text(json.dumps(result,indent=2),encoding='utf-8')
 for row in rows:
  src=contained(root/row['path'],assets);dst=contained(archive/row['path'],archive)
  assert digest(src)==row['sha256'] and not dst.exists()
  dst.parent.mkdir(parents=True,exist_ok=True);shutil.move(str(src),str(dst))
 for row in rows:assert digest(archive/row['path'])==row['sha256'] and not (root/row['path']).exists()
 # Remove only now-empty reviewed directories. Never recursively remove anything.
 for name in roots:
  p=root/name
  if p.is_dir():
   for child in sorted([x for x in p.rglob('*') if x.is_dir()],key=lambda x:len(x.parts),reverse=True):
    if not any(child.iterdir()):child.rmdir()
   if not any(p.iterdir()):p.rmdir()
 print('Archived and verified',len(rows),'files. Restore: python Tools/Content/archive_legacy_resources.py --batch',args.batch,'--restore')

if __name__=='__main__':main()
