# MK-22b collimator adapter: setup A, plate side (Haas DM-1, Mastercam 2026)

**Do not cut yet.** This side goes first (Michael, Dec 31); the sleeve side is `MK-22b-setup-B.md`. Hold until Michael has looked over the drawing and this plan.

This setup makes the flat plate face, the Ø18 beam hole and the 84 mm outline. It uses the redrawn part (plain sleeve, Dec 30), `to-shop/MK-22b/MK-22b.step`.

## Part and stock

- 6061 bar, 3-1/2 in. (88.9 mm) square, sawn 1-9/16 in. (39.7 mm) long. Measure it: it must be at least 38.5 mm (1.516 in.) at its shortest point. This side takes 0.048 in. (1.2 mm), which leaves about 2.5 mm to face off the sleeve side, or 1.3 mm with the shortest bar.
- Flange: 84.0 ±0.1 mm both ways, R4 corners, 8 mm thick. That leaves about 2.45 mm a side.
- Beam hole: Ø18, through a 3 mm lip. The collimator bore meets it from the other side later.
- Plate face: flat within 0.02 mm. It sets the collimator square to the beam.

## Vise

DM-1, left vise: Kurt 3610V, 6 in. wide, 2.75 in. from the right one. Sizes are from Kurt's drawing: jaws 1.735 in. high, fixed jaw at the **front**, by the screw.

1. Clamp on two sides of the bar, sawn ends up and down.
2. Use **7/8 in. parallels**, which leave 21.8 mm (0.86 in.) in the jaws and 17.8 mm (0.70 in.) above them.
3. The bottom is a saw cut, so it may rock. Seat the bar's side against the fixed jaw first.
4. Mark the side against the fixed jaw, for lining up setup B.

The deepest cut is Z-0.465 in. (-11.8 mm) and the jaw tops are at Z-0.702 in. (-17.8 mm), which leaves 6.0 mm. With the shortest bar allowed it leaves 4.8 mm.

## Work zero (G54)

Both can be probed before the first cut, with **T19, the work probe**.

- **X0 Y0:** center of the bar, probed from all four sides.
- **Z0:** the **top of the raw bar**. A sawn top isn't flat, so probe the middle and near the four corners, and use the **lowest** reading. The finished plate face is 0.048 in. (1.219 mm) below it. If the readings differ by more than 0.030 in., square the end up first: the first pass cuts that much deeper at the high spot.

In Mastercam, the STEP file has its origin at the center of the plate face, with the sleeve pointing +Z. The plane `SETUP A PLATE UP` is flipped 180 degrees and its origin is moved 0.048 in. out from the plate face, onto the raw top.

## Operations

All tools are in the shop's `_HAAS DM-1 TOOLING` library. Flood coolant throughout. Depths are from Z0.

| # | Operation | Tool | Depth | Passes | rpm | Feed (in/min) |
|---|---|---|---|---|---|---|
| 1 | Face | T15 2 in. face mill, 5 flutes | Z-0.048 in. (the plate face) | **1 pass, no finishing pass** (Michael); three lines, 1.25 in. apart, all in one direction | 2000 | 30 |
| 2 | Outline, rough | T6 1/2 in. bull nose, R0.06, 3 flutes | Z-0.465 in. | 2 depths, about 0.209 in. each; leave 0.010 in. on the wall | 6100 | 55 |
| 3 | Beam hole, helical bore | T7 3/8 in. end mill, 3 flutes | Z-0.245 in. | 0.040 in. per turn, leave 0.010 in. a side | 8000 | 25 |
| 4 | Beam hole, finish to Ø18 | T7 | Z-0.245 in. | 1 pass, 0.010 in. a side | 8000 | 20 |
| 5 | Outline, finish to 84.00 mm | T7 | Z-0.445 in. | 1 pass, 0.010 in. | 8000 | 45 |
| 6 | Break edges 0.3 mm, outline and hole | T13 1/4 in. 45 degree chamfer mill | set from the tool's real tip | 1 pass | 10000 | 20 |

- **T6, next step:** Michael would run it twice as fast at the same chip load, 12,200 rpm and 110 in/min. Keep 6100 and 55 for the first cut.
- **Why not Dynamic Mill here:** there is only 0.096 in. a side to remove, so it would be one trip around either way. Setup B is where it pays off.
- Climb cut. Start and end the face and outline passes off the bar. Never plunge into the bar with T15.
- Hole feeds are at the tool's center. The cutting edge moves about twice as fast.
- The outline goes past the 8 mm flange, and the hole past the 3 mm lip, so the next setup breaks into clean walls.

