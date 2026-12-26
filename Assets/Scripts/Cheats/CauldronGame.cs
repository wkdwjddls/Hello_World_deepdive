using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>가마솥 컨닝. 재료(Item 프리팹)를 드래그해 가마솥에 넣다 보면 단어가 떠오른다.</summary>
public class CauldronGame : CheatGame
{
    private const float RiseDuration = 0.8f;

    [Header("재료")]
    [Tooltip("선반에 놓을 재료 (Item 프리팹을 드래그)")]
    [SerializeField] private Item[] ingredients;
    [Tooltip("단어가 떠오를 때까지 넣어야 하는 재료 수")]
    [SerializeField, Min(1)] private int requiredCount = 3;
    [Tooltip("복제해서 사용할 재료 칸 (비활성 상태로 둔다)")]
    [SerializeField] private Ingredient ingredientTemplate;

    [Header("가마솥")]
    [Tooltip("재료를 놓을 수 있는 영역")]
    [SerializeField] private RectTransform pot;
    [SerializeField] private Image liquid;
    [Tooltip("재료를 넣을 때마다 이 색에서 저 색으로 변한다")]
    [SerializeField] private Color startColor = Color.gray;
    [SerializeField] private Color doneColor = Color.green;
    [SerializeField] private RectTransform[] bubbles;
    [SerializeField] private float bubbleHeight = 90f;
    [Tooltip("재료가 빠질 때 튀는 물방울. 색은 그때의 물 색을 따른다")]
    [SerializeField] private ParticleStyle splash;

    [Header("단어")]
    [SerializeField] private TMP_Text wordText;
    [SerializeField] private float riseHeight = 130f;

    private readonly List<Ingredient> shelf = new List<Ingredient>();
    private int count;

    protected override void OnPrepare()
    {
        if (shelf.Count == 0)
        {
            foreach (Item item in ingredients)
            {
                Ingredient ingredient = Instantiate(ingredientTemplate, ingredientTemplate.transform.parent);
                ingredient.gameObject.SetActive(true);
                ingredient.Show(item);
                shelf.Add(ingredient);
            }
        }
        foreach (Ingredient ingredient in shelf)
        {
            ingredient.SetUsed(false);
        }

        count = 0;
        liquid.color = startColor;
        SetRise(0f);
    }

    protected override void OnPieceChanged() => wordText.text = Piece;

    private void Update()
    {
        // 거품은 서로 엇갈려 떠올랐다가 사라진다.
        for (int i = 0; i < bubbles.Length; i++)
        {
            float t = Mathf.Repeat(Time.time * 0.6f + (float)i / bubbles.Length, 1f);
            Vector2 position = bubbles[i].anchoredPosition;
            position.y = t * bubbleHeight;
            bubbles[i].anchoredPosition = position;
            bubbles[i].localScale = Vector3.one * Mathf.Sin(t * Mathf.PI);
        }
    }

    /// <summary>재료를 놓은 곳이 가마솥이면 넣는다.</summary>
    public void Drop(Ingredient ingredient, PointerEventData eventData)
    {
        if (IsFound || !RectTransformUtility.RectangleContainsScreenPoint(pot, eventData.position, eventData.pressEventCamera))
        {
            return;
        }

        count++;
        ingredient.SetUsed(true);
        liquid.color = Color.Lerp(startColor, doneColor, (float)count / requiredCount);
        particles.Emit(liquid.transform.position, splash, liquid.color);
        spring.Punch(1.6f);
        if (count >= requiredCount)
        {
            StartCoroutine(RaiseWord());
            Complete();
        }
    }

    private IEnumerator RaiseWord()
    {
        for (float t = 0f; t < RiseDuration; t += Time.deltaTime)
        {
            SetRise(t / RiseDuration);
            yield return null;
        }
        SetRise(1f);
    }

    private void SetRise(float t)
    {
        wordText.alpha = t;
        wordText.rectTransform.anchoredPosition = new Vector2(0f, Mathf.SmoothStep(0f, riseHeight, t));
    }
}
