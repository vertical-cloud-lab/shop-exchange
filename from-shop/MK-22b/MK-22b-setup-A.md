# MK-22b collimator adapter: setup A, plate side (Haas DM-1, Mastercam 2026)

**Do not cut yet.** Hold until the collimator and the four M4 hole positions are measured. No person has checked the drawing or this plan.

This setup makes the flat plate face, the Ø18 beam hole and the 84 mm outline. The sleeve side is being redrawn (digital-alloy-lab PR 669).

## Part and stock

- 6061 bar, 3-1/2 in. (88.9 mm) square, sawn 1-5/8 in. (41.3 mm) long. Measure it: it must be at least 39.5 mm (1.555 in.) at its shortest point.
- Flange: 84 x 84 mm, R4 corners, 8 mm thick. That leaves about 2.45 mm a side.
- Beam hole: Ø18, through a 3 mm lip. The 27.1 mm collimator bore meets it from the other side later.
- Plate face: flat within 0.02 mm. It sets the collimator square to the beam.

## Vise

1. Clamp on two sides of the bar, sawn ends up and down.
2. Use 7/8 in. parallels, which grip about 22 mm (0.87 in.) if the jaws are 1.74 in. deep. About 19.3 mm (0.76 in.) of the bar then stands above the jaws. Measure the jaws.
3. The bottom is a saw cut, so it may rock. Seat the bar's side against the fixed jaw first.
4. Mark the side against the fixed jaw, for lining up the next setup.

The deepest cut is Z-0.525 in. (-13.3 mm) and the jaw tops are at about Z-0.759 in. (-19.3 mm), which leaves 5.9 mm (0.234 in.). With the shortest bar allowed it leaves 4.2 mm.

## Work zero (G54)

Both can be probed before the first cut, with **T19, the work probe**.

- **X0 Y0:** center of the bar, probed from all four sides.
- **Z0:** the **top of the raw bar**. A sawn top isn't flat, so probe the middle and near the four corners, and use the **lowest** reading. The finished plate face is 0.108 in. (2.743 mm) below it. If the readings differ by more than 0.050 in., square the end up first.

In Mastercam, the STEP file has its origin at the center of the plate face, with the sleeve pointing +Z. The plane `SETUP A PLATE UP` is flipped 180 degrees and its origin is moved 0.108 in. out from the plate face, onto the raw top.

## Operations

All tools are in the shop's `_HAAS DM-1 TOOLING` library. Flood coolant throughout. Depths are from Z0.

| # | Operation | Tool | Depth | Passes | rpm | Feed (in/min) |
|---|---|---|---|---|---|---|
| 1 | Face, rough | T15 2 in. face mill, 5 flutes | Z-0.100 in. (0.008 left) | 2 depths, 0.050 in. each; stepover 1.2 in. | 2000 | 30 |
| 2 | Face, finish | T15 | Z-0.108 in. (the plate face) | 0.008 in., all lines in one direction | 2000 | 20 |
| 3 | Outline, rough | T6 1/2 in. bull nose, R0.06, 3 flutes | Z-0.525 in. | 2 depths, about 0.209 in. each; leave 0.010 in. on the wall | 6100 | 55 |
| 4 | Beam hole, helical bore | T7 3/8 in. end mill, 3 flutes | Z-0.305 in. | 0.040 in. per turn, leave 0.010 in. a side | 8000 | 25 |
| 5 | Beam hole, finish to Ø18 | T7 | Z-0.305 in. | 1 pass, 0.010 in. a side | 8000 | 20 |
| 6 | Outline, finish to 84.00 mm | T7 | Z-0.505 in. | 1 pass, 0.010 in. | 8000 | 45 |
| 7 | Break edges 0.3 mm, outline and hole | T13 1/4 in. 45 degree chamfer mill | set from the tool's real tip | 1 pass | 10000 | 20 |

- **T6, next step:** Michael would run it twice as fast at the same chip load, 12,200 rpm and 110 in/min. Keep 6100 and 55 for the first cut.
- Climb cut. Start and end the face and outline passes off the bar. Never plunge into the bar with T15.
- Hole feeds are at the tool's center. The cutting edge moves about twice as fast.
- The outline goes past the 8 mm flange, and the hole past the 3 mm lip, so the next setup breaks into clean walls.

