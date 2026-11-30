# Daily Login

The user approved the wireframe v2 layout on 27 November 2026 with “Yess I like it move forward.” Wireframe v4 retains that layout and includes the user's later reward changes. The user approved [Gouache Storybook painted reference v3](../../Reference%20Images/Daily%20Login/painted-reference-v3.png), reviewed the [Classic HTML preview](../../HTML/Classic/index.html?screen=DailyLogin), and then explicitly requested Unity implementation.

| Day | Free claim | Today's ad claim |
| --- | --- | --- |
| Monday | 5 KK | 10 KK |
| Tuesday | 2× cash earnings for 1 hour | 2× cash earnings for 2 hours |
| Wednesday | 10 KK | 20 KK |
| Thursday | 2× cash earnings for 1 hour | 2× cash earnings for 2 hours |
| Friday | 15 KK | 30 KK |
| Saturday | 4 hours of normal sales paid immediately | 8 hours of normal sales paid immediately |
| Sunday | 1 free Talent pull | 2 free Talent pulls |

The table lists base rewards with the Bazaar Patron boost inactive. The daily ad doubles the duration, cash payout, or number of pulls for the corresponding reward. Saturday uses normal sales before temporary boosts.

## Calendar behavior

- Open Daily Login from the calendar beside the stall on Home. Today starts selected. Monday through Saturday use two rows of three tiles. Sunday has a full-width tile underneath.
- **Today** offers **Collect free** or **Watch ad · 2×**, with exact amounts on both buttons. Both actions redeem the same tile once. A completed ad grants twice the displayed free amount.
- **Missed** marks an unclaimed past tile from the current week. Selecting it shows the reward and a **Watch ad** action. Each recovery requires its own completed ad and pays the displayed reward.
- **Upcoming** tiles show the reward and remain locked until their day. **Collected** tiles show the completed state and cannot be redeemed again.
- The calendar begins anew each Monday at 00:00 UTC. This uses the same UTC day boundary as the existing daily ad offers. Uncollected tiles from the previous week expire at the reset. Already awarded currency stays in the wallet.
- If an ad closes early or is unavailable, the tile stays unclaimed and today's free action stays available. Prevent repeat requests during an ad. Save the grant and the claimed tile together.
- Kaju Katli and free Talent pulls use the Bazaar Patron multiplier when active. Show the resulting free amount and the doubled ad amount. Overlapping timed cash multipliers keep earnings at 2×.

The two review frames use Wednesday as an example. Monday has been collected, Tuesday can be recovered for one hour of 2× earnings, and Wednesday offers 10 KK free or 20 KK after an ad. Use a scrollable calendar body if needed on short phones while keeping the selected reward and action reachable.

[Editable wireframe](wireframe-v4.svg) · [Preview](wireframe-v4.png)

## Full popup redesign · wireframe v5

The user requested a full visual redesign after sharing the Android Daily Login screenshot. They approved this layout with “UX is nice now can we work on the UI”. They then asked for clearer differences among all four day states. [Painted reference v5](../../Reference%20Images/Daily%20Login/painted-reference-v5.png) shows all four states together and is ready for art review.

[Editable SVG](wireframe-v5.svg) · [Today and missed-day review board](wireframe-v5.png) · [Today preview](wireframe-v5-today.png)

The user asked to see [three calendar art variants](../../Reference%20Images/Daily%20Login/Variants/2026-11-30-state-styles/comparison.png) before choosing a final visual direction.

The user preferred the Festival tickets artwork with the Ledger stamps mini day cards, then highlighted the boxed status labels for revision. They approved [the updated art reference](../../Reference%20Images/Daily%20Login/Variants/2026-11-30-state-styles/05-festival-with-simple-day-states.png) with “yes this looks good can you Implement this in the game”. That approval covers the rebuilt Daily Login popup in the existing Main scene.

The saved Main scene passed 23 Unity checks at 390 × 844 and 360 × 540. The tests used a disposable save and a test ad provider. The Daily Login economy suite passed 14 checks. The signed Android staging update was installed on the POCO X2 and its save matched byte for byte after the update.

- Give the selected day's reward its own illustrated panel. Show the day, status, and exact reward there. Use the established cream, navy and gold popup frame and close button.
- Use two compact calendar rows with a wider Sunday tile. Distinguish the selected day with a border, today and missed days with text, collected days with a check and locked rewards with a lock. Day tiles can still be selected to inspect their rewards.
- Place the free claim first. Show the optional ad and its exact doubled reward on a quieter button. Put ad availability on the button and use the same area for in-progress, failure, or save feedback as needed.
- Show a single recovery action for a missed day. For a selected locked or collected day, show its availability or receipt in the reward panel. Keep the real weekly reset time visible beside the calendar.
- Use the existing reward calculation for the displayed values, including Bazaar Patron bonuses and Saturday's actual cash payout. The board uses the base Monday reward and a missed Tuesday as examples. The smaller review frame exercises the calendar and recovery action at 360 × 540.
