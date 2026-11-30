# Leaderboards painted reference v1

The user approved [wireframe v1](../../Wireframes/Leaderboards/wireframe-v1.png) on 2026-11-28 and requested the painted reference. [Painted reference v1](painted-reference-v1.png) was reviewed and revised using the game’s frame in [v2](painted-reference-v2.png).

Built-in ImageGen used the approved wireframe for composition and copy, the [Gouache Storybook scene](../Home/Style%20Explorations/2026-09-17-scene-only/05-gouache-storybook.png) for paint, and the [Classic Statistics capture](../PopupRefresh/2026-10-19/after/Statistics-390x844.png) for UI materials and type. The fixture amounts and names are illustrative.

The render shows Statistics entry, opt-in, compact Weekly rankings, and the compact Monthly offline state. The tie for second place and pinned personal rank are legible. The painted compact controls are slightly tighter than the wireframe. Use the approved wireframe's 48 logical-pixel touch targets when building the screen.

- Wireframe SVG SHA-256 `3D0DBB073A701F5CDFC0943323C106E02CD0275447D733B1CAFB210967A77B1F`
- Wireframe PNG SHA-256 `DBC437D191356BE0B5153D93F00B828B06026C43B150C7DE7669367EB489EF4C`
- Painted PNG SHA-256 `B5A4B5C96207A1542599AC10B935E0825DB4E0D9DBAE076B070991B1C3BAD8F9`

## ImageGen prompt

```text
Create one high-fidelity, wide four-panel painted UI art reference for Rocket Raja, the original portrait Indian Diwali fireworks stall idle game. Deliver a straight-on landscape contact sheet, roughly 2.15:1, with the four portrait modal compositions in the exact order, scale, top alignment and relative heights from Image 1. Show each panel fully with narrow even gutters and a plain matte dusk-indigo review-board background. The two compact panels have shorter frames and retain comfortable usable spacing. Image 1 is the approved wireframe and governs layout, copy, column widths and hierarchy. Image 2 is the approved Gouache Storybook scene and governs painting, lighting and Indian festival character. Image 3 is existing Rocket Raja modal material and typography reference only. Use its parchment, indigo, warm gilt and elegant title typography. Do not copy its old content or layout.

Art direction: richly hand-painted but restrained Gouache Storybook, with fine dry-brush grain on cream and ivory parchment, indigo modal rims, ochre-gold pinstripes, subtle maroon and lantern-warm highlights on the close buttons and borders. Deep cobalt with ink-shadow navy for primary buttons and selected tabs, cream lettering with sharp edges. Dark ink-blue text on quiet pale cream. The pinned personal-rank card has a pale desaturated teal fill and readable dark text. Hint at marigold pigment and painted wood in the fine outer trim only. Avoid large illustration, badges, ornate flourishes around data, phone hardware, glossy effects, decorative lettering or pattern behind copy. Crisp dark type with legible Indian rupee symbols, readable at phone scale. Keep column alignment precise and let the panels look like real production Rocket Raja UI.

Panel 1 is the position of the new entry in Statistics. Title “Statistics”, a close X, “This run” with “Earned this run” ₹1.26M and “Normal sales” ₹18.36K / s. “Lifetime” with “Prestiges” 7 and “Lifetime earnings” ₹54.26M. A full-width cobalt “Leaderboards” action and small right chevron directly below the total.

Panel 2 is the Leaderboards opt-in. Title “Leaderboards”, close X, “Join the rankings” and the text “Your stall name and earnings will appear on the leaderboard when you join.” Name card “Your stall name” and “Festival Lane”. Then “Offline earnings count when synced.” and “Your existing earnings count toward All-Time.” Two separate full-width buttons “Join leaderboards” in cobalt and “Back to Statistics” in ivory.

Panel 3 is the compact active rankings. Title “Leaderboards”, close X, exactly three tabs “Weekly”, “Monthly”, “All-Time”, with Weekly selected. Below “Ends Mon, 30 Nov · 12:00 AM IST” and “Offline earnings count when synced.” Keep the pinned “Your rank · #86” card, “Festival Lane” on the left and “₹8.46M” on the right. Below is the scrollable parchment table with headers “Rank”, “Stall”, “Earnings”, then exactly the rows “1 | Spark Bazaar | ₹285.7M”, “2 | Marigold Market | ₹210.4M”, “2 | Rangoli Corner | ₹210.4M”. The two second places are a tie. Show subtle rules and a discreet thin scroll indicator. Beneath the table keep “Your weekly best” at left and “₹10.91M” at right, then “Last week’s leader” at left and “Lantern House · ₹231.6M” at right. Put the ivory “Leave leaderboards” action at the bottom.

Panel 4 is the compact offline state. Title “Leaderboards”, close X, the same three tabs with Monthly selected. One quiet ivory status card saying “You’re offline”, “Your stall can keep earning.” and “Scores update when you reconnect.” Put the full-width cobalt “Retry” button inside the card. Preserve the deliberate blank lower area.

Keep the wireframe's four short captions above the panels if they fit cleanly. Preserve the same UI order and content. Transcribe only the stated text so temporary fixture values remain easy to read. The image is a style reference for staged review.
```

