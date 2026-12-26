using UnityEngine;

/// <summary>게임을 끈다. Button의 On Click()에 Quit을 연결해 사용한다. 에디터에서는 플레이를 멈춘다.</summary>
public class QuitButton : MonoBehaviour
{
    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
