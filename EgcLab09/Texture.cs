using System;
using OpenTK.Audio.OpenAL;
using OpenTK.Graphics.OpenGL4;
using StbImageSharp;

namespace Egc;

/// <summary>Modul de filtrare al unei texturi (tasta J, secțiunea 5).</summary>
public enum TextureFilter
{
    /// <summary>Cel mai apropiat texel: pixeli "pătrățoși" la mărire.</summary>
    Nearest,
    /// <summary>Media ponderată a celor 4 texeli vecini (biliniar), fără mipmap-uri.</summary>
    Linear,
    /// <summary>Biliniar + mipmap-uri, cu amestec între două niveluri (triliniar). Implicit.</summary>
    Trilinear,
}

/// <summary>
/// NOU (laboratorul 9): o TEXTURĂ = o imagine copiată în memoria plăcii video (secțiunea 2).
/// Pașii: (1) imaginea se citește din fișier (PNG, JPG) într-un tablou de octeți, câte 4 pe texel
/// (R, G, B, A), cu biblioteca StbImageSharp; (2) se creează un obiect textură OpenGL și pixelii se copiază
/// în el (TODO 9.1); (3) la desenare, textura se leagă la o UNITATE de textură, iar shaderul o citește
/// printr-o uniformă sampler2D (secțiunea 6, TODO 9.6).
/// Fișierele se citesc din folderul Textures al PROIECTULUI (lângă .csproj), ca shaderele.
/// </summary>
public sealed class Texture : IDisposable
{
    private static readonly List<Texture> _all = new();
    private static Texture? _white, _black;

    /// <summary>Toate texturile create (tasta J le schimbă filtrarea tuturor).</summary>
    public static IReadOnlyList<Texture> All => _all;

    /// <summary>Folderul cu imaginile (Textures, lângă .csproj).</summary>
    public static string Folder { get; } = FindFolder();

    /// <summary>Textura de 1 × 1 texel alb: "nicio hartă" pentru o hartă care înmulțește (de exemplu cea speculară).</summary>
    public static Texture White => _white ??= new Texture("alb", 1, 1, new byte[] { 255, 255, 255, 255 });

    /// <summary>Textura de 1 × 1 texel negru: "nicio hartă" pentru o hartă care se adună (de exemplu luminile de noapte).</summary>
    public static Texture Black => _black ??= new Texture("negru", 1, 1, new byte[] { 0, 0, 0, 255 });

    public string Name { get; }
    public int Width { get; }
    public int Height { get; }

    /// <summary>Numele obiectului textură OpenGL (0 = încă necreat).</summary>
    public int Handle { get; private set; }

    public TextureWrapMode Wrap { get; private set; } = TextureWrapMode.Repeat;
    public TextureFilter Filter { get; private set; } = TextureFilter.Trilinear;

    /// <summary>
    /// Citește imaginea <paramref name="file"/> din folderul Textures și o trimite plăcii video.
    /// </summary>
    public static Texture FromFile(string file)
    {
        string path = Path.Combine(Folder, file);
        if (!File.Exists(path))
        {
            ConsolePanel.PrintMessage($"Texture: nu găsesc fișierul {path}");
            return new Texture(file + " (lipsă)", 2, 2, new byte[]
            {
                255, 0, 255, 255,   0, 0, 0, 255,
                0, 0, 0, 255,   255, 0, 255, 255,
            });
        }

        // Imaginile se memorează de SUS în jos (primul rând = rândul de sus), dar OpenGL așteaptă primul
        // rând JOS (v = 0 jos, v = 1 sus). De aceea cerem bibliotecii să întoarcă imaginea pe verticală.
        StbImage.stbi_set_flip_vertically_on_load(1);
        using FileStream stream = File.OpenRead(path);
        ImageResult image = ImageResult.FromStream(stream, ColorComponents.RedGreenBlueAlpha);
        return new Texture(file, image.Width, image.Height, image.Data);
    }

