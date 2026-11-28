"""Inspect the built APK, rather than relying on source-only thin-build claims."""
import hashlib
import json
import pathlib
import re
import sys
import zipfile

file = pathlib.Path(sys.argv[1]).resolve()
manifest = json.loads(pathlib.Path(sys.argv[2]).read_text(encoding='utf-8-sig'))
with zipfile.ZipFile(file) as apk:
    assert apk.testzip() is None, 'APK ZIP CRC failure'
    entries = apk.infolist()
    names = set(apk.namelist())
    prefix = 'base/' if 'BundleConfig.pb' in names else ''
    data_root = prefix + 'assets/bin/Data/'
    # An AAB can place serialized Resources in install-time Unity asset packs.
    # Count those modules too; checking base alone could accept a fat bundle.
    data_pattern = r'(?:[^/]+/)?assets/bin/Data/' if prefix else r'assets/bin/Data/'
    scenes = sorted(n for n in names if re.fullmatch(data_pattern + r'level\d+', n))
    assert scenes == [data_root + 'level0'], scenes
    assert not any(pathlib.PurePosixPath(n).name in {p['name'] for p in manifest['packs']} for n in names), 'Remote pack embedded in APK'
    # Unity 6000.5 stores many Resources in GUID-named serialized files rather
    # than the legacy resources.assets container. Inspect the actual player data.
    config_url = b'https://dlsymbiosis.com/downloads/content/full-game-v1/Android/manifest.json'
    candidates = [e for e in entries if re.fullmatch(data_pattern + r'[0-9a-f]{32}', e.filename) or 'resources.assets' in e.filename]
    config_file = next((e.filename for e in sorted(candidates, key=lambda e:e.file_size) if config_url in apk.read(e)), None)
    assert config_file, 'Missing Android full download config'
    data_bytes = sum(e.file_size for e in entries if re.match(data_pattern, e.filename) and '/Managed/' not in e.filename)
    assert data_bytes < 100 * 1024 * 1024, 'Unexpected bulk Unity data in thin player'
    result = dict(file=str(file), bytes=file.stat().st_size, sha256=hashlib.file_digest(file.open('rb'), 'sha256').hexdigest(), zipCrc='PASS', embeddedScenes=scenes, embeddedRemotePacks=0, embeddedUnityDataBytes=data_bytes, configFile=config_file, firstDownloadBytes=sum(p['bytes'] for p in manifest['packs']), largestEntries=[dict(name=e.filename, compressed=e.compress_size, bytes=e.file_size) for e in sorted(entries, key=lambda e:e.compress_size, reverse=True)[:12]])
print(json.dumps(result, indent=2))
