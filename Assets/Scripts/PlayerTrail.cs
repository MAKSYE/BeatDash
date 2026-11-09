using UnityEngine;

// Шлейф із частинок позаду гравця. Повісь на Player (скрипт сам створить систему частинок).
// Частинки сипляться, коли куб на землі, і завжди в кораблі, як у GD. У UFO за замовчуванням без шлейфу.
[RequireComponent(typeof(PlayerController))]
public class PlayerTrail : MonoBehaviour
{
    [Header("Вигляд")]
    public Color trailColor = new Color(0.5f, 1f, 0.1f, 1f);
    public Material particleMaterial;          // необов'язково; якщо порожньо, береться Sprites/Default
    public float particleSize = 0.12f;
    public float lifetime = 0.45f;
    public float emissionRate = 45f;

    [Header("Положення")]
    public Vector2 cubeOffset = new Vector2(-0.45f, -0.45f); // позаду-знизу куба
    public Vector2 shipOffset = new Vector2(-0.6f, 0f);      // позаду корабля
    public Vector2 ufoOffset = new Vector2(-0.5f, -0.1f);    // позаду UFO

    [Header("Коли сипати")]
    public bool onlyWhenGroundedInCube = true;
    public bool emitInUfo = false;             // увімкни, якщо хочеш шлейф і в UFO
    public LayerMask groundLayer;

    private PlayerController player;
    private ParticleSystem ps;
    private Transform psTransform;
    private ParticleSystem.EmissionModule emission;
    private Collider2D solid;

    void Start()
    {
        player = GetComponent<PlayerController>();

        foreach (Collider2D c in GetComponents<Collider2D>())
            if (!c.isTrigger) solid = c;

        GameObject go = new GameObject("Trail");
        psTransform = go.transform;
        psTransform.SetParent(transform, false);

        ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World; // частинки лишаються позаду, а не їдуть із кубом
        main.startLifetime = lifetime;
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 1.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(particleSize * 0.6f, particleSize);
        main.startColor = trailColor;
        main.gravityModifier = 0.3f;
        main.maxParticles = 200;
        main.playOnAwake = false;

        emission = ps.emission;
        emission.rateOverTime = emissionRate;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(0.05f, 0.2f, 0f);
        shape.rotation = new Vector3(0f, 0f, 180f); // викидаємо назад

        // згасання і зменшення з часом
        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        col.color = g;

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sortingOrder = 0;
        r.material = particleMaterial != null ? particleMaterial : new Material(Shader.Find("Sprites/Default"));

        ps.Play();
    }

    void LateUpdate()
    {
        if (ps == null || player == null) return;

        PlayerMode m = player.Mode;

        Vector2 offset;
        switch (m)
        {
            case PlayerMode.Ship: offset = shipOffset; break;
            case PlayerMode.UFO:  offset = ufoOffset;  break;
            default:              offset = cubeOffset; break;
        }

        // при русі вліво шлейф опиняється з іншого боку й летить в інший бік
        int dir = player.MoveDir;
        int grav = player.GravityDir;   // при перевернутій гравітації шлейф опиняється вгорі
        psTransform.localPosition = new Vector3(offset.x * dir, offset.y * grav, 0f);

        var shape = ps.shape;
        shape.rotation = new Vector3(0f, 0f, dir > 0 ? 180f : 0f);

        bool shouldEmit = true;
        if (m == PlayerMode.Wave)
        {
            shouldEmit = false;   // у хвилі свій слід-зигзаг
        }
        else if (m == PlayerMode.UFO)
        {
            shouldEmit = emitInUfo;
        }
        else if ((m == PlayerMode.Cube || m == PlayerMode.Ball || m == PlayerMode.Blink) && onlyWhenGroundedInCube && solid != null)
        {
            Bounds b = solid.bounds;
            // перевіряємо поверхню в бік гравітації (земля або стеля)
            Vector2 origin = new Vector2(b.center.x, grav > 0 ? b.min.y + 0.02f : b.max.y - 0.02f);
            shouldEmit = Physics2D.Raycast(origin, Vector2.down * grav, 0.12f, groundLayer).collider != null;
        }

        emission.enabled = shouldEmit;
    }
}
