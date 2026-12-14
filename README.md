# Chat Tweaks

A clean, scripts-only Core Keeper mod written from scratch to fix vanilla typing issues and add standard text editing controls across chat and menu input fields.

## Features
- **Fast Typing Fix:** Eliminates dropped keystrokes when typing quickly or hitting Backspace/Arrow keys in the same frame, and uses independent per-key repeat timers.
- **Text Selection:** Select text with mouse click/drag, double-click word selection, or `Shift + Left/Right`.
- **Copy / Paste / Cut:** Full `Ctrl + C`, `Ctrl + V` (filtered against control characters/newlines with overflow protection), and `Ctrl + X` support (respecting hidden and read-only fields).
- **Word Navigation & Deletion:** Jump words with `Ctrl + Left/Right` and delete words with `Ctrl + Backspace` / `Ctrl + Delete`.
- **Visual Blinking Cursor & Chat UX:** Adds a blinking vertical caret line to the chat input box (with horizontal scrolling that keeps the caret in view), activates the normal UI mouse pointer over weapon/aiming reticles while chatting, and lets you **right-click** to close chat immediately.
- **Zero AssetBundles:** Built 100% in C# (generates its cursor and selection sprites at runtime), so it works on both Windows and Linux with no external AssetBundle dependencies.

## Compatibility & Limitations
- **No IME / CJK Support:** Does not handle IME composition strings or bundle CJK fonts (such as `Galmuri9`). Built for direct Latin/standard keyboard input.
- **Mod Conflicts:** **Do NOT use alongside existing `BetterTextInput` mods** (the original mod by DongDool or Updated forks). They patch the same typing and chat methods and will conflict.

## Patched Game Methods
- `MenuManager.HandleTypingInput` (prefix)
- `ChatWindow.Awake` (postfix), `ChatWindow.Update` (postfix), `ChatWindow.AppendString` (prefix), `ChatWindow.MoveCharMarker` (prefix), `ChatWindow.AdjustInputFieldPosition` (prefix)
- `InputManager.SetActiveInputField` (postfix), `TextInputField.Awake` (postfix), `RadicalMenuOptionTextInput.Awake` (postfix), `RadicalMenuOptionTextInput.Update` (postfix)
- `UIMouse.UpdateMouseMode` (prefix), `UIMouse.UpdateMouseVisibility` (prefix)
- `AimUI.ShowAim` (prefix)

## Technical Notes
- **Target Game Version:** Core Keeper `1.3.1.2`
- **Client-Side Only:** `requiredOn: 1` (`ModExistsOn.Client`).
- **`accessesExtraAssemblies: true`:** Required so the in-game `RoslynCSharp` compiler can reference `Pug.Other.dll`.
- **Unique Mod Identity:** Uses internal mod name `ChatTweaks` and its own GUID (`a2ad104077194f6f89b3adea0d093d6c`) to avoid colliding with legacy `BetterTextInput` packages.

## Building with CoreKeeperModSDK
1. Open [CoreKeeperModSDK](https://github.com/Pugstorm/CoreKeeperModSDK) in Unity `6000.0.59f2` and run **Update Game Files** from **Update SDK**.
2. Clone or copy this repository into `Assets/Mods/ChatTweaks/`.
3. Open **Mod Management**, select **ChatTweaks**, and click **Build Mod** / **Install Mod**.
4. When packaging a release `.zip`, exclude Unity `buildlogtep.json` and `.meta` files.
