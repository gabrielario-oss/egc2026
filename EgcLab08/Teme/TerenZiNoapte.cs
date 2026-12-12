// VARIANTA B: teren cu ciclu zi-noapte
using OpenTK.Mathematics;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace Egc;

/// <summary>
/// Teren 120 x 120 celule (HeightField), cu inaltimile date de zgomotul fbm calculat in C#.
/// Doua tipuri de lumina: soarele (DIRECTIONALA, traverseaza cerul) si un foc de tabara (PUNCTIFORMA, cu atenuare,
/// vizibila mai ales noaptea). Shaderul este terrain.frag (Phong pe fragment).
///   D = sari un sfert de zi (Tween)     E = teren nou
/// </summary>
public sealed class TerenZiNoapte : Scene
{
    private const string NextHour = "teren: sari un sfert de zi";
    private const string NewTerrain = "teren: genereaza altul";

    private const float DayLength = 45.0f;   // o zi = 45 s de joc

    private Material _terrainMat = null!;
    private Mesh _terrainMesh = null!;
    private SceneObject _sun = null!, _fire = null!;
    private float _time;                                           // timpul de joc, pentru palpairea focului

    private int _seed = 1;
    private float _auto = 0.35f;                                   // ora curenta (0..1), creste cu timpul de joc
    private readonly Tween _skip = Tween.Float(0, 0, 1, Easing.EaseInOut);   // saltul facut cu tasta D
    private float _phase;                                          // 0 = miezul noptii, 0.5 = amiaza

    public override string Name => "teren zi-noapte";
    public override IEnumerable<string> ActionNames => new[] { NextHour, NewTerrain };
    public override string Status => $"ora {_phase * 24:00.0}";

    // --- zgomot fbm (ca in laboratorul 7, dar in C#) -----------------------------------------

