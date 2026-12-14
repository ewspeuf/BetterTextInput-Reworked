using HarmonyLib;
using UnityEngine;

namespace ChatTweaks
{
    [HarmonyPatch(typeof(InputManager), "SetActiveInputField")]
    internal static class InputManager_SetActiveInputField_Patch
    {
        [HarmonyPostfix]
        private static void Postfix(InputManager.TextInputInterface _activeInputField)
        {
            if (TypingInputPatch.ActiveController != null)
            {
                TypingInputPatch.ActiveController.ClearSelection();
                TypingInputPatch.ActiveController = null;
            }

            if (_activeInputField is Component component)
            {
                var controller = component.GetComponent<TextSelectionController>();
                if (controller == null)
                {
                    if (component is TextInputField tif)
                    {
                        controller = TextInputField_Patch.EnsureAttached(tif);
                    }
                    else if (component is RadicalMenuOptionTextInput rmoti)
                    {
                        controller = RadicalMenuOptionTextInput_Patch.EnsureAttached(rmoti);
                    }
                    else if (component is ChatWindow cw)
                    {
                        controller = ChatWindow_Patch.EnsureAttached(cw);
                    }
                }

                TypingInputPatch.ActiveController = controller;
                if (controller != null && Input.GetMouseButton(0))
                {
                    controller.StartClickFromCurrentMouse();
                }
            }
        }
    }

    [HarmonyPatch(typeof(UIMouse))]
    internal static class UIMouse_Patch
    {
        private static bool ShouldForceNormalCursor()
        {
            return Manager.input != null
                && Manager.input.activeInputField != null
                && Manager.input.SystemPrefersKeyboardAndMouse();
        }

        [HarmonyPatch("UpdateMouseMode")]
        [HarmonyPrefix]
        private static bool UpdateMouseModePrefix(UIMouse __instance)
        {
            if (!ShouldForceNormalCursor()) return true;

            if (__instance.mouseMode != UIMouse.MouseMode.Normal)
            {
                __instance.SetMouseMode(UIMouse.MouseMode.Normal, -1);
            }
            Manager.ui?.FadeInMouse();
            return false;
        }

        [HarmonyPatch("UpdateMouseVisibility")]
        [HarmonyPrefix]
        private static void UpdateMouseVisibilityPrefix(ref bool showControllerMapAim, ref bool showMouseIcon)
        {
            if (!ShouldForceNormalCursor()) return;

            showControllerMapAim = false;
            showMouseIcon = true;
        }
    }

    [HarmonyPatch(typeof(AimUI), "ShowAim")]
    internal static class AimUI_Patch
    {
        [HarmonyPrefix]
        private static bool ShowAimPrefix(AimUI __instance)
        {
            if (Manager.input != null && Manager.input.activeInputField != null && Manager.input.SystemPrefersKeyboardAndMouse())
            {
                __instance.HideAim();
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(TextInputField))]
    internal static class TextInputField_Patch
    {
        [HarmonyPatch("Awake")]
        [HarmonyPostfix]
        private static void AwakePostfix(TextInputField __instance)
        {
            EnsureAttached(__instance);
        }

        internal static TextSelectionController EnsureAttached(TextInputField instance)
        {
            if (instance == null || instance.pugText == null) return null;

            var existing = instance.GetComponent<TextSelectionController>();
            if (existing != null) return existing;

            var blinker = instance.characterMarkBlinker;
            var sr = blinker != null ? blinker.GetComponent<SpriteRenderer>() : null;
            int sortingLayerId = sr != null ? sr.sortingLayerID : SortingLayer.NameToID("GUI");
            int sortingOrder = sr != null ? sr.sortingOrder : 12;
            var mask = sr != null ? sr.maskInteraction : SpriteMaskInteraction.None;

            var controller = instance.gameObject.AddComponent<TextSelectionController>();
            controller.Init(
                instance.pugText,
                () => instance.GetMarkerPosition(),
                index => instance.MoveCharMarker(index - instance.GetMarkerPosition()),
                () =>
                {
                    if (instance.characterMarkBlinker != null)
                    {
                        instance.characterMarkBlinker.EnableAndResetBlink();
                    }
                },
                sortingLayerId,
                sortingOrder,
                mask,
                isReadOnly: false,
                isHidden: instance.IsHidden(),
                referenceText: null,
                boundsMaskTransform: null,
                fieldMaxWidth: instance.maxWidth
            );
            return controller;
        }
    }

