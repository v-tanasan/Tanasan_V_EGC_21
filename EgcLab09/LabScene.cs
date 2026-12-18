using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace Egc;

/// <summary>
/// Scena laboratorului 9: un rând de "exponate" cu texturi, pe o podea din dale. De la stânga la dreapta:
///   1. panoul de test (fără lumină): grila uv_test.png, cu repetarea (uTiling), modul de repetare (tasta W)
///      și deplasarea (tasta S) – P1, P4;
///   2. zarul: un cub cu fețele luate dintr-un ATLAS cu 6 imagini (zar.png) – P3;
///   3. lada: harta difuză (lada.png) și harta speculară (lada_spec.png): rama metalică lucește, lemnul nu – P6;
///   4. planeta: o sferă cu o hartă a lumii (planeta_zi.png), oceanele lucioase (planeta_spec.png) și,
///      pe partea de noapte, luminile orașelor (planeta_noapte.png) – P2, P6, P7*;
///   5. imaginea pixel art de 16 × 16 texeli, mărită (fără lumină) – P5, tasta J;
///   6. gardul: o textură cu canal alfa, cu "goluri" între scânduri – P7*.
/// Podeaua (dale.png) se repetă de multe ori (uTiling): la distanță se vede efectul filtrării (P5).
/// </summary>
public sealed class LabScene : Scene
{
    private const string NextWrap = "panoul: modul de repetare (Repeat / MirroredRepeat / ClampToEdge)";
    private const string ToggleScroll = "panoul: deplasarea texturii pornită / oprită";

    private static readonly TextureWrapMode[] WrapModes =
        { TextureWrapMode.Repeat, TextureWrapMode.MirroredRepeat, TextureWrapMode.ClampToEdge };

    private Texture _uvTest = null!;
    private Material _panel = null!;
    private int _wrap;
    private bool _scrolling;

    private SceneObject _lamp = null!;

    public override string Name => "laborator";

    public override IEnumerable<string> ActionNames => new[] { NextWrap, ToggleScroll };

    public override string Status => $"panou: {WrapModes[_wrap]}{(_scrolling ? ", deplasare" : "")}";

