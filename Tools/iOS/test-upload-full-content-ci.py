#!/usr/bin/env python3
"""Offline tests for the iOS content CI uploader; no network or secrets required."""
import hashlib
import importlib.util
import json
import os
import pathlib
import subprocess
import sys
import tempfile
import unittest
import zipfile

SCRIPT = pathlib.Path(__file__).with_name("upload-full-content-ci.py")
SPEC = importlib.util.spec_from_file_location("uploader", SCRIPT)
uploader = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(uploader)


class UploadTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.root = pathlib.Path(self.temp.name)
        self.saved = os.environ.copy()
        for key in uploader.REQUIRED_ENV + ("IOS_CONTENT_PUBLISH_ENABLED",): os.environ.pop(key, None)

    def tearDown(self):
        os.environ.clear(); os.environ.update(self.saved); self.temp.cleanup()

    def configure(self):
        key, known = self.root / "key", self.root / "known_hosts"
        key.write_text("not-a-real-key"); known.write_text("host key")
        os.environ.update({"IOS_CONTENT_PUBLISH_ENABLED":"1", "IOS_CONTENT_SSH_HOST":"ci.example", "IOS_CONTENT_SSH_USER":"content", "IOS_CONTENT_SSH_PORT":"2222", "IOS_CONTENT_SSH_KEY_FILE":str(key), "IOS_CONTENT_SSH_KNOWN_HOSTS_FILE":str(known)})

    def test_missing_config_fails_without_secret_output(self):
        with self.assertRaisesRegex(RuntimeError, "IOS_CONTENT_SSH_HOST"): uploader.ci_config()

    def test_strict_host_key_flags_and_escaping(self):
        self.configure()
        flags = uploader.ssh_base("2222")
        self.assertIn("StrictHostKeyChecking=yes", flags)
        self.assertIn("UserKnownHostsFile=" + os.environ["IOS_CONTENT_SSH_KNOWN_HOSTS_FILE"], flags)
        os.environ["IOS_CONTENT_SSH_HOST"] = "bad;host"
        with self.assertRaisesRegex(RuntimeError, "unsafe"): uploader.ci_config()

    def test_manifest_path_escape_is_rejected(self):
        content = self.root / "content"; content.mkdir()
        with self.assertRaisesRegex(RuntimeError, "Unsafe manifest pack name"):
            uploader.regular_child(content, "../outside.pack")

    def test_publish_uses_mocked_secure_commands(self):
        self.configure()
        content = self.root / "content"; content.mkdir()
        pack = content / "safe.pack"; pack.write_bytes(b"UnityFS-test")
        manifest = {"platform":"iOS", "packs":[{"name":"safe.pack"}]}
        (content / "manifest.json").write_text(json.dumps(manifest))
        calls = []
        original_load, original_run = uploader.load_and_validate, uploader.subprocess.run
        uploader.load_and_validate = lambda ignored: (content, manifest, [pack])
        uploader.subprocess.run = lambda command, **kwargs: calls.append(command)
        try:
            self.assertEqual(uploader.publish(content), 0)
        finally:
            uploader.load_and_validate, uploader.subprocess.run = original_load, original_run
        self.assertEqual([call[0] for call in calls], ["ssh", "scp", "ssh"])
        self.assertIn("StrictHostKeyChecking=yes", calls[0])
        self.assertIn("UserKnownHostsFile=" + os.environ["IOS_CONTENT_SSH_KNOWN_HOSTS_FILE"], calls[0])
        self.assertNotIn(pathlib.Path(os.environ["IOS_CONTENT_SSH_KEY_FILE"]).read_text(), " ".join(map(str, calls[0])))

    def test_remote_failure_preserves_current_manifest(self):
        root = self.root / "remote"; root.mkdir()
        old = root / "manifest.json"; old.write_text('{"old":true}')
        pack = b"UnityFS-test"; digest = hashlib.sha256(pack).hexdigest()
        archive = root / ".incoming-test.zip"
        with zipfile.ZipFile(archive, "x") as z:
            z.writestr("manifest.json", json.dumps({"platform":"iOS", "packs":[{"name":"safe.pack", "bytes":len(pack), "sha256":"0" * 64}]}))
            z.writestr("safe.pack", pack)
        program = uploader.remote_program().replace(uploader.REMOTE_ROOT, str(root).replace("\\", "\\\\"))
        result = subprocess.run([sys.executable, "-c", program, str(archive)], capture_output=True, text=True)
        self.assertNotEqual(result.returncode, 0)
        self.assertEqual(old.read_text(), '{"old":true}')

    def test_remote_promotes_manifest_last_and_reuses_identical_pack(self):
        root = self.root / "remote"; root.mkdir()
        (root / "manifest.json").write_text('{"old":true}')
        pack = b"UnityFS-test"; digest = hashlib.sha256(pack).hexdigest(); (root / "safe.pack").write_bytes(pack)
        archive = root / ".incoming-good.zip"
        manifest = {"platform":"iOS", "packs":[{"name":"safe.pack", "bytes":len(pack), "sha256":digest}]}
        with zipfile.ZipFile(archive, "x") as z: z.writestr("manifest.json", json.dumps(manifest)); z.writestr("safe.pack", pack)
        program = uploader.remote_program().replace(uploader.REMOTE_ROOT, str(root).replace("\\", "\\\\"))
        subprocess.run([sys.executable, "-c", program, str(archive)], check=True)
        self.assertEqual(json.loads((root / "manifest.json").read_text()), manifest)


if __name__ == "__main__": unittest.main()
