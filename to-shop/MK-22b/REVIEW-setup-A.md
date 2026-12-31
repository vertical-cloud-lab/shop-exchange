# Review of MK-22b setup A (Dec 29)

> **Dec 30: this review was of the old slotted part.** The redrawn part is in `MK-22b.pdf` and `MK-22b.step`, and `shop-notes.md` answers most of what follows.

**Good to enter in Mastercam and simulate. Still don't cut.** The stock, zero, depths, vise clearance, speeds and chip loads were recalculated and are consistent. Michael should check them against what the shop normally runs.

## Decide before posting: which side goes first

Setup A leaves only the 8 mm flange to hold while about 28 mm of bar comes off around the sleeve. Two ways to handle it, Michael's call:

1. **Keep setup A first,** and use soft or serrated jaws on the flange with lighter cuts.
2. **Sleeve side first, with a longer bar** (about 55 mm). Cut the sleeve, bore, beam hole and flange outline in one grip, then flip it and face off the extra. This holds the bar better during the heavy cuts, but the plate face is then cut in a second setup, and it must stay square to the bore within 0.05 mm.

## Tool to find for the other side

The collimator bore is 33 mm deep.
- T7 (3/8 in.) reaches only 31.75 mm, by its shoulder length.
- T6 (1/2 in.) reaches 38.1 mm, but its corner radius leaves a 1.5 mm fillet at the bottom, where the collimator may seat.

Ask whether the shop has a longer square end mill or a boring head. The bore's tolerance is +0.05/0.

## Answers to QUESTIONS.md

1. **Collimator diameter:** not measured yet. Program the bore so the diameter is easy to change.
2. **M4 hole positions:** not measured yet.
3. **Plate side after the redraw:** the 84 mm flange and Ø18 hole were asked to stay. The redraw isn't in yet, so the 8 mm thickness, R4 corners and 3 mm lip aren't confirmed.
4. **M4 holes in setup A:** yes, once they're measured. T9 (1/8 in.) can mill them.

## Next

- Enter setup A in Mastercam 2026, run Verify, and save screenshots of the toolpaths and the finished cut in `from-shop/MK-22b/`.
- Note what Claude got wrong or left out, and how long it took to enter. That tells us whether this is worth doing for more parts.
