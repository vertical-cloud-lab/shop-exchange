#!/usr/bin/env bash
# Opens the lab's OneDrive upload page in the browser. Drag full recordings onto it.
# The link is locked to this computer's key and is never printed.
#   tools/open-upload.sh [private key file]
set -eu
cd "$(dirname "$0")/.."
key="${1:-}"
if [ -z "$key" ]; then
  for f in "$HOME"/Documents/shop-recordings/*; do
    [ -f "$f" ] && [ "$(stat -c %s "$f")" -lt 10000 ] && grep -q "PRIVATE KEY" "$f" && key="$f" && break
  done
fi
[ -n "$key" ] || { echo "no private key found in ~/Documents/shop-recordings; pass its path"; exit 1; }
url=$(openssl base64 -d -in to-shop/upload-link.enc.txt | openssl pkeyutl -decrypt -inkey "$key" -pkeyopt rsa_padding_mode:oaep -pkeyopt rsa_oaep_md:sha256)
case "$url" in https://byu-my.sharepoint.com/*) ;; *) echo "the link didn't unlock"; exit 1 ;; esac
[ "${CHECK:-}" ] && { echo "link unlocked"; exit 0; }
explorer.exe "$url" || true
echo "upload page opened"
