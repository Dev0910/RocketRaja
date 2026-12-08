# Rocket Raja prestige pacing

The rebalance starts with the run after the second completed prestige. The opening and first rebuild use their original formulas. In the matched 20-second decision simulation, both versions reached those two prestiges in **29:21** and **10:41**. The first two runs also matched with a 10-second decision interval and with Bazaar Patron active.

## What caused the jump

The previous curve treated each point of Fame as another step on a table fitted for roughly one point per run. The table raised permanent income by orders of magnitude over several steps. Overshooting an earnings target can award several points at once, and Bazaar Patron doubles that reward. Higher targets compensated for the greater power at the end of a run, but the new income applied immediately against the same cash upgrade prices. An eight-hour offline payout settled just before the second prestige produced 12 total Fame in one replay. The third run then reached 459 upgrades before its next prestige.

| Scenario | Previous balance | New balance |
| --- | ---: | ---: |
| Third run at 15 Fame, upgrades at 2:00 | 487 | 129 |
| Fourth run at 1,000 Fame, upgrades at 2:00 | 1,000 | 142 |
| Third run after the eight-hour offline scenario, upgrades at 2:00 | 328 | 84 |
| Same offline scenario, third-run upgrades at prestige | 459 | 160 |
| Same offline scenario, active time to third prestige | 27:29 | 15:46 |
| Third run with Patron, offline income and the second-prestige shop cash purchase, upgrades at prestige | 357 | 162 |
| Run 40 in a replay started at 30 completed prestiges, time to buy all 1,000 | 2:00 | 21:40 |

The first two rows use synthetic save states to isolate the effect of accumulated Fame. The offline and Patron scenarios start with a fresh profile and earn their prestige rewards through the production engine. The offline scenarios exclude the eight-hour absence from active time.

## How it works

- The run after the second prestige starts from the calibrated income and target for two completed prestiges. Each later reset moves the player one step along those curves, through the stage after 32 completed prestiges.
- Fame still accrues at the existing rate. Extra Fame multiplies that stage's product and tap income by `1 + extra / (extra + 8)`. Eight extra Fame grants ×1.5. The multiplier approaches ×2, so a windfall can speed up a rebuild while the catalogue unfolds over multiple runs.
- The standard replays first complete the catalogue after 32 completed prestiges. Subsequent resets use that stage's base income and target. Each further reset gradually raises the target toward ×2 and contributes to the same diminishing Fame bonus. This keeps repeat runs viable once the catalogue is complete.
- Running saves keep their saved target and the income curve associated with it. The next prestige applies the new curve. All earned Fame, Talent cards, Kaju Katli and catalogue discoveries carry forward. An active run saved under the old balance can therefore still play at its old speed.

The income change has its biggest pacing effect early in a rebuild, when upgrade prices are lowest and reinvesting the first sales can quickly compound.

## What the research informed

- Anthony Pecorella's analysis compares five shipped games. *AdVenture Capitalist* and *Cookie Clicker* use sublinear rewards on lifetime earnings. *Egg, Inc.* uses a much flatter reward on run earnings, and *Clicker Heroes* relates rewards to upgrades. Their examples illustrate that the reward metric and conversion curve independently affect whether it pays to reset early or push farther. Rocket Raja preserves the reward and compresses how extra points translate into early purchasing power. [The Math of Idle Games, Part III](https://www.kongregate.com/en/pages/the-math-of-idle-games-part-iii) · [GDC's Quest for Progress](https://www.gdcvault.com/play/1023876/Designing-a-Single-Player-Campaign)
- *Antimatter Dimensions* tracks purchased Dimension Boosts separately from their bonus power. Its boost requirements follow the purchase count while other systems can strengthen their effect. Rocket Raja similarly ties the next target to a completed milestone. [Dimension Boost source](https://raw.githubusercontent.com/IvarK/AntimatterDimensionsSourceCode/master/src/core/dimboost.js)
- Alharthi and colleagues' study of 66 idle games describes progression and how idle games shift player effort toward planning. Demaine and colleagues show that simple purchase-efficiency heuristics can disagree with optimal choices, even in much simpler models. For that reason the replays cover several purchasing policies and measure the time to buy upgrades as well as the time to qualify for prestige. [Playing to Wait, CHI 2018](https://www.researchgate.net/publication/324658906_Playing_to_Wait_A_Taxonomy_of_Idle_Games) · [Cookie Clicker, Demaine et al.](https://arxiv.org/abs/1808.07540)

## Verification

The standard replay uses one-second engine steps, one manual tap per second on average, skill activation and buy decisions every 20 seconds, Buy All, and up to two level purchases at each decision. It stocks unowned products first and ranks the rest by projected income per rupee. All four seeded careers and the no-card career reached the full catalogue in run 33. Seed 1 bought the final upgrade at **16:20** in that run. A Patron-assisted seed 42 reached it in **9:40**. The passive and fixed-quantity policies reached later prestiges, with longer wait times. The pacing figures describe deterministic policies. Player feel on a phone remains to be confirmed.

All 1,336 engine regression checks passed on a clean temporary root after intermittent Windows file-replacement errors in earlier runs. Unity 6.4 passed nine content checks and the 64-check journey using the shipped catalogue and a disposable save. That journey earned and reloaded the first two prestiges and the second-prestige gift through gameplay commands.

The historical tap balance objective is separate from prestige pacing. The matched 185-pair tap matrix, including 15 synthetic level-100 builds, passed 62 pairs on the previous build and 63 with this change. The benchmark checks a narrowly specified 10–20% speed advantage from tapping and a product majority. Misses remain common on this checkout and were outside this rebalance's scope.

Reproduce from the project root with the same lab on the previous and new gameplay code.

```powershell
dotnet run -c Release --project Tools/RedesignLab -- --prestige-checks
dotnet run -c Release --project Tools/RedesignLab -- --balance --runs 34
dotnet run -c Release --project Tools/RedesignLab -- --balance --start 2 --starting-fame 15 --decisions 5 --trace-full --limit 120
dotnet run -c Release --project Tools/RedesignLab -- --balance --start 3 --starting-fame 1000 --decisions 4 --trace-full --limit 120
dotnet run -c Release --project Tools/RedesignLab -- --balance --runs 8 --decisions 10 --offline-second
dotnet run -c Release --project Tools/RedesignLab -- --balance --runs 8 --decisions 10 --offline-second --patron --gift-cash
dotnet run -c Release --project Tools/RedesignLab -- --balance --start 30 --runs 10 --limit 7200
dotnet run -c Release --project Tools/RedesignLab -- --tap-matrix --runs 34
```
