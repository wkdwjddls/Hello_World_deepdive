using System;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

/// <summary>
/// 시작화면에 손님들이 다 같이 모여 있는 모습. 화면 아래에서 한 명씩 올라와 웃으며 인사한 뒤, 저마다 숨 쉬고 흔들리다가 가끔 한 명씩 웃는다.
/// 그림은 손님 프리팹의 표정에서 가져오므로 프리팹의 그림을 바꾸면 여기에도 반영된다. 서 있는 자리와 크기는 각 Image에서 정하고, Pivot은 발밑에 둔다.
/// </summary>
public class GuestCrowd : MonoBehaviour
{
    // 숨 한 번의 길이(초)와 부푸는 정도
    private const float BreathDuration = 3.4f;
    private const float BreathAmount = 0.006f;

    private const float SwayAngle = 0.6f;
    private const float SwaySpeed = 0.35f;

    private const float HopDuration = 0.36f;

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
            Smile(PickMember());
        }
        foreach (Member member in members)
        {
            member.smileLeft -= Time.deltaTime;
            member.hopTime += Time.deltaTime;
        }
        Apply();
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
            member.image.sprite = member.guest.PictureOf(member.smileLeft > 0f ? Mood.Happy : Mood.Idle);

            RectTransform rect = member.image.rectTransform;
            float hop = Mathf.Sin(Mathf.Clamp01(member.hopTime / HopDuration) * Mathf.PI) * hopHeight;
            float hidden = (1f - Entered(i)) * rect.rect.height;
            rect.anchoredPosition = member.home + new Vector2(0f, hop - hidden);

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