## Painted reference v2

The user requested that the leaderboard use the borders from the game’s existing popups. On 2026-11-28, the user approved this revision with “Yes I like it move forward” and directed the HTML stage.

Built-in ImageGen edited [v1](painted-reference-v1.png) using the [shipped Classic popup frame](../../../Assets/Game/ClassicUI/HTMLSync/frame.png) and the [Unity Statistics capture](../../../Documentation/Implementation/ClassicHTMLSync/Unity20261025/04-Statistics.png). The active Statistics popup in Main uses this sprite as a sliced image with the center disabled. Reuse the shipped sprite in the implementation so the straight rails, clipped corners, and corner petals match at each popup size.

The revised board has one slim cobalt-and-gold frame per panel. The approved layout and the fixture copy are visually consistent across the four panels. The wireframe still defines 48 logical-pixel touch targets.

- Painted PNG SHA-256 `D1FFC6191A21FB798AC435085C0F5968E1C55406B20E5950CAAA419F9B82B83D`
- Shipped frame PNG SHA-256 `F0269C31EB21BFA30AA6A9B4B762B0EB7C2C793F36AB38F3BCE363B44041D105`

### ImageGen prompt

```text
Make a targeted border correction to Image 1, Rocket Raja’s four-panel leaderboard art reference. Image 1 is the edit target. Replace only the outside border of each of the four popup panels, using Image 2, the exact gold-and-cobalt popup frame sprite shipped in Rocket Raja’s Classic UI, as the source for the border design. Image 3 is an in-game Unity Statistics capture showing the same frame at its real display thickness and scale. Match Image 3’s slim perimeter, with a single consistent frame around each ivory panel. Use the one narrow cobalt channel and its two fine antique-gold edges, true straight sides and horizontal rails, consistent clean clipped ornamental corners, and the sprite’s very small maroon petals in the corners. At the scale of Image 1 each composed rail should be only about 5 to 7 pixels wide. Use the same frame geometry at all four sizes, as though the corners and edge strips of the shipped frame sprite were nine-sliced.

Remove the existing doubled, wavy or misaligned outlines from Image 1 completely, including across the tops and in all lower corners. The revised frame has no extra outer outline or glow. The parchment backing follows the frame cleanly and the indigo gutters remain plainly visible. Use Image 2 only for its border art and Image 3 only for the in-game rendering of that border. All other content comes from Image 1.

Keep the original landscape aspect ratio, orientation, crop, four headings above the panels, panel widths and heights, interior layout and existing art direction. Preserve the pale parchment, colored tabs, all interior panel lines, shade and styling of the buttons, all four close controls, all labels and copy, and every value exactly from Image 1. Keep Weekly selected on the rankings panel and Monthly selected on the offline panel. Keep the personal rank #86, its ₹8.46M earnings, the two rank-2 ties at ₹210.4M, visible records and the Retry action. Do not redraw or reposition anything inside the border. The deliverable is the edited landscape board at the same relative scale, with one identical game-popup frame per panel.
```

## Festival Podium

On 30 November 2026, the user approved the [Festival Podium reference with the full standings table](Variants/2026-11-30-all-time/04-festival-podium-with-standings-approved.png) and requested the Unity implementation. The approved layout puts the medal cards above the player's pinned rank, followed by the full scrollable All-Time table.

Unity uses the existing popup frame and [one transparent atlas for the three blank plaques](../../../Assets/Game/ClassicUI/Leaderboards/podium-plaques.png). The client fills the rank numbers, stall names, and lifetime earnings from the same server rows used in the table. Tied stalls display the same rank and medal.
