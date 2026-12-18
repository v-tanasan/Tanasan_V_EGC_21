#version 330 core

// Iluminarea Phong pe fragment (laboratorul 8), cu culoarea suprafetei citita dintr-o TEXTURA.
// Hartile materialului (sectiunea 6):
//   uDiffuseMap  - culoarea suprafetei (albedo), folosita de componentele ambientala si difuza;
//   uSpecularMap - cat de lucioasa este suprafata in fiecare punct (alb = lucioasa, negru = mata);
//   uNightMap    - lumina emisa de suprafata, vizibila pe partea neluminata (P7*).

in vec3 vWorldPos;
in vec3 vNormal;
in vec3 vBase;
in vec2 vUV;

uniform sampler2D uDiffuseMap;
uniform sampler2D uSpecularMap;
uniform sampler2D uNightMap;

uniform vec3 uLightPos;
uniform vec3 uLightColor;
uniform vec3 uViewPos;
uniform bool uShowUV;   // tasta U: coordonatele (u, v) ca o culoare
uniform float uAlphaCutoff;   // P7*: texelii cu alfa mai mic nu se deseneaza (0 = toti se deseneaza)

uniform float uKa;
uniform float uKd;
uniform float uKs;
uniform float uShininess;

out vec4 FragColor;

void main()
{
    // TODO 9.2: culoarea suprafetei din textura (texelul din punctul vUV), inmultita cu vBase
    //   Pana atunci, culoarea arata coordonatele (u, v): rosu = u, verde = v (fract = partea fractionara)
    //Intrebare:Culorile de pe prima coloana si ultima coloana ar trebui sa se potriveasca pe fiecare inaltime.
    vec4 texel = texture(uDiffuseMap, vUV);
    //vec3 albedo = vec3(fract(vUV), 0.0) * vBase;
    //vec3 albedo = texture(uDiffuseMap, vUV).rgb * vBase;

    // TODO 9.7* (a): texelii cu alfa mai mic decat uAlphaCutoff nu se deseneaza (discard)
    if (texel.a < uAlphaCutoff)
    {
        discard;
    }
    vec3 albedo = texture(uDiffuseMap, vUV).rgb * vBase;

    if (uShowUV) albedo = vec3(fract(vUV), 0.0);

    // Iluminarea Phong (laboratorul 8, TODO 8.4), completa.
    vec3 N = normalize(vNormal);
    vec3 L = normalize(uLightPos - vWorldPos);
    vec3 V = normalize(uViewPos - vWorldPos);
    float diffuse = max(dot(N, L), 0.0);
    float specular = 0.0;
    if (diffuse > 0.0)
    {
        vec3 R = reflect(-L, N);
        specular = pow(max(dot(R, V), 0.0), uShininess);
    }

    // TODO 9.6 (b): intensitatea reflexiei inmultita cu harta speculara (canalul r)
    //Intrebare: faceti doar (b), fara (a): ce citeste atunci uSpecularMap si cum arata lada? De ce?
    //R:ramane la valoarea implicita 0, deci citeste tot din lada.png, textura difuza legata la 
    //unitatea 0. Luciul urmeaza atunci canalul rosu al culorii lazii. Lemnul va straluci nu va mai fi mat.
    
    //float ks = uKs;
    float ks = uKs * texture(uSpecularMap, vUV).r;

    vec3 color = uKa * albedo + (uKd * diffuse * albedo + ks * specular) * uLightColor;

    // TODO 9.7* (b): luminile de noapte, adaugate acolo unde lumina nu ajunge
    float nightFactor = 1.0 - smoothstep(-0.05, 0.25, dot(N, L));
    color += texture(uNightMap, vUV).rgb * nightFactor;

    FragColor = vec4(color, texel.a);
}
