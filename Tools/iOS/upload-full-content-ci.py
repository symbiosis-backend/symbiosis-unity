#!/usr/bin/env python3
"""Opt-in, manifest-last upload of iOS downloadable content for protected CI."""
import argparse
import hashlib
import json
import os
import pathlib
import re
import shlex
import shutil
import subprocess
import sys
import tempfile
import uuid
import zipfile


REMOTE_ROOT = "/opt/symbiosis/backend/downloads/content/full-game-v1/iOS"
REQUIRED_ENV = (
    "IOS_CONTENT_SSH_HOST", "IOS_CONTENT_SSH_USER", "IOS_CONTENT_SSH_PORT",
    "IOS_CONTENT_SSH_KEY_FILE", "IOS_CONTENT_SSH_KNOWN_HOSTS_FILE",
)


def fail(message):
    raise RuntimeError(message)


def sha256(path):
    digest = hashlib.sha256()
    with path.open("rb") as stream:
        for chunk in iter(lambda: stream.read(1024 * 1024), b""):
            digest.update(chunk)
    return digest.hexdigest()


def regular_child(root, name):
    if not isinstance(name, str) or pathlib.PurePosixPath(name).name != name or "\\" in name:
        fail("Unsafe manifest pack name")
    path = root / name
    if path.is_symlink() or not path.is_file():
        fail("Pack is not a regular file: " + name)
    resolved_root, resolved_path = root.resolve(strict=True), path.resolve(strict=True)
    try:
        resolved_path.relative_to(resolved_root)
    except ValueError:
        fail("Pack escapes content directory: " + name)
    return path


def load_and_validate(content_root):
    content_root = pathlib.Path(content_root).resolve(strict=True)
    manifest_path = content_root / "manifest.json"
    if manifest_path.is_symlink() or not manifest_path.is_file():
        fail("manifest.json must be a regular file")
    subprocess.run([sys.executable, str(pathlib.Path(__file__).parents[1] / "Content" / "validate_full_content.py"), str(content_root)], check=True)
    manifest = json.loads(manifest_path.read_text(encoding="utf-8-sig"))
    if manifest.get("platform") != "iOS" or not isinstance(manifest.get("packs"), list) or not manifest["packs"]:
        fail("Expected a non-empty iOS manifest")
    names = [pack.get("name") for pack in manifest["packs"]]
    if len(names) != len(set(names)):
        fail("Duplicate manifest pack name")
    files = [regular_child(content_root, name) for name in names]
    return content_root, manifest, files


def create_archive(content_root, manifest, files, output):
    """Create a ZIP containing exactly manifest.json and listed regular packs."""
    target = pathlib.Path(output)
    with zipfile.ZipFile(target, "x", compression=zipfile.ZIP_STORED) as archive:
        archive.write(content_root / "manifest.json", "manifest.json")
        for pack, source in zip(manifest["packs"], files):
            archive.write(source, pack["name"])
    with zipfile.ZipFile(target) as archive:
        expected = {"manifest.json", *(pack["name"] for pack in manifest["packs"])}
        if set(archive.namelist()) != expected:
            fail("Created archive has unexpected members")
    return target


def ci_config():
    absent = [name for name in REQUIRED_ENV if not os.environ.get(name)]
    if absent:
        fail("Missing required protected CI configuration: " + ", ".join(absent))
    port = os.environ["IOS_CONTENT_SSH_PORT"]
    if not port.isdecimal() or not 1 <= int(port) <= 65535:
        fail("IOS_CONTENT_SSH_PORT must be a valid port")
    for name in ("IOS_CONTENT_SSH_KEY_FILE", "IOS_CONTENT_SSH_KNOWN_HOSTS_FILE"):
        value = pathlib.Path(os.environ[name])
        if value.is_symlink() or not value.is_file():
            fail(name + " must name a regular protected file")
    host, user = os.environ["IOS_CONTENT_SSH_HOST"], os.environ["IOS_CONTENT_SSH_USER"]
    if not re.fullmatch(r"[A-Za-z0-9][A-Za-z0-9.-]*", host) or not re.fullmatch(r"[A-Za-z0-9][A-Za-z0-9_-]*", user):
        fail("SSH host or user contains unsafe characters")
    return host, user, port


def ssh_base(port):
    return ["-o", "BatchMode=yes", "-o", "IdentitiesOnly=yes", "-o", "StrictHostKeyChecking=yes", "-o", "LogLevel=ERROR", "-o", "UserKnownHostsFile=" + os.environ["IOS_CONTENT_SSH_KNOWN_HOSTS_FILE"], "-i", os.environ["IOS_CONTENT_SSH_KEY_FILE"], "-p", port]


