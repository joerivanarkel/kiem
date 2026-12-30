# Kiem

A habit tracker where every habit is a plant, as an **Android app** and a **website** with one shared Blazor UI. Check it off in the app, or on Android in a widget or notification, and it grows. Miss it and it wilts.

**Website:** https://joerivanarkel.github.io/kiem/ · **Android:** [latest APK](https://github.com/joerivanarkel/kiem/releases/latest) (Android 15 or newer)

See [all plants that can grow](docs/plants.md) (spoilers).

## Layout

| Folder | What it holds |
|---|---|
| `src/Kiem.Core` | All rules, plain C#: schedules, streaks, growth, statistics, reminders, backup. `Store.cs` is what every storage must do, `JsonStore.cs` the storage of the website, `Texts.cs` all texts in English and Dutch |
| `src/Kiem.Sqlite` | The storage of the Android app |
| `src/Kiem.UI` | All screens (Razor), the styling and the drawings, shared by the app and the website |
| `src/Kiem.App` | The Android app: shows `Kiem.UI` in a web view |
| `src/Kiem.App/Droid` | Widgets, notifications, alarm and main activity. `Garden.cs` is the one place every change goes through |
| `src/Kiem.Web` | The website: runs `Kiem.UI` in the browser, installable and usable offline |
| `tests/Kiem.Core.Tests` | Tests for the rules and both storages |
| `tests/Kiem.UI.Tests` | Tests for every screen, in memory |
| `tests/e2e` | Playwright: a real browser using the published website, also days later, offline and with full storage |
| `docs` | [All plants](docs/plants.md) and their stages |
| `tools/art.mjs` | Draws all plants. Run `node tools/art.mjs` after a change |

## Rules

- A day starts at 03:00.
- One miss wilts the plant and resets the streak. Every further miss in a row costs a growth stage. One check-off revives it.
- A skipped day is neutral. A partly done count is a miss.
- A perfect week is worth 7 growth points on every schedule. There are 20 stages: a sprout from 1 point, a young plant from 7, buds from 21, bloom from 45, a tree from 90 and a grand old one at 180, with smaller steps in between.
- A new habit is a seed. What grows from it is random, and a kind that isn't in the garden yet while there is one.
- "Times per week" runs Monday to Sunday and is judged when the week is over. The first, incomplete week is never a miss.
- Streak and growth are calculated from the history and never stored, so correcting a day corrects everything.

The app and the website each keep their own data; export and import move it. The website has no reminders or widgets, because a closed page cannot remind you.

## Tests

```
dotnet test tests/Kiem.Core.Tests
dotnet test tests/Kiem.UI.Tests
```

The browser tests need Node. Use `npx playwright install chromium` once, or set `BROWSER_CHANNEL=msedge` to use Edge:

```
dotnet publish src/Kiem.Web -c Release -o out
cd tests/e2e
npm ci
node e2e.js ../../out/wwwroot shots
```

GitHub runs all of these and builds the APK on every push and PR, so a package upgrade that breaks something fails there. **Not covered:** widgets, notifications, alarms, and the app's own window on a phone. After upgrading MAUI or anything Android, install the APK and check: open the app over an existing one with its data intact, the back button, dark mode, the keyboard on the edit page, export and import, a reminder with its buttons, and all three widgets, the one for today also made tall enough to show the garden.

## Build

Run the website with `dotnet run --project src/Kiem.Web`. The Android app needs the .NET 11 SDK with `dotnet workload install maui-android`, the Android SDK (platform 37.0) and JDK 21.

```
dotnet build src/Kiem.App -c Release -r android-arm64 -p:AndroidKeyStore=true -p:AndroidSigningKeyStore=<path>/kiem.keystore -p:AndroidSigningKeyAlias=kiem -p:AndroidSigningStorePass=file:<path>/password.txt -p:AndroidSigningKeyPass=file:<path>/password.txt
```

Always sign with the same key: Android refuses an update signed with another one, and uninstalling erases the data.

## Release

`.github/workflows/build-apk.yml` runs the tests and builds the APK on every push and PR (find it under the run's **Artifacts**). A version tag also publishes a GitHub Release with the APK:

```
git tag v1.1
git push origin v1.1
```

The version name comes from the tag and the version code from the workflow's run number, so nothing in `Kiem.App.csproj` needs raising. Don't rename the workflow file: that restarts the run number.

A release needs these repository secrets (*Settings → Secrets and variables → Actions*) and fails without them. Other builds fall back to a debug key, and such an APK can't update an installed Kiem.

| Secret | Value |
|---|---|
| `ANDROID_KEYSTORE_BASE64` | `kiem.keystore` as base64 |
| `ANDROID_KEYSTORE_PASSWORD` | the password in `password.txt` |
| `ANDROID_KEY_ALIAS` | `kiem` |
| `ANDROID_KEY_PASSWORD` | the password in `password.txt` |

## Website

`.github/workflows/deploy-web.yml` tests the website on every push and PR and deploys `master` to GitHub Pages. One-time setup: *Settings → Pages → Source: GitHub Actions*.

## Package updates

`.github/workflows/renovate.yml` runs [Renovate](https://docs.renovatebot.com) every night and keeps one PR, from the branch `renovate/all`, with every NuGet, npm and GitHub Actions update. New releases are added to that same PR; after a merge the next updates open a new one. Run it by hand from the **Actions** tab. Don't push to that branch: Renovate then stops updating it.

New majors of the .NET packages (ASP.NET Core, MAUI, Sqlite) are left out, because they need a new `TargetFramework` as well. Settings are in `.github/renovate.json5`.

One-time setup: create a [fine-grained token](https://github.com/settings/personal-access-tokens/new) for only this repository, with read and write on *Contents*, *Pull requests*, *Workflows*, *Issues* and *Commit statuses* and read on *Dependabot alerts*, and save it as the repository secret `RENOVATE_TOKEN`. When the token expires, the workflow fails until you replace it.

Fonts: Gabarito and Figtree, both under the SIL Open Font License (see `src/Kiem.UI/wwwroot/fonts`).
