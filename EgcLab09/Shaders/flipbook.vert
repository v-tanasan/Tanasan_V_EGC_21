#version 330 core

// Tema C: animatie "flipbook". Textura uAtlas contine uGrid.x x uGrid.y cadre (de la stanga la dreapta,
// de SUS in jos). Cadrul curent se calculeaza din timp; coordonatele (u, v) ale varfului (0..1) se
// micsoreaza la dimensiunea unei celule si se muta in celula cadrului.

layout (location = 0) in vec3 aPosition;
layout (location = 2) in vec2 aUV;

uniform mat4 uModel;
uniform mat4 uView;
uniform mat4 uProjection;
uniform float uTime;

uniform vec2 uGrid;        // coloane, randuri
uniform int uFrames;       // numarul de cadre folosite
uniform int uFirstFrame;   // cadrul de pornire (obiecte diferite, faze diferite)
uniform float uFps;        // cadre pe secunda

out vec2 vUV;

void main()
{
    int frame = (int(uTime * uFps) + uFirstFrame) % uFrames;
    float column = float(frame % int(uGrid.x));
    float row = float(frame / int(uGrid.x));                 // 0 = randul de SUS al imaginii
    vec2 cell = vec2(column, uGrid.y - 1.0 - row);           // v = 0 este JOS
    vUV = (cell + aUV) / uGrid;
    gl_Position = uProjection * uView * uModel * vec4(aPosition, 1.0);
}
