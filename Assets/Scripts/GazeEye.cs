using UnityEngine;
using UnityEngine.UI;

/// <summary>계기판 아래의 눈. 손님이 현자를 보고 있는 동안에만 또렷해진다.</summary>
[RequireComponent(typeof(Image))]
public class GazeEye : MonoBehaviour
{
    [SerializeField] private GuestGaze gaze;
    [Tooltip("손님이 보고 있지 않을 때의 진하기")]
    [SerializeField, Range(0f, 1f)] private float restAlpha = 0.25f;
    [Tooltip("진하기가 다 바뀌는 데 걸리는 시간(초)")]
    [SerializeField, Min(0.01f)] private float fadeDuration = 0.15f;

    private Image image;

    private void Awake() => image = GetComponent<Image>();

    private void Update()
    {
        Color color = image.color;
        float goal = gaze.Current == GuestGaze.State.Looking ? 1f : restAlpha;
        color.a = Mathf.MoveTowards(color.a, goal, Time.deltaTime / fadeDuration);
        image.color = color;
    }
}
