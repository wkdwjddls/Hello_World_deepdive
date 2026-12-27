using UnityEngine;
using UnityEngine.UI;

/// <summary>이 그림의 색이 바뀌면 함께 붙어 있는 그림들도 같은 색으로 물들인다. (쓸 수 없는 물건이 어두워질 때 등)</summary>
[RequireComponent(typeof(Graphic))]
public class ChildTint : MonoBehaviour
{
    [SerializeField] private Graphic[] children;

    private Graphic source;

    private void Awake() => source = GetComponent<Graphic>();

    private void LateUpdate()
    {
        foreach (Graphic child in children)
        {
            child.color = source.color;
        }
    }
}
