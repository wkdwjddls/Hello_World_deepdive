using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// 손님 한 명에게 답할 때마다 흐려진 게임 화면 위에 타로카드 세 장을 펼친다. 한 장을 고르면 그 축복이 다음 손님부터 판이 끝날 때까지 이어진다.
/// 고르는 동안에는 게임이 멈추므로 모든 연출은 멈춘 시간과 상관없이 움직인다.
/// </summary>
public class TarotDraw : MonoBehaviour
{
    [Tooltip("나올 수 있는 모든 카드. 이미 고른 카드는 다시 나오지 않는다")]
    [SerializeField] private TarotCard[] cards;

    [Header("연결")]
    [Tooltip("카드를 펼칠 창 (배경 포함)")]
    [SerializeField] private GameObject window;
    [SerializeField] private CanvasGroup windowGroup;
    [SerializeField] private BlurredBackdrop backdrop;
    [Tooltip("안내 문구. 카드를 고르면 사라진다")]
    [SerializeField] private CanvasGroup guide;
    [SerializeField] private TarotCardView[] views;

    [Header("시간 (초)")]
    [SerializeField, Min(0.01f)] private float fadeDuration = 0.6f;
    [Tooltip("카드를 한 장씩 나눠 주는 간격")]
    [SerializeField, Min(0f)] private float dealInterval = 0.18f;
    [Tooltip("고른 카드를 보여주는 시간")]
    [SerializeField, Min(0f)] private float chosenDuration = 1.5f;

    [Header("소리")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip dealSound;
    [SerializeField] private AudioClip chooseSound;

    private TarotCardView chosen;

    /// <summary>나올 수 있는 모든 카드.</summary>
    public IReadOnlyList<TarotCard> Cards => cards;

    private void Awake()
    {
        Blessings.Clear();
        window.SetActive(false);
        // 게임이 멈춰 있어도 카드 소리는 들려야 한다.
        audioSource.ignoreListenerPause = true;
        foreach (TarotCardView view in views)
        {
            view.Clicked += OnClicked;
        }
    }

    /// <summary>카드를 펼치고, 한 장을 골라 축복을 받을 때까지 기다린다. 남은 카드가 없으면 바로 끝난다.</summary>
    public IEnumerator Draw()
    {
        TarotCard[] hand = cards.Where(card => !Blessings.Active.Contains(card))
            .OrderBy(_ => Random.value)
            .Take(views.Length)
            .ToArray();
        if (hand.Length == 0)
        {
            yield break;
        }

        chosen = null;
        GameClock.Pause();
        backdrop.Capture();
        window.SetActive(true);
        guide.alpha = 1f;
        foreach (TarotCardView view in views)
        {
            view.Hide();
        }
        yield return Fade(windowGroup, 0f, 1f);

        for (int i = 0; i < hand.Length; i++)
        {
            views[i].Deal(hand[i]);
            audioSource.PlayOneShot(dealSound);
            yield return new WaitForSecondsRealtime(dealInterval);
        }
        // 다 펼치기 전에는 고를 수 없다.
        yield return new WaitWhile(() => views.Any(view => view.IsMoving));
        SetSelectable(true);
        yield return new WaitUntil(() => chosen != null);

        SetSelectable(false);
        audioSource.PlayOneShot(chooseSound);
        foreach (TarotCardView view in views)
        {
            if (view == chosen)
            {
                view.Present();
            }
            else
            {
                view.Discard();
            }
        }
        Blessings.Add(chosen.Card);
        yield return Fade(guide, 1f, 0f);
        yield return new WaitForSecondsRealtime(chosenDuration);

        yield return Fade(windowGroup, 1f, 0f);
        window.SetActive(false);
        GameClock.Resume();
    }

    private void OnClicked(TarotCardView view)
    {
        if (chosen == null)
        {
            chosen = view;
        }
    }

    private void SetSelectable(bool isSelectable)
    {
        foreach (TarotCardView view in views)
        {
            view.IsSelectable = isSelectable && view.Card != null;
        }
    }

    private IEnumerator Fade(CanvasGroup group, float from, float to)
    {
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / fadeDuration)
        {
            group.alpha = Mathf.Lerp(from, to, t);
            yield return null;
        }
        group.alpha = to;
    }
}
