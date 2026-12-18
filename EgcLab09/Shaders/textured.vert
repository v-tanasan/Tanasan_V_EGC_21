#version 330 core

// Vertex shaderul obiectelor cu texturi (luminate: textured.frag, fara lumina: unlit.frag).
// Ca phong.vert din laboratorul 8: pozitia si normala in world space, pentru lumina calculata pe fragment.
// NOU: coordonatele de textura (u, v) ale varfului, eventual transformate (sectiunea 4).

layout (location = 0) in vec3 aPosition;
layout (location = 1) in vec3 aColor;
layout (location = 2) in vec2 aUV;
layout (location = 3) in vec3 aNormal;

uniform mat4 uModel;
uniform mat4 uView;
uniform mat4 uProjection;
uniform mat3 uNormalMatrix;
uniform vec4 uTint;
uniform float uTime;

uniform float uTiling;   // de cate ori se repeta textura pe suprafata (1 = o data)
uniform vec2 uScroll;    // viteza de deplasare a texturii, in unitati UV pe secunda

out vec3 vWorldPos;
out vec3 vNormal;
out vec3 vBase;   // culoarea varfului x nuanta obiectului
out vec2 vUV;     // coordonatele de textura, interpolate pentru fiecare fragment

void main()
{
    vec4 world = uModel * vec4(aPosition, 1.0);
    vWorldPos = world.xyz;
    vNormal = uNormalMatrix * aNormal;
    vBase = aColor * uTint.rgb;

    // TODO 9.4: repetarea (uTiling) si deplasarea in timp (uScroll, uTime) a texturii
    //   Inmultiti aUV cu uTiling si adunati uScroll * uTime (sectiunea 4.1).
    //Intrebare:Cu ClampToEdge, grila pare ca iese din panou si nu mai revine deoarece coordonatele 
    //UV care trec de marginea texturii "citesc" in continuare texelii de pe margine.
    //Pentru uScroll pozitiv, imaginea se deplaseaza in sens opus coordonatelor adaugate: 
    //spre stanga pe axa U si in jos pe axa V.
    vUV = aUV * uTiling + uScroll * uTime;
    //vUV = aUV;

    gl_Position = uProjection * uView * world;
}