def remote_program():
    # Kept as a fixed program: the caller supplies no arbitrary remote shell text.
    return r'''import hashlib,json,os,pathlib,shutil,stat,sys,zipfile
root=pathlib.Path("/opt/symbiosis/backend/downloads/content/full-game-v1/iOS")
archive=pathlib.Path(sys.argv[1]); stage=root/(".stage-"+archive.stem.split(".")[-1])
def bad(m): raise RuntimeError(m)
def digest(p):
 h=hashlib.sha256()
 with p.open("rb") as f:
  for b in iter(lambda:f.read(1048576),b""): h.update(b)
 return h.hexdigest()
try:
 if not archive.is_file() or archive.is_symlink(): bad("incoming archive is not regular")
 if stage.exists(): bad("staging path already exists")
 stage.mkdir(); expected={"manifest.json"}
 with zipfile.ZipFile(archive) as z:
  infos=z.infolist()
  if len({i.filename for i in infos}) != len(infos): bad("duplicate zip member")
  for i in infos:
   if i.is_dir() or pathlib.PurePosixPath(i.filename).name != i.filename or "\\" in i.filename or stat.S_ISLNK(i.external_attr >> 16): bad("unsafe zip member")
  if "manifest.json" not in z.namelist(): bad("manifest missing")
  manifest=json.loads(z.read("manifest.json").decode("utf-8-sig"))
  if manifest.get("platform") != "iOS" or not isinstance(manifest.get("packs"),list) or not manifest["packs"]: bad("invalid iOS manifest")
  names=[p.get("name") for p in manifest["packs"]]
  if any(not isinstance(n,str) or pathlib.PurePosixPath(n).name != n or "\\" in n for n in names) or len(names)!=len(set(names)): bad("unsafe pack names")
  expected.update(names)
  if set(z.namelist()) != expected: bad("archive members differ from manifest")
  z.extractall(stage)
 for pack in manifest["packs"]:
  p=stage/pack["name"]
  if p.is_symlink() or not p.is_file() or p.stat().st_size != pack["bytes"] or digest(p) != pack["sha256"]: bad("staged pack verification failed: "+pack["name"])
 # Never replace a public payload with different bytes: current manifest remains valid on any failure.
 for pack in manifest["packs"]:
  target=root/pack["name"]
  if target.exists() and (target.is_symlink() or not target.is_file() or digest(target) != pack["sha256"]): bad("published pack differs: "+pack["name"])
 for pack in manifest["packs"]:
  source,target=stage/pack["name"],root/pack["name"]
  if not target.exists(): os.replace(source,target)
 os.replace(stage/"manifest.json",root/"manifest.json")
finally:
 shutil.rmtree(stage,ignore_errors=True)
 archive.unlink(missing_ok=True)
'''


def publish(content_root, dry_run=False):
    content_root, manifest, files = load_and_validate(content_root)
    if os.environ.get("IOS_CONTENT_PUBLISH_ENABLED") != "1":
        print("IOS_CONTENT_PUBLISH_SKIPPED disabled")
        return 0
    host, user, port = ci_config()
    if dry_run:
        print("IOS_CONTENT_PUBLISH_DRY_RUN configured packs=" + str(len(files)))
        return 0
    work = pathlib.Path(tempfile.mkdtemp(prefix="ios-content-upload-"))
    try:
        token = uuid.uuid4().hex
        archive = create_archive(content_root, manifest, files, work / ("content-" + token + ".zip"))
        destination = f"{user}@{host}:{REMOTE_ROOT}/.incoming-{token}.zip"
        base = ssh_base(port)
        subprocess.run(["ssh", *base, f"{user}@{host}", "mkdir -p -- " + REMOTE_ROOT], check=True)
        subprocess.run(["scp", "-q", "-P", port, *base[:-2], str(archive), destination], check=True)
        remote_command = "python3 -c " + shlex.quote(remote_program()) + " " + shlex.quote(REMOTE_ROOT + "/.incoming-" + token + ".zip")
        subprocess.run(["ssh", *base, f"{user}@{host}", remote_command], check=True)
        print("IOS_CONTENT_PUBLISH_SUCCESS packs=" + str(len(files)))
        return 0
    finally:
        shutil.rmtree(work, ignore_errors=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("content_root")
    parser.add_argument("--dry-run", action="store_true")
    args = parser.parse_args()
    try:
        raise SystemExit(publish(args.content_root, args.dry_run))
    except (RuntimeError, subprocess.CalledProcessError, OSError, json.JSONDecodeError, zipfile.BadZipFile) as error:
        print("IOS_CONTENT_PUBLISH_FAILED " + str(error), file=sys.stderr)
        raise SystemExit(1)
