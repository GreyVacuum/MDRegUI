# MDRegUI — MD Registration Tool

> Language: [简体中文](README.md) · [**English**](README.en.md)

> A registration & environment repair tool for Red Alert 2 / Yuri's Revenge mods.
>
> **Project home**: https://github.com/GreyVacuum/MDRegUI
> **Based on** [SadPencil/Mo3RegUI](https://github.com/SadPencil/Mo3RegUI) · GNU GPLv3
> **Authors**: SadPencil (upstream) / **GreyVacuum** (this fork)

---

## Overview

MDRegUI is a one-click tool for RA2/YR mod packs and players: it writes game registry entries, repairs the system environment, and initializes game configuration. Core improvements over upstream Mo3RegUI:

| Capability | Description |
|---|---|
| ✅ **Selectable tasks** | 23 tasks can be freely checked in the UI; defaults come from `MDRegUI.cfg [Tasks]` |
| ✅ **Auto backup + selectable restore** | Modifying tasks snapshot the original state before changes; the restore dialog groups by batch, allows per-item selection, defaults to changed items only, and restore itself is undoable. It **pre-checks backup-copy integrity**: file items whose `.bak` is missing are flagged and disabled up front, so you never learn about a failed restore only after clicking it. The bottom "auto-backup before changes" checkbox toggles this (on by default, cfg `AutoBackup`); turning it off makes changes non-undoable |
| ✅ **No source changes to adapt** | Mod authors edit only `MDRegUI.cfg` (exe names, client INI name, task defaults, behavior params) — no code changes |
| ✅ **Config validation** | Unrecognized cfg keys are reported as warnings in the log — never silently ignored |
| ✅ **Multilingual UI** | 简体中文 / 繁體中文 / English / Русский (Russian); UI language = log language |
| ✅ **Task hover descriptions** | Hover any task to see "what it does · what it touches · restorable or not" — structured in all four languages |
| ✅ **Day/night theme** | 🌙/☀️ one-click toggle, remembered |
| ✅ **Silent mode** | `/silent` command-line switch for pack installer scripts (cfg defaults + auto backup + auto log) |
| ✅ **Auto-save log** | Every run's log is saved to `RegDatas\Logs\` |
| ✅ **Custom images** | Enable `EnableCustomImages` in `MDRegUI.cfg` to replace the app icon and top-bar emblem (off by default — built-in images used) |
| ✅ **Defender exclusions** | One-click add of the game folder to Windows Defender exclusions to stop gamemd.exe / dlls being falsely flagged (restorable; uses official cmdlets, compatible with Tamper Protection) |
| ✅ **Diagnostic report export** | The "Export diagnostics" button re-runs all read-only diagnostics and writes a shareable text report — no system changes, ideal for support requests |

## Usage

1. Place `MDRegUI.exe` (with `MDRegUI.cfg`) in the **game directory** (next to `gamemd.exe`).
2. Run it, check the tasks you need, and click **▶ Start**.
3. Modifying tasks automatically back up to `RegDatas\Backup\` beforehand; click **↺ Restore** to restore per batch and item.
4. For installer scripts: `MDRegUI.exe /silent`.

## Build

- Open `MDRegUI.sln` in Visual Studio 2019/2022, target **.NET Framework 4.0 / AnyCPU**.
- **Zero NuGet dependencies** (localization tables and INI parser are embedded).
- Build variants: `Release` (and `Debug`) = **standard** (no embedded cfg; external `MDRegUI.cfg` must ship beside the exe or the tool refuses to start); `ReleaseEmbed` = **embedded** (external wins; falls back to embedded read-only defaults when missing); `ReleaseEmbedOnly` = **pure embedded** (embedded cfg only; any external `MDRegUI.cfg` is ignored even if present).
- Note: recent VS2022 installs no longer ship the .NET Framework 4.0 targeting pack. If you get `MSB3644`, first install the **.NET Framework 4.0 Targeting Pack** (or the `Microsoft.NETFramework.ReferenceAssemblies.net40` NuGet package); the project then builds normally.

## Configuration

See [Docs/MDRegUI-Cfg-Reference.en.md](Docs/MDRegUI-Cfg-Reference.en.md) (full key reference and effectiveness table). Key points:

- `MDRegUI.cfg` — hand-written by the author, the single entry point for mod adaptation; unknown keys trigger warnings.
- `MDRegUI.ini` — maintained by the program (checkbox memory / theme), safe to delete.

## License

- This project is a **GPLv3** derivative work: see the modification disclosure in
  [Docs/Changes-vs-Mo3RegUI.en.md](Docs/Changes-vs-Mo3RegUI.en.md) and the full text in [LICENSE](LICENSE).
- Icon assets (`Icons/`) are reused from upstream Mo3RegUI (also GPLv3).
- LICENSE and the modification disclosure must accompany any distribution — even if UI attribution elements are hidden via cfg.

## Credits

- [SadPencil/Mo3RegUI](https://github.com/SadPencil/Mo3RegUI) — upstream project
- CnCNet / Ares / Phobos communities — sources of the various environment-repair checks
