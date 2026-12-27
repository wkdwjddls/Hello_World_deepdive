using System;
using System.Collections.Generic;

/// <summary>이번 판에 받은 축복들. 축복을 받는 쪽에서 Amount()로 세기를 물어본다.</summary>
public static class Blessings
{
    private static readonly List<TarotCard> active = new List<TarotCard>();

    /// <summary>지금까지 고른 카드 (고른 순서).</summary>
    public static IReadOnlyList<TarotCard> Active => active;

    /// <summary>축복을 받거나 모두 사라졌을 때 호출된다.</summary>
    public static event Action Changed;

    public static void Add(TarotCard card)
    {
        active.Add(card);
        Changed?.Invoke();
    }

    public static void Clear()
    {
        active.Clear();
        Changed?.Invoke();
    }

    public static bool Has(BlessingKind kind) => Find(kind) != null;

    /// <summary>축복을 받았으면 그 세기, 아니면 normal.</summary>
    public static float Amount(BlessingKind kind, float normal)
    {
        TarotCard card = Find(kind);
        return card != null ? card.Amount : normal;
    }

    private static TarotCard Find(BlessingKind kind) => active.Find(card => card.Kind == kind);
}
