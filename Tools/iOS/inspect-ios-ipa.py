#!/usr/bin/env python3
"""Read-only JSON inventory for an iOS IPA and an optional full-content iOS manifest.

This tool inventories archive metadata; it does not verify a code signature, validate
Apple privacy compliance, run the app, or certify that an IPA is a thin client.
"""

from __future__ import annotations

import argparse
import hashlib
import json
import plistlib
import re
import sys
import zipfile
from pathlib import Path, PurePosixPath
from typing import Any
from urllib.parse import urlparse


MAX_SCAN_FILES = 64
MAX_SCAN_BYTES_PER_FILE = 2 * 1024 * 1024
MAX_SCAN_BYTES_TOTAL = 16 * 1024 * 1024
URL_RE = re.compile(rb"https?://[^\s\x00\"'<>]+", re.IGNORECASE)
SAFE_PACK_BASENAME_RE = re.compile(r"^[A-Za-z0-9][A-Za-z0-9._-]*$")
UNITY_GUID_BASENAME_RE = re.compile(r"^[0-9a-f]{32}$", re.IGNORECASE)
MAIN_INFO_RE = re.compile(r"^Payload/[^/]+\.app/Info\.plist$")
XC_PRIVACY_RE = re.compile(r"\.xcprivacy$", re.IGNORECASE)


def sha256_file(path: Path) -> str:
    digest = hashlib.sha256()
    with path.open("rb") as source:
        for block in iter(lambda: source.read(1024 * 1024), b""):
            digest.update(block)
    return digest.hexdigest()


def as_int(value: Any) -> int | None:
    return value if isinstance(value, int) and not isinstance(value, bool) else None


def json_error(message: str, exit_code: int = 2) -> None:
    print(json.dumps({"ok": False, "error": message}, indent=2, sort_keys=True))
    raise SystemExit(exit_code)


def get_main_app_prefix(names: list[str]) -> str:
    infos = [name for name in names if MAIN_INFO_RE.fullmatch(name)]
    if not infos:
        raise ValueError("missing main Payload/*.app/Info.plist")
    if len(infos) != 1:
        raise ValueError("ambiguous main app: expected exactly one Payload/*.app/Info.plist")
    return infos[0].rsplit("/", 1)[0] + "/"


def read_plist(archive: zipfile.ZipFile, member: str) -> Any:
    try:
        return plistlib.loads(archive.read(member))
    except (ValueError, OSError, zipfile.BadZipFile) as error:
        raise ValueError(f"invalid plist {member}: {error}") from error


def plist_scalar(plist: dict[str, Any], key: str) -> Any:
    value = plist.get(key)
    return value if isinstance(value, (str, int, float, bool, list, dict)) or value is None else str(value)


def inventory_privacy_manifests(archive: zipfile.ZipFile, names: list[str]) -> list[dict[str, Any]]:
    result: list[dict[str, Any]] = []
    for name in names:
        if not XC_PRIVACY_RE.search(name) or name.endswith("/"):
            continue
        item: dict[str, Any] = {"path": name, "parse_valid": False}
        try:
            parsed = read_plist(archive, name)
            item["parse_valid"] = isinstance(parsed, dict)
            if not item["parse_valid"]:
                item["parse_error"] = "plist root is not a dictionary"
        except ValueError as error:
            item["parse_error"] = str(error)
        result.append(item)
    return result


def unity_data_inventory(archive: zipfile.ZipFile, names: list[str], app_prefix: str) -> dict[str, Any]:
    pattern = re.compile(r"^Data/(?:level\d+|Resources)(?:/|$)", re.IGNORECASE)
    files: list[dict[str, Any]] = []
    candidates: list[str] = []
    for name in names:
        if name.endswith("/") or not name.startswith(app_prefix):
            continue
        relative = name[len(app_prefix):]
        if pattern.match(relative):
            info = archive.getinfo(name)
            files.append({"path": relative, "uncompressed_bytes": info.file_size})
        lower = relative.lower()
        basename = PurePosixPath(lower).name
        if lower.startswith("data/") and (
            lower.endswith((".assets", ".resource", ".ress", ".res", ".json", ".txt"))
            or basename in {"globalgamemanagers", "data.unity3d", "boot.config"}
            or UNITY_GUID_BASENAME_RE.fullmatch(basename)
        ):
            candidates.append(name)

    return {"files": files, "serialized_url_candidates": candidates}


