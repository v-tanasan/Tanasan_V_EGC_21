using OpenTK.Graphics.OpenGL4;

namespace Egc;

/// <summary>
/// Materialul unui obiect (laboratorul 7) = programul shader cu care se desenează + valorile uniformelor lui.
/// Mai multe obiecte pot folosi același program cu valori diferite (materiale diferite).
/// Parametrii (Param) sunt uniformele float / int pe care le puteți modifica în timpul rulării, cu săgețile.
/// NOU (laboratorul 9): materialul are și TEXTURI, fiecare citită în shader printr-o uniformă sampler2D
/// (de exemplu uDiffuseMap, uSpecularMap). La desenare, BindTextures le leagă la unitățile 0, 1, 2...
/// </summary>
public sealed class Material
{
    public string Name { get; }
    /// <summary>Programul shader (se poate schimba în timpul rulării).</summary>
    public Shader Shader { get; set; }
    public UniformSet Uniforms { get; } = new();

    /// <summary>Uniformele reglabile de la tastatură, în ordinea în care au fost adăugate.</summary>
    public List<UniformParam> Params { get; } = new();

    /// <summary>Obiectul este transparent (culoarea se amestecă cu ce este în spate, după alfa).</summary>
    public bool Transparent { get; set; }

    /// <summary>NOU: texturile materialului, în ordine: (numele uniformei sampler2D, textura).</summary>
    public List<(string Sampler, Texture Texture)> Textures { get; } = new();

    public Material(string name, Shader shader)
    {
        Name = name;
        Shader = shader;
    }

    /// <summary>NOU: adaugă (sau înlocuiește) textura citită în shader prin uniforma <paramref name="sampler"/>.</summary>
    public Material Texture(string sampler, Texture texture)
    {
        int i = Textures.FindIndex(t => t.Sampler == sampler);
        if (i >= 0) Textures[i] = (sampler, texture);
        else Textures.Add((sampler, texture));
        return this;
    }

    /// <summary>NOU: textura citită prin uniforma <paramref name="sampler"/> (null dacă lipsește).</summary>
    public Texture? GetTexture(string sampler) => Textures.Find(t => t.Sampler == sampler).Texture;

    /// <summary>
    /// NOU: pregătește texturile pentru desenare (secțiunea 6). Shaderul nu primește textura însăși, ci
    /// NUMĂRUL unei unități de textură; textura trebuie legată la acea unitate. Programul trebuie să fie ACTIV.
    /// </summary>
    public void BindTextures(Shader shader)
    {
        // TODO 9.6 (a): fiecare textură la unitatea ei (0, 1, 2...) și numărul unității în uniforma sampler
        //   Pentru unit = 0, 1, ... Textures.Count - 1: Textures[unit].Texture.Use(unit);
        //   și shader.SetInt(Textures[unit].Sampler, unit). La sfârșit, GL.ActiveTexture(TextureUnit.Texture0).
        //   Până atunci se leagă DOAR prima textură, la unitatea 0. Uniformele sampler nesetate au valoarea 0,
        //   deci TOATE citesc prima textură.
        
        /*
        if (Textures.Count == 0) return;
        Textures[0].Texture.Use(0);
        shader.SetInt(Textures[0].Sampler, 0);
        
        if (Textures.Count > 1 && !_warned)
        {
            _warned = true;
            ConsolePanel.PrintMessage("Material.BindTextures: se leagă doar prima textură a fiecărui material – TODO 9.6");
        }
        */

        for (int unit = 0; unit < Textures.Count; unit++)
        {
            Textures[unit].Texture.Use(unit);
            shader.SetInt(Textures[unit].Sampler, unit);
        }

        GL.ActiveTexture(TextureUnit.Texture0);
    }

    private static bool _warned;

    /// <summary>Adaugă un parametru float reglabil, între <paramref name="min"/> și <paramref name="max"/>.</summary>
    public Material Param(string uniform, float min, float max, float value)
    {
        Params.Add(new UniformParam(this, uniform, min, max, value, integer: false));
        Uniforms.Set(uniform, value);
        return this;
    }

    /// <summary>Adaugă un parametru int reglabil (o apăsare = ±1).</summary>
    public Material Param(string uniform, int min, int max, int value)
    {
        Params.Add(new UniformParam(this, uniform, min, max, value, integer: true));
        Uniforms.Set(uniform, value);
        return this;
    }
}

/// <summary>O uniformă float sau int a unui material, cu limite și valoare implicită.</summary>
public sealed class UniformParam
{
    public Material Owner { get; }
    public string Uniform { get; }
    public float Min { get; }
    public float Max { get; }
    public float Default { get; }
    public bool IsInteger { get; }

    public UniformParam(Material owner, string uniform, float min, float max, float value, bool integer)
    {
        Owner = owner;
        Uniform = uniform;
        Min = min;
        Max = max;
        Default = value;
        IsInteger = integer;
    }

    public string Label => $"{Owner.Name}.{Uniform}";

    /// <summary>Valoarea curentă, citită din / scrisă în setul de uniforme al materialului.</summary>
    public float Value
    {
        get => IsInteger ? Owner.Uniforms.Get<int>(Uniform) : Owner.Uniforms.Get<float>(Uniform);
        set
        {
            float v = Math.Clamp(value, Min, Max);
            if (IsInteger) Owner.Uniforms.Set(Uniform, (int)MathF.Round(v));
            else Owner.Uniforms.Set(Uniform, v);
        }
    }

    public string Describe() =>
        IsInteger ? $"{Label} = {Value:0}   [{Min:0} .. {Max:0}]"
                  : $"{Label} = {Value:0.###}   [{Min:0.###} .. {Max:0.###}]";
}
