"""Inventory source resources, exact duplicates and frozen Android core asset sizes.
Read-only with respect to Assets; reports are written outside the player content.
"""
from pathlib import Path
from collections import defaultdict
import argparse, hashlib, json, re

def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--project', default='.')
    parser.add_argument('--build-project', default='../Symbiosis-release-100037')
    parser.add_argument('--output', default='Docs/optimization/assets-2026-11-28')
    args = parser.parse_args()
    root = Path(args.project).resolve()
    out = root / args.output
    out.mkdir(parents=True, exist_ok=True)
    resources = []
    guids = {}
    size_buckets = defaultdict(list)
    for path in (root / 'Assets').rglob('*'):
        if not path.is_file():
            continue
        rel = path.relative_to(root).as_posix()
        if path.suffix == '.meta':
            match = re.search(r'^guid: ([0-9a-f]{32})$', path.read_text(encoding='utf-8', errors='replace'), re.M)
            if match:
                guids[match.group(1)] = rel[:-5]
            continue
        if '/Resources/' not in rel:
            continue
        size = path.stat().st_size
        resource = rel.split('/Resources/', 1)[1]
        folder = '/'.join(resource.split('/')[:2]) if '/' in resource else '(root)'
        resources.append(dict(path=rel, sourceBytes=size, folder=folder))
        if size >= 65536:
            size_buckets[size].append(path)
    duplicates = []
    for size, paths in size_buckets.items():
        if len(paths) < 2:
            continue
        hashes = defaultdict(list)
        for p in paths:
            hashes[hashlib.sha256(p.read_bytes()).hexdigest()].append(p.relative_to(root).as_posix())
        for digest, items in hashes.items():
            if len(items) > 1:
                duplicates.append(dict(sha256=digest, bytesEach=size, possibleSourceSavings=size*(len(items)-1), paths=items))
    duplicates.sort(key=lambda x: x['possibleSourceSavings'], reverse=True)
    groups = defaultdict(lambda: dict(count=0, sourceBytes=0, builtCoreBytes=0))
    by_path = {r['path']: r for r in resources}
    for row in resources:
        group = groups[row['folder']]
        group['count'] += 1
        group['sourceBytes'] += row['sourceBytes']
    build = Path(args.build_project).resolve()
    info = build / 'Library/Bee/artifacts/Android/AssetPacks/assets_info.json'
    mapped_core = 0
    if info.exists():
        data = next(iter(json.loads(info.read_text()).values()))['Assets']
        for row in data:
            if row['AssetType'] != 'CoreAsset':
                continue
            path = Path(row['SourceFile'])
            asset = by_path.get(guids.get(path.name, ''))
            if asset and (build / path).exists():
                size = (build / path).stat().st_size
                asset['builtCoreBytes'] = size
                groups[asset['folder']]['builtCoreBytes'] += size
                mapped_core += size
    summary = dict(resourceFiles=len(resources), sourceBytes=sum(r['sourceBytes'] for r in resources),
                   mappedRawBuiltCoreBytes=mapped_core, exactDuplicateGroups=len(duplicates),
                   possibleDuplicateSourceSavings=sum(r['possibleSourceSavings'] for r in duplicates),
                   note='Duplicate bytes alone do not prove safe removal. Built sizes are uncompressed frozen release100037 data, not promised download savings.')
    reports = dict(summary=summary, groups=dict(sorted(groups.items(), key=lambda x:x[1]['builtCoreBytes'], reverse=True)), resources=resources, duplicates=duplicates)
    (out / 'inventory.json').write_text(json.dumps(reports, indent=2, ensure_ascii=False), encoding='utf-8')
    print(json.dumps(summary, indent=2))
    print('Largest resource groups by mapped raw build bytes:')
    for key, value in list(reports['groups'].items())[:20]:
        print(f"{value['builtCoreBytes']/1048576:8.1f} MiB build | {value['sourceBytes']/1048576:8.1f} MiB source | {key}")

if __name__ == '__main__':
    main()
