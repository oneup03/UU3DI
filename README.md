![UU3D - Unreal Universal 3D](assets/UU3D-banner.png)

# UU3D Injector

The launcher and injector for [UU3D (Unreal Universal 3D)](https://github.com/oneup03/UU3D), which adds stereoscopic 3D output to Unreal Engine games. This repository only holds the launcher, `UU3DInjector.exe`; the mod itself is the UU3D backend.

It is a fork of praydog's [UEVR frontend](https://github.com/praydog/uevr-frontend).

## Use

Keep `UU3DInjector.exe` in the UU3D folder, next to `UEVRBackend.dll` (the Legacy backend; the Modern backend is `modern\UEVRBackend.dll`). Start the game, select it in the launcher and press Inject. Each game remembers whether it uses the Legacy or the Modern backend. Game profiles and logs are in `%APPDATA%\UU3D\<game exe name>\`.

## Building

`dotnet publish UEVR/UEVR.csproj -c Release` with the .NET 6 SDK or newer. Python must be on the PATH (a pre-build step runs `UEVR/hash_executables.py`). The single-file `UU3DInjector.exe` ends up in `UEVR/bin/Release/net6.0-windows/win-x64/publish/`.

## Command line

All arguments are optional. Values are not case-sensitive.

- `--attach=<exe>`: wait for that game to start (for example `--attach=MyGame-Win64-Shipping.exe`) and inject it as soon as it appears.
- `--backend=legacy` or `--backend=modern`: inject this backend into every game for this session, instead of each game's own Legacy/Modern choice. The saved choices are not changed.
- `--output-mode=<value>`: set the 3D Output Mode override, the same as picking it in the launcher (it is saved). `<value>` is an index 0-19, `profile` to turn the override off, or one of: `sbs`, `tab`, `row`, `column`, `checkerboard`, `leiasr`, `fp720p60`, `fp1080p24`, `fp1080p60`, `dual`, `dualflip`, `katanga`, `anaglyph` (Red/Cyan Dubois), `anaglyph-rc`, `anaglyph-rc-dubois`, `anaglyph-rc-deghosted`, `anaglyph-rc-compromise`, `anaglyph-gm`, `anaglyph-gm-dubois`, `anaglyph-gm-deghosted`, `anaglyph-ba`.
- `--inject-and-exit`: inject as soon as a game is found, then close the launcher once the mod has started in the game; the game keeps running. Injects the `--attach` game if given, otherwise whatever the Inject button would inject (the selected process, or the first injectable one found), so use `--attach` when other 3D apps may be running. If the injection fails, the launcher stays open and shows the error.

The 3D Output Mode dropdown in the launcher overrides the output mode of every game profile without changing the profiles. It is a global setting, not per game; "Use profile setting" turns it off.
