using TMPro;
using UnityEngine;

/// <summary>로딩하는 동안 도움말 하나를 무작위로 보여준다.</summary>
public class LoadingTip : MonoBehaviour
{
    private static int lastIndex = -1;

    [SerializeField] private TMP_Text text;
    [SerializeField, TextArea(1, 2)] private string[] tips;

    private void Start()
    {
        int index = Random.Range(0, tips.Length);
        // 연달아 같은 도움말이 나오지 않게 한다.
        if (index == lastIndex)
        {
            index = (index + 1) % tips.Length;
        }
        lastIndex = index;
        text.text = tips[index];
    }
}
