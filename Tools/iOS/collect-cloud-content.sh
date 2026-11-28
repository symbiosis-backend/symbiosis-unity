#!/usr/bin/env bash
set -euo pipefail
# UBA Post-build script: preserve downloadable content as a local audit companion.
# UBA artifact discovery is not a delivery channel. Publication is deliberately
# separate and opt-in: upload-full-content-ci.py requires protected CI SSH files.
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
print('IOS_CONTENT_DELIVERY_PENDING use protected CI uploader; UBA attachment is audit only')
PY

# A failed player export did not expose files at OUTPUT_DIRECTORY as normal UBA
# artifacts in UBA9. Keep a second audit attachment under the real build-report
# tree. This does not guarantee that UBA exposes nested ZIPs in downloaded Build
# Reports; verify that behavior from an actual UBA report before relying on it.
# It is only a content audit attachment and never modifies the IPA.
python3 - "$content_root" "$output_root" "$output_root/extra_data/build_report" <<'PY'
import hashlib, json, os, pathlib, shutil, sys

source, output, report = map(pathlib.Path, sys.argv[1:])
zip_source = output / 'dynasty-legacy-ios-content.zip'
if not zip_source.is_file() or zip_source.is_symlink():
    raise FileNotFoundError('Expected a regular root content ZIP before audit attachment')

output_real = output.resolve(strict=True)
report_real = report.resolve(strict=True)
try:
    report_real.relative_to(output_real)
except ValueError as error:
    raise ValueError('Build-report path escapes OUTPUT_DIRECTORY') from error

audit = report_real / 'content-audit'
if audit.exists() and audit.is_symlink():
    raise ValueError('Refusing symlinked content-audit directory')
audit.mkdir(exist_ok=True)
if audit.is_symlink() or not audit.is_dir():
    raise ValueError('content-audit is not a regular directory')
audit_real = audit.resolve(strict=True)
try:
    audit_real.relative_to(report_real)
except ValueError as error:
    raise ValueError('content-audit path escapes Build Report') from error

audit_zip = audit_real / zip_source.name
summary_path = audit_real / 'dynasty-legacy-ios-content-summary.json'
for target in (audit_zip, summary_path):
    if target.exists() or target.is_symlink():
        raise FileExistsError('Refusing to overwrite existing audit attachment: ' + target.name)

digest = hashlib.sha256()
with zip_source.open('rb') as source_file, audit_zip.open('xb') as audit_file:
    while True:
        chunk = source_file.read(1024 * 1024)
        if not chunk:
            break
        digest.update(chunk)
        audit_file.write(chunk)

manifest = json.loads((source / 'manifest.json').read_text(encoding='utf-8-sig'))
packs = manifest.get('packs', [])
summary = {
    'schema': 'dynasty-legacy-ios-content-audit-v1',
    'platform': manifest.get('platform'),
    'packCount': len(packs),
    'packBytes': sum(int(pack.get('bytes', pack.get('size', 0))) for pack in packs),
    'companionZip': audit_zip.name,
    'companionZipBytes': audit_zip.stat().st_size,
    'companionZipSha256': digest.hexdigest(),
}
for key in ('contentVersion', 'version', 'buildId'):
    if key in manifest:
        summary[key] = manifest[key]
with summary_path.open('x', encoding='utf-8', newline='\n') as handle:
    json.dump(summary, handle, sort_keys=True, indent=2)
    handle.write('\n')
print('IOS_CONTENT_AUDIT_ATTACHMENT_READY', audit_zip.name, summary_path.name)
PY

# An enabled publisher must succeed before the cloud job can report delivery.
# This stays opt-in; the audit ZIP alone is never evidence of public availability.
python3 "$project_root/Tools/iOS/upload-full-content-ci.py" "$content_root"
