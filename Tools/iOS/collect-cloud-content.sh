#!/usr/bin/env bash
set -euo pipefail
# UBA Post-build script: preserve downloadable content as a sibling artifact.
# This runs after Xcode packaging. It neither changes nor re-signs the IPA.
: "${PROJECT_DIRECTORY:?Unity Build Automation project root is required}"
: "${OUTPUT_DIRECTORY:?Unity Build Automation output root is required}"
project_root="$(cd "$PROJECT_DIRECTORY" && pwd -P)"
output_root="$(cd "$OUTPUT_DIRECTORY" && pwd -P)"
content_root="$project_root/ServerData/content/full-game-v1/iOS"
test "$output_root" != "$project_root"
test -f "$content_root/manifest.json"
python3 "$project_root/Tools/Content/validate_full_content.py" "$content_root"
# Emit one ZIP next to normal build outputs. Confirm UBA exposes this companion
# artifact after the first run; its upload behavior is not assumed to be proven.
python3 - "$content_root" "$output_root" <<'PY'
import json, pathlib, sys, zipfile
source, output = map(pathlib.Path, sys.argv[1:])
manifest = json.loads((source / 'manifest.json').read_text(encoding='utf-8-sig'))
if manifest['platform'] != 'iOS':
    raise ValueError('Expected iOS content')
target = output / 'dynasty-legacy-ios-content.zip'
if target.exists():
    raise FileExistsError('Refusing to overwrite an existing content artifact')
with zipfile.ZipFile(target, 'x', compression=zipfile.ZIP_STORED) as archive:
    archive.write(source / 'manifest.json', 'iOS/manifest.json')
    for pack in manifest['packs']:
        name = pack['name']
        if pathlib.PurePosixPath(name).name != name or '\\' in name:
            raise ValueError('Unsafe pack name')
        archive.write(source / name, 'iOS/' + name)
print('IOS_CONTENT_COMPANION_READY', target.name, target.stat().st_size)
PY