    /// <summary>
    /// Creează textura din pixelii <paramref name="rgba"/>: <paramref name="width"/> × <paramref name="height"/>
    /// texeli, câte 4 octeți (R, G, B, A), rând după rând, de JOS în sus.
    /// </summary>
    public Texture(string name, int width, int height, byte[] rgba)
    {
        Name = name;
        Width = width;
        Height = height;
        _all.Add(this);

        // TODO 9.1: obiectul textură și copierea pixelilor în memoria plăcii video
        //   1. Handle = GL.GenTexture(); apoi GL.BindTexture(TextureTarget.Texture2D, Handle);
        //   2. GL.TexImage2D(TextureTarget.Texture2D, 0, PixelInternalFormat.Rgba8, width, height, 0,
        //                    PixelFormat.Rgba, PixelType.UnsignedByte, rgba);
        //   3. GL.GenerateMipmap(GenerateMipmapTarget.Texture2D);
        //   4. SetWrap(Wrap); SetFilter(Filter);
        //   Pana atunci textura nu există: shaderele citesc negru.

        // Intrebare: comentati GL.GenerateMipmap si rulati din nou: de ce panoul devine negru, desi pixelii
        // au fost trimisi ? Ce ar trebui schimbat ca sa mearga fara mipmap - uri ?
        // R: modul implicit de micșorare din OpenGL folosește mipmap-uri. O textură fără ele
        // (fara GenerateMipmap) este „incompleta”, iar shaderul citește negru.
        // Ce trebuie facut: in setFilter() trebuie setat "TextureMinFilter"  -> Linear

        /*
        if (!_warned)
        {
            _warned = true;
            ConsolePanel.PrintMessage("Texture: pixelii nu sunt trimiși plăcii video – TODO 9.1");
        }
        */

        Handle = GL.GenTexture();
        GL.BindTexture(TextureTarget.Texture2D, Handle);
        GL.TexImage2D(TextureTarget.Texture2D, 0, PixelInternalFormat.Rgba8, width, height, 0,
                      PixelFormat.Rgba, PixelType.UnsignedByte, rgba);
        GL.GenerateMipmap(GenerateMipmapTarget.Texture2D);
        SetWrap(Wrap);
        SetFilter(Filter);
    }

    private static bool _warned;

    /// <summary>
    /// Ce se întâmplă cu coordonatele (u, v) din afara intervalului [0, 1] (secțiunea 4.2):
    /// Repeat = se repetă, MirroredRepeat = se repetă în oglindă, ClampToEdge = se prelungește marginea.
    /// </summary>
    public void SetWrap(TextureWrapMode mode)
    {
        Wrap = mode;
        if (Handle == 0) return;
        GL.BindTexture(TextureTarget.Texture2D, Handle);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, (int)mode);   // S = direcția u
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, (int)mode);   // T = direcția v
    }

    /// <summary>
    /// Filtrarea (secțiunea 5): cum se calculează culoarea când un pixel al ecranului acoperă
    /// mai puțin de un texel (MĂRIRE, MagFilter) sau mai mulți texeli (MICȘORARE, MinFilter).
    /// </summary>
    public void SetFilter(TextureFilter filter)
    {
        Filter = filter;
        if (Handle == 0) return;
        GL.BindTexture(TextureTarget.Texture2D, Handle);

        // TODO 9.5: cele trei moduri de filtrare
        //   Nearest   → MinFilter Nearest,            MagFilter Nearest;
        //   Linear    → MinFilter Linear,             MagFilter Linear;
        //   Trilinear → MinFilter LinearMipmapLinear, MagFilter Linear.
        //   (o expresie switch care întoarce perechea (min, mag)). Până atunci, oricare ar fi modul:

        // Intrebare: ce mod ati alege pentru pixel art si pentru podea, in acelasi joc?
        // (Indiciu: filtrarea se seteaza pentru fiecare textura, iar MinFilter si MagFilter sunt independente.)
        // R: pentru pixel art - nearest (pastreaza claritatea la apropiere - marire)
        // iar pentru podea - linear (reduce sclipirea in departare)

        //(TextureMinFilter min, TextureMagFilter mag) = (TextureMinFilter.LinearMipmapLinear, TextureMagFilter.Linear);
        (TextureMinFilter min, TextureMagFilter mag) = filter switch
        {
            TextureFilter.Nearest => (TextureMinFilter.Nearest, TextureMagFilter.Nearest),
            TextureFilter.Linear => (TextureMinFilter.Linear, TextureMagFilter.Linear),
            TextureFilter.Trilinear => (TextureMinFilter.LinearMipmapLinear, TextureMagFilter.Linear),
            _ => throw new ArgumentOutOfRangeException(nameof(filter))
        };


        // Ca sa mearga fara minmap-uri adica fara GL.GenerateMipmap() trebuie:
        // (TextureMinFilter min, TextureMagFilter mag) = (TextureMinFilter.Linear, TextureMagFilter.Linear);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)min);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)mag);
    }

    /// <summary>
    /// Leagă textura la unitatea de textură <paramref name="unit"/> (0, 1, 2...): shaderul o citește prin
    /// uniforma sampler2D care are valoarea <paramref name="unit"/> (secțiunea 6).
    /// </summary>
    public void Use(int unit)
    {
        GL.ActiveTexture(TextureUnit.Texture0 + unit);
        GL.BindTexture(TextureTarget.Texture2D, Handle);
    }

    public void Dispose()
    {
        if (Handle != 0) GL.DeleteTexture(Handle);
        Handle = 0;
        _all.Remove(this);
    }

    /// <summary>Eliberează toate texturile (la închiderea aplicației).</summary>
    public static void DisposeAll()
    {
        foreach (Texture t in _all.ToArray()) t.Dispose();
        _white = _black = null;
    }

    private static string FindFolder()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            if (dir.GetFiles("*.csproj").Length > 0 && Directory.Exists(Path.Combine(dir.FullName, "Textures")))
            {
                return Path.Combine(dir.FullName, "Textures");
            }
            dir = dir.Parent;
        }
        return Path.Combine(AppContext.BaseDirectory, "Textures");
    }
}
