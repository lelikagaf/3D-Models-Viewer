#version 330 core

in vec3 vNormal;
in vec3 vColor;
in vec3 vWorldPosition;
in vec2 vPlateUv;
in float vPlateMask;

uniform int uRenderMode;
uniform bool uMatte;
uniform mat4 uModel;
uniform vec3 uCameraPosition;
uniform vec3 uKeyLightPosition;
uniform sampler2D uPlateTexture;
uniform float uGlassOpacity;
uniform float uInteriorLightIntensity;

out vec4 FragColor;

void main()
{
    if (uRenderMode == 1)
    {
        FragColor = vec4(0.008, 0.010, 0.012, 0.28);
        return;
    }

    vec3 normal = normalize(vNormal);
    if (!gl_FrontFacing)
    {
        normal = -normal;
    }

    vec3 keyLight = normalize(uKeyLightPosition - vWorldPosition);
    vec3 fillLight = normalize(vec3(0.65, 0.35, -0.45));
    float diffuse = max(dot(normal, keyLight), 0.0);
    float fill = max(dot(normal, fillLight), 0.0);
    float softLight = 0.55 + diffuse * 0.50 + fill * 0.16;

    vec3 viewDirection = normalize(uCameraPosition - vWorldPosition);
    vec3 halfVector = normalize(keyLight + viewDirection);
    vec3 baseColor = vColor;
    float nDotH = max(dot(normal, halfVector), 0.0);
    if (uMatte)
    {
        float wrap = max(0.0, (dot(normal, keyLight) + 0.22) / 1.22);
        float sky = 0.5 + 0.5 * normal.y;
        float rim = pow(1.0 - clamp(dot(normal, viewDirection), 0.0, 1.0), 2.4);
        vec3 ambient = mix(vec3(0.40, 0.36, 0.39), vec3(0.62, 0.67, 0.76), sky);
        vec3 light = ambient + vec3(0.56, 0.51, 0.43) * wrap + vec3(0.19, 0.23, 0.28) * fill;
        vec3 sheen = vec3(0.95, 0.88, 0.77) * pow(nDotH, 30.0) * 0.052
            + vec3(0.58, 0.77, 1.0) * (0.05 + fill * 0.40) * rim;
        FragColor = vec4(baseColor * light + sheen, 1.0);
        return;
    }

    if (uRenderMode == 2)
    {
        float viewFacing = max(dot(normal, viewDirection), 0.0);
        float glassFresnel = pow(1.0 - viewFacing, 3.0);
        float lampGlint = pow(nDotH, 140.0) * 0.85;
        vec3 glassColor = clamp(
            vColor * (0.52 + diffuse * 0.10)
                + vec3(lampGlint + glassFresnel * 0.08),
            0.0,
            1.0);
        float glassAlpha = clamp(
            uGlassOpacity + glassFresnel * 0.16 + lampGlint * 0.08,
            uGlassOpacity,
            0.38);
        FragColor = vec4(glassColor, glassAlpha);
        return;
    }

    float blueDominance = vColor.b - max(vColor.r, vColor.g);
    float redDominance = vColor.r - max(vColor.g, vColor.b);
    float blueBodyMask = smoothstep(0.20, 0.34, blueDominance);
    float redBodyMask = smoothstep(0.25, 0.38, redDominance);
    float bodyMask = max(blueBodyMask, redBodyMask);
    float standardSpecular = pow(nDotH, 42.0) * 0.34;
    float clearCoat = pow(nDotH, 110.0) * 0.74;
    float broadSheen = pow(nDotH, 24.0) * 0.10;
    float fresnel = pow(1.0 - max(dot(normal, viewDirection), 0.0), 5.0) * 0.04;
    float specular = mix(standardSpecular, clearCoat + broadSheen + fresnel, bodyMask);
    if (vPlateMask > 0.5)
    {
        baseColor = vec3(texture(uPlateTexture, vPlateUv).r);
        specular = pow(nDotH, 42.0) * 0.08;
    }

    float interiorMask = 1.0 - smoothstep(
        0.010,
        0.040,
        distance(vColor, vec3(0.220, 0.080, 0.025)));
    vec3 frontLampPosition = (
        uModel * vec4(0.0, 0.56, -0.32, 1.0)
    ).xyz;
    vec3 rearLampPosition = (
        uModel * vec4(0.0, 0.54, 0.72, 1.0)
    ).xyz;
    float frontLamp = 1.0 / (
        1.0 + 5.0 * pow(length(frontLampPosition - vWorldPosition), 2.0)
    );
    float rearLamp = 1.0 / (
        1.0 + 5.0 * pow(length(rearLampPosition - vWorldPosition), 2.0)
    );
    vec3 interiorLight = vec3(1.0, 0.76, 0.48)
        * (frontLamp + rearLamp)
        * interiorMask
        * uInteriorLightIntensity;

    vec3 color = clamp(
        baseColor * softLight + vec3(specular) + interiorLight,
        0.0,
        1.0);
    FragColor = vec4(color, 1.0);
}
