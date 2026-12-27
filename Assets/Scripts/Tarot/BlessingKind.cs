/// <summary>타로카드로 받는 축복의 종류. 카드 파일에는 번호로 저장되므로, 새 종류는 맨 끝에 더한다.</summary>
public enum BlessingKind
{
    LongTime,
    FastCalm,
    SlowSuspicion,
    LongWarning,
    // 4번은 없앤 카드의 번호이므로 비워 둔다.
    FewerPages = 5,
    ExtraPhrase,
    KeepDrawing,
    StarGuide,
    FastFlower,
    DeepSleep,
    WideZone,
    LoyalCat,
    SoftSlip,
    BubbleGuide,
    Patient,
    FewerEmbers,
    LongTouch,
    WiseQuestion,
    ClearBall,
    SecondLife,
    CalmPiece,
    FreePiece,
}