    private static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0xFFFFFF) / 16777215.0f;
        }
    }

    private static float ValueNoise(float x, float y, int seed)
    {
        int xi = (int)MathF.Floor(x), yi = (int)MathF.Floor(y);
        float fx = x - xi, fy = y - yi;
        fx = fx * fx * (3 - 2 * fx);
        fy = fy * fy * (3 - 2 * fy);
        float a = Hash(xi, yi, seed), b = Hash(xi + 1, yi, seed);
        float c = Hash(xi, yi + 1, seed), d = Hash(xi + 1, yi + 1, seed);
        return Easing.Lerp(Easing.Lerp(a, b, fx), Easing.Lerp(c, d, fx), fy);
    }

    private static float Fbm(float x, float y, int seed)
    {
        float sum = 0, amp = 0.5f, norm = 0;
        for (int i = 0; i < 5; i++)
        {
            sum += amp * ValueNoise(x, y, seed + i);
            norm += amp;
            x *= 2; y *= 2; amp *= 0.5f;
        }
        return sum / norm;   // 0..1
    }

    private Mesh MakeTerrain() =>
        Shapes.HeightField(40.0f, 120, (x, z) => (Fbm(x * 0.07f, z * 0.07f, _seed) - 0.45f) * 9.0f);

    // --- scena -------------------------------------------------------------------------------

    protected override void Load(Input input)
    {
        CameraPosition = new Vector3(0, 12, 28);
        CameraTarget = Vector3.Zero;
        Light.Orbiting = false;

        input.Bind(NextHour, Keys.D);
        input.Bind(NewTerrain, Keys.E);

        _terrainMat = AddMaterial("teren", "phong.vert", "terrain.frag")
            .Param("uWaterLevel", -3.0f, 3.0f, -0.5f)
            .Param("uSnowLevel", 0.0f, 6.0f, 3.0f)
            .Param("uRockSlope", 0.3f, 0.95f, 0.75f);

        _terrainMesh = AddMesh(MakeTerrain());
        SceneObject terrain = AddObject("teren", _terrainMesh, _terrainMat);
        terrain.Transform.Scale = new Vector3(1.0f, 1.2f, 1.0f);   // scalare NEUNIFORMA: cere matricea normalelor

        _sun = AddObject("soare", AddMesh(Shapes.Sphere(1.5f, 16, 8)));
        _sun.ShowNormals = false;

        _fire = AddObject("foc", AddMesh(Shapes.Sphere(0.25f, 12, 6)));
        _fire.ShowNormals = false;
        _terrainMat.Uniforms.Set("uFireAtten", new Vector3(1.0f, 0.09f, 0.032f));
        PlaceFire();

        UpdateSky();
    }

    /// <summary>Pune focul pe teren, putin deasupra solului (inaltimea se calculeaza ca la teren, cu scalarea 1.2).</summary>
    private void PlaceFire()
    {
        const float x = 6.0f, z = 4.0f;
        float ground = (Fbm(x * 0.07f, z * 0.07f, _seed) - 0.45f) * 9.0f * 1.2f;
        _fire.Transform.Position = new Vector3(x, MathF.Max(ground, _terrainMat.Uniforms.Get<float>("uWaterLevel")) + 0.6f, z);
    }

    public override void Update(float dt, Input input)
    {
        base.Update(dt, input);

        _time += dt;
        _auto += dt / DayLength;
        _skip.Update(dt);

        if (input.WasPressed(NextHour))
        {
            _skip.GoTo(_skip.Scalar + 0.25f, 2.0f);   // Tween: sari lin un sfert de zi
        }

        if (input.WasPressed(NewTerrain))
        {
            _seed++;
            _terrainMesh = ReplaceMesh(_terrainMesh, MakeTerrain());
            PlaceFire();
            ConsolePanel.PrintMessage($"teren nou (seed {_seed})");
        }

        UpdateSky();
    }

    /// <summary>Calculeaza directia, culoarea soarelui si lumina ambientala din ora zilei.</summary>
    private void UpdateSky()
    {
        float t = _auto + _skip.Scalar;
        _phase = t - MathF.Floor(t);
        float a = _phase * MathF.Tau;

        Vector3 sunDir = Vector3.Normalize(new Vector3(MathF.Sin(a), -MathF.Cos(a), 0.35f));   // spre soare
        float e = sunDir.Y;                                                                    // inaltimea soarelui

        // cald spre orizont, alb sus; zero cand soarele e sub orizont
        float warm = 1.0f - Smooth(0.0f, 0.45f, e);
        Vector3 sunColor = Vector3.Lerp(new Vector3(1.0f, 0.96f, 0.88f), new Vector3(1.0f, 0.45f, 0.15f), warm)
                           * Smooth(-0.05f, 0.15f, e);

        // ambientala: scade noaptea
        Vector3 sky = Vector3.Lerp(new Vector3(0.03f, 0.04f, 0.10f), new Vector3(0.45f, 0.55f, 0.70f), Smooth(-0.15f, 0.25f, e));

        _terrainMat.Uniforms.Set("uSunDir", sunDir);
        _terrainMat.Uniforms.Set("uSunColor", sunColor);
        _terrainMat.Uniforms.Set("uSkyColor", sky);

        // Focul: aprins mai tare cand soarele e jos, cu o palpaire usoara
        float flicker = 1.0f + 0.15f * MathF.Sin(_time * 13.0f) + 0.1f * MathF.Sin(_time * 7.3f);
        float night = 1.0f - Smooth(-0.1f, 0.3f, e);
        Vector3 fireColor = new Vector3(1.0f, 0.5f, 0.2f) * (0.4f + 2.2f * night) * flicker;
        _terrainMat.Uniforms.Set("uFirePos", _fire.Transform.Position);
        _terrainMat.Uniforms.Set("uFireColor", fireColor);
        _fire.Tint = new Color4(1.0f, 0.55f, 0.2f, 1.0f);

        _sun.Transform.Position = sunDir * 30.0f;
        _sun.Tint = new Color4(sunColor.X + 0.05f, sunColor.Y + 0.05f, sunColor.Z + 0.05f, 1.0f);
    }

    private static float Smooth(float e0, float e1, float x)
    {
        float t = Math.Clamp((x - e0) / (e1 - e0), 0.0f, 1.0f);
        return t * t * (3 - 2 * t);
    }

    public override IEnumerable<string> Describe()
    {
        foreach (string line in base.Describe()) yield return line;
        yield return $"Ora            : {_phase * 24:00.0}  (o zi = {DayLength:0} s de joc)";
        yield return "Lumini         : soare (directionala) + foc (punctiforma, cu atenuare)";
        yield return $"Teren          : 120 x 120 celule, {_terrainMesh.VertexCount} varfuri, seed {_seed}";
    }
}
