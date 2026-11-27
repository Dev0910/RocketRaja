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
