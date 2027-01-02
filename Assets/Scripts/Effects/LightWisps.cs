using UnityEngine;
using UnityEngine.UI;

/// <summary>아지랑이처럼 휘며 피어오르는 부드러운 불빛 여러 가닥. 무엇이 숨어 있는지 드러내지 않도록 모양은 언제나 글자와 상관없다.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public class LightWisps : MaskableGraphic
{
    private const int Count = 18;
    // 한 가닥을 위아래로 나누는 수. 클수록 매끄럽게 휜다.
    private const int Rows = 20;

    // 불빛이 퍼지는 폭과 높이
    private const float Spread = 540f;
    private const float Height = 230f;

    // 가닥의 가운데에서 가장자리까지의 자리와 진하기. 가장자리로 갈수록 부드럽게 사라진다.
    private static readonly float[] Sides = { -1f, -0.5f, 0f, 0.5f, 1f };
    private static readonly float[] SideAlphas = { 0f, 0.35f, 1f, 0.35f, 0f };

    private float strength;

    /// <summary>불빛의 진하기 (0 ~ 1). 0이면 보이지 않는다.</summary>
    public float Strength
    {
        get => strength;
        set
        {
            if (strength != value)
            {
                strength = value;
                SetVerticesDirty();
            }
        }
    }

    private void Update()
    {
        if (strength > 0f)
        {
            SetVerticesDirty();
        }
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (strength <= 0f)
        {
            return;
        }
        for (int i = 0; i < Count; i++)
        {
            AddWisp(mesh, i, Time.time);
        }
    }

    // 아래는 둥글고 위로 갈수록 가늘어지는 가닥 하나. 위쪽일수록 좌우로 크게 휜다.
    private void AddWisp(VertexHelper mesh, int index, float time)
    {
        float phase = Noise(index, 4) * Mathf.PI * 2f;
        float place = (index + 0.5f) / Count - 0.5f + (Noise(index, 0) - 0.5f) * 0.07f;
        float thinness = 1f - Noise(index, 3);

        // 가운데 가닥일수록 높이 솟고, 가는 가닥일수록 밝다.
        float height = Height * Mathf.Lerp(0.55f, 1f, Noise(index, 1)) * (1f - 2.2f * place * place) * (1f + 0.15f * Mathf.Sin(time * 1.7f + phase));
        float halfWidth = Mathf.Lerp(30f, 10f, thinness);
        float flicker = Mathf.Lerp(0.6f, 1f, 0.5f + 0.5f * Mathf.Sin(time * 2.6f + phase * 3f));
        float brightness = strength * Mathf.Lerp(0.45f, 1f, thinness) * flicker;
        var bottom = new Vector2(place * Spread + Mathf.Sin(time * 0.5f + phase) * 18f, -Height * 0.5f + Noise(index, 2) * 40f);

        for (int row = 0; row <= Rows; row++)
        {
            float way = (float)row / Rows;
            float body = Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.Pow(way, 0.6f)));
            float sway = Mathf.Sin(time * 2.2f + phase - way * 5f) * 24f + Mathf.Sin(time * 1.3f + phase * 2f - way * 3f) * 18f;
            for (int side = 0; side < Sides.Length; side++)
            {
                Color tint = color;
                tint.a *= brightness * body * SideAlphas[side];
                int vertex = mesh.currentVertCount;
                mesh.AddVert(bottom + new Vector2(way * sway + Sides[side] * halfWidth * body, way * height), tint, Vector2.zero);
                if (row > 0 && side > 0)
                {
                    int below = vertex - Sides.Length;
                    mesh.AddTriangle(below - 1, vertex - 1, vertex);
                    mesh.AddTriangle(below - 1, vertex, below);
                }
            }
        }
    }

    // 가닥마다 정해진 0 ~ 1의 값
    private static float Noise(int index, int kind)
    {
        float value = Mathf.Sin(index * 78.233f + kind * 37.719f + 1f) * 43758.547f;
        return value - Mathf.Floor(value);
    }
}
