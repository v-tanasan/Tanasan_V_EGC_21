// Varianta A: ceas analogic.
using OpenTK.Mathematics;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace Egc;

public sealed class ClockScene : Scene
{
    private const string ToggleTheme = "ceas: zi / noapte";
    private Material _clock = null!;
    private Tween _theme = null!;
    private bool _night;
    private double _elapsed;
    private const double StartSeconds = 10 * 3600 + 10 * 60;

    public override string Name => "ceas analogic";
    public override IEnumerable<string> ActionNames => new[] { ToggleTheme };
    public override string Status => $"{DisplayTime} | {(_night ? "noapte" : "zi")}";

    private string DisplayTime =>
        TimeSpan.FromSeconds((StartSeconds + _elapsed) % 86400).ToString(@"hh\:mm\:ss");

    protected override void Load(Input input)
    {
        CameraPosition = new Vector3(0f, 0f, 7f);
        CameraTarget = Vector3.Zero;
        input.Bind(ToggleTheme, Keys.Space);
        _clock = AddMaterial("ceas", "procedural.vert", "clock.frag")
            .Param("uRadius", 0.32f, 0.48f, 0.46f)
            .Param("uRimWidth", 0.012f, 0.06f, 0.028f);
        _clock.Transparent = true;
        _theme = Tween.Float(0f, 0f, 0.8f, Easing.EaseInOut);
        AddObject("cadran", AddMesh(Shapes.Quad(4.5f, 4.5f)), _clock);
        UpdateUniforms();
    }

    public override void Update(float dt, Input input)
    {
        if (input.WasPressed(ToggleTheme))
        {
            _night = !_night;
            _theme.GoTo(_night ? 1f : 0f, 0.8f);
        }
        _theme.Update(dt);
        _elapsed += dt;
        UpdateUniforms();
    }

    private void UpdateUniforms()
    {
        double seconds = StartSeconds + _elapsed;
        double tick = Math.Floor(seconds);
        float progress = Math.Clamp((float)(seconds - tick) / 0.14f, 0f, 1f);
        // Unwrapped seconds prevent the hand moving backwards at 59 -> 00.
        double displayedSecond = tick - 1 + Easing.EaseOut(progress);
        _clock.Uniforms.Set("uSecondAngle", (float)(displayedSecond % 60 * Math.PI / 30));
        _clock.Uniforms.Set("uMinuteAngle", (float)(seconds / 60 % 60 * Math.PI / 30));
        _clock.Uniforms.Set("uHourAngle", (float)(seconds / 3600 % 12 * Math.PI / 6));
        _clock.Uniforms.Set("uTheme", _theme.Scalar);
    }

    public override IEnumerable<string> Describe()
    {
        yield return $"Ora simulată: {DisplayTime} (pornire la 10:10)";
        yield return $"Tema: {(_night ? "noapte" : "zi")} | Tranziție: {_theme.Scalar:F2}";
        yield return "Secundar: salt de 0,14 s cu EaseOut; timpul urmează pauza și scara jocului.";
        yield return "Săgeți sus/jos: parametru; stânga/dreapta: valoare; Space: tema.";
    }
}
