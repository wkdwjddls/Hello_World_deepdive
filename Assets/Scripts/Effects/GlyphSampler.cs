using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>글자의 획을 따라 늘어선 점들을 구한다. 별을 늘어놓아 글자를 만드는 연출에 쓴다.</summary>
public static class GlyphSampler
{
    // SDF 글꼴에서 획의 가장자리 값. 획의 한가운데로 갈수록 커진다.
    private const float EdgeAlpha = 128f;

    // 가장 굵은 획의 이 비율보다 얕은 곳은 획의 모서리로 뻗은 잔가지로 보고 버린다.
    private const float MinDepth = 0.4f;

    // 획의 한가운데는 이만큼 떨어진 양옆보다 값이 뚜렷이 크다.
    private const int RidgeReach = 2;
    private const int RidgeDrop = 10;

    private static readonly Vector2Int[] Directions = { new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(1, 1), new Vector2Int(1, -1) };

    /// <summary>획의 한가운데를 따라 거의 같은 간격으로 점을 늘어놓는다.</summary>
    /// <param name="spacing">점 사이의 간격 (text의 로컬 단위).</param>
    /// <returns>text의 로컬 좌표.</returns>
    public static List<Vector2> TraceStrokes(TMP_Text text, float spacing)
    {
        text.ForceMeshUpdate(true);
        var points = new List<Vector2>();
        for (int i = 0; i < text.textInfo.characterCount; i++)
        {
            if (text.textInfo.characterInfo[i].isVisible)
            {
                AddPoints(text.textInfo.characterInfo[i], spacing, points);
            }
        }
        return points;
    }

    private static void AddPoints(TMP_CharacterInfo character, float spacing, List<Vector2> points)
    {
        Texture atlas = character.fontAsset.atlasTextures[character.textElement.glyph.atlasIndex];
        Vector2 uvMin = character.vertex_BL.uv;
        Vector2 uvSize = (Vector2)character.vertex_TR.uv - uvMin;
        int width = Mathf.Max(1, Mathf.RoundToInt(uvSize.x * atlas.width));
        int height = Mathf.Max(1, Mathf.RoundToInt(uvSize.y * atlas.height));
        Color32[] pixels = ReadPixels(atlas, uvMin, uvSize, width, height);

        Vector2 min = character.vertex_BL.position;
        Vector2 size = (Vector2)character.vertex_TR.position - min;
        List<Vector2> ridge = FindRidge(pixels, width, height);
        for (int i = 0; i < ridge.Count; i++)
        {
            ridge[i] = min + Vector2.Scale(ridge[i], size);
        }
        AddChain(ridge, spacing, points);
    }

    // 획의 한가운데에 있는 픽셀들 (0 ~ 1)
    private static List<Vector2> FindRidge(Color32[] pixels, int width, int height)
    {
        float deepest = EdgeAlpha;
        foreach (Color32 pixel in pixels)
        {
            deepest = Mathf.Max(deepest, pixel.a);
        }
        float threshold = Mathf.Lerp(EdgeAlpha, deepest, MinDepth);

        int AlphaAt(int x, int y) => x < 0 || y < 0 || x >= width || y >= height ? 0 : pixels[y * width + x].a;

        bool IsRidge(int x, int y)
        {
            int alpha = AlphaAt(x, y);
            foreach (Vector2Int way in Directions)
            {
                bool isPeak = alpha >= AlphaAt(x + way.x, y + way.y) && alpha >= AlphaAt(x - way.x, y - way.y);
                Vector2Int far = way * RidgeReach;
                int sides = Mathf.Max(AlphaAt(x + far.x, y + far.y), AlphaAt(x - far.x, y - far.y));
                if (isPeak && alpha - sides >= RidgeDrop)
                {
                    return true;
                }
            }
            return false;
        }

        var ridge = new List<Vector2>();
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                if (AlphaAt(x, y) >= threshold && IsRidge(x, y))
                {
                    ridge.Add(new Vector2((x + 0.5f) / width, (y + 0.5f) / height));
                }
            }
        }
        return ridge;
    }

    // 이미 놓은 점에서 간격만큼 떨어진 곳 가운데 가장 가까운 곳을 이어서 고른다. 아무 데나 고르면 점 사이가 들쭉날쭉해진다.
    private static void AddChain(List<Vector2> ridge, float spacing, List<Vector2> points)
    {
        var distances = new float[ridge.Count];
        System.Array.Fill(distances, float.MaxValue);
        int next = ridge.Count > 0 ? 0 : -1;
        while (next >= 0)
        {
            Vector2 chosen = ridge[next];
            points.Add(chosen);
            next = -1;
            for (int i = 0; i < ridge.Count; i++)
            {
                distances[i] = Mathf.Min(distances[i], Vector2.Distance(ridge[i], chosen));
                if (distances[i] >= spacing && (next < 0 || distances[i] < distances[next]))
                {
                    next = i;
                }
            }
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