### Does the face mill bite, and does the bar stay put?

- **Bite:** the cutter is engaged 1.25 to 1.5 in. of its 2 in. width, at 0.003 in. per tooth. That is at the light end for a face mill in aluminum. If it rubs or squeals, raise the feed, not the depth.
- **Push on the bar:** about 65 lbf at its peak. If the top is 0.030 in. high in places, about 105 lbf there.
- **Grip:** Kurt gives 3,800 lbf at 50 ft-lb on the handle (1,700 at 20, 6,350 at 80). At 0.15 friction, 50 ft-lb holds about 1,100 lbf before the bar slips: 17 times the push, or 10 times on a high spot.
- These are hand estimates (1,500 N/mm² cutting force), not measured.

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
| T15 face (checked at 0.035; now 0.048) | 0.035 x 1.6 | 3763 | 250 | 2000 / 30 |
| T6 outline, rough | 0.207 x 0.087 | 10385 | 179 | 6100 / 55 |
| T7 outline, finish | 0.394 x 0.010 | 13847 | 176 | 8000 / 45 |
| T7 beam hole, rough | 0.039 x 0.375 (as a slot) | 11077 | 113 at the edge, about 51 at the tool center | 8000 / 25 at the center |

Keep this plan's values for the first cut. FSWizard's are full-production numbers for a rigid setup, so treat them as room to speed up, not a target. T15's assumes inserts made for aluminum.

## Tools that are missing

Nothing is missing for this setup. T6, T7, T13, T15 and the T19 probe are all on the shop's DM-1 list (checked Dec 31), so they're already in the machine. For later:

- **Collimator bore, finish pass:** 33 mm deep with a corner of R0.2 at most. No DM-1 tool does it. Michael has a 1/2 in. 3-flute carbide end mill with 1-1/2 in. of flute; its corner still needs checking.
- **Saw cut through the sleeve:** on the bandsaw (Michael), 26 mm deep, 1.0 to 1.6 mm wide.
- **Four M4 clearance holes:** T5 to spot, then T1 (3/16 in.). The drawing allows Ø4.5 to 4.9. They wait for the measured spacing.

The four M4 holes are worth adding to this setup once measured, since the plate face is already up and they would share its zero.

## Checks in Mastercam (Dec 31)

- Verify: 128 of 128 moves, no collisions, with Kurt's vise sizes. Raised jaws gave 6 rows, and a holder driven into the bar gave 22, 7 of them naming the holder.
- The finished part was measured from Verify's own STL at 6 spots: plate face, beam hole and the step outside the outline are right (`mastercam/part-check.txt`).
- **Until 12:58 on Dec 31 the bar sat 0.048 in. too low in Verify**, one facing depth, so the facing pass cut air and its empty report meant nothing. The toolpaths and the zero were not affected.

## Check before posting

- [ ] The tools in the machine match the library: number, diameter, flutes, stickout, and H and D equal to the tool number.
- [x] The machine definition and post are the shop's: `GENERIC HAAS 3X MILL` (Michael, Dec 31).
- [ ] **Units.** The part is in mm and the tool library is in inches. Check the 84 mm outline measures 84 mm (3.307 in.) in Mastercam, and that G20 or G21 in the program matches the control.
- [ ] The vises in the file match the machine: Kurt's sizes, 2.75 in. apart. Backplot and Verify show no contact, and nothing lower than Z-0.465 in.
- [ ] Each tool approaches at a safe height, 0.2 in. or more above the raw top (Z0).
- [ ] Coolant is on for every tool.

## At the machine

- A person checks the program and runs it: single block, low rapids, and a first pass well above the part.
- Before unclamping, measure the 84.0 outline (±0.1) and the Ø18 hole (±0.2).
- After unclamping, check the face is flat within 0.02 mm on a surface plate. Clamping can hide a bow.

## For the next setup

- It holds the part by 6 mm of the flange. See `MK-22b-setup-B.md`.
- The Ø18 hole and the outline come from the same zero, so either can locate the collimator bore.
- Don't run `MK-22b_A.ngc` from digital-alloy-lab. It was posted for LinuxCNC in mm, with different tool numbers.
