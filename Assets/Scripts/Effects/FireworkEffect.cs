using UnityEngine;
using UnityEngine.UIElements;
using System.Collections.Generic;

/// <summary>
/// Фейерверк поверх UI Toolkit.
/// Вешается на GameObject с UIDocument (или UIManager).
/// Вызов: FireworkEffect.PlayAtScreenCenter() — или Play(positionInRoot).
/// </summary>
public class FireworkEffect : MonoBehaviour
{
    public static FireworkEffect Instance { get; private set; }

    [SerializeField] private int particlesPerBurst = 12;
    [SerializeField] private float lifetime = 1.2f;
    [SerializeField] private float gravity = 220f;

    private UIDocument _doc;
    private VisualElement _fxLayer;
    private bool _scheduled;

    private class Particle
    {
        public Label label;
        public Vector2 pos;
        public Vector2 velocity;
        public float age;
        public Color color;
    }

    private readonly List<Particle> _particles = new();

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        _doc = GetComponent<UIDocument>();
    }

    private void Start()
    {
        if (_doc == null) _doc = FindAnyObjectByType<UIDocument>();
        if (_doc == null || _doc.rootVisualElement == null) return;

        if (_doc.rootVisualElement.Q<VisualElement>("FireworkLayer") != null) return;

        _fxLayer = new VisualElement { name = "FireworkLayer" };
        _fxLayer.pickingMode = PickingMode.Ignore;
        _fxLayer.style.position = Position.Absolute;
        _fxLayer.style.left = 0;
        _fxLayer.style.top = 0;
        _fxLayer.style.right = 0;
        _fxLayer.style.bottom = 0;
        _doc.rootVisualElement.Add(_fxLayer);
    }

    public static void PlayAtScreenCenter()
    {
        if (Instance == null || Instance._doc == null || Instance._doc.rootVisualElement == null) return;
        var r = Instance._doc.rootVisualElement.contentRect;
        Instance.SpawnBurst(new Vector2(r.width * 0.5f, r.height * 0.4f));
    }

    public static void Play(Vector2 positionInRoot)
    {
        if (Instance == null) return;
        Instance.SpawnBurst(positionInRoot);
    }

    private void SpawnBurst(Vector2 center)
    {
        if (_fxLayer == null || _particles.Count > 200) return;

        Color[] palette =
        {
            new Color(1f, 0.85f, 0.2f),
            new Color(1f, 0.3f, 0.3f),
            new Color(0.4f, 0.9f, 0.4f),
            new Color(0.5f, 0.8f, 1f),
            new Color(1f, 1f, 1f)
        };

        for (int i = 0; i < particlesPerBurst; i++)
        {
            float angle = (i / (float)particlesPerBurst) * Mathf.PI * 2f;
            float speed = Random.Range(60f, 160f);
            Vector2 vel = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;

            var lbl = new Label("✦");
            lbl.pickingMode = PickingMode.Ignore;
            lbl.style.position = Position.Absolute;
            lbl.style.fontSize = Random.Range(14, 24);
            var col = palette[Random.Range(0, palette.Length)];
            lbl.style.color = col;
            lbl.style.left = center.x;
            lbl.style.top = center.y;

            _fxLayer.Add(lbl);

            _particles.Add(new Particle
            {
                label = lbl,
                pos = center,
                velocity = vel,
                age = 0f,
                color = col
            });
        }

        if (!_scheduled)
        {
            _scheduled = true;
            _fxLayer.schedule.Execute(UpdateParticles).Every(16);
        }
    }

    private void UpdateParticles()
    {
        float dt = 0.016f;

        for (int i = _particles.Count - 1; i >= 0; i--)
        {
            var p = _particles[i];
            p.age += dt;

            if (p.age >= lifetime)
            {
                if (p.label.parent != null) p.label.RemoveFromHierarchy();
                _particles.RemoveAt(i);
                continue;
            }

            p.velocity.y += gravity * dt;
            p.pos += p.velocity * dt;

            float t = p.age / lifetime;
            float alpha = 1f - t;

            p.label.style.left = p.pos.x;
            p.label.style.top = p.pos.y;
            p.label.style.opacity = alpha;
            p.label.style.color = new Color(p.color.r, p.color.g, p.color.b, alpha);
        }

        if (_particles.Count == 0)
            _scheduled = false;
    }
}