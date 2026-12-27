using UnityEngine;

/// <summary>배경 스프라이트가 화면 비율과 상관없이 카메라를 가득 채우도록 크기를 맞춘다.</summary>
[RequireComponent(typeof(SpriteRenderer))]
public class CoverCamera : MonoBehaviour
{
    [Tooltip("이보다 작아지지 않는다. 1보다 작게 하면 그림이 화면보다 클 때 잘리지 않고 딱 맞게 줄어든다")]
    [SerializeField, Min(0.01f)] private float minScale = 1f;

    private Vector2 spriteSize;
    private float lastAspect;

    private void Awake()
    {
        spriteSize = GetComponent<SpriteRenderer>().sprite.bounds.size;
    }

    private void LateUpdate()
    {
        Camera cam = Camera.main;
        if (Mathf.Approximately(cam.aspect, lastAspect))
        {
            return;
        }

        lastAspect = cam.aspect;
        float height = cam.orthographicSize * 2f;
        float scale = Mathf.Max(minScale, height * cam.aspect / spriteSize.x, height / spriteSize.y);
        transform.localScale = new Vector3(scale, scale, 1f);
    }
}