def scan_manifest_url_presence(archive: zipfile.ZipFile, candidates: list[str], app_prefix: str) -> dict[str, Any]:
    scanned_files = 0
    scanned_bytes = 0
    locations: list[dict[str, Any]] = []
    for name in candidates:
        if scanned_files >= MAX_SCAN_FILES or scanned_bytes >= MAX_SCAN_BYTES_TOTAL:
            break
        info = archive.getinfo(name)
        to_read = min(info.file_size, MAX_SCAN_BYTES_PER_FILE, MAX_SCAN_BYTES_TOTAL - scanned_bytes)
        if to_read <= 0:
            break
        with archive.open(name) as stream:
            content = stream.read(to_read)
        scanned_files += 1
        scanned_bytes += len(content)
        for match in URL_RE.finditer(content):
            url = match.group(0).decode("utf-8", "replace")
            if "manifest" in url.lower() and ("ios" in url.lower() or "/content/" in url.lower()):
                locations.append({"path": name[len(app_prefix):], "offset": match.start()})
                break
    return {
        "present": bool(locations),
        "matched_file_locations": locations,
        "scan_limits": {
            "max_files": MAX_SCAN_FILES,
            "max_bytes_per_file": MAX_SCAN_BYTES_PER_FILE,
            "max_total_bytes": MAX_SCAN_BYTES_TOTAL,
        },
        "scanned_files": scanned_files,
        "scanned_bytes": scanned_bytes,
        "note": "URLs are intentionally not emitted; inventory records only bounded presence and location.",
    }


def safe_pack_basename(value: Any) -> str:
    if not isinstance(value, str) or not value:
        raise ValueError("pack name is missing")
    name = PurePosixPath(value).name
    if name != value or name in {".", ".."} or not SAFE_PACK_BASENAME_RE.fullmatch(name):
        raise ValueError(f"unsafe pack name: {value!r}")
    return name


def optional_manifest_inventory(manifest_path: Path, archive_names: list[str]) -> dict[str, Any]:
    try:
        manifest = json.loads(manifest_path.read_text(encoding="utf-8-sig"))
    except (OSError, UnicodeDecodeError, json.JSONDecodeError) as error:
        raise ValueError(f"invalid optional manifest: {error}") from error
    if not isinstance(manifest, dict) or manifest.get("platform") != "iOS":
        raise ValueError("optional manifest must be a JSON object with platform exactly 'iOS'")
    packs = manifest.get("packs")
    if not isinstance(packs, list):
        raise ValueError("optional iOS manifest packs must be an array")

    names: list[str] = []
    pack_rows: list[dict[str, Any]] = []
    total_bytes = 0
    for index, pack in enumerate(packs):
        if not isinstance(pack, dict):
            raise ValueError(f"manifest pack {index} is not an object")
        pack_name = safe_pack_basename(pack.get("name"))
        if pack_name in names:
            raise ValueError(f"duplicate manifest pack name: {pack_name}")
        size = as_int(pack.get("bytes"))
        if size is None or size < 0:
            raise ValueError(f"manifest pack {pack_name} has invalid bytes")
        names.append(pack_name)
        total_bytes += size
        pack_rows.append({"basename": pack_name, "bytes": size})

    archive_basenames = {PurePosixPath(name).name for name in archive_names if not name.endswith("/")}
    embedded = [name for name in names if name in archive_basenames]
    return {
        "path": str(manifest_path),
        "platform": "iOS",
        "pack_count": len(pack_rows),
        "first_download_bytes": total_bytes,
        "first_download_packs": pack_rows,
        "embedded_remote_pack_basenames": embedded,
        "embedded_remote_pack_matches_manifest": len(embedded) == len(names),
        "note": "The manifest model has no separate first-download subset; this sum is all listed packs and is not a runtime download measurement.",
    }


