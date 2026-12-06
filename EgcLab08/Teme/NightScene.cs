// Varianta A - o piateta noaptea: luna, patru felinare si lanterna camerei.
using OpenTK.Mathematics;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace Egc;

public sealed class NightScene : Scene
{
    private const string ToggleLamp = "felinarul urmator: aprindere / stingere";
    private readonly Vector3[] _lampPositions =
    {
        new(-4.5f, 3.2f, -2.0f), new(4.5f, 3.2f, -2.0f),
        new(-4.5f, 3.2f, 3.5f), new(4.5f, 3.2f, 3.5f)
    };
    private readonly Tween[] _lampTweens = new Tween[4];
    private readonly bool[] _lampEnabled = { true, true, true, true };
    private readonly SceneObject[] _bulbs = new SceneObject[4];
    private readonly Vector3 _lampColor = new(1.0f, 0.73f, 0.35f);
    private Material _night = null!;
    private Mesh _cube = null!;
    private int _nextLamp;

    public override string Name => "Tema 8 A - piateta noaptea";
    public override string Status =>
        $"C: felinar {_nextLamp + 1} | intensitati: " +
        string.Join(", ", _lampTweens.Select(t => t.Scalar.ToString("0.00")));
    public override IEnumerable<string> ActionNames => new[] { ToggleLamp };

    public NightScene()
    {
        CameraPosition = new Vector3(12, 10, 17);
        CameraTarget = new Vector3(0, 1, 0);
        NormalLength = 0.15f;
    }

    protected override void Load(Input input)
    {
        input.Bind(ToggleLamp, Keys.C);
        _night = AddMaterial("Noapte", "phong.vert", "night.frag")
            .Param("uMoonStrength", 0.0f, 1.0f, 0.18f)
            .Param("uSpotPower", 0.0f, 5.0f, 1.4f)
            .Param("uSpotAngle", 8.0f, 40.0f, 22.0f)
            .Param("uKs", 0.0f, 1.0f, 0.4f)
            .Param("uShininess", 2.0f, 128.0f, 32.0f);
        _night.Uniforms.Set("uAmbient", new Vector3(0.035f, 0.045f, 0.075f));
        _night.Uniforms.Set("uMoonDir", Vector3.Normalize(new Vector3(-0.5f, -1.0f, -0.3f)));
        _night.Uniforms.Set("uMoonColor", new Vector3(0.45f, 0.60f, 1.0f));
        _night.Uniforms.Set("uLampColor", _lampColor);

        _cube = AddMesh(Shapes.Cube());
        Mesh bulbMesh = AddMesh(Shapes.Sphere(1.0f, 20, 12));
        Color4 stone = new(0.42f, 0.44f, 0.50f, 1.0f);
        Color4 metal = new(0.13f, 0.16f, 0.20f, 1.0f);
        Box("Pavaj", new Vector3(0, -0.2f, 0), new Vector3(15, 0.4f, 13), stone);
        Box("Alee", new Vector3(0, 0.015f, 1), new Vector3(3, 0.03f, 10),
            new Color4(0.62f, 0.58f, 0.49f, 1));

        for (int i = 0; i < _lampPositions.Length; i++)
        {
            Vector3 p = _lampPositions[i];
            Box($"Soclu {i + 1}", new Vector3(p.X, 0.15f, p.Z),
                new Vector3(0.6f, 0.3f, 0.6f), stone);
            Box($"Stalp {i + 1}", new Vector3(p.X, 1.6f, p.Z),
                new Vector3(0.15f, 3.2f, 0.15f), metal);
            Box($"Acoperis felinar {i + 1}", p + new Vector3(0, 0.35f, 0),
                new Vector3(0.8f, 0.12f, 0.8f), metal);
            _bulbs[i] = AddObject($"Bec {i + 1}", bulbMesh);
            _bulbs[i].Transform.Position = p;
            _bulbs[i].Transform.Scale = new Vector3(0.23f);
            _bulbs[i].ShowNormals = false;
            _lampTweens[i] = Tween.Float(1, 1, 1, Easing.EaseInOut);
        }

        // Casele si bancile sunt cuburi scalate neuniform, cu muchii dure.
        for (int i = 0; i < 3; i++)
        {
            float x = -4.5f + 4.5f * i;
            float height = 3.0f + 0.5f * i;
            Box($"Casa {i + 1}", new Vector3(x, height / 2, -5),
                new Vector3(3.2f, height, 2.2f),
                new Color4(0.48f + 0.08f * i, 0.32f, 0.26f, 1));
            Box($"Acoperis casa {i + 1}", new Vector3(x, height + 0.12f, -5),
                new Vector3(3.5f, 0.24f, 2.5f), metal);
        }
        foreach (float x in new[] { -2.7f, 2.7f })
        {
            Box("Banca", new Vector3(x, 0.65f, 1), new Vector3(1.8f, 0.18f, 0.65f),
                new Color4(0.45f, 0.23f, 0.10f, 1));
            Box("Spatar", new Vector3(x, 1.05f, 0.7f), new Vector3(1.8f, 0.7f, 0.12f), stone);
            foreach (float dx in new[] { -0.6f, 0.6f })
                Box("Picior banca", new Vector3(x + dx, 0.3f, 1),
                    new Vector3(0.12f, 0.6f, 0.5f), metal);
        }
        UpdateLights();
    }

