# Bazaar Patron

The user approved wireframe v1 on 2026-11-27 and confirmed two hours of double cash, Kaju Katli, Fame and free Talent draws. The editable SVG and its PNG preview show the arrival, offer and active boost. The layout follows the current Classic Home screen. The user also approved [painted reference v1](../../Reference%20Images/Bazaar%20Patron/painted-reference-v1.png) on 2026-11-27.

## Arrival and interaction

- The Bazaar Patron is a visiting festival merchant with an ivory kurta, teal jacket, marigold scarf and red ledger. He peeks onto the left edge of the lower stall, opposite the shopkeeper. His portrait and the **2× · 2h** chip share a single hit target. Keep the product plaques, central **Tap to earn** control and tabs clear.
- For the first tuning pass, roll a 2–4 minute delay after onboarding and the first stocked product. Only foreground time on Home counts while gameplay input is available and a rewarded ad is ready. The patron remains for 20 seconds. A missed or declined offer starts a new 6–10 minute interval. Defer his appearance during a tutorial step, popup, transition or ad. In reduced motion he appears in place.
- Tapping the invitation opens the review card. **Not now**, Close and Back return to Home. **Watch ad** requires one explicit tap. During presentation, block repeat requests. If inventory disappears, show **Ad unavailable** and let the player leave or retry when ready. If the player closes the ad early, show **Ad closed early** and leave the offer available if another ad is ready.
- Only an earned reward confirmed and saved by the game starts the two-hour countdown. Use an absolute expiry so the time remaining can be restored on relaunch. After success the patron leaves and the **2× rewards** timer appears in the Home earnings panel. The normal display returns at expiry.

## Confirmed reward scope and proposed grant rules

| Source | Treatment during the two-hour boost |
| --- | --- |
| Cash earned in play | Double normal sales, manual taps, Helping Hands and Bulk Order. Apply the multiplier once to the payout from each source. |
| Offline cash | Double the portion earned during the boost window, within the existing offline cap. The separate offline rewarded-ad bonus applies to the unboosted receipt amount so the two ads do not multiply each other. |
| Achievement claims | Double the Kaju Katli granted on a successful claim during the boost window. Each claim keeps its existing one-time identity. |
| Prestige rewards | Double Fame and free Talent draw credits awarded during the boost window, along with earned Kaju Katli gifts. Normal eligibility and one-time grant checks apply. |
| Shop purchases and Talent draws | Purchased quantities and card odds follow their displayed terms. Purchasing the existing 24-hour profit boost during the visit boost keeps both expiry times, with cash profits capped at 2× from these two offers together. Avoid inviting a player while either boost is active. |

The player-facing offer covers cash, Kaju Katli, Fame and free Talent draws for two hours. The timing ranges, overlap rules and offline settlement details are proposed implementation rules.

The current native rewarded placement handles a single offline receipt in [ClassicUI.Offline.cs](../../../Assets/Game/Runtime/Classic/ClassicUI.Offline.cs). The paid profit boost has its own timer and purchase checks in [RedesignShopOffers.cs](../../../Assets/Game/Core/RedesignShopOffers.cs). The visitor would need its own offer and saved grant identity. These wireframes illustrate the proposal and use fixture values.

When implementing the reviewed reference, check the stall edge and both modal actions at 390×844 and 360×540. In a compact layout, preserve the tap target and keep the footer reachable by letting the reward details scroll.
