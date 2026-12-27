using System;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Random = UnityEngine.Random;

/// <summary>
/// 시작화면에 손님들이 다 같이 모여 있는 모습. 화면 아래에서 한 명씩 올라와 웃으며 인사한 뒤, 저마다 숨 쉬고 흔들리다가 가끔 한 명씩 웃는다.
/// 손님을 클릭하면 몸을 떨며 표정이 바뀐다. 클릭을 받으려면 각 Image의 Raycast Target이 켜져 있어야 한다.
/// 그림은 손님 프리팹의 표정에서 가져오므로 프리팹의 그림을 바꾸면 여기에도 반영된다. 서 있는 자리와 크기는 각 Image에서 정하고, Pivot은 발밑에 둔다.
/// </summary>
public class GuestCrowd : MonoBehaviour, IPointerDownHandler
{
    // 숨 한 번의 길이(초)와 부푸는 정도
    private const float BreathDuration = 3.4f;
    private const float BreathAmount = 0.006f;

    private const float SwayAngle = 0.6f;
    private const float SwaySpeed = 0.35f;

    private const float HopDuration = 0.36f;

    // 그림에서 이보다 투명한 곳은 클릭해도 그 손님을 누른 것이 아니다.
    private const float SolidAlpha = 0.5f;

    [Serializable]
    private class Member
    {
        [Tooltip("표정 그림을 가져올 손님 프리팹")]
        public GuestExpression guest;
        public Image image;

        [NonSerialized] public Vector2 home;
        [NonSerialized] public float seed;
        [NonSerialized] public float smileLeft;
        [NonSerialized] public float hopTime;
        [NonSerialized] public float pokeLeft;
        [NonSerialized] public float shakeLeft;
        // 이어서 클릭한 횟수
        [NonSerialized] public int pokeCount;
    }

    [Tooltip("위에서부터 차례로 등장한다. 뒷줄이 먼저 나오도록 둔다")]
    [SerializeField] private Member[] members;

    [Header("등장 (초)")]
    [SerializeField, Min(0f)] private float startDelay = 0.3f;
    [Tooltip("다음 손님이 나오기까지의 간격")]
    [SerializeField, Min(0f)] private float enterInterval = 0.22f;
    [SerializeField, Min(0.1f)] private float enterDuration = 0.9f;

    [Header("웃음 (초)")]
    [Tooltip("다 모인 뒤 웃으며 인사하는 시간")]
    [SerializeField, Min(0f)] private float greetDuration = 2.2f;
    [Tooltip("한 명씩 웃는 간격 (최소, 최대)")]
    [SerializeField] private Vector2 smileInterval = new Vector2(2.5f, 5f);
    [SerializeField, Min(0f)] private float smileDuration = 2f;
    [Tooltip("웃으면서 폴짝 뛰는 높이")]
    [SerializeField, Min(0f)] private float hopHeight = 16f;

    [Header("클릭했을 때")]
    [Tooltip("이어서 클릭할 때마다 차례로 짓는 표정. 원래 표정으로 돌아온 뒤에는 처음부터 다시 시작한다")]
    [SerializeField] private Mood[] pokeMoods = { Mood.Suspicious, Mood.Sigh, Mood.Happy };
    [Tooltip("바뀐 표정을 짓고 있는 시간(초)")]
    [SerializeField, Min(0f)] private float pokeDuration = 1.8f;
    [Tooltip("몸을 떠는 시간(초)")]
    [SerializeField, Min(0.01f)] private float shakeDuration = 0.5f;
    [Tooltip("몸을 떠는 폭")]
    [SerializeField, Min(0f)] private float shakeWidth = 12f;

    private float elapsed;
    private float nextSmile;
    private int lastSmiling = -1;

    private float EnterEnd => startDelay + enterInterval * (members.Length - 1) + enterDuration;

    private void Awake()
    {
        foreach (Member member in members)
        {
            member.home = member.image.rectTransform.anchoredPosition;
            member.seed = Random.value * 100f;
            member.smileLeft = EnterEnd + greetDuration + Random.value * 0.6f;
            member.hopTime = HopDuration;
        }
        nextSmile = EnterEnd + greetDuration + smileInterval.x;
        Apply();
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        if (elapsed >= nextSmile)
        {
            nextSmile = elapsed + Random.Range(smileInterval.x, smileInterval.y);
            Member member = PickMember();
            if (member.pokeLeft <= 0f)
            {
                Smile(member);
            }
        }
        foreach (Member member in members)
        {
            member.smileLeft -= Time.deltaTime;
            member.hopTime += Time.deltaTime;
            member.pokeLeft -= Time.deltaTime;
            member.shakeLeft -= Time.deltaTime;
        }
        Apply();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
        {
            return;
        }

        Member member = FindMember(eventData.position, eventData.pressEventCamera);
        if (member != null)
        {
            Poke(member);
        }
    }

