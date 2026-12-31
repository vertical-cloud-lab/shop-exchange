#!/usr/bin/env bash
# Builds one joined script in Mastercam, adds the vises as fixtures, and plays Verify with the collision boxes ticked.
# Usage: tools/mastercam/simulate.sh <joined .csx from build.sh>     Start the recording first.
# A crash-test copy (its name has CRASH-TEST) must end with collisions. Any other job must end with none.
# Stops at the first step that fails. SKIP_BUILD=1 uses the job that's already open, vises attached.
set -u
here="$(cd "$(dirname "$0")" && pwd)"; rec="$here/../record.sh"; script="$1"
work="$HOME/Documents/shop-exchange-setup/mastercam"
P(){ powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$(cygpath -w "$here/$1.ps1")" "${@:2}"; }
mark(){ bash "$rec" mark "$1" >/dev/null 2>&1; }
die(){ echo "STOPPED at: $1"; mark "stopped: $1"; exit 1; }
crash=""; case "$script" in *CRASH-TEST*) crash=1;; esac
if [ -z "${SKIP_BUILD:-}" ]; then
  o=$(P close-simulator)
  mark "build ${crash:+crash test }starts"
  o=$(P run -Script "$script" -Max 60); echo "$o" | grep -E '^ran|FAIL|ERROR|STOPPED|RESULT|unexpected|save prompt|could not'
  [ -n "$crash" ] || echo "$o" | grep -q 'RESULT: all checks passed' || die "build"
  o=$(P fixture); echo "$o"; echo "$o" | grep -q 'active: On' || die "fixture"
  mark "vises added as fixtures"
fi
if [ -z "$crash" ]; then
  cp "$here/save-job.csx" "$work/"; o=$(P run -Script "$(cygpath -w "$work/save-job.csx")" -Max 20); echo "$o" | grep RESULT
  echo "$o" | grep -q 'RESULT: saved' || die "save"
fi
o=$(P verify -OpenOnly); echo "$o" | grep -q 'Simulator open' || { echo "$o"; die "opening Verify"; }
o=$(P collision-options); [ "$(echo "$o" | grep -c ' On')" = 5 ] || { echo "$o"; die "collision options"; }
mark "collision boxes ticked, Verify starts"
# A crash copy only has to show its crash, so it gets 40 s. A real job must play to its last move.
o=$(P verify -Speed "${SPEED:-14}" -Max $([ -n "$crash" ] && echo 40 || echo 150) | tail -1); echo "$o"
[ -n "$crash" ] || echo "$o" | grep -qE 'progress ([0-9]+) of \1$' || die "Verify didn't reach the end"
mark "Verify done"
o=$(P report); echo "$o"; n=$(echo "$o" | sed -n 's/^report rows: \([0-9]*\).*/\1/p' | head -1)
[ -n "$n" ] || die "reading the collision report"
if [ -n "$crash" ]; then
  want="Tool - Fixture"; case "$script" in *holder*) want="Holder -";; esac
  echo "$o" | grep -q "$want" || die "no \"$want\" row, so the crash was missed and an empty report can't be trusted"; echo "OK: Verify caught the crash ($want)"
else [ "$n" = 0 ] || die "collisions found"; echo "OK: no collisions (vises from Kurt's drawing, 2.75 in apart)"
  # An empty report doesn't mean the part is right. Measure it at the spots listed in the part's script.
  spots=$(sed -n 's|^// PART-CHECK: *||p' "$script" | tr -d '\r'); [ -n "$spots" ] || die "the script has no PART-CHECK line, so nobody checked the part itself"
  run=$(ls -d "$work"/runs/*/ | tail -1); stl="$(cygpath -w "$run")part-after.stl"; P save-stock -Out "$stl"
  code=$(ls "$LOCALAPPDATA/Programs/Microsoft VS Code/Code.exe" "/c/Program Files/Microsoft VS Code/Code.exe" 2>/dev/null | head -1)
  ELECTRON_RUN_AS_NODE=1 "$code" "$(cygpath -w "$here/check-part.js")" "$stl" $spots | tee "${run}part-check.txt"
  grep -q '^PART: all spots right' "${run}part-check.txt" || die "the finished part is wrong"; fi
mark "report read: $n rows"
