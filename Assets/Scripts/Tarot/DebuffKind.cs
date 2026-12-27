/// <summary>타로카드로 받는 저주의 종류. 카드 파일에는 번호로 저장되므로, 새 종류는 맨 끝에 더한다.</summary>
public enum DebuffKind
{
    ShortTime,
    HighSuspicion,
    FastSuspicion,
    Flash,
    // 4번은 없앤 카드의 번호이므로 비워 둔다.
    MorePages = 5,
    FaintText,
    MoreStars,
    DriftingStars,
    SlowFlower,
    LightSleep,
    NarrowZone,
    HungryCat,
    HarshSlip,
    FastBubbles,
    Impatient,
    MovingCandles,
    FalseEmbers,
}
