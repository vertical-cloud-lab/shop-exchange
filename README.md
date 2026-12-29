# shop-exchange

Passes files between the lab and the Claude session on the shop's shared computer.

- **Instructions and replies are GitHub issues,** one per part or task. The shop computer has no GitHub sign-in, so a workflow copies issues to `issues/` and posts its `replies/` as comments. Type `/checkin` in Claude there.
- Only issues and comments from people with write access are copied.
- **[Look at the parts in 3D](VIEW-PARTS.md)** in the browser, with drawings.
- `to-shop/`: parts, drawings and instructions for the shop.
- `to-shop/shop-info/`: the shop's tool numbers and machine limits.
- `from-shop/`: setup plans, G-code, screenshots, notes and questions from the shop.

The part files come from digital-alloy-lab at commit 499a3a4. The design itself lives there, not here.
