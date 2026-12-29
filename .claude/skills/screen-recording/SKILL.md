---
name: screen-recording
description: Record Mastercam work on the shop computer and cut it into short clips. Use before entering a setup in Mastercam, running Verify or simulation, or when anyone asks for a recording, video, clip or walkthrough.
---

# Screen recording on the shop computer

Record every Mastercam setup and every Verify run from the first click, whether a person or Claude is driving. That includes scripted builds and mistakes. Claude starts, marks, stops and cuts.

## Before the first recording

`tools/record.sh` needs ffmpeg. If it's missing, ask the person at the computer before installing anything, then run `winget install --id Gyan.FFmpeg -e --scope user`. If they'd rather not, or it's blocked, they can use Windows' own recorder (Win+Shift+S, then the video icon) and save into `~/Documents/shop-recordings`.

PowerToys' Mouse Highlighter (Win+Shift+H) rings each click, which helps viewers. Ask before installing that too.

## Record

1. Tell the person it's about to record the whole screen, without sound. Have them close email, chat, sign-in pages and anything with names, and turn on Do Not Disturb.
2. `tools/record.sh start MK-22b-setup-A` (add `1` at the end for the second monitor). Wait for "recording", then run `tools/record.sh status` to see that the file is growing. Check it again every 10 minutes or so.
3. `tools/record.sh mark "tool library loaded"` before each step: stock, planes, each operation, Verify, posting, and any mistake or fix. The marks are the cut points.
4. `tools/record.sh note "..."` whenever you decide or notice something. These become the voice-over, so say it the way you'd explain it to a student: what you're about to do and why, what you checked, what surprised you, what went wrong and how you fixed it. One or two sentences each, about one a minute.
5. In Mastercam, turn on the machine, vise and tool holder in the simulation if they're available. We want the real tool paths with the real tool and stock. Hold still for 3 seconds on each result.
6. `tools/record.sh stop`. Don't kill ffmpeg.
7. `tools/record.sh sheet <video>` and look at the pages: is it the right monitor, readable, not black, and free of names, logins and license details?

Record one take for each setup, and don't lock the screen while it runs.

## Cut

- Make one clip of about 1 to 3 minutes per setup, from mark to mark. Cut waiting and wrong turns out. Menu work can run 3 to 5 times faster; play the Verify run and the finished part at normal speed.
- In ffmpeg, put `-ss` and `-t` **before** `-i`, or a sped-up cut comes out the wrong length.
- Keep the text readable: 1080p or larger, and PNG for screenshots.
- Don't add sound. The lab adds the voice-over with Kokoro, from the notes in the marks file.

## Send

- Check every clip with `sheet` again. **This repo is public**, so blur or cut anything private before pushing.
- Push clips under 25 MB to `from-shop/<part>/video/` with the marks file and its notes, and link them in a reply on the part's issue. The lab adds the voice and puts them on YouTube.
- Never push full recordings. They stay in `~/Documents/shop-recordings` and go to the lab's OneDrive: run `tools/open-upload.sh`, drag the files onto the page, and enter "Shop" and "Computer" as the name. Never print or commit the link, and check each file for private things first. Push their marks files, and give their names and lengths in the reply.
