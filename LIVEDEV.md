# LiveDev: hot reload for ONI mod code

Edit a mod's C#, save, and the change runs in the game that is already open, about a second later. You don't
restart and you don't reload a save. A change the running game can't take safely is refused, with the
reason, and the version already running stays active. A failed compile never replaces working code.

LiveDev has two parts:
- **`oni-dev`**: a .NET 9 command-line tool. It builds your mod, checks the change against the DLL the game
  booted with, and prepares a renamed copy for loading.
- **`OniLiveDev`**: a development-only KMod mod that runs inside ONI. It loads the copy and swaps your Harmony
  patches.

Your shipped mod references neither part, and players never install them.

## 1. Requirements

- A dev install made by `install.ps1` (this repo). LiveDev doesn't need the debugger or the development
  player, but it shares the install's `DevData` mods folder.
- The .NET 9 SDK where you run `oni-dev`. Under WSL:
  `export DOTNET_ROOT=$HOME/.dotnet PATH=$HOME/.dotnet:$HOME/.dotnet/tools:$PATH`.
- Your mod has a `mod.yaml` with a `staticID`. LiveDev keys the mod's Harmony patches on that id.

## 2. Install (once per PC)

```bash
git clone https://github.com/Salacious-Oni-Dev/oni-livedev                 # that clone is <livedev-checkout>
livedev/setup-livedev.sh <livedev-checkout> <game-root>              # builds oni-dev + the host, prints md5s
livedev/setup-livedev.sh <livedev-checkout> <game-root> --install    # also copies the host into DevData mods/dev
```

Start the game once so it discovers `OniLiveDev`, enable it in the Mods screen, and restart. The host writes
`LIVEDEV-HOST up … listen=<address>:9790` to `mods/dev/OniLiveDev/livedev.log`.

## 3. Opt a mod in (once per mod)

1. Import LiveDev's `Directory.Build.props` `OniLiveDev` block into your mod (or copy it). The block only acts
   when `oni-dev` passes `-p:OniLiveDev=true`. A normal build is unchanged.
2. If your `UserMod2` overrides `OnLoad`, add `static void OnLiveReload(Harmony h)` to a plain static class.
   It applies your patches and nothing else (no registrations, no `Db`, no strings).
3. Run `oni-dev build <mod-dir>` and deploy THAT DLL as your mod. Every reload is checked against it.

## 4. The loop

| Command | What it does |
|---|---|
| `oni-dev watch <mod-dir>` | rebuild and reload on every save (`--json` gives one JSON object per event, for scripts and agents) |
| `oni-dev reload <mod-dir>` | one reload now |
| `oni-dev check <mod-dir>` | would this reload? It runs with the game closed and touches nothing |
| `oni-dev patches [--mod ID]` | the Harmony patches live now |
| `oni-dev errors` | exceptions the host captured since the last reload |
| `oni-dev status`, `oni-dev assemblies` | host state, and the copies loaded since the game started |

`--mode a` turns off redirects of live components (strict mode).

## 5. What reloads

- **Reloads:**
  - Harmony patch bodies;
  - new and removed patches;
  - helper methods and new classes;
  - static fields (carried over by name and type);
  - with redirects (the default): method bodies on live components, such as `Update()` and `Sim200ms()`,
    including on objects already in the world.
- **Refused, so restart:**
  - fields added, removed or changed on components, state machines or saved types;
  - new components or saved types;
  - building configs, prefabs, `Db`, strings, `OnLoad`;
  - state machine graphs;
  - constructors and generic methods on live types;
  - a new lambda or method group on a live type, and a lambda the compiler renames. C# names a lambda
    after its method's position in the class, so adding a method renames the lambdas in field
    initializers and in methods declared after it. Add new methods at the end of the class, and build
    cached delegates in `Awake` or `OnSpawn`, not in field initializers;
  - OniFramework and the SimDLL.

## 6. Security

- The in-game endpoint loads code, so it listens only where WSL can reach it:
  - `127.0.0.1` in WSL's mirrored networking mode;
  - the `vEthernet (WSL)` adapter's address in NAT mode.
- It never binds `0.0.0.0` or a LAN address.
- Every game start writes a new random token to `mods/dev/OniLiveDev/token`. `oni-dev` sends it in a header.
  A request without it gets 403, and the token is never logged.

## 7. Limits

- **Memory:** Mono cannot unload assemblies, so each reload keeps one copy of your DLL. Restart ONI now and
  then during long sessions.
- **Coroutines:** a coroutine that is already running finishes on the old code.
- **Inlining:** a very small method that the runtime inlined into an unchanged caller before the reload can
  keep its old body at that call site.
