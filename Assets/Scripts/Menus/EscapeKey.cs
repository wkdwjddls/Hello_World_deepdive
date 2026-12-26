using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Esc 키. 창이 여러 개 겹쳐 있어도 한 번 누르면 하나만 닫히도록, 한 프레임에 한 곳에서만 쓸 수 있다.</summary>
public static class EscapeKey
{
    private static int usedFrame = -1;

    /// <summary>이번 프레임에 눌렸고 아직 아무도 쓰지 않았으면 true. 그 뒤로는 다른 곳에서 쓸 수 없다.</summary>
    public static bool TryUse()
    {
        bool isPressed = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
        if (!isPressed || usedFrame == Time.frameCount)
        {
            return false;
        }

        usedFrame = Time.frameCount;
        return true;
    }
}
