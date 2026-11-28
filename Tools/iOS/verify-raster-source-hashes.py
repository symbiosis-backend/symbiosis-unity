#!/usr/bin/env python3
"""Verify RasterRuntimeV1 source hashes without changing a checkout or index."""

from __future__ import annotations

import argparse
import hashlib
import json
import re
import subprocess
import sys
from pathlib import Path, PurePosixPath


MANIFEST_PATH = "Assets/Resources/DynastyLegacy/RasterRuntimeV1/layers.json"
SOURCE_ROOT = "Assets/Resources/DynastyLegacy/"
SHA256_RE = re.compile(r"^[0-9a-f]{64}$")
REVISION_RE = re.compile(r"^[0-9A-Fa-f]{7,64}$")


class VerificationError(Exception):
    pass


def project_root() -> Path:
    return Path(__file__).resolve().parents[2]


def canonical_source_path(value: object) -> str:
    if not isinstance(value, str) or not value.startswith(SOURCE_ROOT):
        raise VerificationError("layer source must be under " + SOURCE_ROOT)
    if "\\" in value or value.startswith("/"):
        raise VerificationError("layer source must use a relative POSIX path")
    path = PurePosixPath(value)
    if path.is_absolute() or ".." in path.parts or "." in path.parts:
        raise VerificationError("layer source contains a traversal component")
    if path.suffix.lower() != ".svg" or len(path.parts) <= len(PurePosixPath(SOURCE_ROOT).parts):
        raise VerificationError("layer source must be a DynastyLegacy SVG")
    return value


def git_blob(repo: Path, revision: str, relative_path: str) -> bytes:
    result = subprocess.run(
        ["git", "-C", str(repo), "show", f"{revision}:{relative_path}"],
        stdout=subprocess.PIPE,
        stderr=subprocess.PIPE,
        check=False,
    )
    if result.returncode:
        raise VerificationError("git blob is unavailable for " + relative_path)
    return result.stdout


def read_bytes(repo: Path, revision: str | None, relative_path: str) -> bytes:
    if revision:
        return git_blob(repo, revision, relative_path)
    path = repo.joinpath(*PurePosixPath(relative_path).parts)
    try:
        return path.read_bytes()
    except OSError as error:
        raise VerificationError("working-tree file is unavailable for " + relative_path) from error


def verify(repo: Path, revision: str | None) -> tuple[int, int]:
    manifest_bytes = read_bytes(repo, revision, MANIFEST_PATH)
    try:
        manifest = json.loads(manifest_bytes.decode("utf-8-sig"))
        layers = manifest["layers"]
    except (UnicodeDecodeError, json.JSONDecodeError, KeyError, TypeError) as error:
        raise VerificationError("invalid raster layers manifest") from error
    if not isinstance(layers, list) or not layers:
        raise VerificationError("raster layers manifest has no layers")

    failures: list[str] = []
    for index, layer in enumerate(layers):
        if not isinstance(layer, dict):
            failures.append(f"layer[{index}] is not an object")
            continue
        try:
            source = canonical_source_path(layer.get("source"))
            expected = layer.get("sourceSHA256")
            if not isinstance(expected, str) or not SHA256_RE.fullmatch(expected):
                raise VerificationError("sourceSHA256 must be 64 lowercase hexadecimal characters")
            actual = hashlib.sha256(read_bytes(repo, revision, source)).hexdigest()
            if actual != expected:
                failures.append(source + " SHA256 mismatch")
        except VerificationError as error:
            failures.append(f"layer[{index}] {error}")

    if failures:
        for failure in failures[:20]:
            print("FAIL", failure, file=sys.stderr)
        if len(failures) > 20:
            print(f"FAIL {len(failures) - 20} additional layer failures", file=sys.stderr)
        return len(layers), len(failures)
    return len(layers), 0


def main(argv: list[str]) -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--repo", type=Path, default=project_root(), help="project root (default: this project)")
    parser.add_argument("--revision", help="immutable Git commit SHA; reads raw blobs without checkout")
    args = parser.parse_args(argv)
    repo = args.repo.resolve()
    if not repo.is_dir():
        parser.error("--repo is not a directory")
    revision = args.revision
    if revision and not REVISION_RE.fullmatch(revision):
        parser.error("--revision must be a Git object SHA")
    try:
        layer_count, failure_count = verify(repo, revision)
    except VerificationError as error:
        print("FAIL", error, file=sys.stderr)
        return 2
    context = revision if revision else "working-tree"
    if failure_count:
        print(f"RASTER_SOURCE_HASHES FAIL context={context} layers={layer_count} mismatches={failure_count}")
        return 1
    print(f"RASTER_SOURCE_HASHES PASS context={context} layers={layer_count} mismatches=0")
    return 0


if __name__ == "__main__":
    raise SystemExit(main(sys.argv[1:]))