    private void Box(string name, Vector3 position, Vector3 scale, Color4 color)
    {
        SceneObject obj = AddObject(name, _cube, _night);
        obj.Transform.Position = position;
        obj.Transform.Scale = scale;
        obj.Tint = color;
    }

    public override void Update(float dt, Input input)
    {
        if (input.WasPressed(ToggleLamp))
        {
            int i = _nextLamp;
            _lampEnabled[i] = !_lampEnabled[i];
            _lampTweens[i].GoTo(_lampEnabled[i] ? 1.0f : 0.0f, 1.5f);
            _nextLamp = (_nextLamp + 1) % _lampPositions.Length;
        }
        foreach (Tween tween in _lampTweens)
            tween.Update(dt);
        foreach (SceneObject obj in Objects)
            obj.Update(dt);
        UpdateLights();
    }

    private void UpdateLights()
    {
        for (int i = 0; i < _lampPositions.Length; i++)
        {
            float power = _lampTweens[i].Scalar;
            _night.Uniforms.Set($"uLampPos[{i}]", _lampPositions[i]);
            _night.Uniforms.Set($"uLampPower[{i}]", power * 4.0f);
            _bulbs[i].Tint = new Color4(
                _lampColor.X * power, _lampColor.Y * power, _lampColor.Z * power, 1);
        }
    }

    public override void SetFrameUniforms(UniformSet frame)
    {
        // Uniformele specifice raman pe material, pentru a nu fi trimise
        // shaderelor basic si normals, care nu le folosesc.
        _night.Uniforms.Set("uSpotPos", Camera.Position);
        _night.Uniforms.Set("uSpotDir", Vector3.Normalize(Camera.Target - Camera.Position));
    }

    public override IEnumerable<string> Describe()
    {
        yield return "Varianta A - piateta cu luna, patru felinare si lanterna camerei.";
        yield return $"Obiecte: {Objects.Count}; iluminare Blinn-Phong pe fragment.";
        yield return "C comuta cate un felinar; tranzitie EaseInOut de 1.5 secunde de joc.";
        yield return "Luna directionala; felinare cu atenuare; spot cu margine neteda.";
        for (int i = 0; i < _lampPositions.Length; i++)
            yield return $"Felinar {i + 1}: pozitie {_lampPositions[i]}, intensitate {_lampTweens[i].Scalar:0.00}";
        yield return $"Lanterna: pozitie {Camera.Position}, directie {Camera.Target - Camera.Position}";
    }
}
