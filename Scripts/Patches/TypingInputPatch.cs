using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace ChatTweaks
{
    [HarmonyPatch(typeof(MenuManager))]
    internal static class TypingInputPatch
    {
        private const float InitialRepeatDelay = 0.35f;
        private const float RepeatInterval = 0.045f;
        // Upper cap for pasting into non-chat single-line fields to prevent overflow and render stalls.
        private const int MaxSingleFieldPasteLength = 256;

        private static readonly Dictionary<KeyCode, float> NextRepeatTimes = new Dictionary<KeyCode, float>();
        internal static TextSelectionController ActiveController;

        [HarmonyPatch("HandleTypingInput")]
        [HarmonyPrefix]
        private static bool HandleTypingInputPrefix(MenuManager __instance, ref bool __result)
        {
            if (!Manager.input.SystemPrefersKeyboardAndMouse() || ActiveController == null)
            {
                return true;
            }

            var activeField = Manager.input.activeInputField;
            if (activeField == null)
            {
                return true;
            }

            // Deactivate keys
            if (Input.GetKeyDown(KeyCode.Escape) || (activeField is ChatWindow && Input.GetMouseButtonDown(1)))
            {
                ActiveController.ClearSelection();
                activeField.Deactivate(false);
                __result = true;
                return false;
            }

            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                ActiveController.ClearSelection();
                activeField.Deactivate(true);
                __result = false;
                return false;
            }

            if (Input.GetKeyDown(KeyCode.Tab))
            {
                ActiveController.ClearSelection();
                activeField.Deactivate(false);
                __result = true;
                return false;
            }

            bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            ActiveController.HandleMouseInput();

            bool altGr = Input.GetKey(KeyCode.RightAlt);
            bool ctrl = (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)) && !altGr;

            if (ctrl)
            {
                HandleCtrlShortcuts(activeField, ActiveController);
                __result = true;
                return false;
            }

            HandleNavigationAndDeletion(activeField, ActiveController, shift);
            HandleTypedCharacters(activeField, ActiveController);

            __result = true;
            return false;
        }

        private static void HandleCtrlShortcuts(
            InputManager.TextInputInterface activeField,
            TextSelectionController controller)
        {
            if (Input.GetKeyDown(KeyCode.C))
            {
                controller.CopySelection();
                return;
            }

            if (Input.GetKeyDown(KeyCode.X))
            {
                controller.CutSelection();
                return;
            }

            if (Input.GetKeyDown(KeyCode.V) || Manager.input.IsPasteButtonDown())
            {
                PasteClipboard(activeField, controller);
                return;
            }

            if (ShouldTriggerKey(KeyCode.LeftArrow))
            {
                controller.MoveByWord(-1);
                return;
            }

            if (ShouldTriggerKey(KeyCode.RightArrow))
            {
                controller.MoveByWord(1);
                return;
            }

            if (ShouldTriggerKey(KeyCode.Home))
            {
                controller.MoveToEdge(false);
                return;
            }

            if (ShouldTriggerKey(KeyCode.End))
            {
                controller.MoveToEdge(true);
                return;
            }

            if (ShouldTriggerKey(KeyCode.Backspace) && !controller.IsReadOnly)
            {
                DeleteWordBackward(activeField, controller);
                return;
            }

            if (ShouldTriggerKey(KeyCode.Delete) && !controller.IsReadOnly)
            {
                DeleteWordForward(activeField, controller);
            }
        }

        private static void HandleNavigationAndDeletion(
            InputManager.TextInputInterface activeField,
            TextSelectionController controller,
            bool shift)
        {
            if (ShouldTriggerKey(KeyCode.LeftArrow))
            {
                controller.MoveByChars(-1, shift);
            }
            else if (ShouldTriggerKey(KeyCode.RightArrow))
            {
                controller.MoveByChars(1, shift);
            }
            else if (ShouldTriggerKey(KeyCode.Home))
            {
                controller.MoveToEdge(false);
            }
            else if (ShouldTriggerKey(KeyCode.End))
            {
                controller.MoveToEdge(true);
            }

            if (controller.IsReadOnly)
            {
                return;
            }

            if (ShouldTriggerKey(KeyCode.Backspace))
            {
                if (!controller.DeleteSelection())
                {
                    activeField.RemoveCharBehindMarker();
                    controller.ResetCursorBlink();
                }
            }
            else if (ShouldTriggerKey(KeyCode.Delete))
            {
                if (!controller.DeleteSelection())
                {
                    activeField.RemoveCharAtMarker();
                    controller.ResetCursorBlink();
                }
            }
        }

        private static void HandleTypedCharacters(
            InputManager.TextInputInterface activeField,
            TextSelectionController controller)
        {
            if (controller.IsReadOnly)
            {
                return;
            }

            string printable = WordNavigation.FilterPrintable(Input.inputString);
            if (string.IsNullOrEmpty(printable))
            {
                return;
            }

            if (controller.HasSelection)
            {
                controller.DeleteSelection();
            }

            activeField.AppendString(printable);
            activeField.WasAutoActivated = false;
            controller.ResetCursorBlink();
            controller.UpdateHighlightVisual();
        }

        private static void PasteClipboard(
            InputManager.TextInputInterface activeField,
            TextSelectionController controller)
        {
            if (controller.IsReadOnly)
            {
                return;
            }

            string clipboard = GUIUtility.systemCopyBuffer;
            if (string.IsNullOrEmpty(clipboard))
            {
                return;
            }

            clipboard = clipboard.Replace('\r', ' ').Replace('\n', ' ').Replace('\t', ' ');
            clipboard = WordNavigation.FilterPrintable(clipboard);
            if (string.IsNullOrEmpty(clipboard))
            {
                return;
            }

            if (controller.HasSelection)
            {
                controller.DeleteSelection();
            }

            int maxChars = activeField.MaxCharactersForOnScreenKeyboard;
            if (maxChars > 0 && controller.PugText != null)
            {
                int remaining = maxChars - controller.PugText.GetTextLength();
                if (remaining <= 0)
                {
                    return;
                }
                if (clipboard.Length > remaining)
                {
                    clipboard = clipboard.Substring(0, remaining);
                }
            }

            if (!(activeField is ChatWindow) && clipboard.Length > MaxSingleFieldPasteLength)
            {
                clipboard = clipboard.Substring(0, MaxSingleFieldPasteLength);
            }

            if (activeField is RadicalMenuOptionTextInput rmoti && rmoti.maxWidth > 0f && controller.PugText != null)
            {
                PasteFittingWidth(activeField, clipboard);
            }
            else
            {
                activeField.AppendString(clipboard);
            }

            activeField.WasAutoActivated = false;
            controller.ResetCursorBlink();
            controller.UpdateHighlightVisual();
        }

        private static void PasteFittingWidth(InputManager.TextInputInterface activeField, string clipboard)
        {
            string beforeText = activeField.GetInputText() ?? string.Empty;
            int beforeCaret = activeField.GetMarkerPosition();

            activeField.AppendString(clipboard);
            string afterText = activeField.GetInputText() ?? string.Empty;
            if (afterText.Length > beforeText.Length || clipboard.Length <= 1)
            {
                return;
            }

            // RadicalMenuOptionTextInput rejects the entire AppendString when width > maxWidth;
            // binary search for the longest prefix that fits.
            int low = 1;
            int high = clipboard.Length - 1;
            int bestLen = 0;

            while (low <= high)
            {
                int mid = (low + high) / 2;
                activeField.AppendString(clipboard.Substring(0, mid));
                string probeText = activeField.GetInputText() ?? string.Empty;

                if (probeText.Length > beforeText.Length)
                {
                    bestLen = mid;
                    activeField.SetInputText(beforeText);
                    activeField.MoveCharMarker(beforeCaret - activeField.GetMarkerPosition());
                    low = mid + 1;
                }
                else
                {
                    high = mid - 1;
                }
            }

            if (bestLen > 0)
            {
                activeField.AppendString(clipboard.Substring(0, bestLen));
            }
        }

        private static void DeleteWordBackward(
            InputManager.TextInputInterface activeField,
            TextSelectionController controller)
        {
            if (controller.DeleteSelection())
            {
                return;
            }

            string text = activeField.GetInputText() ?? string.Empty;
            int caret = Mathf.Clamp(activeField.GetMarkerPosition(), 0, text.Length);
            if (caret <= 0) return;

            int wordStart = WordNavigation.FindPreviousWordStart(text, caret);
            string updated = text.Remove(wordStart, caret - wordStart);
            activeField.SetInputText(updated);
            activeField.MoveCharMarker(wordStart - activeField.GetMarkerPosition());
            controller.ResetCursorBlink();
        }

        private static void DeleteWordForward(
            InputManager.TextInputInterface activeField,
            TextSelectionController controller)
        {
            if (controller.DeleteSelection())
            {
                return;
            }

            string text = activeField.GetInputText() ?? string.Empty;
            int caret = Mathf.Clamp(activeField.GetMarkerPosition(), 0, text.Length);
            if (caret >= text.Length) return;

            int wordEnd = WordNavigation.FindNextWordEnd(text, caret);
            string updated = text.Remove(caret, wordEnd - caret);
            activeField.SetInputText(updated);
            activeField.MoveCharMarker(caret - activeField.GetMarkerPosition());
            controller.ResetCursorBlink();
        }

        private static bool ShouldTriggerKey(KeyCode key)
        {
            if (Input.GetKeyDown(key))
            {
                NextRepeatTimes[key] = Time.unscaledTime + InitialRepeatDelay;
                return true;
            }

            if (Input.GetKey(key))
            {
                if (!NextRepeatTimes.TryGetValue(key, out float nextTime))
                {
                    NextRepeatTimes[key] = Time.unscaledTime + InitialRepeatDelay;
                    return false;
                }

                if (Time.unscaledTime >= nextTime)
                {
                    NextRepeatTimes[key] = Time.unscaledTime + RepeatInterval;
                    return true;
                }
            }
            else
            {
                NextRepeatTimes.Remove(key);
            }

            return false;
        }
    }
}
