#!/usr/bin/env bash
# Join mill-setup.csx and a part's script into one file that Mastercam's NET-Script Editor can run.
# Usage: tools/mastercam/build.sh from-shop/<part>/mastercam/<setup>.csx [jaws|holder]
# "jaws" or "holder" builds a crash-test copy: Verify must report that crash, or its report can't be trusted.
set -eu
here="$(cd "$(dirname "$0")" && pwd)"; part="$1"; crash="${2:-}"
out="$HOME/Documents/shop-exchange-setup/mastercam/$(basename "$part" .csx)${crash:+-CRASH-TEST-$crash}.csx"
case "$crash" in ""|jaws|holder) ;; *) echo "crash must be jaws or holder"; exit 1;; esac
{ awk '/^\/\/@@PART@@/{exit} {print}' "$here/mill-setup.csx"
  if [ -n "$crash" ]; then echo "new Part().Run(\"$crash\");"; else echo "new Part().Run(\"\");"; fi
  awk 'f{print} /^\/\/@@PART@@/{f=1}' "$here/mill-setup.csx"
  echo; cat "$part"; } | tr -d '\r' > "$out"
echo "$(cygpath -w "$out")"
