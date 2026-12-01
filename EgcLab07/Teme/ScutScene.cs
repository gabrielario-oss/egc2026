// Varianta B: bara de viață și scutul
using OpenTK.Mathematics;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace Egc;

/// <summary>
/// Tema 7, varianta B: un personaj (cub), o bară de viață cu segmente (healthbar.frag) și un scut (shield.frag).
/// X = lovitură, V = vindecare, Space = scut pornit / oprit. Toate tranzițiile folosesc Tween pe uniforme.
/// </summary>
public sealed class ScutScene : Scene
{
    private const string Hit = "scut: lovitură";
    private const string Heal = "scut: vindecare";
    private const string ToggleShield = "scut: pornit / oprit";

    private Material _bar = null!, _shield = null!;
    private SceneObject _hero = null!;

    private Tween _value = null!, _trail = null!, _power = null!;   // viața afișată, "urma", scutul (0..1)
    private float _life = 1.0f;          // viața reală, în [0, 1]
    private float _trailHold;            // cât mai rămâne urma neschimbată
    private bool _trailPending;
    private float _flash, _shieldFlash;  // 1 la lovitură, apoi scad exponențial
    private bool _shieldOn;

    public override string Name => "scut";
    public override IEnumerable<string> ActionNames => new[] { Hit, Heal, ToggleShield };
    public override string Status => $"viață: {_life * 100:0}% | scut: {(_shieldOn ? "pornit" : "oprit")}";

    protected override void Load(Input input)
    {
        CameraPosition = new Vector3(0.0f, 1.8f, 6.0f);
        CameraTarget = new Vector3(0.0f, 1.5f, 0.0f);

        input.Bind(Hit, Keys.X);
        input.Bind(Heal, Keys.V);
        input.Bind(ToggleShield, Keys.Space);

        Mesh grid = AddMesh(Shapes.Grid(10, 1.0f, new Color4(0.30f, 0.33f, 0.38f, 1.0f)));
        Mesh quad = AddMesh(Shapes.Quad(3.0f, 0.4f));
        Mesh sphere = AddMesh(Shapes.ShadedSphere(1.3f, 48, 24));
        Mesh cube = AddMesh(Shapes.ShadedCube());

        AddObject("podea", grid);

        _bar = AddMaterial("bară", "procedural.vert", "healthbar.frag")
            .Param("uSegments", 1, 20, 10)
            .Param("uRadius", 0.05f, 0.5f, 0.3f);
        _bar.Transparent = true;
        _bar.Uniforms.Set("uAspect", 7.5f);
        _bar.Uniforms.Set("uColorLow", new Vector3(0.90f, 0.15f, 0.15f));
        _bar.Uniforms.Set("uColorMid", new Vector3(0.95f, 0.80f, 0.15f));
        _bar.Uniforms.Set("uColorHigh", new Vector3(0.25f, 0.85f, 0.30f));

        _shield = AddMaterial("scut", "procedural.vert", "shield.frag")
            .Param("uBands", 2.0f, 20.0f, 8.0f)
            .Param("uSpeed", 0.0f, 3.0f, 0.5f);
        _shield.Transparent = true;
        _shield.Uniforms.Set("uColor", new Vector3(0.3f, 0.75f, 1.0f));

        _value = Tween.Float(1, 1, 0.35f, Easing.EaseInOut);
        _trail = Tween.Float(1, 1, 0.5f, Easing.EaseInOut);
        _power = Tween.Float(0, 0, 0.5f, Easing.EaseInOut);

        _hero = AddObject("erou", cube);
        _hero.Transform.Position = new Vector3(0, 1.0f, 0);
        _hero.Transform.Scale = new Vector3(1.2f);
        _hero.Spin = new Vector3(0, 30, 0);
        AddObject("bară", quad, _bar).Transform.Position = new Vector3(0, 2.9f, 0);
        AddObject("scut", sphere, _shield).Transform.Position = new Vector3(0, 1.0f, 0);
    }

    public override void Update(float dt, Input input)
    {
        base.Update(dt, input);

        if (input.WasPressed(Hit))
        {
            _life = MathF.Max(0.0f, _life - (_shieldOn ? 0.06f : 0.15f));
            _value.GoTo(_life, 0.35f);
            _trailHold = 0.7f;
            _trailPending = true;
            if (_shieldOn) _shieldFlash = 1.0f; else _flash = 1.0f;
        }
        if (input.WasPressed(Heal))
        {
            _life = MathF.Min(1.0f, _life + 0.2f);
            _value.GoTo(_life, 0.35f);
            _trail.GoTo(_life, 0.35f);
            _trailPending = false;
        }
        if (input.WasPressed(ToggleShield))
        {
            _shieldOn = !_shieldOn;
            _power.GoTo(_shieldOn ? 1.0f : 0.0f, 0.5f);
        }

        // Urma rămâne vizibilă câteva clipe, apoi se alătură barii.
        if (_trailPending && (_trailHold -= dt) <= 0.0f)
        {
            _trail.GoTo(_life, 0.5f);
            _trailPending = false;
        }
        _value.Update(dt);
        _trail.Update(dt);
        _power.Update(dt);

        // Flash-ul scade exponențial: același rezultat la orice număr de cadre pe secundă.
        _flash *= MathF.Exp(-6.0f * dt);
        _shieldFlash *= MathF.Exp(-6.0f * dt);

        _bar.Uniforms.Set("uValue", _value.Scalar);
        _bar.Uniforms.Set("uTrail", MathF.Max(_trail.Scalar, _value.Scalar));
        _bar.Uniforms.Set("uFlash", _flash);
        _shield.Uniforms.Set("uPower", _power.Scalar);
        _shield.Uniforms.Set("uFlash", _shieldFlash);
        _hero.Tint = new Color4(0.4f + 0.6f * _flash, 0.7f * (1.0f - _flash), 1.0f * (1.0f - _flash), 1.0f);
    }

    public override IEnumerable<string> Describe()
    {
        foreach (string line in base.Describe()) yield return line;
        yield return $"Viață / urmă  : {_life:0.##} / {_trail.Scalar:0.##}   scut: {(_shieldOn ? "pornit" : "oprit")}";
    }
}
