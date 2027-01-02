using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>방울이나 수정구처럼 둥근 곳, 또는 밤하늘처럼 네모난 곳에 글을 넣는다. 길면 낱말 사이에서 줄을 바꾸고, 그래도 넘치면 글자를 줄인다.</summary>
public static class RoundText
{
    private const float SmallestSize = 10f;

    // 네모난 곳에 넣을 때 한글 한 글자의 높이와, 줄 사이의 거리 (글자의 크기가 1)
    private const float LetterHeight = 1f;
    private const float LineStep = 1.1f;

    /// <summary>모든 줄이 원 안에 들어가는 가장 큰 크기로 글을 놓는다. 원은 줄이 많을수록 한 줄이 짧아야 한다.</summary>
    /// <param name="radius">글자가 벗어날 수 없는 원의 반지름.</param>
    /// <param name="largest">글자의 가장 큰 크기.</param>
    public static void Fit(TMP_Text label, string text, float radius, float largest)
    {
        Place(label, text, largest, (count, scale, lineHeight) =>
        {
            float reach = radius * scale;
            float half = lineHeight * count * 0.5f;
            return half < reach ? 2f * Mathf.Sqrt(reach * reach - half * half) : 0f;
        });
    }

    /// <summary>모든 줄이 네모 안에 들어가는 가장 큰 크기로 글을 놓는다.</summary>
    /// <param name="area">글자가 벗어날 수 없는 네모의 크기.</param>
    /// <param name="largest">글자의 가장 큰 크기.</param>
    public static void FitBox(TMP_Text label, string text, Vector2 area, float largest)
    {
        // 글꼴의 줄 간격은 넓어서, 두 줄이 되어도 글자를 크게 보이도록 좁힌다.
        label.lineSpacing = (LineStep - label.font.faceInfo.lineHeight / label.font.faceInfo.pointSize) * 100f;
        Place(label, text, largest, (count, scale, _) =>
        {
            float height = largest * (LetterHeight + LineStep * (count - 1));
            return height <= area.y * scale ? area.x * scale : 0f;
        });
    }

    // room은 줄의 수, 글자를 줄이는 대신 자리를 키우는 비율, 한 줄의 높이를 받아 한 줄에 쓸 수 있는 폭을 돌려준다. 높이가 넘치면 0이다.
    private static void Place(TMP_Text label, string text, float largest, Func<int, float, float, float> room)
    {
        label.enableAutoSizing = false;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.fontSize = largest;

        // 글자의 폭과 높이는 크기에 비례하므로 가장 큰 크기에서 한 번만 잰다.
        string[] words = (text ?? string.Empty).Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
        float[] widths = Array.ConvertAll(words, word => label.GetPreferredValues(word).x);
        Vector2 letter = label.GetPreferredValues("가");
        float space = label.GetPreferredValues("가 가").x - letter.x * 2f;

        for (float size = largest; size >= SmallestSize; size--)
        {
            // 글자를 줄이는 대신 자리를 키워서 견준다.
            float scale = largest / size;
            for (int count = 1; count <= words.Length; count++)
            {
                float limit = room(count, scale, letter.y);
                if (limit <= 0f)
                {
                    break;
                }
                List<string> lines = Wrap(words, widths, space, limit);
                if (lines != null && lines.Count <= count)
                {
                    label.fontSize = size;
                    label.text = string.Join("\n", lines);
                    return;
                }
            }
        }
        label.fontSize = SmallestSize;
        label.text = string.Join("\n", words);
    }

    // 낱말 사이에서만 줄을 바꾼다. 한 줄에 들어가지 않는 낱말이 있으면 null.
    private static List<string> Wrap(string[] words, float[] widths, float space, float limit)
    {
        var lines = new List<string>();
        float width = 0f;
        for (int i = 0; i < words.Length; i++)
        {
            if (widths[i] > limit)
            {
                return null;
            }
            if (lines.Count > 0 && width + space + widths[i] <= limit)
            {
                lines[lines.Count - 1] += " " + words[i];
                width += space + widths[i];
            }
            else
            {
                lines.Add(words[i]);
                width = widths[i];
            }
        }
        return lines;
    }
}
