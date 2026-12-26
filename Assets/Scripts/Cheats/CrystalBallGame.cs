using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 구슬 컨닝. 수정 구슬을 문질러 안개를 걷으면, 단어가 자음과 모음으로 흩어져 떠다니고 그 사이에 알파벳이 섞여 있다.
/// 알파벳과 같은 키를 눌러 모두 없애고 안개를 걷으면, 자음과 모음이 모여 단어가 된다.
/// </summary>
public class CrystalBallGame : CheatGame, IDragHandler
{
    // 이만큼 문지를 때마다 반짝임이 튄다.
    private const float SparkDistance = 140f;

    // 문지르기 전에도 은은하게 빛나는 밝기
    private const float IdleGlow = 0.16f;

    // 충분히 걷은 뒤 남은 안개가 사라지는 시간(초)
    private const float ClearDuration = 0.4f;

    // 손을 멈춘 뒤 문지르는 소리가 잦아드는 시간(초)
    private const float QuietDuration = 0.25f;

    // 안개가 이보다 옅어야 그 자리의 글자를 알아본 것으로 본다.
    private const float VisibleFog = 0.6f;

    // 겹친 글자가 서로 밀려나는 빠르기
    private const float PushSpeed = 4f;

    // 글자를 고르게 흩어 놓는 각도 (황금각)
    private const float SpreadAngle = 137.5f;

    [Header("안개")]
    [Tooltip("안개를 이만큼 걷으면 나머지도 저절로 걷힌다 (1 = 전부)")]
    [SerializeField, Range(0.1f, 1f)] private float requiredClear = 0.8f;
    [Tooltip("한 번에 닦이는 넓이 (구슬 반지름의 몇 배인지)")]
    [SerializeField, Range(0.05f, 1f)] private float brushRadius = 0.34f;
    [Tooltip("닦이는 정도. 클수록 적게 문질러도 걷힌다")]
    [SerializeField, Range(0.01f, 1f)] private float brushStrength = 0.34f;
    [Tooltip("구슬 부분의 영역. 이 원 안에서 문질러야 한다")]
    [SerializeField] private RectTransform ball;
    [Tooltip("UI/CrystalFog 셰이더를 쓰는 안개 그림. 글자보다 앞에 둔다")]
    [SerializeField] private RawImage fog;
    [SerializeField] private Image glow;
    [Tooltip("문지르는 손끝에서 튀는 반짝임")]
    [SerializeField] private ParticleStyle rubSparks;
    [Tooltip("문지르는 동안 나는 소리")]
    [SerializeField] private LoopSound rubSound;

    [Header("떠다니는 글자")]
    [Tooltip("복제해서 사용할 글자 (비활성 상태로 둔다)")]
    [SerializeField] private DriftingLetter letterTemplate;
    [Tooltip("섞일 수 있는 알파벳 (대문자). ㅇ을 닮은 O, ㄴ을 닮은 L처럼 한글 자모와 헷갈리는 것은 넣지 않는다")]
    [SerializeField] private string intruders = "GKMNPRSW";
    [Tooltip("한 번에 섞이는 알파벳의 수. 서로 다른 것만 나온다")]
    [SerializeField, Min(0)] private int intruderCount = 5;
    [Tooltip("글자가 떠다니는 넓이 (구슬 반지름의 몇 배인지)")]
    [SerializeField, Range(0.1f, 1f)] private float driftArea = 0.78f;
    [Tooltip("글자끼리 이보다 가까워지면 겹치지 않게 서로 밀어낸다")]
    [SerializeField, Min(0f)] private float spacing = 50f;
    [Tooltip("알파벳을 없앴을 때 튀는 반짝임")]
    [SerializeField] private ParticleStyle eraseBurst;
    [SerializeField] private AudioClip eraseSound;
    [Tooltip("안개를 다 걷었는데 알파벳이 남아 있으면 나타나는 안내")]
    [SerializeField] private CanvasGroup keyHint;

