# Game UI surface: Mod Settings Tool

> The game UI this mod binds to. FLUID living document: REPLACE stale lines as the surface is mapped;
> never append dated addenda. The Settings "Mods" tab is **proven** in both the store Escape menu (§B,
> inherited from the RDC Stock Manager mod) and the main-menu Settings window (§B2). The **Main Menu**
> installed-mod list surface is **mapped** (§C, via the read-only spike).

## A. Scenes

| Scene | Role | This mod |
|---|---|---|
| `Main Menu` | the main menu | **Part 1**, the installed-mod list (§C) **+ Part 2**, the "Mods" tab in the main-menu Settings window (§B2) |
| `Main Scene` | singleplayer store | **Part 2**, the Escape-menu "Mods" tab (surface PROVEN, see §B) |
| `Multiplayer` | co-op store (host + client both load it) | **Part 2**, the same Escape-menu "Mods" tab, plus a one-line co-op advisory; editing is local (see §E) |

`Patches/PatchGate.cs` gates by scene name: `InMenu()` (main menu), `InStore()` (either store scene,
singleplayer `Main Scene` or co-op `Multiplayer`), and `InCoop()` (co-op only, for the advisory).

### Language selection

Never read `LocalizationSettings.SelectedLocale` while plugins load. The getter can wait for the game's language to
finish loading, and the launch then freezes. At startup the mod uses the language it cached last time, then the
system language, then English. After that the host looks for the game's own choice, at most once a second in the
three scenes above and only while the mod is enabled. An existing settings object alone does not show that the
language is ready, so the check goes step by step:

1. It reads the wrapper properties for the backing fields: the static `LocalizationSettings.s_Instance` and its
   `m_SelectedLocaleAsync`.
2. It keeps that same `AsyncOperationHandle<Locale>` and requires `IsValid()`, then `IsDone`, then
   `Status == Succeeded` before it reads `Result.Identifier.Code`. An invalid handle can report done.
3. Missing members, exceptions, unusable codes and pending or failed operations leave the current language and the
   cached one alone. A usable result updates the cache through its own live config entry. A changed language
   refreshes the menu list and the Mods tab, and staged edits are kept. BepInEx descriptions stay in the language
   of the launch.

The first `[Locale]` log line records the language at startup and its source. The second records the first ready
game language and the milliseconds since the config was set up, even if the two are the same. These members are the
same in game versions 1.7.4 and 1.7.3.

## B. Escape-menu Settings tab (PROVEN, ported from RDC Stock Manager)

Reached WITHOUT `GameObject.Find` literals:

```
FindObjectOfType<EscapeMenuManager>()            // global; .HasInstance / .Instance also exist
  .settingsMenu        : SettingsMenuManager
    .m_tabManager      : TabManager
      .m_Tabs          : Il2CppReferenceArray<WindowTab>   // FIXED ARRAY, grow + copy, not .Add
      .OpenTab(string tabName)
  (taskbar) : <Window BG>/Taskbar/<buttons row>            // a GridLayoutGroup; pin to 1 row when adding
```

