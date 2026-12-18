#version 330 core

// Textura fara lumina: culoarea texelului x nuanta obiectului (panoul de test, imaginea pixel art).
// Shaderul este complet: el arata textura "asa cum este", ca sa vedem ce face TODO 9.1.

in vec2 vUV;

uniform sampler2D uDiffuseMap;   // textura, legata la o unitate de textura (sectiunea 6)
uniform vec4 uTint;
uniform bool uShowUV;            // tasta U: coordonatele (u, v) afisate ca o culoare

out vec4 FragColor;

void main()
{
    // texture(sampler, uv) = culoarea texturii in punctul (u, v), filtrata (sectiunea 5).
    vec4 texel = texture(uDiffuseMap, vUV);
    if (uShowUV) texel = vec4(fract(vUV), 0.0, 1.0);
    FragColor = texel * uTint;
}
