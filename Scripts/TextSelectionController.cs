using System;
using UnityEngine;

namespace ChatTweaks
{
    internal class TextSelectionController : MonoBehaviour
    {
        private const float PixelsPerUnit = 16f;
        private const float HalfPixelOffset = 0.03125f;
        private const float DefaultHighlightHeightPixels = 10f;
        // Vertical hit tolerance in world units for clicking inside a text field without a bounds mask.
        private const float ClickHalfHeight = 0.55f;
        private const float DoubleClickThreshold = 0.35f;
        private static readonly Color SelectionColor = new Color(1f, 1f, 1f, 0.25f);

        private static Sprite _leftPivotPixelSprite;
        private static Sprite _centerPivotPixelSprite;

        public PugText PugText { get; private set; }
        public bool IsReadOnly { get; private set; }
        public bool IsHidden { get; private set; }

        private Func<int> _getCaret;
        private Action<int> _setCaret;
        private Action _onResetBlink;
        private PugText _referenceText;
        private Transform _boundsMaskTransform;
        private float _fieldMaxWidth;

        private SpriteRenderer _highlightRenderer;
        private int _sortingLayerId;
        private int _sortingOrder;
        private SpriteMaskInteraction _maskInteraction;

        private int _selectionAnchor = -1;
        private bool _isDragging;
        private float _lastClickTime = -10f;
        private int _lastClickIndex = -1;

        public int CaretIndex
        {
            get => _getCaret != null ? _getCaret() : 0;
            set => _setCaret?.Invoke(value);
        }

        public bool HasSelection => _selectionAnchor >= 0 && _selectionAnchor != CaretIndex;

        public int SelectionStart => HasSelection ? Math.Min(_selectionAnchor, CaretIndex) : CaretIndex;

        public int SelectionEnd => HasSelection ? Math.Max(_selectionAnchor, CaretIndex) : CaretIndex;

        public static Sprite GetLeftPivotPixelSprite()
        {
            if (_leftPivotPixelSprite == null)
            {
                _leftPivotPixelSprite = CreateWhitePixelSprite(new Vector2(0f, 0.5f));
            }
            return _leftPivotPixelSprite;
        }

        public static Sprite GetCenterPivotPixelSprite()
        {
            if (_centerPivotPixelSprite == null)
            {
                _centerPivotPixelSprite = CreateWhitePixelSprite(new Vector2(0.5f, 0.5f));
            }
            return _centerPivotPixelSprite;
        }

