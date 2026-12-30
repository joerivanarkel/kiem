# Kiem

A habit tracker for Android where every habit is a plant. Check it off in the app, a widget or a notification and it grows. Miss it and it wilts.

**Download:** [latest APK](https://github.com/joerivanarkel/kiem/releases/latest) (Android 15 or newer)

## Layout

| Folder | What it holds |
|---|---|
| `src/Kiem.Core` | All rules and storage, plain C# without Android: schedules, streaks, growth, statistics, reminders, backup |
| `src/Kiem.App/Droid` | Widgets, notifications, alarm and main activity. `Garden.cs` is the one place every change goes through |
| `src/Kiem.App/Pages` | The screens. `Ui.cs` holds the colours and building blocks |
| `src/Kiem.App/Texts.cs` | All texts, English and Dutch side by side |
| `tests/Kiem.Core.Tests` | Tests for the rules and storage |
| `tools/art.mjs` | Draws all plants. Run `node tools/art.mjs` after a change |

## Rules

- A day starts at 03:00.
- One miss wilts the plant and resets the streak. Every further miss in a row costs a growth stage. One check-off revives it.
- A skipped day is neutral. A partly done count is a miss.
- A perfect week is worth 7 growth points on every schedule. Stages begin at 0, 1, 7, 21 and 45 points.
- "Times per week" runs Monday to Sunday and is judged when the week is over. The first, incomplete week is never a miss.
- Streak and growth are calculated from the history and never stored, so correcting a day corrects everything.

## Build

Needs the .NET 11 SDK with `dotnet workload install maui-android`, the Android SDK (platform 37.0) and JDK 21.

```
dotnet test tests/Kiem.Core.Tests
dotnet build src/Kiem.App -c Release -r android-arm64 -p:AndroidKeyStore=true -p:AndroidSigningKeyStore=<path>/kiem.keystore -p:AndroidSigningKeyAlias=kiem -p:AndroidSigningStorePass=file:<path>/password.txt -p:AndroidSigningKeyPass=file:<path>/password.txt
```

Always sign with the same key: Android refuses an update signed with another one, and uninstalling erases the data.

## Release

`.github/workflows/build-apk.yml` runs the tests and builds the APK on every push to `master` and every PR (find it under the run's **Artifacts**). A version tag also publishes a GitHub Release with the APK:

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

Fonts: Gabarito and Figtree, both under the SIL Open Font License (see `Resources/Fonts`).
