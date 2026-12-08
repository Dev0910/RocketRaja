<p align="center">
  <img src="Assets/Branding/AppIcon.png" width="128" alt="Rocket Raja icon showing a lantern-lit Diwali fireworks stall">
</p>

<h1 align="center">Rocket Raja</h1>

<p align="center">Grow a Diwali fireworks stall into a festival landmark in this portrait incremental game.</p>

<p align="center">
  <img src="https://img.shields.io/badge/Engine-Unity_6-000000?logo=unity&logoColor=white" alt="Unity 6">
  <img src="https://img.shields.io/badge/Language-C%23-512BD4" alt="C#">
  <img src="https://img.shields.io/badge/Platform-Android-3DDC84?logo=android&logoColor=white" alt="Android">
  <img src="https://img.shields.io/badge/Build-Windows_Preview-3161AF" alt="Windows development preview">
</p>

## How it plays

Tap the stall to earn rupees, stock your first shelf with Phuljhari, and reinvest the proceeds. Products earn automatically once stocked. Use Festival Rush, Helping Hands, and Bulk Order to give your run a boost.

- **Build your stall.** Grow eight product families through shelf levels and a catalog of 1,000 cash upgrades.
- **Prestige for Fame.** Start a new run with permanent progress and draw from 28 Talent cards.
- **Come back for rewards.** Collect offline earnings and daily rewards, and check the stall for Rocket Courier deliveries and Bazaar Patron offers.
- **Reach the Grand Diwali Finale.** Progress through the district milestones to unlock the finale and earn the Rocket Raja title.

<p align="center">
  <img src="UI%20Builder/HTML/Classic/renders/leaderboards/home-390x844.png" width="196" alt="Rocket Raja design preview with stocked fireworks shelves, a rupee balance, and three skills">
  <img src="UI%20Builder/HTML/Classic/renders/daily-login/today-390x844.png" width="196" alt="Rocket Raja design preview with the daily rewards calendar open over the stall">
</p>

<p align="center"><sub>Home and Daily Login previews from the project's HTML design workbench.</sub></p>

## Run from source

1. Clone the repository and add the `RocketRaja` folder in Unity Hub. The project uses **Unity 6000.4.9f1**.
2. Open [Bootstrap.unity](Assets/Scenes/Bootstrap.unity) and press **Play**. Bootstrap loads the local profile and opens the stall.
3. For a standalone test, use one of the Unity Editor build commands below. Install Android Build Support for the Android target.

| Unity menu | Output |
| --- | --- |
| **Rocket Raja → Build Windows Preview** | `Builds/Windows/RocketRaja.exe` |
| **Rocket Raja → Build Android Test APK** | `Builds/Android/RocketRaja-test.apk`, an ARM64 development build for Android 7.1 / API 25 or later |

Progress is stored on the device and backed up locally. Live rankings require an Android build configured for the leaderboard service. [Local save behavior](Documentation/Implementation/LocalOnly/README.md) · [Leaderboard implementation](Documentation/Implementation/Classic-HTML-to-Unity-TODO.md)

## Development and verification

The Unity interface uses native uGUI. The economy and save logic live in plain C#, and the game imports its upgrades, talents, and Prestige data from the authored game-design tables.

| Path | Purpose |
| --- | --- |
| [Game Design](Game%20Design) | Upgrade catalog, Talent roster, and progression specifications |
| [Assets/Game/Core](Assets/Game/Core) | Economy, progression, reward processing, and save formats |
| [Assets/Game/Runtime/Classic](Assets/Game/Runtime/Classic) | Native stall screens and gameplay presentation |
| [Tools/RedesignLab](Tools/RedesignLab) | .NET 10 gameplay checks and balance simulations |

Run these from the repository root with the **.NET 10 SDK**.

```sh
dotnet run --project Tools/RedesignLab -- --daily-login-checks
dotnet run --project Tools/RedesignLab -- --rocket-courier-checks
dotnet run --project Tools/RedesignLab -- --grand-finale-checks
dotnet run --project Tools/RedesignLab -- --balance --runs 3
```

The balance simulation models a scripted purchasing policy. The full `RedesignLab` suite currently stops at a product appearance assertion on `main`.

The [development branch](https://github.com/Dev0910/RocketRaja/tree/codex/ui-unification) includes the newer full-screen Prestige sequence, revised onboarding and visitor offers, and changes to later-run pacing. [Prestige pacing notes](https://github.com/Dev0910/RocketRaja/blob/codex/ui-unification/Documentation/PrestigePacing.md)

[Artwork and third-party notices](Documentation/ThirdPartyNotices.md)
