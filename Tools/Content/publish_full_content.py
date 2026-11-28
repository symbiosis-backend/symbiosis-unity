"""Publish only verified manifest-listed static packs; manifest is promoted last."""
import json
import pathlib
import subprocess
import sys
import tarfile

folder = pathlib.Path(sys.argv[1]).resolve()
subprocess.run([sys.executable, str(pathlib.Path(__file__).with_name('validate_full_content.py')), str(folder)], check=True)
manifest = json.loads((folder / 'manifest.json').read_text(encoding='utf-8-sig'))
platform = manifest['platform']
assert platform in ('Android', 'StandaloneWindows64', 'iOS')
archive = folder.parent / ('publish-' + platform + '.tar')
with tarfile.open(archive, 'w') as tar:
    for pack in manifest['packs']:
        tar.add(folder / pack['name'], arcname=pack['name'])
    tar.add(folder / 'manifest.json', arcname='manifest.pending.json')
    tar.add(pathlib.Path(__file__).with_name('validate_full_content.py'), arcname='validate_full_content.py')
remote = '/opt/symbiosis/backend/downloads/content/full-game-v1/' + platform
subprocess.run(['ssh', 'oz-server', 'mkdir -p ' + remote], check=True)
subprocess.run(['scp', str(archive), 'oz-server:' + remote + '/incoming.tar'], check=True)
# Validate the private pending manifest first. Existing published manifest remains
# untouched until every referenced payload is present and verified on the server.
command = "cd " + remote + " && tar -xf incoming.tar && python3 -c " + "'import pathlib; p=pathlib.Path(\"validate_full_content.py\"); s=p.read_text().replace(\"manifest.json\",\"manifest.pending.json\"); exec(compile(s,str(p),\"exec\"))'" + " . && mv manifest.pending.json manifest.json && rm incoming.tar"
subprocess.run(['ssh', 'oz-server', command], check=True)
print('STATIC_PUBLISH_SUCCESS', platform, remote)
