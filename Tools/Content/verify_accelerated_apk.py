"""Verify the new loader was actually packaged, rather than only edited in source."""
import json
import pathlib
import re
import sys
import zipfile

apk_path = pathlib.Path(sys.argv[1])
catalog = json.loads(pathlib.Path(sys.argv[2]).read_text(encoding='utf-8-sig'))
with zipfile.ZipFile(apk_path) as apk:
    prefix = 'base/' if 'BundleConfig.pb' in apk.namelist() else ''
    data_pattern = r'(?:[^/]+/)?assets/bin/Data/' if prefix else r'assets/bin/Data/'
    metadata = [name for name in apk.namelist() if name.endswith('/global-metadata.dat')]
    assert len(metadata) == 1, metadata
    compiled = apk.read(metadata[0])
    assert b'Adaptive download ready: cached=' in compiled, 'Adaptive coordinator missing from IL2CPP metadata'
    assert b'PackageStats' in compiled and b'SteelSheen' in compiled, 'Updated UI missing from IL2CPP metadata'
    ids = [item['id'].encode() for item in catalog['items']]
    catalog_files = []
    for entry in apk.infolist():
        if not (re.fullmatch(data_pattern + r'[0-9a-f]{32}', entry.filename) or
                'resources.assets' in entry.filename):
            continue
        payload = apk.read(entry)
        if all(identifier in payload for identifier in ids):
            catalog_files.append(entry.filename)
    assert catalog_files, 'Fourteen-slide catalog missing from APK player data'
    assert len(ids) == 14 and len(set(ids)) == 14
    background = '--android-background' in sys.argv[3:]
    http_engine = '--android-http-engine' in sys.argv[3:]
    first_install = '--first-install-restart' in sys.argv[3:]
    if first_install:
        assert b'first-full-install-restart-v1.ok' in compiled, 'Persistent first-install marker missing'
        assert b'Restarting the content bootstrap before publishing first readiness.' in compiled, 'Pre-readiness bootstrap reinitialization missing'
    if background:
        assert b'com.ozkullar.symbiosis.content.FullGameDownloadService' in compiled, 'Native bridge missing from IL2CPP metadata'
        dex_files = [name for name in apk.namelist() if re.fullmatch(re.escape('base/dex/' if prefix else '') + r'classes\d*\.dex', name)]
        assert any(b'Lcom/ozkullar/symbiosis/content/FullGameDownloadService;' in apk.read(name)
                   for name in dex_files), 'Foreground download service missing from DEX'
    if http_engine:
        dex_files = [name for name in apk.namelist() if re.fullmatch(re.escape('base/dex/' if prefix else '') + r'classes\d*\.dex', name)]
        dex = b''.join(apk.read(name) for name in dex_files)
        assert b'Lcom/ozkullar/symbiosis/content/FullGameHttpTransport;' in dex, 'Hybrid transport missing from DEX'
        assert b'Lcom/ozkullar/symbiosis/content/FullGameHttpTransport$Api34;' in dex, 'Isolated API34 transport missing'
        assert b'Landroid/net/http/HttpEngine;' in dex, 'System HttpEngine reference missing'
print(json.dumps(dict(adaptiveNativeMetadata='PASS', updatedUiNativeMetadata='PASS',
                      packagedSlides=len(ids), catalogFiles=catalog_files,
                      androidBackgroundNative='PASS' if background else 'not requested',
                      firstInstallNativeMetadata='PASS' if first_install else 'not requested',
                      androidHttpEngine='PASS' if http_engine else 'not requested'), indent=2))
