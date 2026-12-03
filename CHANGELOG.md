# Changelog

Notable changes to this repository, newest first. All SDK repositories share one version
number per release; see [Compatibility](https://github.com/Salacious-Oni-Dev/oni-sdk-docs/blob/main/guides/compatibility.md).

## 0.1.0-beta.1

*Oxygen Not Included: now with actual reasons for the oxygen to be not included.*

Targets U60, build 764025, Spaced Out.

- The profiler restore works on build 764025. The game renamed the end-of-frame profiler tick
  and moved scripted profiles to its performance-capture monitor; both shapes are looked up by
  name, so the scripted profile in `settings.yml` captures again and one source builds against
  either build.
- A video's sound ends with its screen. A development copy resumes a save at boot while the
  first-launch intro short may still be playing; the intro's sound no longer plays on over the
  loaded colony, and the tutorial-video mixer snapshot is released.
- New: [LIVEDEV.md](LIVEDEV.md) and `livedev/setup-livedev.sh` set up LiveDev (hot reload for mod
  code, from the [oni-livedev](https://github.com/Salacious-Oni-Dev/oni-livedev) repository) on a
  development copy. The script builds the `oni-dev` tool and the `OniLiveDev` host and, with
  `--install`, copies the host into the copy's mods folder. It never edits `mods.json`.

## 0.1.0-alpha.1 (2026-10-01)

First public release.

- `install.ps1` makes a development copy of the game from your Steam install in a folder you
  choose. The Steam install is only read. Run it again after a game update to update the copy.
- A managed debugger: Unity Doorstop starts the game's Mono soft debugger on
  `127.0.0.1:56000`, and both game assemblies are marked debuggable so breakpoints and locals
  work from dnSpy, Rider or Visual Studio.
- The copy keeps its own data: saves, mods, settings, logs and Workshop mod files stay inside
  its `DevData` folder.
- Development patches: Klei's debug keys, profiler, cell event log and debug overlays made to
  work again, a load-progress panel, and a faster boot. A profiler capture can also be
  controlled over HTTP on `127.0.0.1`, on a port you choose.
- `-DevelopmentPlayer` optionally installs Unity's development player, with the Unity Profiler
  connection. That connection listens on every network interface; the README's Security
  section says what that means.