    [HarmonyPatch(typeof(RadicalMenuOptionTextInput))]
    internal static class RadicalMenuOptionTextInput_Patch
    {
        [HarmonyPatch("Awake")]
        [HarmonyPostfix]
        private static void AwakePostfix(RadicalMenuOptionTextInput __instance)
        {
            EnsureAttached(__instance);
        }

        internal static TextSelectionController EnsureAttached(RadicalMenuOptionTextInput instance)
        {
            if (instance == null || instance.pugText == null) return null;

            var existing = instance.GetComponent<TextSelectionController>();
            if (existing != null) return existing;

            var blinker = instance.characterMarkBlinker;
            var sr = blinker != null ? blinker.GetComponent<SpriteRenderer>() : null;
            int sortingLayerId = sr != null ? sr.sortingLayerID : SortingLayer.NameToID("GUI");
            int sortingOrder = sr != null ? sr.sortingOrder : 12;
            var mask = sr != null ? sr.maskInteraction : SpriteMaskInteraction.None;

            var controller = instance.gameObject.AddComponent<TextSelectionController>();
            controller.Init(
                instance.pugText,
                () => instance.GetMarkerPosition(),
                index => instance.MoveCharMarker(index - instance.GetMarkerPosition()),
                () =>
                {
                    if (instance.characterMarkBlinker != null)
                    {
                        instance.characterMarkBlinker.EnableAndResetBlink();
                    }
                },
                sortingLayerId,
                sortingOrder,
                mask,
                isReadOnly: instance.readOnly,
                isHidden: instance.IsHidden(),
                referenceText: null,
                boundsMaskTransform: null,
                fieldMaxWidth: instance.maxWidth
            );
            return controller;
        }

        [HarmonyPatch("Update")]
        [HarmonyPostfix]
        private static void UpdatePostfix(RadicalMenuOptionTextInput __instance)
        {
            var controller = __instance.GetComponent<TextSelectionController>();
            if (controller != null)
            {
                controller.SetReadOnly(__instance.readOnly);
                controller.SetHidden(__instance.IsHidden());
            }
        }
    }

    [HarmonyPatch(typeof(ChatWindow))]
    internal static class ChatWindow_Patch
    {
        // Matches ChatWindow.maxMessageLength (private static, 1000 in Core Keeper 1.3.1.2); re-verify on game updates.
        private const int MaxChatLength = 1000;
        private const float PixelsPerUnit = 16f;
        private const float CursorHeightPixels = 12f;

        private static CharacterMarkBlinker _chatCursorBlinker;
        private static TextSelectionController _chatController;
        private static bool _wasChatActive;

        [HarmonyPatch("Awake")]
        [HarmonyPostfix]
        private static void AwakePostfix(ChatWindow __instance)
        {
            EnsureAttached(__instance);
        }

        internal static TextSelectionController EnsureAttached(ChatWindow instance)
        {
            if (instance == null || instance.inputField == null) return null;

            var existing = instance.GetComponent<TextSelectionController>();
            if (existing != null && _chatCursorBlinker != null)
            {
                return existing;
            }

            // ChatWindow's inputField and SpriteMask render on the "GUI" sorting layer (custom mask range [-1, 1]).
            int guiSortingLayerId = SortingLayer.NameToID("GUI");

            if (_chatCursorBlinker == null)
            {
                var cursorObj = new GameObject("ChatTweaksChatCursor");
                cursorObj.transform.SetParent(instance.transform, false);
                cursorObj.layer = instance.inputField.gameObject.layer;
                cursorObj.transform.localScale = new Vector3(1f, CursorHeightPixels, 1f);

                var cursorSr = cursorObj.AddComponent<SpriteRenderer>();
                cursorSr.sprite = TextSelectionController.GetCenterPivotPixelSprite();
                cursorSr.color = Color.white;
                cursorSr.sortingLayerID = guiSortingLayerId;
                cursorSr.sortingOrder = 1;
                // Keep cursor visible even when the chat input is empty (ChatWindow.LateUpdate disables inputFieldMask when empty).
                cursorSr.maskInteraction = SpriteMaskInteraction.None;

                _chatCursorBlinker = cursorObj.AddComponent<CharacterMarkBlinker>();
                _chatCursorBlinker.sr = cursorSr;
                cursorObj.SetActive(false);
            }

            if (existing == null)
            {
                _chatController = instance.gameObject.AddComponent<TextSelectionController>();
                _chatController.Init(
                    instance.inputField,
                    () => instance.GetMarkerPosition(),
                    index => instance.MoveCharMarker(index - instance.GetMarkerPosition()),
                    () =>
                    {
                        if (_chatCursorBlinker != null)
                        {
                            _chatCursorBlinker.EnableAndResetBlink();
                        }
                    },
                    guiSortingLayerId,
                    0,
                    SpriteMaskInteraction.VisibleInsideMask,
                    isReadOnly: false,
                    isHidden: false,
                    referenceText: instance.inputFieldPrompt,
                    boundsMaskTransform: instance.inputFieldMask
                );
                _wasChatActive = false;
                return _chatController;
            }

            _chatController = existing;
            return existing;
        }

