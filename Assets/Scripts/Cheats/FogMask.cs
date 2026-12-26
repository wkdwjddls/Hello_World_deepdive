using UnityEngine;

/// <summary>둥근 구슬 안에 안개가 얼마나 남았는지를 칸마다 기억한다. 닦은 자리만 걷힌다.</summary>
public class FogMask
{
    private const int Size = 64;

    // 손끝의 반지름을 이만큼으로 나눈 간격마다 한 번씩 닦는다.
    private const float StampsPerRadius = 3f;

    private readonly float[] amounts = new float[Size * Size];
    private readonly byte[] pixels = new byte[Size * Size];

    public FogMask()
    {
        Texture = new Texture2D(Size, Size, TextureFormat.R8, false, true) { wrapMode = TextureWrapMode.Clamp };
        Fill();
    }

    /// <summary>안개의 양을 담은 그림 (빨강 값이 1이면 가득).</summary>
    public Texture2D Texture { get; }

    /// <summary>걷힌 비율 (0 ~ 1).</summary>
    public float Cleared { get; private set; }

    public void Fill()
    {
        for (int i = 0; i < amounts.Length; i++)
        {
            amounts[i] = 1f;
        }
        Apply();
    }

    /// <summary>from에서 to까지 닦는다. 구슬 가운데가 (0, 0), 가장자리까지의 거리가 1이다.</summary>
    /// <param name="strength">한 번 닦을 때 걷히는 비율. 같은 거리를 여러 번에 나눠 문질러도 걷히는 양은 같다.</param>
    public void Wipe(Vector2 from, Vector2 to, float radius, float strength)
    {
        float stamps = Vector2.Distance(from, to) / (radius / StampsPerRadius);
        int count = Mathf.CeilToInt(stamps);
        if (count == 0)
        {
            return;
        }

        float share = 1f - Mathf.Pow(1f - strength, stamps / count);
        for (int i = 1; i <= count; i++)
        {
            Stamp(Vector2.Lerp(from, to, (float)i / count), radius, share);
        }
        Apply();
    }

    /// <summary>그 자리에 남은 안개의 양 (0 ~ 1). 좌표는 Wipe()와 같다.</summary>
    public float AmountAt(Vector2 position)
    {
        int x = Mathf.Clamp((int)((position.x + 1f) * 0.5f * Size), 0, Size - 1);
        int y = Mathf.Clamp((int)((position.y + 1f) * 0.5f * Size), 0, Size - 1);
        return amounts[y * Size + x];
    }

    private void Stamp(Vector2 center, float radius, float strength)
    {
        for (int i = 0; i < amounts.Length; i++)
        {
            float distance = Vector2.Distance(PositionOf(i), center) / radius;
            if (distance < 1f)
            {
                amounts[i] *= 1f - strength * Mathf.SmoothStep(1f, 0f, distance);
            }
        }
    }

    private void Apply()
    {
        float left = 0f;
        int count = 0;
        for (int i = 0; i < amounts.Length; i++)
        {
            pixels[i] = (byte)Mathf.RoundToInt(amounts[i] * 255f);
            if (PositionOf(i).sqrMagnitude < 1f)
            {
                left += amounts[i];
                count++;
            }
        }
        Cleared = 1f - left / count;
        Texture.LoadRawTextureData(pixels);
        Texture.Apply(false);
    }

    private static Vector2 PositionOf(int index)
    {
        return new Vector2(index % Size + 0.5f, index / Size + 0.5f) / Size * 2f - Vector2.one;
    }
}
