"""Post replies/<issue>/*.md as comments, then copy each issue to issues/<issue>.md. See the workflow's header."""
import json, os, re, subprocess
from pathlib import Path

REPO = os.environ["GITHUB_REPOSITORY"]
BOT = "github-actions[bot]"


def gh(*args, body=None):
    r = subprocess.run(["gh", "api", *args], input=body, capture_output=True, text=True, encoding="utf8")
    if r.returncode:
        raise RuntimeError(r.stderr.strip())
    return json.loads(r.stdout) if r.stdout.strip() else None


def pages(path):
    out, n = [], 1
    while True:
        got = gh(f"{path}{'&' if '?' in path else '?'}per_page=100&page={n}")
        out += got
        if len(got) < 100:
            return out
        n += 1


_ok = {}


def trusted(login):
    if login == BOT:
        return True
    if login not in _ok:
        try:
            _ok[login] = gh(f"repos/{REPO}/collaborators/{login}/permission")["permission"] in ("admin", "write")
        except RuntimeError:
            _ok[login] = False
    return _ok[login]


def absolute(text):
    """Relative links to files in the repo don't work in a comment."""
    base = f"https://github.com/{REPO}/blob/{os.environ['GITHUB_SHA']}/"
    text = re.sub(r"(!\[[^\]]*\]\()((?:from-shop|to-shop)/[^)\s]+)\)", rf"\1{base}\2?raw=true)", text)
    return re.sub(r"(?<!!)(\[[^\]]*\]\()((?:from-shop|to-shop)/[^)\s]+)\)", rf"\1{base}\2)", text)


issues = {i["number"]: i for i in pages(f"repos/{REPO}/issues?state=all") if "pull_request" not in i}

for f in sorted(Path("replies").glob("*/*.md")):
    if not f.parent.name.isdigit() or int(f.parent.name) not in issues:
        print(f"skipped {f}: no such issue")
        continue
    n, mark = int(f.parent.name), f"<!-- reply: {f.as_posix()} -->"
    if any(mark in (c["body"] or "") and c["user"]["login"] == BOT for c in pages(f"repos/{REPO}/issues/{n}/comments")):
        continue
    text = f"**From the shop computer**\n\n{absolute(f.read_text(encoding='utf8')).strip()}\n\n{mark}\n"
    gh("-X", "POST", f"repos/{REPO}/issues/{n}/comments", "--input", "-", body=json.dumps({"body": text}))
    print(f"posted {f} on issue {n}")

Path("issues").mkdir(exist_ok=True)
for n, i in issues.items():
    if not trusted(i["user"]["login"]):
        print(f"issue {n} not copied: author has no write access")
        continue
    parts = [f"# Issue {n}: {i['title']}", f"State: **{i['state']}** · {i['html_url']}", (i["body"] or "").strip()]
    for c in pages(f"repos/{REPO}/issues/{n}/comments"):
        if trusted(c["user"]["login"]):
            parts += [f"---\n\n**{c['user']['login']}**, {c['created_at']}", (c["body"] or "").strip()]
    Path(f"issues/{n}.md").write_text("\n\n".join(parts).replace("\r\n", "\n") + "\n", encoding="utf8")
