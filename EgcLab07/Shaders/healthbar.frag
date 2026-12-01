#version 330 core

// Tema 7 (B): bara de viata cu colturi rotunjite, segmente, urma si puls sub 25%.

in vec3 vColor;
in vec2 vUV;

uniform bool uShowUV;
uniform float uTime;
uniform float uValue;       // viata afisata, in [0, 1]
uniform float uTrail;       // viata de dinainte de lovitura (urma), >= uValue
uniform float uFlash;       // 1 la lovitura, apoi scade
uniform float uAspect;      // latime / inaltime
uniform float uRadius;      // raza colturilor, in inaltimi
uniform int uSegments;
uniform vec3 uColorLow;
uniform vec3 uColorMid;
uniform vec3 uColorHigh;

out vec4 FragColor;

// Distanta cu semn pana la un dreptunghi rotunjit (negativa in interior).
float roundBox(vec2 p, vec2 b, float r)
{
    vec2 q = abs(p) - b + r;
    return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - r;
}

void main()
{
    if (uShowUV)
    {
        FragColor = vec4(vUV, 0.0, 1.0);
        return;
    }

    vec2 p = (vUV - 0.5) * vec2(uAspect, 1.0);
    float d = roundBox(p, vec2(uAspect, 1.0) * 0.5, uRadius);
    float aa = max(fwidth(d), 1e-4);
    float shape = 1.0 - smoothstep(-aa, aa, d);

    // Segmentele: goluri subtiri intre ele.
    float seg = vUV.x * float(uSegments);
    float f = fract(seg);
    float gap = smoothstep(0.05, 0.05 + fwidth(seg), min(f, 1.0 - f));

    float aax = max(fwidth(vUV.x), 1e-4);
    float fill = 1.0 - smoothstep(uValue - aax, uValue + aax, vUV.x);
    float trail = (1.0 - smoothstep(uTrail - aax, uTrail + aax, vUV.x)) * (1.0 - fill);

    // Culoarea depinde de valoare: rosu -> galben -> verde; sub 25% bara pulseaza.
    vec3 base = mix(uColorLow, uColorMid, smoothstep(0.2, 0.45, uValue));
    base = mix(base, uColorHigh, smoothstep(0.5, 0.75, uValue));
    float low = 1.0 - smoothstep(0.2, 0.3, uValue);
    base *= 1.0 + 0.3 * low * sin(uTime * 8.0);

    vec3 color = vec3(0.07, 0.08, 0.10);
    color = mix(color, mix(base, vec3(1.0), 0.6), trail * gap);
    color = mix(color, base, fill * gap);
    color = mix(color, vec3(1.0), uFlash * 0.7);
    color = mix(color, vec3(0.85), smoothstep(-0.05 - aa, -0.05 + aa, d) * 0.9);   // rama

    FragColor = vec4(color, shape);
}
