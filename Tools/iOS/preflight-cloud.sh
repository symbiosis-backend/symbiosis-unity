#!/usr/bin/env bash
set -euo pipefail
: "${PROJECT_DIRECTORY:?Unity Build Automation project root is required}"
# Fail before starting Unity if Git checkout changed any byte of a baked SVG.
python3 "$PROJECT_DIRECTORY/Tools/iOS/verify-raster-source-hashes.py" --repo "$PROJECT_DIRECTORY"
