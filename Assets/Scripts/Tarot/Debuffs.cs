using System;
using System.Collections.Generic;

/// <summary>이번 판에 걸린 저주들. 저주를 받는 쪽에서 Amount()로 세기를 물어본다.</summary>
public static class Debuffs
{
    private static readonly List<TarotCard> active = new List<TarotCard>();

    /// <summary>지금까지 고른 카드 (고른 순서).</summary>
    public static IReadOnlyList<TarotCard> Active => active;

    /// <summary>저주가 걸리거나 모두 풀렸을 때 호출된다.</summary>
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

    public static bool Has(DebuffKind kind) => Find(kind) != null;

    /// <summary>저주가 걸려 있으면 그 세기, 아니면 normal.</summary>
    public static float Amount(DebuffKind kind, float normal)
    {
        TarotCard card = Find(kind);
        return card != null ? card.Amount : normal;
    }

    private static TarotCard Find(DebuffKind kind) => active.Find(card => card.Kind == kind);
}