    protected override void Load(Input input)
    {
        CameraPosition = new Vector3(0.0f, 3.6f, 9.0f);
        CameraTarget = new Vector3(0.0f, 1.2f, 0.0f);

        input.Bind(NextWrap, Keys.W);
        input.Bind(ToggleScroll, Keys.S);

        // --- Texturile: imaginile din folderul Textures ------------------------------------------
        _uvTest = Texture.FromFile("uv_test.png");
        Texture dice = Texture.FromFile("zar.png");
        Texture crate = Texture.FromFile("lada.png");
        Texture crateSpecular = Texture.FromFile("lada_spec.png");
        Texture planetDay = Texture.FromFile("planeta_zi.png");
        Texture planetSpecular = Texture.FromFile("planeta_spec.png");
        Texture planetNight = Texture.FromFile("planeta_noapte.png");
        Texture tiles = Texture.FromFile("dale.png");
        Texture pixel = Texture.FromFile("pixel.png");
        Texture fence = Texture.FromFile("gard.png");

        // --- Materialele -------------------------------------------------------------------------
        _panel = AddUnlitMaterial("panou", _uvTest)
            .Param("uTiling", 0.5f, 4.0f, 1.0f);
        Material pixelArt = AddUnlitMaterial("pixel", pixel);

        Material floorMat = AddTexturedMaterial("podea", tiles)
            .Param("uTiling", 1.0f, 40.0f, 20.0f);
        floorMat.Uniforms.Set("uKs", 0.15f);

        Material diceMat = AddTexturedMaterial("zar", dice);
        diceMat.Uniforms.Set("uKs", 0.5f);
        diceMat.Uniforms.Set("uShininess", 64.0f);

        Material crateMat = AddTexturedMaterial("ladă", crate, crateSpecular)
            .Param("uKs", 0.0f, 2.0f, 1.0f)
            .Param("uShininess", 1.0f, 256.0f, 48.0f);

        Material planetMat = AddTexturedMaterial("planetă", planetDay, planetSpecular, planetNight);
        planetMat.Uniforms.Set("uKa", 0.06f);
        planetMat.Uniforms.Set("uKs", 0.8f);
        planetMat.Uniforms.Set("uShininess", 24.0f);

        Material fenceMat = AddTexturedMaterial("gard", fence);
        fenceMat.Uniforms.Set("uKs", 0.1f);

        // --- Formele -----------------------------------------------------------------------------
        Mesh square = AddMesh(Shapes.Quad(1.0f, 1.0f));      // UV de la (0, 0) la (1, 1)
        Mesh floor = AddMesh(Shapes.Quad(30.0f, 30.0f));
        Mesh die = AddMesh(DieMesh());
        Mesh cube = AddMesh(Shapes.Cube());
        Mesh sphere = AddMesh(Shapes.Sphere(0.8f, 64, 32));
        Mesh lamp = AddMesh(Shapes.Sphere(0.12f, 16, 8));

        // --- Obiectele ---------------------------------------------------------------------------
        const float y = 1.1f;

        SceneObject ground = AddObject("podea", floor, floorMat);
        ground.Transform.Rotation = new Vector3(-90, 0, 0);   // din planul XY în planul XZ, cu fața în sus
        ground.ShowNormals = false;

        SceneObject panel = AddObject("panou", square, _panel);
        panel.Transform.Position = new Vector3(-5.0f, y + 0.15f, 0);
        panel.Transform.Scale = new Vector3(1.6f, 1.6f, 1.0f);
        panel.Transform.Rotation = new Vector3(0, 20, 0);

        SceneObject dieObj = AddObject("zar", die, diceMat);
        dieObj.Transform.Position = new Vector3(-3.0f, y, 0);
        dieObj.Transform.Scale = new Vector3(0.9f);
        dieObj.Transform.Rotation = new Vector3(25, 35, 0);
        dieObj.Spin = new Vector3(0, 20, 0);

        SceneObject crateObj = AddObject("ladă", cube, crateMat);
        crateObj.Transform.Position = new Vector3(-1.2f, y, 0);
        crateObj.Transform.Rotation = new Vector3(0, 25, 0);
        crateObj.Spin = new Vector3(0, 10, 0);

        SceneObject planet = AddObject("planetă", sphere, planetMat);
        planet.Transform.Position = new Vector3(0.75f, y + 0.1f, 0);
        planet.Spin = new Vector3(0, 12, 0);

        SceneObject pixelObj = AddObject("pixel art", square, pixelArt);
        pixelObj.Transform.Position = new Vector3(2.75f, y + 0.15f, 0);
        pixelObj.Transform.Scale = new Vector3(1.5f, 1.5f, 1.0f);
        pixelObj.Transform.Rotation = new Vector3(0, -10, 0);

        SceneObject fenceObj = AddObject("gard", square, fenceMat);
        fenceObj.Transform.Position = new Vector3(4.8f, y + 0.15f, 0);
        fenceObj.Transform.Scale = new Vector3(1.7f, 1.7f, 1.0f);
        fenceObj.Transform.Rotation = new Vector3(0, -20, 0);

        // Lumina se vede ca o sferă mică, desenată fără iluminare, în culoarea luminii.
        _lamp = AddObject("lumina", lamp);
        _lamp.ShowNormals = false;
        Light.OrbitCenter = new Vector3(0.0f, 3.4f, 0.0f);
        Light.OrbitRadius = 3.5f;
        Light.Angle = 70.0f;
    }

