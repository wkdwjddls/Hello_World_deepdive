using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>글자 획 위의 점들을 뽑는다. 입자를 모아 글자를 만드는 연출에 쓴다.</summary>
public static class GlyphSampler
{
    // SDF 글꼴에서 이 값을 넘으면 획의 안쪽이다.
    private const byte InsideAlpha = 140;

    /// <returns>text의 로컬 좌표. 글자마다 고르게 나누어 모두 count개 안팎이 된다.</returns>
    public static List<Vector2> Sample(TMP_Text text, int count)
    {
        text.ForceMeshUpdate(true);
        var visible = new List<TMP_CharacterInfo>();
        for (int i = 0; i < text.textInfo.characterCount; i++)
        {
            if (text.textInfo.characterInfo[i].isVisible)
            {
                visible.Add(text.textInfo.characterInfo[i]);
            }
        }

        var points = new List<Vector2>();
        foreach (TMP_CharacterInfo character in visible)
        {
            AddPoints(character, Mathf.CeilToInt((float)count / visible.Count), points);
        }
        return points;
    }

    private static void AddPoints(TMP_CharacterInfo character, int count, List<Vector2> points)
    {
        Texture atlas = character.fontAsset.atlasTextures[character.textElement.glyph.atlasIndex];
        Vector2 uvMin = character.vertex_BL.uv;
        Vector2 uvSize = (Vector2)character.vertex_TR.uv - uvMin;
        int width = Mathf.Max(1, Mathf.RoundToInt(uvSize.x * atlas.width));
        int height = Mathf.Max(1, Mathf.RoundToInt(uvSize.y * atlas.height));
        Color32[] pixels = ReadPixels(atlas, uvMin, uvSize, width, height);

        var inside = new List<Vector2>();
        for (int i = 0; i < pixels.Length; i++)
        {
            if (pixels[i].a > InsideAlpha)
            {
                inside.Add(new Vector2((i % width + 0.5f) / width, (i / width + 0.5f) / height));
            }
        }
        if (inside.Count == 0)
        {
            return;
        }

        // 획 전체에 고르게 퍼지도록 일정한 간격으로 뽑는다.
        Vector2 min = character.vertex_BL.position;
        Vector2 size = (Vector2)character.vertex_TR.position - min;
        for (int i = 0; i < count; i++)
        {
            int index = Mathf.Min(inside.Count - 1, (int)((i + Random.value) * inside.Count / count));
            points.Add(min + Vector2.Scale(inside[index], size));
        }
    }

    // 글꼴 그림은 바로 읽을 수 없으므로 필요한 부분만 옮겨 그린 뒤 읽는다.
    private static Color32[] ReadPixels(Texture atlas, Vector2 uvMin, Vector2 uvSize, int width, int height)
    {
        RenderTexture previous = RenderTexture.active;
        RenderTexture target = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
        Graphics.Blit(atlas, target, uvSize, uvMin);

        RenderTexture.active = target;
        var copy = new Texture2D(width, height, TextureFormat.RGBA32, false);
        copy.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        Color32[] pixels = copy.GetPixels32();

        RenderTexture.active = previous;
        RenderTexture.ReleaseTemporary(target);
        Object.Destroy(copy);
        return pixels;
    }
}
