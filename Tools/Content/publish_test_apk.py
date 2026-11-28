"""Atomically publish this task's verified test APK, never the production updater."""
import hashlib
import pathlib
import subprocess
import sys
import urllib.request

file = pathlib.Path(sys.argv[1]).resolve()
assert file.name == 'Symbiosis-full-download-20261128-test.apk' and file.stat().st_size > 0
digest = hashlib.file_digest(file.open('rb'), 'sha256').hexdigest()
root = '/opt/symbiosis/backend/downloads/apk-tests'
temporary = root + '/.' + file.name + '.upload'
destination = root + '/' + file.name
subprocess.run(['ssh','oz-server','mkdir -p ' + root], check=True)
subprocess.run(['scp',str(file),'oz-server:' + temporary], check=True)
verify = "import hashlib,pathlib; p=pathlib.Path(" + repr(temporary) + "); assert hashlib.file_digest(p.open('rb'),'sha256').hexdigest()==" + repr(digest) + "; p.replace(" + repr(destination) + ")"
# Quote as a single shell argument without exposing any credentials.
import shlex
subprocess.run(['ssh','oz-server','python3 -c ' + shlex.quote(verify)], check=True)
url = 'https://dlsymbiosis.com/downloads/apk-tests/' + file.name
public_hash = hashlib.sha256()
with urllib.request.urlopen(url, timeout=60) as response:
    assert response.status == 200 and int(response.headers['Content-Length']) == file.stat().st_size
    while block := response.read(1024 * 1024):
        public_hash.update(block)
assert public_hash.hexdigest() == digest
print('TEST_APK_PUBLIC_HASH_PASS', url, 'bytes=' + str(file.stat().st_size), 'sha256=' + digest)
