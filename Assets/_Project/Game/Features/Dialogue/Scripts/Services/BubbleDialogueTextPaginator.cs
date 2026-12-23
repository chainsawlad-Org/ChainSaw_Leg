
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace ChainSawLeg.Features.Dialogue
{
    public static class BubbleDialogueTextPaginator
    {
        private const int MaxLinesPerPage = 4;

        public static List<string> CreatePages(
            TMP_Text textComponent,
            string text)
        {
            List<string> pages = new List<string>();

            if (textComponent == null || string.IsNullOrEmpty(text))
                return pages;

            string previousText = textComponent.text;

            int previousMaxVisibleCharacters =
                textComponent.maxVisibleCharacters;

            try
            {
                textComponent.text = text;
                textComponent.maxVisibleCharacters = int.MaxValue;

                textComponent.ForceMeshUpdate();

                TMP_TextInfo textInfo = textComponent.textInfo;

                if (textInfo.lineCount <= MaxLinesPerPage)
                {
                    pages.Add(text);
                    return pages;
                }

                int lineIndex = 0;
                int pageStartIndex = 0;

                while (lineIndex < textInfo.lineCount)
                {
                    int lastLineIndex = Mathf.Min(
                        lineIndex + MaxLinesPerPage - 1,
                        textInfo.lineCount - 1);

                    TMP_LineInfo lastLine =
                        textInfo.lineInfo[lastLineIndex];

                    int maxEndIndex = GetLineEndIndex(
                        textInfo,
                        lastLine);

                    if (maxEndIndex <= pageStartIndex)
                        break;

                    int pageEndIndex = FindSentenceBoundary(
                        text,
                        pageStartIndex,
                        maxEndIndex);

                    if (pageEndIndex <= pageStartIndex)
                    {
                        pageEndIndex = FindWordBoundary(
                            text,
                            pageStartIndex,
                            maxEndIndex);
                    }

                    if (pageEndIndex <= pageStartIndex)
                        pageEndIndex = maxEndIndex;

                    AddPage(
                        pages,
                        text,
                        pageStartIndex,
                        pageEndIndex);

                    pageStartIndex = pageEndIndex;

                    while (pageStartIndex < text.Length &&
                           char.IsWhiteSpace(text[pageStartIndex]))
                    {
                        pageStartIndex++;
                    }

                    lineIndex = FindNextLineIndex(
                        textInfo,
                        pageStartIndex);
                }

                if (pageStartIndex < text.Length)
                {
                    AddPage(
                        pages,
                        text,
                        pageStartIndex,
                        text.Length);
                }

                if (pages.Count == 0)
                    pages.Add(text);

                return pages;
            }
            finally
            {
                textComponent.text = previousText;

                textComponent.maxVisibleCharacters =
                    previousMaxVisibleCharacters;

                textComponent.ForceMeshUpdate();
            }
        }

        private static int GetLineEndIndex(
            TMP_TextInfo textInfo,
            TMP_LineInfo line)
        {
            if (line.characterCount <= 0)
                return 0;

            TMP_CharacterInfo lastCharacter =
                textInfo.characterInfo[line.lastCharacterIndex];

            return lastCharacter.index +
                   lastCharacter.stringLength;
        }

        private static int FindSentenceBoundary(
            string text,
            int startIndex,
            int endIndex)
        {
            int result = -1;

            for (int i = startIndex; i < endIndex; i++)
            {
                char character = text[i];

                if (character != '.' &&
                    character != '!' &&
                    character != '?' &&
                    character != '…')
                {
                    continue;
                }

                int nextIndex = i + 1;

                while (nextIndex < endIndex &&
                       IsClosingPunctuation(text[nextIndex]))
                {
                    nextIndex++;
                }

                if (nextIndex >= text.Length ||
                    char.IsWhiteSpace(text[nextIndex]))
                {
                    result = nextIndex;
                }
            }

            return result;
        }

        private static bool IsClosingPunctuation(char character)
        {
            return character == '"' ||
                   character == '\'' ||
                   character == '»' ||
                   character == ')' ||
                   character == ']' ||
                   character == '}';
        }

        private static int FindWordBoundary(
            string text,
            int startIndex,
            int endIndex)
        {
            int result = -1;

            for (int i = startIndex; i < endIndex; i++)
            {
                if (char.IsWhiteSpace(text[i]))
                    result = i;
            }

            return result;
        }

        private static int FindNextLineIndex(
            TMP_TextInfo textInfo,
            int pageStartIndex)
        {
            for (int i = 0; i < textInfo.lineCount; i++)
            {
                TMP_LineInfo line = textInfo.lineInfo[i];

                if (line.characterCount <= 0)
                    continue;

                TMP_CharacterInfo firstCharacter =
                    textInfo.characterInfo[line.firstCharacterIndex];

                if (firstCharacter.index >= pageStartIndex)
                    return i;
            }

            return textInfo.lineCount;
        }

        private static void AddPage(
            List<string> pages,
            string source,
            int startIndex,
            int endIndex)
        {
            if (endIndex <= startIndex)
                return;

            pages.Add(
                source.Substring(
                    startIndex,
                    endIndex - startIndex).Trim());
        }
    }
}
