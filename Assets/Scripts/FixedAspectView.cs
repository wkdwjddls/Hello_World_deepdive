using UnityEngine;

/// <summary>
/// 화면 비율이 달라도 배경과 물건의 위치가 어긋나지 않도록, 게임 화면 전체를 정해진 비율로 고정한다.
/// 배경(카메라)과 UI(캔버스)를 같은 영역에 그리고, 남는 자리는 검은 띠로 둔다.
/// </summary>
[RequireComponent(typeof(Camera))]
public class FixedAspectView : MonoBehaviour
{
    private const int CanvasOrder = 100;

    [Tooltip("배경 위에 그릴 캔버스. 카메라와 같은 영역에 그려진다")]
    [SerializeField] private Canvas canvas;
    [Tooltip("고정할 화면 비율 (가로, 세로)")]
    [SerializeField] private Vector2 aspect = new Vector2(16f, 9f);

    private Camera view;
    private Camera bars;
    private Vector2Int lastSize;

    private void Awake()
    {
        view = GetComponent<Camera>();
        bars = CreateBars();
        Fit();

        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = view;
        canvas.sortingOrder = CanvasOrder;
    }

    private void LateUpdate()
    {
        if (ScreenSize != lastSize)
        {
            Fit();
        }
    }

    private Vector2Int ScreenSize => view.targetTexture != null
        ? new Vector2Int(view.targetTexture.width, view.targetTexture.height)
        : new Vector2Int(Screen.width, Screen.height);

    private void Fit()
    {
        lastSize = ScreenSize;
        // 1보다 크면 화면이 더 넓고, 작으면 더 좁다.
        float ratio = lastSize.x * aspect.y / (lastSize.y * aspect.x);
        // 1픽셀이 안 되는 차이로 가는 띠가 생기지 않게 한다.
        bool isFull = Mathf.Abs(ratio - 1f) * Mathf.Max(lastSize.x, lastSize.y) < 2f;
        float width = isFull ? 1f : Mathf.Min(1f, 1f / ratio);
        float height = isFull ? 1f : Mathf.Min(1f, ratio);
        view.rect = new Rect((1f - width) * 0.5f, (1f - height) * 0.5f, width, height);
        bars.targetTexture = view.targetTexture;
        bars.enabled = !isFull;
    }

    // 카메라가 그리지 않는 자리는 지워지지 않으므로, 먼저 화면 전체를 검게 칠한다.
    private Camera CreateBars()
    {
        var root = new GameObject("Bars");
        root.transform.SetParent(transform, false);
        var back = root.AddComponent<Camera>();
        back.clearFlags = CameraClearFlags.SolidColor;
        back.backgroundColor = Color.black;
        back.cullingMask = 0;
        back.orthographic = true;
        back.depth = view.depth - 1f;
        return back;
    }
}
