# Changelog

## [1.0.0] - 2026-12-14
### Initial Release (Chat Tweaks)
- Clean, self-contained C# mod written from scratch with zero external assets, zero AssetBundles, and zero `Access.dll` dependencies (rebranded from internal prototype as **Chat Tweaks** v1.0.0).
- **Fixed fast-typing dropped keys:** Replaced `MenuManager.HandleTypingInput` so `Backspace`, `Delete`, `Arrow`, and key-release events never discard `Input.inputString` characters in the same frame; added per-key repeat timers and `AltGr` support.
- **Text selection:** Added `TextSelectionController` with runtime-generated highlight sprite (mouse click/drag, double-click word selection, and `Shift+Left/Right`).
- **Clipboard:** Added `Ctrl+C`, `Ctrl+V` (filtered against control characters/newlines, with overflow clamping and width-fitting paste for `RadicalMenuOptionTextInput`), and `Ctrl+X` support (respecting `readOnly` and `IsHidden()` fields).
- **Word navigation:** Added `Ctrl+Left/Right`, `Ctrl+Backspace`, and `Ctrl+Delete` via pure C# `WordNavigation`.
- **Visual blinking cursor & chat UX:** Added a runtime-generated blinking caret (`CharacterMarkBlinker`) to `ChatWindow` with caret-tracking horizontal scroll, forced normal UI cursor over weapon/aiming reticles while typing (`UIMouse`, `AimUI`), and right-click to close chat immediately.
