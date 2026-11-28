"""Verify real downloadable pack bytes, graph, resource index and scenes."""
import hashlib
import json
import pathlib
import sys

folder = pathlib.Path(sys.argv[1]).resolve()
manifest = json.loads((folder / 'manifest.json').read_text(encoding='utf-8-sig'))
packs = {p['name']: p for p in manifest['packs']}
assert len(packs) == len(manifest['packs']) and packs
for name, pack in packs.items():
    assert pathlib.Path(name).name == name
    file = folder / name
    with file.open('rb') as stream:
        assert stream.read(8).startswith(b'UnityFS'), ('Invalid bundle header', name)
    assert file.stat().st_size == pack['bytes'], name
    assert hashlib.file_digest(file.open('rb'), 'sha256').hexdigest() == pack['sha256'], name
    assert set(pack['dependencies']).issubset(packs), name
    assert pack['url'] == 'https://dlsymbiosis.com/downloads/content/full-game-v1/' + manifest['platform'] + '/' + name
typed_keys = set()
pack_names = {}
for item in manifest['resources']:
    assert item['bundle'] in packs and item['assetPath'] and item['assetType']
    identity = (item['key'].lower(), item['assetType'])
    assert identity not in typed_keys, identity
    typed_keys.add(identity)
    basename = pathlib.PurePosixPath(item['assetPath']).name.lower()
    names = pack_names.setdefault(item['bundle'], set())
    assert basename not in names, ('Imported asset basename collision', item['bundle'], basename)
    names.add(basename)
assert any(s['name'] == 'Entry' for s in manifest['scenes'])
for scene in manifest['scenes']:
    assert scene['bundle'] in packs
    assert scene['path'].endswith('.unity') and scene['name'] != 'ContentBootstrap'
print(json.dumps(dict(platform=manifest['platform'], packs=len(packs), resources=len(typed_keys), scenes=len(manifest['scenes']), firstDownloadBytes=sum(p['bytes'] for p in packs.values()), validation='PASS'), indent=2))
