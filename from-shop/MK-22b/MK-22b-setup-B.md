# MK-22b collimator adapter: setup B, sleeve side (Haas DM-1, Mastercam 2026)

**Do not cut yet.** Hold until Michael has looked over the drawing, this plan and the Mastercam file.

This setup flips the part, faces it to 36.0 mm, and cuts the sleeve, the top of the flange and a rough bore. It **stops at a Ø25.0 bore**. The finish pass waits for the collimator's measured diameter (Blank A).

Setup A comes first (Michael, Dec 31), so only the 8 mm flange is left to hold. The plan is built around that.

## Vise

DM-1, left vise: Kurt 3610V, 6 in. wide. Jaws are 1.735 in. high. The fixed jaw is at the front, by the screw.

1. Plate face (datum A) **down on 1-1/2 in. parallels**. The jaws then hold **6 mm (0.235 in.)** of the 8 mm flange, and their tops sit 2 mm below the flange's top. Don't use 1-3/8 in. parallels: the jaws would stand above the flange, in the cutter's path.
2. Flip the part left to right, so the marked side goes back against the **fixed jaw**.
3. Clean the jaws and parallels, and check that both parallels are tight after clamping. Datum A must sit flat, because it sets every height.
4. **Tighten to 50 ft-lb or more.** Kurt gives 3,800 lbf at 50 ft-lb and 6,350 lbf at 80. Check the plate for marks and bow afterward.
5. **Look at the jaws first.** The left vise has old cuts along the top edges. With only 6 mm of grip, clamp where the jaws are whole, or use soft jaws with a 6 mm step.

### Will it hold?

Hand estimates at 50 ft-lb, not measured (0.15 friction, 1,500 N/mm² cutting force, up to 2,200 for thin chips):

| Cut | Push on the part | Margin before it tips | Margin before it slips |
|---|---|---|---|
| Face, 0.049 in. deep | about 65 lbf | 5.7 times, or 3.4 on a 0.030 in. high spot | 17 times |
| Dynamic Mill, 1.09 in. deep x 0.050 in. wide | about 70 to 100 lbf | 7 to 10 times | 11 times or more |

Tipping is the weak point. Dynamic Mill beats shallow layers here, because it pushes at the middle of the height, not at the top.

## Work zero (G54, set again for this side)

Use **T19, the work probe**.

- **Z0:** the top of a **parallel**, where it sticks out past the part. That is datum A, and every height on the drawing is from it.
- **X0 Y0, first:** center of the raw bar, probed from the same four sides as in setup A, above Z12 mm. The bar overhangs the flange by about 2.45 mm a side.
- **X0 Y0, again after operation 2:** indicate the 84 mm flange edges and reset the center before operation 3. Setup A cut the outline and the beam hole from one zero, so this keeps the sleeve and bore true to them. Only about 2 mm of edge shows above the jaws, so use a test indicator, not the probe. **Put a program stop (M0) there.**

## Operations

All tools are on the shop's DM-1 list. Flood coolant throughout. Heights are from Z0, in mm.

| # | Operation | Tool | Bottom | Passes | rpm | Feed (in/min) | Time |
|---|---|---|---|---|---|---|---|
| 1 | Face | T15 2 in. face mill | 36.0 | 2 equal passes, 0.049 in. each, no thin finishing pass | 2000 | 30 | 1:26 |
| 2 | Around the sleeve, **Dynamic Mill** | T6 1/2 in. bull nose, R0.06 | 8.25 | 1 full-depth pass, 0.050 in. stepover (10%), 0.010 in. left on wall and floor | 12200 | 110 | 2:34 |
| | **Stop: reset X0 Y0** | | | | | | |
| 3 | Bore, rough to Ø25.0 | T6 | 3.2 | helix, 0.040 in. per turn | 6100 | 25 | 2:04 |
| 4 | Flange top, finish | T6 | 8.0 | rings, 0.300 in. apart | 6100 | 40 | 2:03 |
| 5 | Sleeve, finish to Ø34.96 | T6 | 8.0 | 1 pass, 0.010 in. | 6100 | 30 | 0:32 |
| 6 | Break edge, sleeve top, 0.3 mm | T13 1/4 in. 45 degree chamfer mill | 34.7 | 1 pass | 10000 | 20 | 0:21 |

About 9 minutes of cutting. Layered roughing took 25 minutes for operation 2 alone.

### Dynamic Mill settings (Michael's suggestion)

- Bar is the machining region, **From outside**. The sleeve's circle is an **avoidance region**.
- **Arc filter on:** 0.002 in. total tolerance, a quarter for the cut and three quarters for the line/arc filter, arcs in XY. Mastercam's default has the filter off.
- Result: about 720 moves in 154 s, or roughly 5 a second. The DM-1 won't have to slow down to read it.
- Back feed 250 in/min, micro lift 0.010 in.

## Checks

- Verify: 870 of 870 moves, no collisions. Raised jaws gave 24 rows, and a holder driven into the part gave 206, so an empty report means something.
- The finished part was measured from Verify's own STL at 12 spots: plate, sleeve, bore floor and beam hole are all where they should be (`mastercam/setup-B/part-check.txt`).
- **One version cut the sleeve off, and Verify still said "no collisions".** The sleeve had been picked as a second area to cut. If anyone re-picks the chains, check that the sleeve is still listed under **Avoidance regions**.
- The holders stay at least 5.3 mm above the faced top. The cutters stay 2.0 mm or more above the jaws.

## At the machine

- A person checks the program and runs it: single block, low rapids, and a first pass well above the part.
- After operation 5, measure the sleeve. The drawing allows Ø35.00 -0.02/-0.06, a band of only 0.04 mm.
- The flange's upper outside edge can't be chamfered here, since the jaws are too close. Break it by hand.
- Leave the part clamped if the bore can be finished the same day. Once it's out, the bore can't be picked up as truly.

## Still to do, after Blank A is measured

1. **Finish the bore** to Blank A + 0.03 mm (+0.02/0), 33 mm deep, corner R0.2 mm at most. Michael has a 1/2 in. 3-flute carbide end mill with 1-1/2 in. of flute. It works if its corner is 0.008 in. or sharper and it can stick out about 1.5 in.
2. **Saw the slots last, on the bandsaw** (Michael): one straight cut through both walls, from the open end down to 10.0 mm above datum A (+0.5/0). The kerf must be 1.0 to 1.6 mm (0.040 to 0.063 in.), so check the blade's set width, not just its thickness. Use a stop block. Then deburr and measure the bore again. `shop-notes.md` has the details.

## Questions for Michael

- [ ] Is the end mill's corner square enough, and can it stick out 1.5 in.?
- [ ] Do the old cuts in the left vise's jaws fall where the flange would be held?
- [ ] Should the sleeve's finish pass use wear compensation at the control? The file uses computer compensation, so its size can't be adjusted at the machine.
