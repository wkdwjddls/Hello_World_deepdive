using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

/// <summary>한 번에 뿌리는 입자의 모양과 움직임. 범위는 (최소, 최대)이다.</summary>
[Serializable]
public class ParticleStyle
{
    public Sprite sprite;
    public Color color = Color.white;
    [Min(0)] public int count = 8;
    public Vector2 size = new Vector2(10f, 20f);
    public Vector2 speed = new Vector2(100f, 250f);
    public Vector2 life = new Vector2(0.4f, 0.8f);
    [Tooltip("위쪽을 기준으로 퍼지는 각도. 360이면 사방으로 퍼진다")]
    [Range(0f, 360f)] public float spread = 360f;
    [Tooltip("아래로 떨어지는 힘. 음수면 떠오른다")]
    public float gravity;
}

/// <summary>UI 위에 입자를 뿌린다. 한 번 만든 입자는 다시 사용한다.</summary>
public class UiParticles : MonoBehaviour
{
    private class Particle
    {
        public Image image;
        public Vector2 velocity;
        public float gravity;
        public float age;
        public float life;
        public float alpha;
    }

    [Tooltip("동시에 보일 수 있는 최대 개수")]
    [SerializeField, Min(1)] private int capacity = 120;
    [Tooltip("복제해서 사용할 입자 (비활성 상태로 둔다)")]
    [SerializeField] private Image template;

    private readonly List<Particle> alive = new List<Particle>();
    private readonly Stack<Particle> pool = new Stack<Particle>();

    public void Emit(Vector3 worldPosition, ParticleStyle style) => Emit(worldPosition, style, style.color);

    /// <summary>모양은 그대로 두고 색만 바꿔 뿌린다.</summary>
    public void Emit(Vector3 worldPosition, ParticleStyle style, Color color)
    {
        if (!isActiveAndEnabled)
        {
            return;
        }

        Vector3 local = transform.InverseTransformPoint(worldPosition);
        for (int i = 0; i < style.count && alive.Count < capacity; i++)
        {
            Particle particle = pool.Count > 0 ? pool.Pop() : new Particle { image = Instantiate(template, transform) };
            float angle = (90f + Random.Range(-0.5f, 0.5f) * style.spread) * Mathf.Deg2Rad;
            particle.velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(style.speed.x, style.speed.y);
            particle.gravity = style.gravity;
            particle.age = 0f;
            particle.life = Mathf.Max(0.05f, Random.Range(style.life.x, style.life.y));
            particle.alpha = color.a;

            Image image = particle.image;
            image.sprite = style.sprite;
            image.color = color;
            image.rectTransform.sizeDelta = Vector2.one * Random.Range(style.size.x, style.size.y);
            image.rectTransform.localPosition = local;
            image.rectTransform.localScale = Vector3.one;
            image.gameObject.SetActive(true);
            alive.Add(particle);
        }
    }

    private void Update()
    {
        for (int i = alive.Count - 1; i >= 0; i--)
        {
            Particle particle = alive[i];
            particle.age += Time.deltaTime;
            if (particle.age >= particle.life)
            {
                Recycle(particle);
                alive.RemoveAt(i);
                continue;
            }

            particle.velocity += Vector2.down * (particle.gravity * Time.deltaTime);
            RectTransform rect = particle.image.rectTransform;
            rect.localPosition += (Vector3)(particle.velocity * Time.deltaTime);

            // 갑자기 생기거나 사라지지 않도록 나타날 때와 끝날 때 옅어진다.
            float t = particle.age / particle.life;
            Color color = particle.image.color;
            color.a = particle.alpha * Mathf.Clamp01(t * 8f) * (1f - t * t);
            particle.image.color = color;
            rect.localScale = Vector3.one * (1f - 0.4f * t);
        }
    }

    private void OnDisable()
    {
        foreach (Particle particle in alive)
        {
            Recycle(particle);
        }
        alive.Clear();
    }

    private void Recycle(Particle particle)
    {
        particle.image.gameObject.SetActive(false);
        pool.Push(particle);
    }
}
