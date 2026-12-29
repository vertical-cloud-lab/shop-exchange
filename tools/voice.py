"""Voice a clip from its marks file: each NOTE starts at its own time; the picture holds when the voice runs longer.
Runs on the lab side, not the shop computer. Python 3.12 with kokoro==0.9.4, torch==2.8.0 (CPU), soundfile and en_core_web_sm; ffmpeg on PATH.
usage: voice.py clip.mp4 clip.marks.txt out.mp4"""
import re, subprocess, sys, json
from pathlib import Path
import numpy as np, soundfile as sf
clip, marks, out = map(Path, sys.argv[1:4]); W = out.with_suffix(""); W.mkdir(parents=True, exist_ok=True)
SAY = [(r"\bVerify\b", "Verify"), (r"\bMK-(\d+)([a-z]?)", r"M K \1 \2"), (r"\bCNC\b", "C N C")]
raw = marks.read_text(encoding="utf8")  # recorder files mark spoken lines with "NOTE: "; hand-made ones just list time and text
notes = [(int(m[1])*60+float(m[2]), m[3].strip()) for m in re.finditer(r"^(\d+):([\d.]+)\s+" + ("NOTE: " if "NOTE: " in raw else "") + r"(.+)$", raw, re.M)]
pr = lambda k, s="format": json.loads(subprocess.run(["ffprobe","-v","error","-show_entries",f"{s}={k}","-of","json",str(clip)],capture_output=True,text=True).stdout)
dur = float(pr("duration")["format"]["duration"])
from kokoro import KPipeline
pipe = KPipeline(lang_code="a", repo_id="hexgrad/Kokoro-82M", device="cpu")
if notes[0][0] > 0.05: notes.insert(0, (0.0, ""))
segs, t = [], 0.0
for i, (a, text) in enumerate(notes):
    b = notes[i+1][0] if i+1 < len(notes) else dur
    say = text
    for x, y in SAY: say = re.sub(x, y, say)
    wav = np.concatenate([np.zeros(6000)] + [np.asarray(r.audio) for r in pipe(say, voice="af_heart", speed=1.0)] + [np.zeros(12000)]) if say else np.zeros(1)
    L = max(b-a, len(wav)/24000); wav = np.pad(wav, (0, max(0, round(L*24000)-len(wav))))
    sf.write(W/f"{i}.wav", wav, 24000)
    v = W/f"{i}.mp4"
    subprocess.run(["ffmpeg","-nostdin","-v","error","-y","-ss",f"{a}","-t",f"{b-a}","-i",str(clip),"-i",str(W/f"{i}.wav"),
      "-vf",f"fps=30,scale=1920:1080:force_original_aspect_ratio=decrease,pad=1920:1080:-1:-1,tpad=stop_mode=clone:stop_duration={L},format=yuv420p","-t",f"{L:.3f}",
      "-af","loudnorm=I=-16:TP=-1.5" if say else "anull","-ar","48000","-ac","2","-c:v","libx264","-preset","veryfast","-crf","18","-c:a","aac","-b:a","160k",str(v)],check=True)
    segs.append(v); print(f"{t:6.1f}  {b-a:5.1f}s video, {L:5.1f}s with voice | {text[:70]}", flush=True); t += L
(W/"l.txt").write_text("".join(f"file '{s.name}'\n" for s in segs))
subprocess.run(["ffmpeg","-nostdin","-v","error","-y","-f","concat","-safe","0","-i",str(W/"l.txt"),"-c","copy","-movflags","+faststart",str(out)],check=True)
print("total", round(t,1))