    /// <summary>
    /// Zarul: cubul din Shapes.Cube (24 de vârfuri: fiecare față are vârfurile ei, cu UV de la (0, 0) la (1, 1)),
    /// cu coordonatele (u, v) mutate în celula potrivită a atlasului zar.png (secțiunea 3.3):
    ///   rândul de SUS al imaginii (v între 0.5 și 1): fețele 1, 2, 3;
    ///   rândul de JOS al imaginii (v între 0 și 0.5): fețele 4, 5, 6.
    /// Fețele opuse ale unui zar au suma 7.
    /// </summary>
    private static Mesh DieMesh()
    {
        Mesh mesh = Shapes.Cube();
        // Ordinea fețelor în Shapes.Cube: +Z, +X, −Z, −X, +Y, −Y. Numărul de pe fiecare:
        int[] numbers = { 1, 2, 6, 5, 3, 4 };

        // TODO 9.3: coordonatele (u, v) ale fiecărei fețe, în celula numărului ei din atlas
        //   Pentru fiecare față (0..5): n = numbers[face] − 1, coloana n % 3, rândul n / 3;
        //   colțul stânga-jos al celulei: (coloana / 3, rândul de sus ? 0.5 : 0), dimensiunea celulei (1/3, 1/2);
        //   pentru cele 4 vârfuri ale feței (v = 4 · face + 0..3): uv = mesh.GetUV(v), apoi
        //   mesh.SetUV(v, colț + uv * dimensiune) (Vector2 * Vector2 se înmulțesc pe componente).
        //   La sfârșit, mesh.UpdateVertices(). Până atunci, fiecare față arată tot atlasul.
        
        // Daca se inverseaza randurile, celulele se schimba in perechile 1 <-> 4, 2 <-> 5, 3 <-> 6.
        // Marginea întunecata din jurul fiecarei celule serveste drept zona tampon. Cu filtrarea Linear,
        // la granita dintre celule se pot amesteca texeli din ambele parti. Banda întunecata reduce
        // riscul ca punctele sau cifra din celula vecina sa se vada pe muchia zarului.
        
        Vector2 dimCelula = new Vector2(1f / 3f, 1f / 2f);
        
        for(int fata = 0; fata < numbers.Length; fata++)
        {
            int n = numbers[fata] - 1;
            int coloana = n % 3;
            int rand = n / 3;

            Vector2 coltStanga = new Vector2(coloana * dimCelula.X, (1 - rand) * dimCelula.Y);

            for(int varf = 0; varf < 4; varf++)
            {
                int v = 4 * fata + varf;
                Vector2 uv = mesh.GetUV(v);
                mesh.SetUV(v, coltStanga + uv * dimCelula);
            }
        }
        mesh.UpdateVertices();

        return mesh;
    }

    public override void Update(float dt, Input input)
    {
        base.Update(dt, input);

        if (input.WasPressed(NextWrap))
        {
            _wrap = (_wrap + 1) % WrapModes.Length;
            _uvTest.SetWrap(WrapModes[_wrap]);
            ConsolePanel.PrintMessage($"panoul: {WrapModes[_wrap]} (se vede cu panou.uTiling > 1)");
        }
        if (input.WasPressed(ToggleScroll))
        {
            _scrolling = !_scrolling;
            _panel.Uniforms.Set("uScroll", _scrolling ? new Vector2(0.15f, 0.05f) : Vector2.Zero);
            ConsolePanel.PrintMessage($"panoul: deplasarea {(_scrolling ? "pornită" : "oprită")}");
        }

        _lamp.Transform.Position = Light.Position;
        _lamp.Tint = new Color4(Light.Color.X, Light.Color.Y, Light.Color.Z, 1.0f);
    }

    public override IEnumerable<string> Describe()
    {
        foreach (string line in base.Describe()) yield return line;
        yield return $"Panoul         : {WrapModes[_wrap]}, deplasare {(_scrolling ? "pornită" : "oprită")}";
        foreach (Texture t in Texture.All)
        {
            yield return $"  textura {t.Name,-20} {t.Width,5} × {t.Height,-5} {t.Wrap}, {t.Filter}";
        }
    }
}
