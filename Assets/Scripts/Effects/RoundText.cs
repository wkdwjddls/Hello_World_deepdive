using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>방울이나 수정구처럼 둥근 곳에 글을 넣는다. 길면 낱말 사이에서 줄을 바꾸고, 그래도 넘치면 글자를 줄인다.</summary>
public static class RoundText
{
    private const float SmallestSize = 10f;

    /// <summary>모든 줄이 원 안에 들어가는 가장 큰 크기로 글을 놓는다. 원은 줄이 많을수록 한 줄이 짧아야 한다.</summary>
    /// <param name="radius">글자가 벗어날 수 없는 원의 반지름.</param>
    /// <param name="largest">글자의 가장 큰 크기.</param>
    public static void Fit(TMP_Text label, string text, float radius, float largest)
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
            // 글자를 줄이는 대신 원을 키워서 견준다.
            float reach = radius * largest / size;
            for (int count = 1; count <= words.Length; count++)
            {
                float half = letter.y * count * 0.5f;
                if (half >= reach)
                {
                    break;
                }
                List<string> lines = Wrap(words, widths, space, 2f * Mathf.Sqrt(reach * reach - half * half));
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
