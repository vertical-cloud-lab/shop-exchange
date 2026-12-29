#!/usr/bin/env bash
# Screen recorder for the shop computer (Git Bash + ffmpeg). No microphone.
#   tools/record.sh start <name> [monitor]   start; monitor is 0 (default), 1, ...
#   tools/record.sh mark <label>             note the time of a step
#   tools/record.sh note "<why>"            what Claude is thinking or just noticed, for the voice-over
#   tools/record.sh status                   is it recording, for how long, and is the file growing
#   tools/record.sh stop                     finish the file and print where it is
#   tools/record.sh sheet <video>            timestamped contact sheet, to check it and plan cuts
# Files go to ~/Documents/shop-recordings, outside the repo.
set -u
D="$HOME/Documents/shop-recordings"; S="$D/.now"; mkdir -p "$D"
FF=$(command -v ffmpeg || ls "$LOCALAPPDATA"/Microsoft/WinGet/Packages/Gyan.FFmpeg*/ffmpeg-*/bin/ffmpeg.exe 2>/dev/null | head -1)
[ -n "$FF" ] || { echo "ffmpeg not found; see .claude/skills/screen-recording/SKILL.md"; exit 1; }
now() { date +%s.%N; }
case "${1:-}" in
start)
  [ -d "$S" ] && { echo "already recording, or the last one wasn't stopped: run 'stop' first"; exit 1; }
  name=$(echo "${2:?name}" | tr -c 'A-Za-z0-9._\n-' '-'); out="$D/$(date +%Y%m%d-%H%M%S)-$name"; m="${3:-0}"
  mkdir "$S"; echo "$out" > "$S/out"; now > "$S/t0"; : > "$out.marks.txt"
  # ffmpeg closes the file cleanly when it reads "q"; mkv stays playable even after a crash
  rec() { rm -f "$S/done"; ( while [ ! -f "$S/stop" ] && [ ! -f "$S/done" ]; do sleep 0.3; done; echo q ) |
      { "$FF" -hide_banner -loglevel warning -y "$@" -c:v libx264 -preset veryfast -crf 23 -g 30 -pix_fmt yuv420p -cluster_time_limit 1000 -flush_packets 1 "$out.mkv" >> "$out.log" 2>&1; touch "$S/done"; }; }
  even="scale=trunc(iw/2)*2:trunc(ih/2)*2"; how="monitor $m"
  rec -filter_complex "ddagrab=output_idx=$m:framerate=15,hwdownload,format=bgra,$even" > /dev/null 2>&1 &
  sleep 3
  if [ -f "$S/done" ]; then  # that method needs an unlocked local screen; try the older one
    how="all monitors (fallback: check the first minute isn't black)"; now > "$S/t0"
    rec -f gdigrab -framerate 15 -i desktop -vf "$even" > /dev/null 2>&1 &
    sleep 3
  fi
  if [ -f "$S/done" ]; then echo "recording didn't start:"; tail -5 "$out.log"; rm -rf "$S"; exit 1; fi
  echo "recording $how to $out.mkv" ;;
mark|note)
  [ -d "$S" ] || { echo "not recording"; exit 1; }
  awk -v a="$(cat "$S/t0")" -v b="$(now)" -v l="$([ "$1" = note ] && echo 'NOTE: ')${2:?text}" 'BEGIN{t=b-a; printf "%d:%04.1f  %s\n", int(t/60), t%60, l}' | tee -a "$(cat "$S/out").marks.txt" ;;
status)
  [ -d "$S" ] || { echo "NOT recording"; exit 1; }
  [ -f "$S/done" ] && { echo "NOT recording: ffmpeg stopped on its own; run stop to save what it got"; exit 1; }
  out=$(cat "$S/out"); a=$(wc -c < "$out.mkv"); sleep 8; b=$(wc -c < "$out.mkv")
  awk -v a="$(cat "$S/t0")" -v b="$(now)" 'BEGIN{t=b-a; printf "recording for %d:%02d\n", int(t/60), t%60}'
  [ "$b" -gt "$a" ] && echo "file is growing: $((b/1000000)) MB, $out.mkv" || { echo "WARNING: the file isn't growing: $out.mkv"; exit 1; } ;;
stop)
  [ -d "$S" ] || { echo "not recording"; exit 1; }
  out=$(cat "$S/out"); touch "$S/stop"
  for i in $(seq 1 60); do [ -f "$S/done" ] && break; sleep 0.5; done
  [ -f "$S/done" ] || { echo "ffmpeg is still closing the file; run stop again"; exit 1; }
  rm -rf "$S"; "$FF" -hide_banner -loglevel error -y -i "$out.mkv" -c copy -movflags +faststart "$out.mp4" && rm "$out.mkv"
  "$FF" -hide_banner -i "$out.mp4" 2>&1 | grep -E 'Duration|Video:'; ls -lh "$out.mp4" | awk '{print $5}'; echo "$out.mp4" ;;
sheet)
  v="${2:?video}"; "$FF" -hide_banner -loglevel error -y -i "$v" -vf "fps=1/10,scale=480:-2,drawtext=fontfile='C\:/Windows/Fonts/arial.ttf':text='%{pts\:hms}':x=6:y=6:fontsize=20:fontcolor=white:box=1:boxcolor=black,tile=4x5" -fps_mode vfr "${v%.*}-sheet%02d.png" && ls "${v%.*}"-sheet*.png ;;
*) sed -n '2,10p' "$0" ;;
esac
