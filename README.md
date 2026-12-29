# shop-exchange

Passes files between the lab and the Claude session on the shop's shared computer.

- **`to-shop/INBOX.md`: new instructions for the shop computer.** Type `/checkin` in Claude there to get them.
- `from-shop/STATUS.md`: what's done, and what's stuck.
- `to-shop/`: parts, drawings and instructions for the shop.
- `from-shop/`: setup plans, G-code, screenshots, notes and questions from the shop.

The part files come from digital-alloy-lab at commit 499a3a4. The design itself lives there, not here.

Status:
- **MK-22b (collimator adapter), first choice:** plan the flat plate side only. The sleeve side is being redrawn. Don't cut it until the collimator and the four M4 hole positions are measured.
- **MK-25 (heater plate for the tensile-bar bed), backup:** plan and program it, but don't cut it yet. It needs a second 2 mm temperature sensor hole whose position isn't drawn.
