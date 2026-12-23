# Installer

`SlotsAndDaggersAccessibilityInstaller.exe` is attached to every GitHub release. It finds the game through Steam (with a Browse fallback),
downloads the latest release zip of this repository, extracts it into the game folder, checks that every file landed, records the installed
version, and uninstalls cleanly. It works with a screen reader, and `--cli` gives a terminal flow.

It is built from the shared installer codebase of the accessibility mods (one `Game` entry per game in `src/games.rs`, entry point
`src/bin/slotsanddaggers.rs`). It reads the release list at run time, so it only needs rebuilding when the zip's layout or the uninstall list changes.

## Making a release

1. Set the version in `SlotsAndAccess/SlotsAndAccess.csproj` and `SlotsAndAccess/Plugin.cs`, and commit.
2. `pwsh ./package.ps1` checks that all ten languages are complete and writes `dist/SlotsAndAccess-vX.Y.Z.zip`, laid out as the game folder:
   BepInEx 5.4.23.5 x64, the plugin, `prism.dll` with its licences, the README.
3. `git tag vX.Y.Z`, `git push origin main vX.Y.Z`, then `gh release create` with the zip and the installer.

The plugin is built against the game's own DLLs, which may not be redistributed, so releases are built locally rather than in CI. The installer
takes the first `.zip` of a release: attach exactly one.
