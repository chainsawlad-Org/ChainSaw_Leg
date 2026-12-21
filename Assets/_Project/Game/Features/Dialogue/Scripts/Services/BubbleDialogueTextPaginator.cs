
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace ChainSawLeg.Features.Dialogue
{
    public static class BubbleDialogueTextPaginator
    {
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

                if (textInfo.lineCount == 0)
                {
                    pages.Add(text);
                    return pages;
                }

                RectTransform rectTransform =
                    textComponent.rectTransform;

                Vector4 margins = textComponent.margin;

                float availableHeight =
                    rectTransform.rect.height -
                    margins.y -
                    margins.w;

                if (availableHeight <= 0f)
                {
                    pages.Add(text);
                    return pages;
                }

                int pageStartIndex = 0;
                int pageEndIndex = 0;

                float pageTop = 0f;
                float pageBottom = 0f;

                bool hasPageContent = false;

                for (int i = 0; i < textInfo.lineCount; i++)
                {
                    TMP_LineInfo line = textInfo.lineInfo[i];

                    if (line.characterCount == 0)
                        continue;

                    TMP_CharacterInfo firstCharacter =
                        textInfo.characterInfo[line.firstCharacterIndex];

                    TMP_CharacterInfo lastCharacter =
                        textInfo.characterInfo[line.lastCharacterIndex];

                    int lineEndIndex =
                        lastCharacter.index + lastCharacter.stringLength;

                    float lineTop = line.ascender;
                    float lineBottom = line.descender;

                    if (!hasPageContent)
                    {
                        pageTop = lineTop;
                        pageBottom = lineBottom;

                        pageEndIndex = lineEndIndex;

                        hasPageContent = true;
                        continue;
                    }

                    float newPageHeight =
                        pageTop - Mathf.Min(pageBottom, lineBottom);

                    if (newPageHeight > availableHeight)
                    {
                        AddPage(
                            pages,
                            text,
                            pageStartIndex,
                            pageEndIndex);

                        pageStartIndex = firstCharacter.index;

                        pageTop = lineTop;
                        pageBottom = lineBottom;
                        pageEndIndex = lineEndIndex;
                    }
                    else
                    {
                        pageBottom = Mathf.Min(
                            pageBottom,
                            lineBottom);

                        pageEndIndex = lineEndIndex;
                    }
                }

                if (hasPageContent)
                {
                    AddPage(
                        pages,
                        text,
                        pageStartIndex,
                        pageEndIndex);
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
                    endIndex - startIndex));
        }
    }
}