def inspect(ipa_path: Path, manifest_path: Path | None) -> dict[str, Any]:
    if not ipa_path.is_file():
        raise ValueError("IPA path is not a file")
    try:
        with zipfile.ZipFile(ipa_path) as archive:
            bad_member = archive.testzip()
            if bad_member is not None:
                raise ValueError(f"malformed zip member: {bad_member}")
            names = archive.namelist()
            app_prefix = get_main_app_prefix(names)
            info_path = app_prefix + "Info.plist"
            info = read_plist(archive, info_path)
            if not isinstance(info, dict):
                raise ValueError("main Info.plist root is not a dictionary")
            data_inventory = unity_data_inventory(archive, names, app_prefix)
            permissions = sorted(key for key in info if key.startswith("NS") and key.endswith("UsageDescription"))
            device_family = plist_scalar(info, "UIDeviceFamily")
            inventory: dict[str, Any] = {
                "ok": True,
                "ipa": {
                    "path": str(ipa_path),
                    "sha256_compressed_ipa_bytes": sha256_file(ipa_path),
                    "compressed_ipa_bytes": ipa_path.stat().st_size,
                    "uncompressed_zip_bytes": sum(item.file_size for item in archive.infolist()),
                },
                "main_app": {
                    "path": app_prefix.rstrip("/"),
                    "info_plist_path": info_path,
                    "bundle_identifier": plist_scalar(info, "CFBundleIdentifier"),
                    "version": plist_scalar(info, "CFBundleShortVersionString"),
                    "build": plist_scalar(info, "CFBundleVersion"),
                    "minimum_os_version": plist_scalar(info, "MinimumOSVersion"),
                    "sdk_version": plist_scalar(info, "DTPlatformVersion"),
                    "supported_orientations": plist_scalar(info, "UISupportedInterfaceOrientations"),
                    "device_family": device_family,
                    "admob_application_identifier": plist_scalar(info, "GADApplicationIdentifier"),
                    "tracking_usage_description_present": bool(info.get("NSUserTrackingUsageDescription")),
                    "permission_usage_description_keys": permissions,
                    "embedded_mobileprovision_present": (app_prefix + "embedded.mobileprovision") in names,
                    "code_signature_present": any(name.startswith(app_prefix + "_CodeSignature/") for name in names),
                },
                "privacy_manifests": inventory_privacy_manifests(archive, names),
                "unity_data": {
                    "levelN_or_resources_files": data_inventory["files"],
                    "ios_manifest_url_scan": scan_manifest_url_presence(archive, data_inventory["serialized_url_candidates"], app_prefix),
                },
                "checks": {
                    "main_app_info_plist": "PASS",
                    "zip_integrity": "PASS",
                    "optional_manifest": "NOT_PROVIDED",
                },
                "limitations": [
                    "Inventory presence is not code-signature verification; this tool does not verify signatures on Windows or any other platform.",
                    "Inventory is not native, privacy-manifest, App Store, consent, or real-device compliance verification.",
                    "Inventory does not certify thin-client PASS; embedded pack matches are reported only as archive evidence.",
                    "Bounded serialized-file scanning can miss an iOS manifest URL stored outside scanned files, after the byte limit, or in encoded/compressed data.",
                    "Unity Data discovery currently inventories only paths beneath the sole main Payload/*.app; it does not claim support for Unity data located in a framework path until an actual archive demonstrates that layout.",
                ],
            }
            if manifest_path is not None:
                inventory["optional_ios_manifest"] = optional_manifest_inventory(manifest_path, names)
                inventory["checks"]["optional_manifest"] = "PASS"
            return inventory
    except zipfile.BadZipFile as error:
        raise ValueError(f"malformed zip: {error}") from error


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("ipa", type=Path, help="IPA archive to inspect")
    parser.add_argument("--ios-manifest", type=Path, help="optional FullGameContent iOS manifest JSON")
    args = parser.parse_args()
    try:
        result = inspect(args.ipa, args.ios_manifest)
    except ValueError as error:
        json_error(str(error))
    print(json.dumps(result, indent=2, sort_keys=True))


if __name__ == "__main__":
    main()