### Speeds and feeds

These are starting values, not proven on this machine. They assume short tools and sharp carbide for aluminum. Use the shop's proven numbers if it has them. The library's own values:

| Tool | rpm | Feed (in/min) | Comment |
|---|---|---|---|
| T15 | 1069 | 2.7 | About 0.0005 in. per tooth, so it would rub. Check the inserts' grade and the cutter's rpm limit before using 2000. |
| T6 | 3056 | 18.3 | Safe to use as a slower first cut. |
| T7 | 4074 | 18.1 | Safe for the outline. For the hole, scale the feed down with the rpm. |
| T13 | 15000 | 30 | |

### FSWizard check (app.fswizard.com, Dec 29)

6061-T6, uncoated carbide, 15,000 rpm limit. Stickout was assumed: T6 1.75 in., T7 1.5 in., T15 2.5 in. Measure the real tools.

| Cut | Depth x width (in.) | FSWizard rpm | FSWizard feed (in/min) | This plan |
|---|---|---|---|---|
| T15 face, rough (checked at 0.035; now 0.050) | 0.035 x 1.6 | 3763 | 250 | 2000 / 30 |
| T6 outline, rough | 0.207 x 0.087 | 10385 | 179 | 6100 / 55 |
| T7 outline, finish | 0.394 x 0.010 | 13847 | 176 | 8000 / 45 |
| T7 beam hole, rough | 0.039 x 0.375 (as a slot) | 11077 | 113 at the edge, about 51 at the tool center | 8000 / 25 at the center |

Keep this plan's values for the first cut. FSWizard's are full-production numbers for a rigid setup, so treat them as room to speed up, not a target. T15's assumes inserts made for aluminum.

## Tools that are missing

Nothing is missing for this setup. For later:

- **M4 clearance holes (4 x 4.5 mm):** the library has a spot drill (T5) but no 4.5 mm drill. T9 (1/8 in. end mill, 1/2 in. of flute) could mill them helically.
- **Clamp screw:** there is no 3.3 mm drill and no M4 tap.

The four M4 holes are worth adding to this setup once measured, since the plate face is already up and they would share its zero.

## Check before posting

- [ ] The tools in the machine match the library: number, diameter, flutes, stickout, and H and D equal to the tool number.
- [ ] The machine definition and post are the ones the shop uses for the DM-1. The shared folder has `GENERIC HAAS 3X MILL`, and nothing named DM-1.
- [ ] **Units.** The part is in mm and the tool library is in inches. Check the 84 mm outline measures 84 mm (3.307 in.) in Mastercam, and that G20 or G21 in the program matches the control.
- [ ] Vise, jaws and parallels are modeled. Backplot and Verify show no contact, and nothing lower than Z-0.525 in.
- [ ] Each tool approaches at a safe height, 0.2 in. or more above the raw top (Z0).
- [ ] Coolant is on for every tool.

## At the machine

- A person checks the program and runs it: single block, low rapids, and a first pass well above the part.
- Before unclamping, measure the 84.00 outline (general tolerance ±0.2) and the Ø18 hole (±0.1).
- After unclamping, check the face is flat within 0.02 mm on a surface plate. Clamping can hide a bow.

## For the next setup

- It will hold the part by the 8 mm flange only, while removing about 28 mm of bar around the sleeve. Plan soft jaws or another way to hold it before cutting setup A.
- The Ø18 hole and the outline come from the same zero, so either can locate the collimator bore.
- Don't run `MK-22b_A.ngc` from digital-alloy-lab. It was posted for LinuxCNC in mm, with different tool numbers.
- **Which side goes first is still open.** The lab's review (`to-shop/MK-22b/REVIEW-setup-A.md`) also suggests sleeve side first with a bar about 55 mm long. This plan only covers plate side first. Michael decides before posting.
- The 33 mm deep collimator bore needs a longer square end mill or a boring head. T7 is too short, and T6 leaves a 1.5 mm fillet at the bottom.
