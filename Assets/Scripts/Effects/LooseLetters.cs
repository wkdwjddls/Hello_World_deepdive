using TMPro;
using UnityEngine;

/// <summary>
/// 글자를 하나씩 떼어 높이, 기울기, 크기가 조금씩 다르게 놓는다. 아지랑이처럼 일렁이게 하거나, 둥근 면을 따라 둘러 놓을 수도 있다.
/// </summary>
[RequireComponent(typeof(TMP_Text))]
public class LooseLetters : MonoBehaviour
{
    // 글자마다 일렁이는 때가 어긋나는 정도
    private const float PhaseStep = 1.3f;

    // 빛줄기일 때 글자마다 이 높이의 한 줄만 위아래로 늘여 보여준다 (0 = 글자의 아래, 1 = 위).
    private const float StreakRow = 0.5f;

    // 빛줄기가 글자보다 위로 더 솟는 정도 (글자의 높이가 1)
    private const float StreakRise = 0.5f;

    [Header("흐트러진 정도")]
    [Tooltip("위아래로 어긋나는 최대 거리. 번갈아 오르내린다")]
    [SerializeField, Min(0f)] private float height = 8f;
    [Tooltip("기우는 최대 각도")]
    [SerializeField, Min(0f)] private float tilt = 7f;
    [Tooltip("커지거나 작아지는 최대 비율")]
    [SerializeField, Range(0f, 0.5f)] private float sizeChange = 0.1f;

    [Header("일렁임 (0이면 움직이지 않는다)")]
    [SerializeField, Min(0f)] private float waveHeight;
    [Tooltip("글자의 위쪽이 좌우로 흔들리는 거리")]
    [SerializeField, Min(0f)] private float waveLean;
    [SerializeField, Min(0f)] private float waveSpeed = 3f;
    [Tooltip("밝기가 흔들리는 정도")]
    [SerializeField, Range(0f, 1f)] private float flicker;

    [Header("둥근 면")]
    [Tooltip("글자를 두를 공의 반지름. 0이면 평평하다")]
    [SerializeField, Min(0f)] private float radius;

    private TMP_Text label;

    /// <summary>공이 돌아간 각도(라디안). 0이면 글이 정면에 온다. 뒤로 넘어간 글자는 보이지 않는다.</summary>
    public float Turn { get; set; }

    /// <summary>글자의 모양이 드러난 정도 (0 ~ 1). 0이면 위로 번진 빛줄기만 보여 무슨 글자인지 읽을 수 없다.</summary>
    public float Form { get; set; } = 1f;

    private void OnEnable()
    {
        label = GetComponent<TMP_Text>();
        label.OnPreRenderText += Arrange;
    }

    private void OnDisable()
    {
        label.OnPreRenderText -= Arrange;
    }

    // 메시를 다시 만들면 글자가 제자리로 돌아오고, 곧바로 Arrange가 불린다.
    private void LateUpdate() => label.ForceMeshUpdate();

    private void Arrange(TMP_TextInfo info)
    {
        for (int i = 0; i < info.characterCount; i++)
        {
            TMP_CharacterInfo letter = info.characterInfo[i];
            if (letter.isVisible)
            {
                Arrange(info.meshInfo[letter.materialReferenceIndex], letter, i);
            }
        }
    }

    private void Arrange(TMP_MeshInfo mesh, TMP_CharacterInfo letter, int index)
    {
        float side = index % 2 == 0 ? 1f : -1f;
        float scale = 1f + sizeChange * Mathf.Lerp(-1f, 1f, Noise(index, 2));
        Quaternion rotation = Quaternion.Euler(0f, 0f, tilt * Mathf.Lerp(-1f, 1f, Noise(index, 1)));

        float time = Time.time * waveSpeed + index * PhaseStep;
        float sway = Mathf.Sin(time) * 0.65f + Mathf.Sin(time * 1.9f + 1f) * 0.35f;
        float lean = Mathf.Sin(time * 1.3f + 0.7f) * waveLean;

        Vector2 center = (letter.bottomLeft + letter.topRight) * 0.5f;
        Vector2 place = center;
        place.y += side * height * Mathf.Lerp(0.35f, 1f, Noise(index, 0)) + sway * waveHeight;

        float width = 1f;
        if (radius > 0f)
        {
            float angle = center.x / radius + Turn;
            place.x = Mathf.Sin(angle) * radius;
            width = Mathf.Max(0f, Mathf.Cos(angle));
        }

        float alpha = width * (1f - flicker * Mathf.PerlinNoise(index * 3.7f, Time.time * waveSpeed));
        float streak = 1f - Form;
        float row = Mathf.Lerp(mesh.uvs0[letter.vertexIndex].y, mesh.uvs0[letter.vertexIndex + 1].y, StreakRow);
        float rise = (letter.topRight.y - letter.bottomLeft.y) * StreakRise * streak;
        for (int corner = 0; corner < 4; corner++)
        {
            int vertex = letter.vertexIndex + corner;
            // 1번과 2번이 위쪽 꼭짓점이다.
            bool isTop = corner == 1 || corner == 2;
            Vector2 offset = rotation * (((Vector2)mesh.vertices[vertex] - center) * scale);
            offset.x = (offset.x + (isTop ? lean : 0f)) * width;
            offset.y += isTop ? rise : 0f;
            mesh.vertices[vertex] = place + offset;
            Color32 color = mesh.colors32[vertex];
            // 빛줄기는 위로 갈수록 사그라진다.
            color.a = (byte)(color.a * alpha * (isTop ? Form : 1f));
            mesh.colors32[vertex] = color;
            mesh.uvs0[vertex].y = Mathf.Lerp(mesh.uvs0[vertex].y, row, streak);
        }
    }

    // 같은 낱말은 언제나 같은 모양으로 흐트러진다.
    private float Noise(int index, int kind)
    {
        float value = Mathf.Sin(label.text[0] * 0.37f + index * 78.233f + kind * 37.719f) * 43758.547f;
        return value - Mathf.Floor(value);
    }
}