        private static Sprite CreateWhitePixelSprite(Vector2 pivot)
        {
            var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();

            var sprite = Sprite.Create(tex, new Rect(0f, 0f, 1f, 1f), pivot, PixelsPerUnit);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        public void Init(
            PugText pugText,
            Func<int> getCaret,
            Action<int> setCaret,
            Action onResetBlink,
            int sortingLayerId,
            int sortingOrder,
            SpriteMaskInteraction maskInteraction,
            bool isReadOnly = false,
            bool isHidden = false,
            PugText referenceText = null,
            Transform boundsMaskTransform = null,
            float fieldMaxWidth = 0f)
        {
            PugText = pugText;
            _getCaret = getCaret;
            _setCaret = setCaret;
            _onResetBlink = onResetBlink;
            _referenceText = referenceText;
            _boundsMaskTransform = boundsMaskTransform;
            _fieldMaxWidth = fieldMaxWidth;
            IsReadOnly = isReadOnly;
            IsHidden = isHidden;
            _sortingLayerId = sortingLayerId;
            _sortingOrder = sortingOrder;
            _maskInteraction = maskInteraction;

            if (_highlightRenderer != null)
            {
                _highlightRenderer.sortingLayerID = sortingLayerId;
                _highlightRenderer.sortingOrder = sortingOrder;
                _highlightRenderer.maskInteraction = maskInteraction;
            }

            ClearSelection();
        }

        public void SetHidden(bool hidden)
        {
            IsHidden = hidden;
        }

        public void SetReadOnly(bool readOnly)
        {
            IsReadOnly = readOnly;
        }

        private void EnsureHighlightRenderer()
        {
            if (_highlightRenderer != null) return;

            var obj = new GameObject("ChatTweaksSelection");
            obj.transform.SetParent(transform, false);
            obj.layer = PugText != null ? PugText.gameObject.layer : gameObject.layer;

            _highlightRenderer = obj.AddComponent<SpriteRenderer>();
            _highlightRenderer.sprite = GetLeftPivotPixelSprite();
            _highlightRenderer.color = SelectionColor;
            _highlightRenderer.sortingLayerID = _sortingLayerId;
            _highlightRenderer.sortingOrder = _sortingOrder;
            _highlightRenderer.maskInteraction = _maskInteraction;
            obj.SetActive(false);
        }

        public void ResetCursorBlink()
        {
            _onResetBlink?.Invoke();
        }

        public void ClearSelection()
        {
            _selectionAnchor = -1;
            _isDragging = false;
            if (_highlightRenderer != null)
            {
                _highlightRenderer.gameObject.SetActive(false);
            }
        }

        public void HandleMouseInput()
        {
            if (PugText == null) return;

            if (Input.GetMouseButtonDown(0))
            {
                Vector2 mousePos = GetMouseUIPosition();
                if (!IsMouseInsideField(mousePos))
                {
                    _isDragging = false;
                    return;
                }

                int clickedIndex = GetCharIndexAtPosition(mousePos);
                float now = Time.unscaledTime;

                if (now - _lastClickTime <= DoubleClickThreshold && Math.Abs(clickedIndex - _lastClickIndex) <= 1)
                {
                    string text = PugText.GetText() ?? string.Empty;
                    if (text.Length > 0)
                    {
                        WordNavigation.GetWordRangeAt(text, clickedIndex, out int wordStart, out int wordEnd);
                        _selectionAnchor = wordStart;
                        CaretIndex = wordEnd;
                        _isDragging = false;
                        _lastClickTime = -10f;
                        ResetCursorBlink();
                        UpdateHighlightVisual();
                        return;
                    }
                }

                _lastClickTime = now;
                _lastClickIndex = clickedIndex;
                _selectionAnchor = clickedIndex;
                CaretIndex = clickedIndex;
                _isDragging = true;
                ResetCursorBlink();
                UpdateHighlightVisual();
            }
            else if (_isDragging && Input.GetMouseButton(0))
            {
                Vector2 mousePos = GetMouseUIPosition();
                int dragIndex = GetCharIndexAtPosition(mousePos);
                if (dragIndex != CaretIndex)
                {
                    CaretIndex = dragIndex;
                    ResetCursorBlink();
                    UpdateHighlightVisual();
                }
            }
            else if (_isDragging && Input.GetMouseButtonUp(0))
            {
                _isDragging = false;
                if (_selectionAnchor == CaretIndex)
                {
                    ClearSelection();
                }
            }
        }

        public void StartClickFromCurrentMouse()
        {
            if (PugText == null) return;
            Vector2 mousePos = GetMouseUIPosition();
            if (!IsMouseInsideField(mousePos)) return;

            int clickedIndex = GetCharIndexAtPosition(mousePos);
            _selectionAnchor = clickedIndex;
            CaretIndex = clickedIndex;
            _isDragging = true;
            _lastClickTime = Time.unscaledTime;
            _lastClickIndex = clickedIndex;
            ResetCursorBlink();
            UpdateHighlightVisual();
        }

        private static Vector2 GetMouseUIPosition()
        {
            var ui = Manager.ui;
            if (ui != null && ui.mouse != null)
            {
                if (ui.mouse.pointer != null)
                {
                    return ui.mouse.pointer.position;
                }
                return ui.mouse.GetMouseUIViewPosition();
            }

            var cam = Manager.camera != null ? Manager.camera.uiCamera : Camera.main;
            if (cam != null)
            {
                return cam.ScreenToWorldPoint(Input.mousePosition);
            }

            return Input.mousePosition;
        }

        private bool IsMouseInsideField(Vector2 uiWorldPos)
        {
            if (_boundsMaskTransform != null)
            {
                Vector3 center = _boundsMaskTransform.position;
                float halfW = Mathf.Abs(_boundsMaskTransform.lossyScale.x) / (2f * PixelsPerUnit);
                float halfH = Mathf.Abs(_boundsMaskTransform.lossyScale.y) / (2f * PixelsPerUnit);
                return uiWorldPos.x >= center.x - halfW && uiWorldPos.x <= center.x + halfW &&
                       uiWorldPos.y >= center.y - halfH && uiWorldPos.y <= center.y + halfH;
            }

            if (PugText == null) return false;

            Vector3 origin = GetCaretWorldPosition(0);
            float width = Mathf.Max(_fieldMaxWidth, PugText.dimensions.width, 4f);

            return uiWorldPos.x >= origin.x - 0.5f && uiWorldPos.x <= origin.x + width + 0.5f &&
                   uiWorldPos.y >= origin.y - ClickHalfHeight && uiWorldPos.y <= origin.y + ClickHalfHeight;
        }

        private int GetCharIndexAtPosition(Vector2 worldPos)
        {
            if (PugText == null) return 0;

            int textLength = PugText.GetTextLength();
            var ends = PugText.localCharacterEndPositions;
            int maxIndex = ends != null ? Math.Min(textLength, ends.Count) : 0;
            if (maxIndex <= 0)
            {
                return 0;
            }

            float baseX = GetCaretWorldPosition(0).x;
            int bestIndex = 0;
            float bestDist = Mathf.Abs(worldPos.x - baseX);

            for (int i = 1; i <= maxIndex; i++)
            {
                float dist = Mathf.Abs(worldPos.x - (baseX + ends[i - 1].x));
                if (dist < bestDist)
                {
                    bestDist = dist;
                    bestIndex = i;
                }
            }

            return bestIndex;
        }

        public void MoveByChars(int delta, bool extendSelection)
        {
            if (PugText == null) return;
            int length = PugText.GetTextLength();

            if (!extendSelection && HasSelection)
            {
                int collapsed = delta < 0 ? SelectionStart : SelectionEnd;
                ClearSelection();
                CaretIndex = Mathf.Clamp(collapsed, 0, length);
                ResetCursorBlink();
                return;
            }

            if (extendSelection && _selectionAnchor < 0)
            {
                _selectionAnchor = CaretIndex;
            }
            else if (!extendSelection)
            {
                ClearSelection();
            }

            CaretIndex = Mathf.Clamp(CaretIndex + delta, 0, length);
            ResetCursorBlink();
            UpdateHighlightVisual();
        }

        public void MoveByWord(int direction)
        {
            if (PugText == null) return;
            string text = PugText.GetText() ?? string.Empty;
            int current = Mathf.Clamp(CaretIndex, 0, text.Length);

            ClearSelection();
            CaretIndex = direction < 0
                ? WordNavigation.FindPreviousWordStart(text, current)
                : WordNavigation.FindNextWordEnd(text, current);
            ResetCursorBlink();
        }

        public void MoveToEdge(bool toEnd)
        {
            if (PugText == null) return;
            ClearSelection();
            CaretIndex = toEnd ? PugText.GetTextLength() : 0;
            ResetCursorBlink();
        }

        public string GetSelectedText()
        {
            if (!HasSelection || PugText == null) return string.Empty;
            string text = PugText.GetText() ?? string.Empty;
            int start = Mathf.Clamp(SelectionStart, 0, text.Length);
            int end = Mathf.Clamp(SelectionEnd, start, text.Length);
            return text.Substring(start, end - start);
        }

        public void CopySelection()
        {
            if (!HasSelection || IsHidden) return;
            GUIUtility.systemCopyBuffer = GetSelectedText();
        }

        public void CutSelection()
        {
            if (!HasSelection || IsHidden || IsReadOnly) return;
            GUIUtility.systemCopyBuffer = GetSelectedText();
            DeleteSelection();
        }

        public bool DeleteSelection()
        {
            if (!HasSelection || PugText == null || IsReadOnly) return false;

            string text = PugText.GetText() ?? string.Empty;
            int start = Mathf.Clamp(SelectionStart, 0, text.Length);
            int end = Mathf.Clamp(SelectionEnd, start, text.Length);
            int count = end - start;

            ClearSelection();
            if (count > 0)
            {
                PugText.SetText(text.Remove(start, count));
                PugText.Render(false, true);
            }

            CaretIndex = start;
            ResetCursorBlink();
            return true;
        }

        public Vector3 GetCaretWorldPosition(int charIndex)
        {
            if (PugText == null)
            {
                return transform.position;
            }

            float baseX = PugText.transform.position.x + PugText.dimensions.min.x + HalfPixelOffset;
            float baseY;

            if (PugText.dimensions.height > 0f)
            {
                baseY = PugText.transform.position.y + PugText.dimensions.center.y;
            }
            else if (_referenceText != null && _referenceText.dimensions.height > 0f)
            {
                baseY = _referenceText.transform.position.y + _referenceText.dimensions.center.y;
            }
            else
            {
                baseY = PugText.transform.position.y;
            }

            float offsetX = 0f;
            var ends = PugText.localCharacterEndPositions;
            if (charIndex > 0 && ends != null && ends.Count > 0)
            {
                int clamped = Mathf.Clamp(charIndex, 1, ends.Count);
                offsetX = ends[clamped - 1].x;
            }

            return new Vector3(baseX + offsetX, baseY, PugText.transform.position.z);
        }

        public void UpdateHighlightVisual()
        {
            if (PugText == null)
            {
                if (_highlightRenderer != null)
                {
                    _highlightRenderer.gameObject.SetActive(false);
                }
                return;
            }

            if (!HasSelection)
            {
                if (_highlightRenderer != null)
                {
                    _highlightRenderer.gameObject.SetActive(false);
                }
                return;
            }

            EnsureHighlightRenderer();

            Vector3 startPos = GetCaretWorldPosition(SelectionStart);
            Vector3 endPos = GetCaretWorldPosition(SelectionEnd);
            float minX = Mathf.Min(startPos.x, endPos.x);
            float maxX = Mathf.Max(startPos.x, endPos.x);
            float widthPixels = (maxX - minX) * PixelsPerUnit;

            if (widthPixels <= 0.01f)
            {
                _highlightRenderer.gameObject.SetActive(false);
                return;
            }

            float heightPixels = PugText.dimensions.height > 0f
                ? Mathf.Clamp(PugText.dimensions.height * PixelsPerUnit, DefaultHighlightHeightPixels, 16f)
                : DefaultHighlightHeightPixels;

            _highlightRenderer.transform.position = new Vector3(minX, startPos.y, PugText.transform.position.z);
            _highlightRenderer.transform.localScale = new Vector3(widthPixels, heightPixels, 1f);
            _highlightRenderer.gameObject.SetActive(true);
        }

        private void LateUpdate()
        {
            if (_highlightRenderer != null && _highlightRenderer.gameObject.activeSelf)
            {
                UpdateHighlightVisual();
            }
        }

        private void OnDisable()
        {
            ClearSelection();
            if (TypingInputPatch.ActiveController == this)
            {
                TypingInputPatch.ActiveController = null;
            }
        }
    }
}
