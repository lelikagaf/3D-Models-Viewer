#version 330 core
in vec2 screen;
uniform vec4 uFraming;
uniform vec2 uShadow;
out vec4 FragColor;

void main()
{
    vec2 p = (screen - vec2(-0.15, 0.17)) * vec2(0.78, 0.68);
    vec3 studio = mix(vec3(0.122, 0.16, 0.225), vec3(0.35, 0.422, 0.50), exp(-1.6 * dot(p, p)));
    float angle = uShadow.x;
    if (angle > -0.07 && angle < 1.52)
    {
        vec2 floorPos = (screen - uFraming.xy) * uFraming.zw * (uShadow.y + 2.4 * sin(angle));
        floorPos.y += 2.4 * cos(angle);
        floorPos /= vec2(0.66, 0.049 + 0.61 * sin(max(0.0, angle)));
        float weight = smoothstep(-0.07, 0.03, angle) * (1.0 - smoothstep(1.0, 1.52, angle));
        studio *= 1.0 - 0.62 * weight * exp(-dot(floorPos, floorPos));
    }
    FragColor = vec4(studio, 1.0);
}
