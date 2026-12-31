# Changelog

All notable changes to Mod Settings Tool. The newest release is at the top. Dates are year-month-day.

## 0.4.4 (2026-12-30)

### Fixed

- Fixed a freeze that could happen while Mod Settings Tool was loading.
- Fixed the "scroll down for more" line on the Mods tab keeping the old language after you changed the game's language.
- Fixed missing text boxes on the Mods tab.
- Fixed Settings closing without a question when you pressed Escape while typing a value.
- Fixed an error on the Mods tab when you switched between mouse and gamepad.

## 0.4.3 (2026-07-31)

### Changed

- The settings-menu hooks are now applied one at a time, so a future game update that breaks one of them no
  longer disables the others.
- If the hook behind the "unsaved changes" prompt is ever lost, mod settings are applied as you change them
  instead of being dropped when you leave the menu.

### Fixed

- Hardened the fallback that adds the Mods tab when the normal settings-menu hook is unavailable. It could keep
  searching for the menu without limit, stop trying for good, or leave the tab missing for a few seconds after
  opening Settings. Normal play was not affected: the game's own settings-menu event adds the tab.

## 0.4.2 (2026-07-21)

### Fixed

- The Mods tab opened blank on the main menu after the Supermarket Simulator 1.5.0 update. The tab is built
  from a copy of the Gameplay tab, which now ships with a collapsed scroll area, and the copy inherited it. The
  copy is now sized correctly before the page is built. The in-game Mods tab was not affected.
- Removed a stray scrollbar that sat in the middle of the settings pane on every mod page.

## 0.4.1 (2026-07-07)

### Fixed

- Removed the background retries that rebuilt the Mods tab twice a second during normal play and in menus,
  which caused frame hitches.
- Failed attempts to add the Mods tab are now cheap: the tool checks for the menu it needs before running any
  wider search.

## 0.4.0 (2026-07-07)

This release localizes Mod Settings Tool's own UI and config text, and makes its BepInEx config easier to
read without losing existing settings.

### Added

- Localization for Mod Settings Tool's own labels, prompts, tooltips, status text, popups, config labels, and
  config descriptions.
- Support for the current Steam-listed Supermarket Simulator interface languages, with English as the
  authoritative fallback.
- Runtime language detection from the game's selected locale when available, with sensible aliases for Steam
  and Unity language codes.
- A saved language cache so BepInEx config descriptions can use the last detected language on the next launch.

### Changed

- The tool's own config keys now use clearer names:
  `[General] Enable Mod Settings Tool`, `[Main Menu] Show Mod List`, `[Interface] Settings Order`,
  `[Interface] Show Setting Descriptions`, and `[Localization] Detected Language Cache`.
- Existing values migrate from the old keys automatically, including `[General] Enabled`,
  `[MainMenu] ShowModList`, `[UI] SettingOrder`, and `[UI] ShowDescriptions`.
- Visible UI text refreshes when the game language changes during a scene instead of waiting for a scene
  change.

### Notes

- Other mods' names, config labels, config descriptions, GUIDs, and values are still shown exactly as those
  mods provide them.
- Old Mod Settings Tool config keys are left in the `.cfg` as harmless rollback data after migration.

## 0.3.0 (2026-06-19)

### Added

- Co-op support. Open the Mods tab in a co-op game (press Escape, then Settings) to edit any mod's settings.
  Edits save locally through each mod's own config, and a note on each mod's page reminds you that some mods
  only apply changes on the host.

## 0.2.0 (2026-06-17)

This release brings the Mods tab to the main menu, reworks the right pane, simplifies mod health to
loaded/failed, and respects the configuration metadata that mods provide.

### Added

- The Mods tab now also appears on the main-menu Settings page, not just the in-store Escape menu, so you
  can review and edit any mod's settings before loading a save.
- A reworked right pane: a per-mod header with the mod's name, version, GUID, and load status (with the
  failure reason when it failed), settings grouped into collapsible sections, and a cleaner look that fits
  the game's menus.
- Per-setting descriptions under each control, with a toggle to hide them for a denser list.
- Per-mod search to filter a long settings list as you type.
- A colour editor for colour-valued settings: a live swatch with RGBA sliders and a hex field, collapsed
  by default behind the colour row.
- Reset for a single setting and "Reset all to defaults", with a marker showing which settings differ from
  their default. Resets are staged like any edit and applied on Save.
- Support for the metadata mods attach to their settings (ConfigurationManagerAttributes): custom display
  names, categories, ordering, an "Advanced Settings" group for advanced or non-browsable settings
  (surfaced at the bottom, never hidden), read-only settings, and hidden per-setting reset buttons.
- The main-menu list can be turned on or off from the tool's own settings and updates live, no restart
  needed.

### Changed

- Mod health is now binary: green when a mod loaded, red when it failed to load, with the reason shown.
  The previous "warnings" (amber) tier and the log scan were removed. Mod Settings Tool is a configuration
  manager, not a diagnostic tool.
- Settings appear in the mod author's declared order by default, with an option to sort alphabetically.
- A "Debug" section is moved to the bottom of a mod's page and collapsed by default.

### Fixed

- A mod that fails to load because it depends on a BepInEx-pack utility now shows red with its reason
  instead of being hidden from the list.
- "Reset all to defaults" no longer changes read-only or unsupported settings, and settings whose default
  is empty now reset correctly.
- Flags-style enum settings show and restore their combined default value correctly.
- Colour values with a malformed alpha are rejected instead of being saved as transparent.
- The mouse wheel over an open dropdown scrolls the dropdown list, not the page behind it.
- Large whole-number settings compare exactly, so the modified marker and reset stay accurate.

## 0.1.0 (2026-06-16)

The first public release. Mod Settings Tool runs on the current Supermarket Simulator (Unity 6, IL2CPP)
under Tobey's BepInEx Pack.

### Added

- Main-menu mod list: a list of installed mods to the right of the menu buttons, color-coded by health.
  Green is healthy, amber loaded with warnings, and red failed to load with the reason shown beside it.
- In-game Mods tab: a tab in the Escape-menu Settings window with a scrollable, alphabetical list of every
  installed mod. Pick one to edit its settings on the right.
- Controls generated from each mod's BepInEx config: toggles, sliders, enum and choice dropdowns, text and
  number inputs, and keybinds you can rebind by pressing a key or clear with one click.
- Staged editing: changes apply only when you press Save, and they are written through each mod's own live
  config entry, so the owning mod and BepInEx stay authoritative. A Discard path reverts unsaved edits.
- A row for mods that expose no settings, which read "No settings to change."
- An `[General] Enabled` option in the tool's own config. With it off, no patches run and the menus are
  vanilla.

### Notes

- The tool is read-only toward every other mod and the game. It never hand-edits another mod's `.cfg` file
  and never writes your save.
- It works with any BepInEx mod that uses the standard configuration system.
