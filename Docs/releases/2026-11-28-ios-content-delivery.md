# iOS downloadable content delivery — 2026-11-28

## Status

UBA12 successfully produced the signed IPA for build `100047`, but its ~1.18 GB / 261-pack iOS content set was not exposed as a UBA artifact. The root ZIP and the build-report attachment created by `Tools/iOS/collect-cloud-content.sh` remain audit evidence only. They are not a publication mechanism and must not be treated as proof that the public iOS manifest is available.

The client remains a thin bootstrap client; downloadable iOS content must be published independently to the fixed public destination:

`/opt/symbiosis/backend/downloads/content/full-game-v1/iOS`

No production connection, configuration, upload, restart, UBA rerun, or paid operation was performed by this change.

## Protected CI bridge

`Tools/iOS/upload-full-content-ci.py` is invoked by `collect-cloud-content.sh` after the audit attachments are created and is disabled unless `IOS_CONTENT_PUBLISH_ENABLED=1`. It validates the existing iOS content manifest locally, packages exactly `manifest.json` plus the listed regular packs, and uploads it only after all required protected CI inputs are present:

- `IOS_CONTENT_SSH_HOST`
- `IOS_CONTENT_SSH_USER`
- `IOS_CONTENT_SSH_PORT`
- `IOS_CONTENT_SSH_KEY_FILE` — path to a preconfigured protected key file
- `IOS_CONTENT_SSH_KNOWN_HOSTS_FILE` — path to a preconfigured protected known-hosts file

The values and the files are supplied by CI secrets/storage, never committed. Host-key verification is mandatory (`StrictHostKeyChecking=yes`), identity selection is explicit, batch mode is used, and no private-key content is passed or logged. Missing configuration or a failed upload exits non-zero when enabled, so CI cannot incorrectly report content as ready.

Example CI step (only after access approval):

```bash
IOS_CONTENT_PUBLISH_ENABLED=1 \
IOS_CONTENT_SSH_HOST="$IOS_CONTENT_SSH_HOST" \
IOS_CONTENT_SSH_USER="$IOS_CONTENT_SSH_USER" \
IOS_CONTENT_SSH_PORT="$IOS_CONTENT_SSH_PORT" \
IOS_CONTENT_SSH_KEY_FILE="$RUNNER_TEMP/ios-content-key" \
IOS_CONTENT_SSH_KNOWN_HOSTS_FILE="$RUNNER_TEMP/ios-content-known-hosts" \
python3 Tools/iOS/upload-full-content-ci.py ServerData/content/full-game-v1/iOS
```

`--dry-run` validates the local content and protected CI configuration but makes no network call. With publication disabled, the tool prints a skip result and exits successfully.

## Remote safety contract

The remote program is fixed in the uploader and is restricted to the iOS content destination. It rejects unsafe or duplicate ZIP entries, links, path traversal, a non-iOS manifest, and a ZIP whose contents differ from the manifest. Every staged pack is checked for byte count and SHA-256 before any public state changes.

Existing public packs with the same hash are reused. A same-name public pack with a different hash aborts before changes. New packs are placed before `manifest.json`; the manifest is atomically promoted last. Thus an interrupted/failed transfer leaves the previously public manifest untouched.

## Prerequisites before an actual run

1. An approved CI runner with `ssh`, `scp`, Python 3, and the generated iOS content directory.
2. A least-privilege server account allowed to create files only in the fixed iOS content destination.
3. Protected CI file material for the SSH key and pinned `known_hosts` entry, plus explicit host/user/port variables.
4. A review that the manifest’s public URLs and expected build/version correspond to the intended signed IPA.
5. After the first approved run, independently fetch and verify the public manifest/packs before declaring TestFlight downloadable content ready.