    // 그림의 투명한 여백이 서로 겹치므로, 앞에 있는 손님부터 그려진 부분을 눌렀는지 확인한다.
    private Member FindMember(Vector2 screenPoint, Camera view)
    {
        return members
            .OrderByDescending(member => member.image.transform.GetSiblingIndex())
            .FirstOrDefault(member => IsDrawnAt(member.image, screenPoint, view));
    }

    private static bool IsDrawnAt(Image image, Vector2 screenPoint, Camera view)
    {
        RectTransform rect = image.rectTransform;
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, screenPoint, view, out Vector2 point)
            && rect.rect.Contains(point)
            && AlphaAt(image.sprite, Rect.PointToNormalized(rect.rect, point)) >= SolidAlpha;
    }

    // 그림 파일의 Read/Write 설정 없이도 읽을 수 있도록, 그 자리만 한 픽셀로 옮겨 그려서 읽는다.
    private static float AlphaAt(Sprite sprite, Vector2 place)
    {
        Texture2D texture = sprite.texture;
        Vector2 pixel = Rect.NormalizedToPoint(sprite.textureRect, place);
        var uv = new Vector2(pixel.x / texture.width, pixel.y / texture.height);

        RenderTexture spot = RenderTexture.GetTemporary(1, 1, 0, RenderTextureFormat.ARGB32);
        RenderTexture previous = RenderTexture.active;
        Graphics.Blit(texture, spot, Vector2.zero, uv);
        RenderTexture.active = spot;
        var reader = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        reader.ReadPixels(new Rect(0f, 0f, 1f, 1f), 0, 0);
        float alpha = reader.GetPixel(0, 0).a;
        Destroy(reader);
        RenderTexture.active = previous;
        RenderTexture.ReleaseTemporary(spot);
        return alpha;
    }

    private void Poke(Member member)
    {
        member.pokeCount = member.pokeLeft > 0f ? member.pokeCount + 1 : 0;
        member.pokeLeft = pokeDuration;
        member.shakeLeft = shakeDuration;
        // 인사하며 웃던 중이었어도, 표정이 풀리면 평소 얼굴로 돌아간다.
        member.smileLeft = 0f;
    }

    private Mood MoodOf(Member member)
    {
        if (member.pokeLeft > 0f && pokeMoods.Length > 0)
        {
            return pokeMoods[member.pokeCount % pokeMoods.Length];
        }
        return member.smileLeft > 0f ? Mood.Happy : Mood.Idle;
    }

    // 떨림이 규칙적으로 보이지 않도록 빠르기가 다른 두 흔들림을 섞고, 서서히 잦아들게 한다.
    private float Tremble(Member member)
    {
        float strength = Mathf.Clamp01(member.shakeLeft / shakeDuration);
        return (Mathf.Sin(Time.time * 47f) * 0.65f + Mathf.Sin(Time.time * 71f) * 0.35f) * shakeWidth * strength;
    }

    private void Smile(Member member)
    {
        member.smileLeft = smileDuration;
        member.hopTime = 0f;
    }

    // 같은 손님이 이어서 웃지 않게 한다.
    private Member PickMember()
    {
        int index = Random.Range(0, members.Length);
        if (index == lastSmiling)
        {
            index = (index + 1) % members.Length;
        }
        lastSmiling = index;
        return members[index];
    }

    private void Apply()
    {
        for (int i = 0; i < members.Length; i++)
        {
            Member member = members[i];
            member.image.sprite = member.guest.PictureOf(MoodOf(member));

            RectTransform rect = member.image.rectTransform;
            float hop = Mathf.Sin(Mathf.Clamp01(member.hopTime / HopDuration) * Mathf.PI) * hopHeight;
            float hidden = (1f - Entered(i)) * rect.rect.height;
            rect.anchoredPosition = member.home + new Vector2(Tremble(member), hop - hidden);

            // 발밑을 축으로 숨 쉬고 흔들린다.
            float breath = Mathf.Sin((Time.time / BreathDuration + member.seed) * Mathf.PI * 2f) * BreathAmount;
            rect.localScale = new Vector3(1f + breath * 0.35f, 1f + breath, 1f);
            float sway = Mathf.PerlinNoise(Time.time * SwaySpeed, member.seed) * 2f - 1f;
            rect.localRotation = Quaternion.Euler(0f, 0f, sway * SwayAngle);
        }
    }

    // 화면 아래에서 올라온 정도 (0 ~ 1). 살짝 지나쳤다가 제자리로 내려온다.
    private float Entered(int index)
    {
        float left = 1f - Mathf.Clamp01((elapsed - startDelay - enterInterval * index) / enterDuration);
        return 1f - left * left * (1.8f * left - 0.8f);
    }
}