    [Header("단어")]
    [SerializeField] private TMP_Text wordText;
    [Tooltip("자음과 모음이 모여 단어가 되는 시간(초)")]
    [SerializeField, Min(0.1f)] private float gatherDuration = 0.9f;

    private readonly List<DriftingLetter> jamo = new List<DriftingLetter>();
    private readonly List<DriftingLetter> aliens = new List<DriftingLetter>();
    private FogMask mask;
    private float rubbed;
    private float nextSpark;
    private bool isClear;
    private bool isSolved;
    private float gathered;

    // 단어가 모이는 동안에는 이미 답을 얻은 것으로 본다.
    public override bool IsPlaying => base.IsPlaying && !isSolved;

    protected override Vector3 Center => ball.position;

    private FogMask Mask => mask ??= new FogMask();
    private float Radius => ball.rect.width * 0.5f;

    private void OnDestroy()
    {
        if (mask != null)
        {
            Destroy(mask.Texture);
        }
    }

    protected override void OnPrepare()
    {
        rubbed = 0f;
        nextSpark = SparkDistance;
        isClear = false;
        isSolved = false;
        gathered = 0f;
        keyHint.alpha = 0f;
        Mask.Fill();
        fog.texture = Mask.Texture;
        SetFogAlpha(1f);

        char[] picked = intruders.OrderBy(_ => Random.value).Take(intruderCount).ToArray();
        Scatter(aliens, picked);
        Refresh();
    }

    protected override void OnPieceChanged()
    {
        wordText.text = Piece;
        IEnumerable<char> letters = (Piece ?? string.Empty).Where(each => !char.IsWhiteSpace(each));
        Scatter(jamo, letters.SelectMany(Hangul.Split).ToArray());
    }

    // 문장의 순서를 알 수 없도록 아무 데나 흩어 놓되, 한곳에 몰리지 않게 나선을 따라 놓는다.
    private void Scatter(List<DriftingLetter> list, char[] letters)
    {
        Clear(list);
        float turn = Random.Range(0f, 360f);
        int[] places = Enumerable.Range(0, letters.Length).OrderBy(_ => Random.value).ToArray();
        for (int i = 0; i < letters.Length; i++)
        {
            float angle = (turn + places[i] * SpreadAngle) * Mathf.Deg2Rad;
            float distance = Radius * driftArea * Mathf.Sqrt((places[i] + 0.5f) / letters.Length);
            DriftingLetter letter = Instantiate(letterTemplate, letterTemplate.transform.parent);
            letter.gameObject.SetActive(true);
            letter.Launch(letters[i], new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance, Radius * driftArea);
            list.Add(letter);
        }
    }

    private static void Clear(List<DriftingLetter> list)
    {
        foreach (DriftingLetter letter in list)
        {
            // 사라지는 연출이 끝나 이미 없어졌을 수 있다.
            if (letter != null)
            {
                Destroy(letter.gameObject);
            }
        }
        list.Clear();
    }

    public void OnDrag(PointerEventData eventData)
    {
        Vector2 pointer = ToBall(eventData.position, eventData);
        if (!IsLeft(eventData) || GameClock.IsPaused || !IsPlaying || isClear || pointer.magnitude > 1f)
        {
            return;
        }

        Mask.Wipe(ToBall(eventData.position - eventData.delta, eventData), pointer, brushRadius, brushStrength);
        rubbed += DragDelta(ball, eventData).magnitude;
        rubSound.Level = 1f;
        if (rubbed >= nextSpark)
        {
            nextSpark = rubbed + SparkDistance;
            particles.Emit(PointerPosition(ball, eventData), rubSparks);
            spring.Punch(0.3f);
        }
        isClear = Mask.Cleared >= requiredClear;
        Refresh();
    }

