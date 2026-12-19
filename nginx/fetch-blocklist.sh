#!/bin/sh
set -eu

DEST="${1:-/etc/nginx/blocklist.geo}"
URL="https://raw.githubusercontent.com/firehol/blocklist-ipsets/master/firehol_level1.netset"
TMP="$(mktemp)"

curl -fsSL --retry 3 --retry-delay 2 "$URL" -o "$TMP"
grep -E '^[0-9]' "$TMP" | awk '{print $1 " 1;"}' > "$DEST"
rm -f "$TMP"
