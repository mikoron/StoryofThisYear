using UnityEngine;
using UnityEngine.UI;

/// <summary>ParticleSystemの四角い破片をOverlay Canvas上に描く。粒の配列は使い回す。</summary>
[RequireComponent(typeof(ParticleSystem), typeof(CanvasRenderer))]
public sealed class WSTitleParticleGraphic : MaskableGraphic
{
    [SerializeField, Min(1)] private int burstCount = 6;
    [SerializeField, Min(0.01f)] private float lifetime = 0.4f;
    [SerializeField, Min(1)] private float speed = 110;
    [SerializeField, Min(1)] private float size = 9;
    [SerializeField] private Color fragmentColor = new Color(0.65f, 0.78f, 0.73f, 1);
    private ParticleSystem source;
    private readonly ParticleSystem.Particle[] particles = new ParticleSystem.Particle[128];
    private int particleCount;

    protected override void Awake()
    {
        base.Awake();
        source = GetComponent<ParticleSystem>();
        raycastTarget = false;
    }

    public void Burst(RectTransform tile)
    {
        if(source == null || tile == null) return;

        source.Play();
        Vector3 position = rectTransform.InverseTransformPoint(tile.position);

        for(int i = 0; i < burstCount; i++)
        {
            Vector2 direction = Random.insideUnitCircle.normalized;
            Color particleColor = fragmentColor;

            if(i % 2 == 0)
            {
                particleColor = new Color(1, 0.98f, 0.9f, 1);
            }

            var parameters = new ParticleSystem.EmitParams
            {
                position = position,
                velocity = direction * Random.Range(speed * 0.6f, speed),
                startSize = Random.Range(size * 0.6f, size),
                startLifetime = lifetime,
                startColor = particleColor
            };
            source.Emit(parameters, 1);
        }
    }

    private void LateUpdate()
    {
        if(source == null) return;

        int previousCount = particleCount;
        particleCount = source.GetParticles(particles);

        if(particleCount > 0 || previousCount > 0)
        {
            SetVerticesDirty();
        }
    }

    protected override void OnPopulateMesh(VertexHelper helper)
    {
        helper.Clear();

        if(source == null) return;

        for(int i = 0; i < particleCount; i++)
        {
            var particle = particles[i];
            float halfSize = particle.GetCurrentSize(source) * 0.5f;
            Color tint = particle.GetCurrentColor(source);
            tint.a *= Mathf.Clamp01(particle.remainingLifetime / Mathf.Max(0.001f, particle.startLifetime));
            Vector3 position = particle.position;
            int vertex = helper.currentVertCount;
            helper.AddVert(position + new Vector3(-halfSize, -halfSize), tint, Vector2.zero);
            helper.AddVert(position + new Vector3(-halfSize, halfSize), tint, Vector2.zero);
            helper.AddVert(position + new Vector3(halfSize, halfSize), tint, Vector2.zero);
            helper.AddVert(position + new Vector3(halfSize, -halfSize), tint, Vector2.zero);
            helper.AddTriangle(vertex, vertex + 1, vertex + 2);
            helper.AddTriangle(vertex, vertex + 2, vertex + 3);
        }
    }

    public void Clear()
    {
        if(source != null)
        {
            source.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        particleCount = 0;
        SetVerticesDirty();
    }

    protected override void OnDisable()
    {
        Clear();
        base.OnDisable();
    }
}
