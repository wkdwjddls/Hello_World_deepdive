using System;
using System.Collections.Generic;

/// <summary>이번 판에 받은 축복들. 축복을 받는 쪽에서 Amount()로 세기를 물어본다.</summary>
public static class Blessings
{
    private static readonly List<TarotCard> active = new List<TarotCard>();
    // 한 번만 쓸 수 있는 축복 가운데 이미 쓴 것
    private static readonly HashSet<BlessingKind> spent = new HashSet<BlessingKind>();

    /// <summary>지금까지 고른 카드 (고른 순서).</summary>
    public static IReadOnlyList<TarotCard> Active => active;

    /// <summary>축복을 받거나 쓰거나 모두 사라졌을 때 호출된다.</summary>
    public static event Action Changed;
    private static void NotifyChanged() => Changed?.Invoke();

    // 카드와 일회성 축복의 사용 여부를 함께 복원한 후 UI를 한 번만 갱신한다.
    internal sealed class Snapshot
    {
        private readonly TarotCard[] cards = active.ToArray();
        private readonly BlessingKind[] used = new List<BlessingKind>(spent).ToArray();

        internal void Restore()
        {
            active.Clear();
            active.AddRange(cards);
            spent.Clear();
            spent.UnionWith(used);
            NotifyChanged();
        }
    }

    public static void Add(TarotCard card)
    {
        active.Add(card);
        NotifyChanged();
    }

    public static void Clear()
    {
        active.Clear();
        spent.Clear();
        NotifyChanged();
    }

    /// <summary>한 판에 한 번만 쓸 수 있는 축복을 쓴다.</summary>
    /// <returns>축복을 받지 않았거나 이미 썼으면 false.</returns>
    public static bool TryUse(BlessingKind kind)
    {
        if (!Has(kind) || !spent.Add(kind))
        {
            return false;
        }
        NotifyChanged();
        return true;
    }

    public static bool IsSpent(BlessingKind kind) => spent.Contains(kind);

    public static bool Has(BlessingKind kind) => Find(kind) != null;

    /// <summary>축복을 받았으면 그 세기, 아니면 normal.</summary>
    public static float Amount(BlessingKind kind, float normal)
    {
        TarotCard card = Find(kind);
        return card != null ? card.Amount : normal;
    }

    private static TarotCard Find(BlessingKind kind) => active.Find(card => card.Kind == kind);
}
