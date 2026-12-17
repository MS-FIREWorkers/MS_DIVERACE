using UnityEngine;

[DisallowMultipleComponent]
public sealed class DayFireworkFlight : MonoBehaviour
{
    private enum Style { Aerial, Sparkler }
    [SerializeField] private Style _style = Style.Aerial;
    [SerializeField] private ParticleSystem _smoke = null;
    [SerializeField, Min(.1f)] private float _height = 4.9f;
    [SerializeField, Min(.1f)] private float _riseTime = 2.15f;
    [Tooltip("上昇中の塊と尾に共通の太さ")]
    [SerializeField, Min(.05f)] private float _flightWidth = .364f;
    [Tooltip("頂点で開いた後の煙の大きさ")]
    [SerializeField, Min(.1f)] private float _size = 1.12f;
    [SerializeField, Min(0)] private float _sway = .19f;
    [SerializeField, Min(0)] private float _trailSeconds = .78f;
    [SerializeField] private Color[] _burstColors =
    {
        new Color(.94f, .12f, .26f), new Color(.12f, .53f, .94f), new Color(1f, .66f, .08f)
    };

    private const int Puffs = 20;
    private const int Trail = 28;
    private const int PerCloud = Puffs + Trail;
    private const float Stagger = .32f;
    private const float Dissolve = 1.35f;
    private readonly ParticleSystem.Particle[] _particles = new ParticleSystem.Particle[PerCloud * 3];
    private int _nextCloud;
    private float _phase;

    private void Awake()
    {
        var main = _smoke.main;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.maxParticles = _particles.Length;
        main.duration = _riseTime + Mathf.Max(Dissolve, _trailSeconds) + 2 * Stagger + .2f;
        // The head and the trailing smoke have separate size and opacity curves.
        var size = _smoke.sizeOverLifetime;
        size.enabled = false;
        var color = _smoke.colorOverLifetime;
        color.enabled = false;
        enabled = false;
    }

    public void Begin()
    {
        _phase = Random.Range(0f, 6.28f);
        _nextCloud = 0;
        enabled = true;
        Advance();
    }

    private void Update() => Advance();

    private void Advance()
    {
        if (!_smoke.isPlaying)
        {
            enabled = false;
            return;
        }

        int clouds = _style == Style.Aerial ? 3 : 2;
        while (_nextCloud < clouds && _smoke.time >= _nextCloud * Stagger)
            EmitCloud(_nextCloud++);

        int count = _smoke.GetParticles(_particles);
        if (count == 0 && _nextCloud == clouds) enabled = false;
        for (int i = 0; i < count; i++)
        {
            ref var puff = ref _particles[i];
            int id = (int)puff.randomSeed - 1;
            int cloud = id / PerCloud;
            int j = id % PerCloud;
            float age = puff.startLifetime - puff.remainingLifetime;
            if (j < Puffs) SetHead(ref puff, cloud, j, age);
            else SetTrail(ref puff, cloud, j - Puffs, age);
        }
        if (count > 0) _smoke.SetParticles(_particles, count);
    }

    private void EmitCloud(int cloud)
    {
        int count = _trailSeconds > 0 ? PerCloud : Puffs;
        for (int j = 0; j < count; j++)
        {
            var puff = new ParticleSystem.EmitParams
            {
                randomSeed = (uint)(1 + cloud * PerCloud + j),
                position = Path(cloud, 0),
                velocity = Vector3.zero,
                rotation = Random.Range(0f, 360f),
                angularVelocity = Random.Range(-32f, 32f),
                startSize = .1f,
                startLifetime = _riseTime + (j < Puffs ? Dissolve : _trailSeconds),
                startColor = Color.clear
            };
            _smoke.Emit(puff, 1);
        }
    }

    private Vector3 Path(int cloud, float t)
    {
        float side = cloud == 0 ? -1 : cloud == 1 ? 1 : 0;
        float phase = _phase + cloud * 2.4f;
        bool aerial = _style == Style.Aerial;
        float rise = t * (1.38f - .38f * t);
        float drift = Mathf.Sin(phase + t * (aerial ? 6f : 9f)) + .24f * Mathf.Sin(phase + t * 15f);
        float x = side * (.85f + rise * (aerial ? 1.05f : .54f)) + _sway * drift + .18f * t;
        return new Vector3(x, -.62f + (_height - .48f * Mathf.Abs(side)) * rise, .4f);
    }

    private void SetTrail(ref ParticleSystem.Particle puff, int cloud, int j, float age)
    {
        // Follow earlier points on the same path, then drift away after the head opens.
        float fraction = (j + 1f) / Trail;
        float delay = fraction * _trailSeconds;
        float travel = age - delay;
        float fade = Mathf.Clamp01(travel * 12) * (1 - Mathf.SmoothStep(0, 1, (travel - _riseTime) * 4));
        var point = Path(cloud, Mathf.Clamp01(travel / _riseTime));
        point.x += fraction * (.09f + .04f * Mathf.Sin(age * 3 + j * .45f));
        puff.position = point;
        puff.startSize = _flightWidth;
        puff.startColor = new Color(.49f, .49f, .49f, .68f * (1 - fraction * .92f) * fade);
    }

    private void SetHead(ref ParticleSystem.Particle puff, int cloud, int j, float age)
    {
        float after = Mathf.Max(0, age - _riseTime);
        float open = 1 - Mathf.Exp(-after * 8);
        float edge = Mathf.Sqrt((j + .5f) / Puffs);
        float angle = _phase + cloud * 2.4f + j * 2.4f + after * .22f;
        var point = Path(cloud, Mathf.Min(1, age / _riseTime));
        // The head spans two offset radii plus one puff diameter.
        float radius = edge * (Mathf.Lerp(.24f * _flightWidth, .74f * _size, open) + .12f * _size * after);
        point.x += radius * Mathf.Cos(angle) + .13f * after;
        point.y += radius * Mathf.Sin(angle) + .16f * after;
        point.z += radius * .38f * Mathf.Sin(angle * 1.7f);
        puff.position = point;
        float diameter = Mathf.Lerp(.52f * _flightWidth, .64f * _size, open) + .22f * _size * after;
        puff.startSize = diameter * (1.1f - .24f * edge);

        float gray = .34f + .23f * edge;
        Color tint = _burstColors.Length == 0 ? Color.gray : _burstColors[cloud % _burstColors.Length];
        Color c = Color.Lerp(new Color(gray, gray, gray), tint, Mathf.Clamp01(after * 16));
        c.a = (.76f - .26f * edge) * Mathf.Clamp01(age * 12)
            * (1 - Mathf.SmoothStep(0, 1, (after - .23f) / (Dissolve - .23f)));
        puff.startColor = c;
    }
}
