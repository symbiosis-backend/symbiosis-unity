"""Check public catalog, all pack headers, sampled complete transfers and Range."""
import concurrent.futures
import hashlib
import json
import pathlib
import sys
import urllib.request

url = 'https://dlsymbiosis.com/downloads/content/full-game-v1/' + sys.argv[1] + '/manifest.json'
with urllib.request.urlopen(url, timeout=30) as response:
    data = response.read()
manifest = json.loads(data)
if len(sys.argv) > 2:
    assert data == pathlib.Path(sys.argv[2]).read_bytes(), 'Public manifest differs from the verified local artifact'
packs = {p['name']: p for p in manifest['packs']}
def head(pack):
    with urllib.request.urlopen(urllib.request.Request(pack['url'], method='HEAD'), timeout=30) as response:
        assert response.status == 200
        assert int(response.headers['Content-Length']) == pack['bytes'], pack['name']
with concurrent.futures.ThreadPoolExecutor(max_workers=4) as pool:
    list(pool.map(head, packs.values()))
if '--heads-only' in sys.argv:
    print(json.dumps(dict(platform=manifest['platform'], manifestSha256=hashlib.sha256(data).hexdigest(), publicPackHeads=len(packs), firstDownloadBytes=sum(p['bytes'] for p in packs.values()), validation='PASS_HEADS'), indent=2))
    sys.exit(0)
samples = {min(packs, key=lambda n: packs[n]['bytes']), max(packs, key=lambda n: packs[n]['bytes'])}
samples.update(scene['bundle'] for scene in manifest['scenes'])
for typename in ('TextAsset', 'Texture2D', 'AudioClip', 'Material', 'GameObject'):
    entry = next((r for r in manifest['resources'] if r['assetType'].startswith('UnityEngine.' + typename + ',')), None)
    if entry:
        samples.add(entry['bundle'])
for name in sorted(samples):
    digest = hashlib.sha256()
    pack = packs[name]
    with urllib.request.urlopen(pack['url'], timeout=60) as response:
        while chunk := response.read(1024 * 1024):
            digest.update(chunk)
    assert digest.hexdigest() == pack['sha256'], name
pack = max(packs.values(), key=lambda p: p['bytes'])
with urllib.request.urlopen(urllib.request.Request(pack['url'], headers={'Range':'bytes=0-15'}), timeout=30) as response:
    assert response.status == 206 and len(response.read()) == 16
print(json.dumps(dict(platform=manifest['platform'], manifestSha256=hashlib.sha256(data).hexdigest(), publicPackHeads=len(packs), fullGetHashSamples=len(samples), range206='PASS', firstDownloadBytes=sum(p['bytes'] for p in packs.values()), validation='PASS'), indent=2))
