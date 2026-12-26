using UnityEngine;

/// <summary>배경 스프라이트가 화면 비율과 상관없이 카메라를 가득 채우도록 크기를 맞춘다.</summary>
[RequireComponent(typeof(SpriteRenderer))]
public class CoverCamera : MonoBehaviour
{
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
        float scale = Mathf.Max(1f, height * cam.aspect / spriteSize.x, height / spriteSize.y);
        transform.localScale = new Vector3(scale, scale, 1f);
    }
}