        [HarmonyPatch("Update")]
        [HarmonyPostfix]
        private static void UpdatePostfix(ChatWindow __instance, bool ___textInputActive, int ___inputFieldMarker)
        {
            if (_chatCursorBlinker == null || _chatController == null)
            {
                EnsureAttached(__instance);
                if (_chatCursorBlinker == null || _chatController == null) return;
            }

            if (!___textInputActive)
            {
                if (_wasChatActive)
                {
                    _wasChatActive = false;
                    _chatCursorBlinker.gameObject.SetActive(false);
                    _chatController.ClearSelection();
                }
                return;
            }

            if (!_wasChatActive)
            {
                _wasChatActive = true;
                _chatCursorBlinker.gameObject.SetActive(true);
                _chatCursorBlinker.EnableAndResetBlink();
            }

            AdjustInputFieldPosition(__instance, ___inputFieldMarker);

            Vector3 caretPos = _chatController.GetCaretWorldPosition(___inputFieldMarker);
            _chatCursorBlinker.transform.position = new Vector3(
                caretPos.x,
                caretPos.y,
                __instance.inputField.transform.position.z - 0.01f
            );
        }

        [HarmonyPatch("MoveCharMarker")]
        [HarmonyPrefix]
        private static bool MoveCharMarkerPrefix(ChatWindow __instance, int n, ref int ___inputFieldMarker)
        {
            int length = __instance.inputField != null ? __instance.inputField.GetTextLength() : 0;
            ___inputFieldMarker = Mathf.Clamp(___inputFieldMarker + n, 0, length);
            return false;
        }

        [HarmonyPatch("AppendString")]
        [HarmonyPrefix]
        private static bool AppendStringPrefix(ChatWindow __instance, string input, ref int ___inputFieldMarker)
        {
            var pugText = __instance.inputField;
            if (pugText == null || string.IsNullOrEmpty(input))
            {
                return false;
            }

            string current = pugText.GetText() ?? string.Empty;
            if (current.Length >= MaxChatLength)
            {
                return false;
            }

            int remaining = MaxChatLength - current.Length;
            if (input.Length > remaining)
            {
                input = input.Substring(0, remaining);
            }

            int marker = Mathf.Clamp(___inputFieldMarker, 0, current.Length);
            string updated = marker == current.Length
                ? current + input
                : current.Insert(marker, input);

            pugText.SetText(updated);
            ___inputFieldMarker = marker + input.Length;
            pugText.Render(false, true);
            AdjustInputFieldPosition(__instance, ___inputFieldMarker);
            __instance.WasAutoActivated = false;

            return false;
        }

        [HarmonyPatch("AdjustInputFieldPosition")]
        [HarmonyPrefix]
        private static bool AdjustInputFieldPosition(ChatWindow __instance, int ___inputFieldMarker)
        {
            if (__instance.inputField == null || __instance.inputFieldMask == null)
            {
                return false;
            }

            int length = __instance.inputField.GetTextLength();
            int marker = Mathf.Clamp(___inputFieldMarker, 0, length);

            if (marker <= 0)
            {
                var pos0 = __instance.inputField.transform.localPosition;
                pos0.x = 0f;
                __instance.inputField.transform.localPosition = pos0;
                return false;
            }

            float visibleWidth = __instance.inputFieldMask.localScale.x / PixelsPerUnit;
            float margin = visibleWidth / 5f;
            float promptOffset = __instance.inputFieldPrompt != null
                ? __instance.inputFieldPrompt.transform.localPosition.x
                : 0f;

            var ends = __instance.inputField.localCharacterEndPositions;
            float caretLocalX = (ends != null && marker <= ends.Count)
                ? ends[marker - 1].x
                : __instance.inputField.dimensions.width;

            float charPos = caretLocalX - promptOffset;
            var localPos = __instance.inputField.transform.localPosition;
            localPos.x = -Mathf.Max(0f, charPos - visibleWidth + margin);
            __instance.inputField.transform.localPosition = localPos;

            return false;
        }
    }
}
