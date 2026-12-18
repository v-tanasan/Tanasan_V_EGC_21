#version 330 core

in vec2 vUV;

uniform sampler2D uAtlas;
uniform vec4 uTint;

out vec4 FragColor;

void main()
{
    vec4 texel = texture(uAtlas, vUV);
    if (texel.a < 0.02) discard;
    FragColor = texel * uTint;
}
