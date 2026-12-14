using System;
using System.Text;

namespace ChatTweaks
{
    internal static class WordNavigation
    {
        public static int FindPreviousWordStart(string text, int caretIndex)
        {
            if (string.IsNullOrEmpty(text) || caretIndex <= 0)
            {
                return 0;
            }

            int i = Math.Min(caretIndex, text.Length);

            while (i > 0 && char.IsWhiteSpace(text[i - 1]))
            {
                i--;
            }

            if (i <= 0)
            {
                return 0;
            }

            if (IsWordChar(text[i - 1]))
            {
                while (i > 0 && IsWordChar(text[i - 1]))
                {
                    i--;
                }
            }
            else
            {
                while (i > 0 && !char.IsWhiteSpace(text[i - 1]) && !IsWordChar(text[i - 1]))
                {
                    i--;
                }
            }

            return i;
        }

        public static int FindNextWordEnd(string text, int caretIndex)
        {
            if (string.IsNullOrEmpty(text) || caretIndex >= text.Length)
            {
                return text?.Length ?? 0;
            }

            int i = Math.Max(0, caretIndex);

            while (i < text.Length && char.IsWhiteSpace(text[i]))
            {
                i++;
            }

            if (i >= text.Length)
            {
                return text.Length;
            }

            if (IsWordChar(text[i]))
            {
                while (i < text.Length && IsWordChar(text[i]))
                {
                    i++;
                }
            }
            else
            {
                while (i < text.Length && !char.IsWhiteSpace(text[i]) && !IsWordChar(text[i]))
                {
                    i++;
                }
            }

            return i;
        }

        public static void GetWordRangeAt(string text, int index, out int start, out int end)
        {
            if (string.IsNullOrEmpty(text))
            {
                start = 0;
                end = 0;
                return;
            }

            int pos = Math.Max(0, Math.Min(index, text.Length - 1));
            start = pos;
            end = pos + 1;

            if (char.IsWhiteSpace(text[pos]))
            {
                while (start > 0 && char.IsWhiteSpace(text[start - 1])) start--;
                while (end < text.Length && char.IsWhiteSpace(text[end])) end++;
            }
            else if (IsWordChar(text[pos]))
            {
                while (start > 0 && IsWordChar(text[start - 1])) start--;
                while (end < text.Length && IsWordChar(text[end])) end++;
            }
            else
            {
                while (start > 0 && !char.IsWhiteSpace(text[start - 1]) && !IsWordChar(text[start - 1])) start--;
                while (end < text.Length && !char.IsWhiteSpace(text[end]) && !IsWordChar(text[end])) end++;
            }
        }

        public static string FilterPrintable(string raw)
        {
            if (string.IsNullOrEmpty(raw))
            {
                return string.Empty;
            }

            var sb = new StringBuilder(raw.Length);
            for (int i = 0; i < raw.Length; i++)
            {
                char c = raw[i] == '\u3000' ? ' ' : raw[i];
                if (char.IsControl(c))
                {
                    continue;
                }
                sb.Append(c);
            }

            return sb.ToString();
        }

        private static bool IsWordChar(char c)
        {
            return char.IsLetterOrDigit(c) || c == '_';
        }
    }
}
