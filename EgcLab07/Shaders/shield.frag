#version 330 core

// Tema 7 (B): scutul, o sfera transparenta cu benzi de energie animate.

in vec3 vColor;
in vec2 vUV;

uniform bool uShowUV;
uniform float uTime;
uniform vec3 uColor;
uniform float uBands;     // numarul de benzi
uniform float uSpeed;     // viteza benzilor
uniform float uPower;     // 0 = oprit, 1 = pornit (Tween)
uniform float uFlash;     // 1 cand scutul e lovit, apoi scade

out vec4 FragColor;

void main()
{
    if (uShowUV)
    {
        FragColor = vec4(vUV, 0.0, 1.0);
        return;
    }

    float wave = 0.5 + 0.5 * sin(6.2831853 * (vUV.y * uBands + vUV.x * 3.0 - uTime * uSpeed));
    float band = smoothstep(0.55, 0.95, wave);
    float alpha = uPower * (0.12 + 0.45 * band) + uFlash * 0.5 * uPower;
    vec3 color = mix(uColor, vec3(1.0), uFlash * 0.8);
    FragColor = vec4(color * vColor, clamp(alpha, 0.0, 1.0));
}
