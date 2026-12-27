using UnityEngine;

/// <summary>왜, 어느 손님 앞에서 실패했는지. 실패 화면에서 보여준다.</summary>
public class FailureReport
{
    /// <summary>컨닝을 들켜서 실패했으면 true, 시간이 다 되었으면 false.</summary>
    public bool WasCaught { get; }

    public string GuestName { get; }

    /// <summary>끝내 답하지 못한 질문.</summary>
    public string Question { get; }

    /// <summary>실패한 순간의 표정.</summary>
    public Sprite Picture { get; }

    /// <summary>손님마다 다른 그림의 크기. 플레이 화면에 서 있던 크기와 같다.</summary>
    public float PictureScale { get; }

    public int FoundPieces { get; }

    public FailureReport(bool wasCaught, Target guest, Sprite picture, int foundPieces)
    {
        WasCaught = wasCaught;
        GuestName = guest.TargetName;
        Question = guest.Question;
        Picture = picture;
        PictureScale = guest.transform.localScale.y;
        FoundPieces = foundPieces;
    }
}
