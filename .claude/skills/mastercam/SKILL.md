---
name: mastercam
description: Build, check and simulate a mill setup in Mastercam 2026 on the shop computer with the scripts in tools/mastercam. Use for any part that needs a Mastercam job, a Verify run or a change to one.
---

# Mastercam setups by script

The script makes ordinary Mastercam operations in an ordinary `.mcam` file. People review it in the usual parameter pages, so they never need to read the code. Never press Generate, never post G-code, never cut.

## Steps

1. Write the setup plan first: `from-shop/<part>/<setup>.md`.
2. Write the part's script, `from-shop/<part>/mastercam/<setup>.csx`. Copy an existing one: only sizes, tools and operations change.
3. Start the recording (`screen-recording` skill) before the first build, so mistakes and crash tests are in it.
4. In Mastercam, open the NET-Script Editor once and leave it open. Then:

```bash
J=$(tools/mastercam/build.sh from-shop/<part>/mastercam/<setup>.csx)         # joins the shared code and the part
tools/mastercam/simulate.sh "$J"                                             # build, vises, save, Verify, report
J=$(tools/mastercam/build.sh from-shop/<part>/mastercam/<setup>.csx jaws)    # then again with: holder
SPEED=20 tools/mastercam/simulate.sh "$J"                                     # must report the crash
```

5. **Look at the finished cut.** On Dec 31 a build passed every check, with no collisions, after milling the sleeve off. `simulate.sh` now measures the finished part at the spots on the part script's `// PART-CHECK:` line, so list every feature there.
6. Reopen the good job, so nobody reviews a crash copy by mistake.

Each run gets its own folder in `Documents/shop-exchange-setup/mastercam/runs`, with `log.txt` (the checks) and `parameters.txt` (every value read back). Publish those two and the part's script.

## Work zero

- **Put Z0 on a surface that exists before the first cut and can be probed:** the top of the raw bar, or the parallels. Never the finished face.
- X0 Y0 is the bar's center, probed from its sides.
- For a flipped part, use the parallels: set `RawTop = BarZ`, and give the leftover bar as `StockStl`.
- With Z0 on the raw top, a shorter bar brings every cut closer to the jaws. Set `BarMin`; the script checks clearance for that bar too.
- Say in the setup sheet where to probe, and with which tool.

## Choosing values

- Use round inch numbers for leads, stepovers, depths and retracts. The file and the DM-1 library are in inches.
- Facing: full depth in equal passes of about 0.040 to 0.050 in., **no thin finishing pass** (Michael: it leaves a better finish). Don't face off more than the part needs.
- Roughing: **Dynamic Mill or OptiRough** (Michael), full depth, about 10% stepover. Turn on the line/arc filter, which is off by default, or the control can't read the code fast enough. A single trip around a thin wall of stock doesn't need it.
- Drill before milling slots that the holes run into, since a drill can't cut through an open wall. Spot drill first. Any inch drill size is available (Michael).
- One-way facing with a 1.3 in. stepover makes three lines across a 3.5 in. bar. Zig-zag always makes an even number, so four. Look at the toolpath picture.
- Depth cuts are split evenly, so a 0.050 in. limit can come out as 0.035. Choose the total to get the pass you want.
- `ReverseDirectionOnLastPass` is on by default for facing and turns the last pass around. Turn it off for one-way finishing passes.
- Select the part's own edges (`OutlineEdges`, `HoleEdge`), not redrawn circles or points.

## Dynamic Mill

The script API can't create one or mark an avoidance region. So set it up once in Mastercam's own pages, then export it with its geometry to `Documents/shop-exchange-setup/mastercam/<setup>-dynamic.mcam-operations` (not to GitHub: it has folder paths in it). `Dynamic()` imports it.

- The bar is the machining region, "From outside". **The part's boss is an avoidance region.** As a second machining region it gets milled away.
- Never `Commit()` the imported operation: that drops the avoidance region. To change a value, edit the template and export it again.
- It calculates in the background and only finishes after the script returns, so the checks run off a timer.
- `page.ps1` sets and reads the fields on any toolpath page.

## Tools and holders

- The script reads a copy of `_HAAS DM-1 TOOLING.tooldb` and adds each tool with its holder and stick-out. It fails if one differs from the plan.
- Michael: tools on the shop's DM-1 list (`to-shop/shop-info/cnc-tool-numbers.md`) are already in the machine. Ask Michael for anything else.
- Look a holder up by the tool's slot. `ToolHolder.GetMillHolderFromOperation` returns the last tool's holder for every operation.
- Stick-out can't be set shorter than the tool's shoulder length.

## Vises and collisions

- The DM-1's vises are two Kurt 3610V, 2.75 in. apart, fixed jaw at the front. They're modeled from Kurt's drawing on level 120. Parallels: 1/2 to 1-1/2 in. in 1/8 in. steps. A solid isn't checked until it's attached as a fixture: Machine tab > small arrow in the Simulator group > Workholding > Fixtures > add from level > tick the row. `fixture.ps1` does this; the script API can't.
- **"Tool vs. Fixture", shank and shoulder are off by default**, even with Collision Checking on. Tick them: Verify tab > small arrow in the Collision group. `collision-options.ps1` does it.
- **An empty report proves nothing until a crash test fails.** Run both: `jaws` (raised 11 mm) and `holder` (T6 or the first outline tool, driven too deep).
- One row in the report can hold two events. `report.ps1` prints both, joined with "+".
- Verify must reach its last move. A run that stops early also shows an empty report.

## Script API traps

- `new DrillPoint(arc)` takes the hole size from the arc and ignores `CircleDiameter`. Draw a circle of the size you want.
- `#load` doesn't compile in the NET-Script Editor. `build.sh` joins the files instead.
- `GetOperationExtents` and `ConvertToViewCoordinates` turn points into the plane's directions but leave out its origin. Subtract the origin.
- Tie the stock to the setup plane (`StockPlaneID`), or Verify puts it on the wrong side of a flipped part. `StockOrigin` also leaves out the plane's origin, so add it. Until Dec 31 the bar sat one facing depth too low, and facing cut air with an empty report.
- `CreateRectangleWithFillets` keeps the sharp corners, which breaks the chain.
- `RectangularBoundingBox` also counts other visible solids. Hide them before measuring one.

## Clicks that tend to miss

- The clicks need Mastercam maximized on the main monitor at 1920 x 1200, and nobody using the mouse. Say so in chat first, and check that no other window covers it. If someone starts using the screen, stop the recording.
- The small corner arrows on the ribbon need a slow press (move, wait, press, wait, release).
- Everything opens more slowly while recording. Wait for the button to be enabled, not for a fixed time.
- Canceling the Machine Group Setup panel after a change leaves an "Are you sure?" prompt open behind it.
- The save prompt before a new job is declined only for files under `runs`. If the title has a `*`, run `keep-open-job.csx` first: it saves a copy and its parameters, to compare with the last build.
- Title bars and file dialogs show the login's path. Crop or cut them from public clips.
