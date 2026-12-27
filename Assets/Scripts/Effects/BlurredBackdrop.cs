using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 지금 화면을 한 장 찍어 흐리게 만든 뒤 배경으로 깐다. 게임이 멈춰 있는 창의 뒤에 쓴다.
/// </summary>
[RequireComponent(typeof(RawImage))]
public class BlurredBackdrop : MonoBehaviour
{
    // 화면을 찍는 동안 캔버스가 모든 그림보다 앞에 오게 한다.
    private const int CaptureOrder = 100;

    private static readonly int Direction = Shader.PropertyToID("_Direction");

    [Tooltip("Hidden/SoftBlur 셰이더를 쓰는 머티리얼")]
    [SerializeField] private Material blur;
    [Tooltip("흐린 그림의 세로 크기(픽셀). 작을수록 더 흐려진다. 화면 해상도가 달라도 같은 정도로 흐려진다")]
    [SerializeField, Range(60, 540)] private int resolution = 270;
    [Tooltip("흐리기를 되풀이하는 횟수. 클수록 더 흐려진다")]
    [SerializeField, Range(1, 8)] private int passes = 3;

    private RawImage image;
    private RenderTexture blurred;

    private void OnDestroy()
    {
        Release();
    }

    /// <summary>이 그림이 아직 보이지 않을 때 불러야 한다. 부른 순간의 화면이 찍힌다.</summary>
    public void Capture()
    {
        if (image == null)
        {
            image = GetComponent<RawImage>();
        }

        RenderTexture screen = CaptureScreen();
        Release();
        int width = Mathf.Max(1, resolution * screen.width / screen.height);
        blurred = new RenderTexture(width, resolution, 0, RenderTextureFormat.ARGB32);
        RenderTexture half = RenderTexture.GetTemporary(screen.width / 2, screen.height / 2, 0, RenderTextureFormat.ARGB32);
        RenderTexture side = RenderTexture.GetTemporary(width, resolution, 0, RenderTextureFormat.ARGB32);
        Graphics.Blit(screen, half);
        Graphics.Blit(half, blurred);
        for (int i = 0; i < passes; i++)
        {
            Smear(blurred, side, new Vector2(i + 1f, 0f));
            Smear(side, blurred, new Vector2(0f, i + 1f));
        }
        RenderTexture.ReleaseTemporary(side);
        RenderTexture.ReleaseTemporary(half);
        RenderTexture.ReleaseTemporary(screen);
        image.texture = blurred;
    }

    private void Smear(RenderTexture from, RenderTexture to, Vector2 direction)
    {
        blur.SetVector(Direction, direction);
        Graphics.Blit(from, to, blur);
    }

    // UI는 카메라에 찍히지 않으므로, 잠깐 카메라가 그리는 캔버스로 바꿔 게임 화면과 함께 찍는다.
    private RenderTexture CaptureScreen()
    {
        Camera view = Camera.main;
        Canvas canvas = GetComponentInParent<Canvas>(true).rootCanvas;
        Rect area = canvas.pixelRect;
        RenderTexture screen = RenderTexture.GetTemporary(Mathf.Max(2, (int)area.width), Mathf.Max(2, (int)area.height), 24, RenderTextureFormat.ARGB32);

        RenderMode mode = canvas.renderMode;
        Camera canvasCamera = canvas.worldCamera;
        int order = canvas.sortingOrder;
        RenderTexture target = view.targetTexture;
        Rect rect = view.rect;

        view.targetTexture = screen;
        view.rect = new Rect(0f, 0f, 1f, 1f);
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = view;
        canvas.sortingOrder = CaptureOrder;
        Canvas.ForceUpdateCanvases();
        view.Render();

        view.targetTexture = target;
        view.rect = rect;
        canvas.renderMode = mode;
        canvas.worldCamera = canvasCamera;
        canvas.sortingOrder = order;
        Canvas.ForceUpdateCanvases();
        return screen;
    }

    private void Release()
    {
        if (blurred != null)
        {
            blurred.Release();
            Destroy(blurred);
        }
    }
}