`WindowTab` → `.TabName` (string), `.firstSelectedObject` / `.backupSelectedObject` (null them after
clearing cloned content), content at `Scroll/Viewport/Content`. A real settings tab's rows are the clone
templates for Toggle / Slider (find a DIRECT child of Content that has the control and is NOT a dropdown
row, the dropdown's item-template Toggle is a 0-width trap).

**Critical hazards (already handled in `UI/ModsTab.cs`):**
- The settings-tab controls only resolve once the **Settings submenu is active**, poll for that, then
  build once (idempotent). At Esc-menu open the submenu is still inactive.
- Cloned controls carry **serialized `onValueChanged`** (e.g. mouse sensitivity), replace the whole
  event object before wiring ours (`UI/UiListeners.cs`), or editing our control flips a real game setting.
- Adding a 6th taskbar button **wraps** the GridLayoutGroup, pin `constraint = FixedRowCount`,
  `constraintCount = 1`.

`UI/ModsTab.cs` ports the full clone-tab + taskbar-button + control-factory recipe and **builds the two-pane
"Mods" tab** (`PopulateMods`): a left scrollable alphabetical mod list + a right per-mod config page (§D),
with a staged Save / Discard / Cancel model and a close-guard on the Escape-menu close path
(`SettingsMenuManager.set_Enable`) for keybind-capture and unsaved edits.

### B2. Main-menu Settings tab (PROVEN, same machinery)

The main-menu Settings window is the SAME `SettingsMenuManager` as the store's, only the way you reach it
differs, so the identical clone-tab recipe injects the "Mods" tab there too:

```
FindObjectOfType<MainMenuManager>()              // GameSingletons.Get<MainMenuManager>(); see §C
  .m_SettingsMenu      : SettingsMenuManager      // same type the store reaches via EscapeMenuManager.settingsMenu
    .m_tabManager      : TabManager   (.m_Tabs / .OpenTab, as §B)
  .Settings()                                      // opens the settings window
```

`ModsTab.FindSettingsManager()` picks the store vs menu `SettingsMenuManager` by scene (`PatchGate.InStore`
→ `EscapeMenuManager.Instance.settingsMenu`; `PatchGate.InMenu` → `MainMenuManager.m_SettingsMenu`) and
`TryBuild(SettingsMenuManager)` clones into whichever is active. The Host drives the build + `Tick()` in
BOTH scenes, and because `set_Enable` is on the shared `SettingsMenuManager`, the existing open-build and
unsaved-close patches cover the menu too (gated to `PatchGate.Active()`). Per-scene `ModsTab.Invalidate()`
resets the built panel/taskbar state, so the menu and store each build their own clone.

## C. Main Menu (PROVEN, mapped by the spike)

Reached WITHOUT `GameObject.Find` literals, via the menu controller:

```
FindObjectOfType<MainMenuManager>()      // global namespace; one per Main Menu; sits ON the menu canvas
  .transform                             // == the "Menu" canvas root
```

The root **`Menu`** IS the main-menu Canvas (`<RectTransform, Canvas, CanvasScaler, GraphicRaycaster,
MainMenuManager, …>`, 1920×1080 reference). Its direct children include the six landing buttons, stacked in
a vertical column at **x = 0**, center-anchored (aMin=aMax=0.5,0.5), each **239.9 × 72**, 100 px apart:

| Button (direct child of `Menu`) | anchoredPosition Y |
|---|---|
| `New Game Button`    | +100 |
| `Continue Button`    |    0 |
| `Load Button`        | −100 |
| `Multiplayer Button` | −200 |
| `Settings Button`    | −300 |
| `Quit Button`        | −400 |

Each button is a real `UnityEngine.UI.Button` (`<RectTransform, CanvasRenderer, Image, Outline, Button>`)
with a single child label `Text (TMP)` = `<RectTransform, CanvasRenderer, TextMeshProUGUI,
LocalizeStringEvent>`. Also present: `Window BG` (panel behind the buttons, pos (1.5,−103.9), size 323×718),
`Title`, `Icon`, social buttons.

Build recipe for `UI/MainMenuModList.cs`:
- **Parent the list under** the `Menu` canvas (`MainMenuManager.transform`).
- **Anchor it to the RIGHT of the column.** The buttons span x≈[−120,+120]; `Window BG`'s right edge ≈ x+163.
  Place the list panel center-anchored at x ≳ +200 (tune at smoke), occupying the vertical band y≈[+136,−436].
- **Clone-source for a row label:** a landing button's child `Text (TMP)` (a `TextMeshProUGUI`). **Disable its
  `LocalizeStringEvent`** on the clone (else the game's localization overwrites our text), the same hazard
  handled for the tab, then set text + color (binary load health: green = loaded / red = failed to load).
- **Overflow:** the menu has clonable `ScrollRect`s (`Menu/LoadPanel`, `Road Map BG/Scroll View`); wrap the
  list in one when it exceeds the band (dozens of mods / low resolution).

The Host's per-frame `MainMenuModList.EnsureBuilt()` builds it the frame the `Menu` canvas exists, no
precise Harmony hook needed, so `Patches/MenuPatches.cs` stays EscapeMenu-only.

## D. The generic config controls (BUILT)

`Config/ConfigBinding.cs` classifies each entry into a `ControlKind`; `UI/ModsTab.cs` generates the matching
control, each persistent-listener-safe (`UI/UiListeners.cs`) and staged (written live only on Save):
- **Toggle** / **Slider**: cloned from a settings tab's own toggle/slider row (`FindRowTemplate`, which
  excludes dropdown rows; the dropdown's item-template Toggle is a 0-width trap).
- **Dropdown** (`TMP_Dropdown` / the game's `CustomDropdown`) for `EnumDropdown` / `ChoiceDropdown`, options
  are applied AND re-applied on the next frame (`_pendingDropdowns` in `Tick`) plus `Hide()` + template
  deactivate, or the first open shows "Option 1" and gets stuck.
- **`TMP_InputField`** for `TextInput` / `IntInput` / `FloatInput`, the hex field and the search box: the settings
  tabs contain NO input field, so `MakeTextBox` builds one (a flat light background with an outline, a masked text
  area, a copy of the label template as its text). Do not copy a loaded field. Which one Unity lists first depends
  on the scene, and in the store it can be the tablet's `Cart Item/Unit Text`, whose background image ships
  switched off (0.4.3 showed values without a box there). `TMP_InputField` makes its caret in `OnEnable`, and only
  when its text component is set, so the box stays inactive until it is complete. A color-valued `TextInput` gets a
  collapsible color editor instead (a live swatch + R/G/B/A sliders + hex field, collapsed by default behind the
  color row); a plain `TextInput` shows a small swatch when its value parses as a color
  (`ColorUtility.TryParseHtmlString` + rgb/csv).
- **Typed values, keys and colors** stand on a copy of a toggle row without its checkbox (`CloneControlRow`). In the
  game the checkbox is an object of its own with `Toggle`, `GamepadUISelectable` and `UIFocusScroller`, and it has to
  go as a whole. A `GamepadUISelectable` without its Toggle throws when it wakes up and each time
  `ControllerInputManager.gamePadConnected` fires, and the exception ends that event for every listener after it
  (0.4.3 removed only the Toggle).
- **KeyBind**: a press-a-key keycap capture (reads `UnityEngine.Input`; no IMGUI), only for a real
  `UnityEngine.KeyCode` setting (incl. IL2CPP-wrapped variants). Esc cancels the capture without closing
  Settings; mouse buttons + Esc are excluded via `IsBindable`.
- The right pane groups settings into collapsible sections (a "Debug" section is pinned last), with a
  per-mod header, per-mod search, a per-setting reset + modified marker, and an "Advanced Settings" group
  for advanced / non-browsable entries. Author-declared order by default, alphabetical optional.

Every edit writes `ConfigBinding.Value` (the live `ConfigEntry.BoxedValue`), only on Save. The Escape-menu
close path is guarded in `Patches/MenuPatches.cs` (`SettingsMenuManager.set_Enable`). In a store Esc calls it while
a field may still have the keyboard, and a field stages its edit only when it gives the keyboard up, so
`ModsTab.OnSettingsClosing` ends the typing before it looks for unsaved edits. In the main menu the game's Settings
ignore Esc, and a field there takes its old text back.

## E. Co-op (the `Multiplayer` store scene)

Co-op runs in a separate scene named `Multiplayer`, which the host and joining clients both load. The game's
netcode is Photon PUN (`Photon.Pun.PhotonNetwork`), but Mod Settings Tool does not reference it: the tool is a
LOCAL config editor, so the in-store "Mods" tab is enabled in `Multiplayer` exactly as in `Main Scene`
(`PatchGate.InStore()` matches either store scene). Edits write to each mod's live `ConfigEntry` and BepInEx
persists them locally, on the host or a client alike, so co-op needs no networking or host/client role
detection.

Nothing is blocked or hidden in co-op: every installed mod is listed and editable, the same as singleplayer.
There is no general way to tell whether some other mod acts on a given setting in co-op, and a `BoxedValue`
write is always locally valid, so the tool shows a single informational banner at the top of each Mods-tab
page (`ModsTab.AddCoopNotice`, gated on `PatchGate.InCoop()`) rather than gating per mod: "Co-op session:
settings save locally. Some mods only apply changes on the host...". The main-menu list (Part 1) is
unaffected; it lives in the `Main Menu` scene, shared by both modes.