    // 구슬 가운데가 (0, 0), 가장자리까지의 거리가 1인 좌표
    private Vector2 ToBall(Vector2 screenPosition, PointerEventData eventData)
    {
        return (ToLocal(ball, screenPosition, eventData) - ball.rect.center) / Radius;
    }

    private void Update()
    {
        rubSound.Level = Mathf.MoveTowards(rubSound.Level, 0f, Time.deltaTime / QuietDuration);
        if (isClear || IsFound)
        {
            SetFogAlpha(Mathf.MoveTowards(fog.color.a, 0f, Time.deltaTime / ClearDuration));
        }

        if (isSolved)
        {
            Assemble();
        }
        else if (IsPlaying && !GameClock.IsPaused)
        {
            Separate();
            ReadKeys();
            if (isClear && aliens.Count == 0)
            {
                Solve();
            }
        }
        bool needsKey = isClear && aliens.Count > 0;
        keyHint.alpha = Mathf.MoveTowards(keyHint.alpha, needsKey ? 1f : 0f, Time.deltaTime * 4f);
        Refresh();
    }

    private void Separate()
    {
        DriftingLetter[] letters = jamo.Concat(aliens).ToArray();
        for (int i = 0; i < letters.Length; i++)
        {
            for (int j = i + 1; j < letters.Length; j++)
            {
                Vector2 way = letters[j].Position - letters[i].Position;
                float overlap = spacing - way.magnitude;
                if (overlap > 0f)
                {
                    Vector2 push = way.normalized * (overlap * 0.5f * PushSpeed * Time.deltaTime);
                    letters[i].Nudge(-push);
                    letters[j].Nudge(push);
                }
            }
        }
    }

    // 자판의 위치로 확인하므로 한글 입력 상태에서도 그대로 눌린다.
    private void ReadKeys()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return;
        }

        for (int i = aliens.Count - 1; i >= 0; i--)
        {
            if (keyboard[Key.A + (aliens[i].Letter - 'A')].wasPressedThisFrame && IsVisible(aliens[i]))
            {
                Erase(aliens[i]);
            }
        }
    }

    private bool IsVisible(DriftingLetter letter)
    {
        return isClear || Mask.AmountAt(letter.Position / Radius) < VisibleFog;
    }

    private void Erase(DriftingLetter letter)
    {
        aliens.Remove(letter);
        letter.Vanish();
        particles.Emit(letter.transform.position, eraseBurst);
        PlaySound(eraseSound);
        spring.Punch(0.6f);
    }

    // 자음과 모음이 자기 글자가 놓일 자리로 모여든다.
    private void Solve()
    {
        isSolved = true;
        gathered = 0f;
        float width = wordText.preferredWidth;
        int index = 0;
        for (int i = 0; i < Piece.Length; i++)
        {
            if (char.IsWhiteSpace(Piece[i]))
            {
                continue;
            }

            var place = new Vector2(width * ((i + 0.5f) / Piece.Length - 0.5f), 0f);
            foreach (char _ in Hangul.Split(Piece[i]))
            {
                jamo[index++].Gather(place, gatherDuration);
            }
        }
        jamo.Clear();
    }

    private void Assemble()
    {
        gathered = Mathf.Min(1f, gathered + Time.deltaTime / gatherDuration);
        if (gathered >= 1f && !IsFound)
        {
            Complete();
        }
    }

    private void SetFogAlpha(float alpha)
    {
        fog.color = new Color(1f, 1f, 1f, alpha);
    }

    private void Refresh()
    {
        float progress = Mathf.Clamp01(Mask.Cleared / requiredClear);
        float idle = IdleGlow * (1f + 0.5f * Mathf.Sin(Time.time * 2f));
        glow.color = new Color(glow.color.r, glow.color.g, glow.color.b, Mathf.Max(progress, idle));
        // 자모가 거의 다 모였을 때 단어가 또렷해진다.
        wordText.alpha = Mathf.InverseLerp(0.6f, 1f, gathered);
    }
}
