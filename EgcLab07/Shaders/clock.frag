#version 330 core
in vec2 vUV;
in vec3 vColor;
uniform bool uShowUV;
uniform float uRadius;
uniform float uRimWidth;
uniform float uHourAngle;
uniform float uMinuteAngle;
uniform float uSecondAngle;
uniform float uTheme;
out vec4 FragColor;
const float TAU = 6.28318530718;

// Signed distance coverage with a screen-space antialiasing width.
float cover(float d)
{
    float aa = max(fwidth(d), 0.00001);
    return 1.0 - smoothstep(-aa, aa, d);
}
float segment(vec2 p, vec2 a, vec2 b)
{
    vec2 ab = b - a;
    float t = clamp(dot(p - a, ab) / dot(ab, ab), 0.0, 1.0);
    return length(p - a - t * ab);
}
float hand(vec2 p, float angle, float len, float width)
{
    vec2 dir = vec2(sin(angle), cos(angle));
    return cover(segment(p, -dir * 0.025, dir * len) - width);
}
void main()
{
    if (uShowUV)
    {
        FragColor = vec4(vUV, 0.0, 1.0);
        return;
    }
    vec2 p = vUV - vec2(0.5);
    float r = length(p);
    float alpha = cover(r - uRadius);
    vec3 face = mix(vec3(0.96, 0.94, 0.87), vec3(0.025, 0.045, 0.08), uTheme);
    vec3 ink = mix(vec3(0.09, 0.12, 0.17), vec3(0.83, 0.92, 1.0), uTheme);
    vec3 rim = mix(vec3(0.55, 0.36, 0.14), vec3(0.25, 0.45, 0.6), uTheme);
    vec3 color = mix(rim, face, cover(r - (uRadius - uRimWidth)));
    // Each index is a fixed radial segment: 60 marks, including 12 hour marks.
    float marks = 0.0;
    for (int i = 0; i < 60; ++i)
    {
        bool major = (i % 5 == 0);
        float angle = float(i) * TAU / 60.0;
        vec2 dir = vec2(sin(angle), cos(angle));
        float outer = uRadius - uRimWidth - 0.018;
        float len = major ? 0.044 : 0.020;
        float width = major ? 0.005 : 0.002;
        marks = max(marks, cover(segment(p, dir * (outer - len), dir * outer) - width));
    }
    color = mix(color, ink, marks);
    color = mix(color, ink, hand(p, uHourAngle, uRadius * 0.49, 0.012));
    color = mix(color, ink, hand(p, uMinuteAngle, uRadius * 0.72, 0.008));
    color = mix(color, vec3(0.95, 0.20, 0.15), hand(p, uSecondAngle, uRadius * 0.78, 0.003));
    color = mix(color, ink, cover(r - 0.018));
    FragColor = vec4(color * vColor, alpha);
}
