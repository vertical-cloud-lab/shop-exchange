---
description: Get new instructions from the lab's GitHub issues, work on them, and reply
---

1. Run `git pull --rebase`.
2. Read `issues/*.md`. Each is a copy of a GitHub issue with its comments, oldest first. List the open ones that have something new for the shop, in one line each.
3. If there's nothing new, say so and stop.
4. Otherwise tell the person at the computer what you plan to do, then work through it, asking them for anything only they can do.
5. Save files in `from-shop/<part>/`.
6. To reply on an issue, write `replies/<issue number>/<YYYY-MM-DD-HHMM>.md`: a short comment in Markdown, linking files as `from-shop/...`. Use a new file for each reply.
7. Commit and push. GitHub posts the reply as a comment within about a minute.
