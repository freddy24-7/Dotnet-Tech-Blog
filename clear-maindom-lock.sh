#!/usr/bin/env bash
# Remove stale Umbraco MainDom lock files so the app can start.
# Run this when you see "Cannot acquire MainDom (timeout)" after a crash or dotnet watch restart.
set -e
TEMP_DIR="umbraco/Data/TEMP"
if [[ ! -d "$TEMP_DIR" ]]; then
  echo "No umbraco/Data/TEMP folder found."
  exit 0
fi
count=0
for f in "$TEMP_DIR"/MainDom_*.lock*; do
  [[ -e "$f" ]] || continue
  rm -f "$f"
  echo "Removed: $f"
  ((count++)) || true
done
if [[ $count -eq 0 ]]; then
  echo "No MainDom lock files found."
else
  echo "Cleared $count lock file(s). You can start the app again."
fi
