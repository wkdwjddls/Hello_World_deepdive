using UnityEngine;
using UnityEngine.UI;

/// <summary>일시정지 메뉴. 플레이 중에 Esc나 화면 구석의 톱니바퀴를 누르면 게임이 멈추고 나타나며, Esc를 다시 누르면 이어서 한다.</summary>
public class PauseMenu : MonoBehaviour
{
    [Tooltip("열고 닫을 창 (배경 가림막 포함)")]
    [SerializeField] private GameObject window;
    [Tooltip("플레이 화면 구석의 톱니바퀴")]
    [SerializeField] private Button openButton;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button mainButton;
    [SerializeField] private SettingsWindow settings;
    [Tooltip("이 창이 떠 있으면 멈출 수 없다")]
    [SerializeField] private GameObject resultWindow;

    [Header("이동할 씬 (Build Settings에 등록되어 있어야 함)")]
    [SerializeField] private string restartSceneName = "Loading";
    [SerializeField] private string mainSceneName = "Main";

    private bool isLeaving;

    private void Awake()
    {
        window.SetActive(false);
        openButton.onClick.AddListener(Open);
        resumeButton.onClick.AddListener(Close);
        restartButton.onClick.AddListener(() => Leave(restartSceneName));
        settingsButton.onClick.AddListener(settings.Open);
        mainButton.onClick.AddListener(() => Leave(mainSceneName));
    }

    // 멈춘 채 다른 씬으로 가도 시간이 다시 흐르게 한다.
    private void OnDestroy() => GameClock.Resume();

    private void Update()
    {
        if (isLeaving || settings.IsOpen)
        {
            return;
        }

        if (window.activeSelf)
        {
            if (EscapeKey.TryUse())
            {
                Close();
            }
        }
        else if (CanOpen && EscapeKey.TryUse())
        {
            Open();
        }
    }

    // 첫 플레이 안내가 떠 있을 때는 이미 멈춰 있다.
    private bool CanOpen => !isLeaving && !GameClock.IsPaused && !resultWindow.activeSelf;

    private void Open()
    {
        if (CanOpen)
        {
            GameClock.Pause();
            window.SetActive(true);
        }
    }

    private void Close()
    {
        if (!isLeaving)
        {
            window.SetActive(false);
            GameClock.Resume();
        }
    }

    /// <summary>멈춘 채 다른 씬으로 간다. 화면이 어두워지는 동안에도 게임은 멈춰 있어야 한다.</summary>
    public void Leave(string sceneName)
    {
        isLeaving = true;
        SceneFader.Load(sceneName);
    }
}
