using UnityEngine;

/// <summary>
/// START 버튼을 누르면 로딩 씬으로 이동한다. Button의 On Click()에 StartGame을 연결해 사용한다.
/// </summary>
public class StartButton : MonoBehaviour
{
    [Header("이동할 씬 (Build Settings에 등록되어 있어야 함)")]
    [SerializeField] private string loadingSceneName = "Loading";

    public void StartGame()
    {
        // Fail의 다시 하기만 직전 판에 이어진다. 메인으로 나가면 기록을 버린다.
        PlayRecorder.SelectRetry(gameObject.scene.name == "Fail" && loadingSceneName == "Loading");
        SceneFader.Load(loadingSceneName);
    }
}
