<p align="center">
  <img src="Assets/Branding/AppIcon.png" width="128" alt="Rocket Raja icon showing a lantern-lit Diwali fireworks stall">
</p>

<h1 align="center">Rocket Raja</h1>

<p align="center">Grow a Diwali fireworks stall into a festival landmark in this portrait incremental game.</p>

This development branch includes the full-screen Prestige sequence and the later-run economy rebalance featured in the portfolio. The [default branch](https://github.com/Dev0910/RocketRaja/tree/main) documents its own preview build.

## How it plays

- **Stock and grow the stall.** Tap to earn rupees, buy Phuljhari for the first shelf, and reinvest in eight product families through [1,000 cash upgrades](Game%20Design/1000%20Unlockables%20Catalogue.md).
- **Prestige for Fame.** Reopen the stall with permanent progress and collect from a roster of [28 Talent cards](Game%20Design/Talent%20and%20Prestige%20Draft.md#all-28-cards).
- **Return for rewards.** Collect offline earnings and Daily Login rewards, catch Rocket Courier deliveries, and unlock the Grand Diwali Finale.

## Run from source

1. Install **Unity 6000.4.9f1**. Add the Android Build Support module with SDK, NDK, and OpenJDK if you plan to build an APK.
2. Clone this development branch.

   ```sh
   git clone --branch codex/ui-unification https://github.com/Dev0910/RocketRaja.git
   ```

3. Open the `RocketRaja` folder in Unity Hub. After import, open [Bootstrap.unity](Assets/Scenes/Bootstrap.unity) and press **Play**. Bootstrap opens the stall with the local profile.
4. To build a standalone development preview, use the menu commands below.

| Unity menu | Output |
| --- | --- |
| **Rocket Raja → Build Windows Preview** | `Builds/Windows/RocketRaja.exe` |
| **Rocket Raja → Build Android Test APK** | `Builds/Android/RocketRaja-test.apk`, an ARM64 development build for Android 7.1 / API 25 or later |

Progress stays on the device with a local backup. Live rankings require a configured Android build. [Local save behavior](Documentation/Implementation/LocalOnly/README.md) · [Leaderboard implementation](Documentation/Implementation/Classic-HTML-to-Unity-TODO.md)

## Engineering and verification

The Unity presentation uses uGUI. The economy, progression, reward processing, and save formats are implemented in [plain C#](Assets/Game/Core). The game imports the upgrade and Talent tables from [Game Design](Game%20Design).

[Prestige pacing notes](Documentation/PrestigePacing.md) describe the curve change and its replay setup. In a scripted third run starting at 15 Fame, the rebalance reduced upgrade purchases in the first two minutes from **487 to 129**. The matched replays reached the first two Prestiges at the same times.

Run the following checks from the repository root with the **.NET 10 SDK**.

```sh
dotnet run -c Release --project Tools/RedesignLab -- --prestige-checks
dotnet run -c Release --project Tools/RedesignLab -- --daily-login-checks
dotnet run -c Release --project Tools/RedesignLab -- --rocket-courier-checks
dotnet run -c Release --project Tools/RedesignLab -- --grand-finale-checks
```

[Release requirements](Documentation/ReleaseRunbook.md) · [Artwork and third-party notices](Documentation/ThirdPartyNotices.md)
