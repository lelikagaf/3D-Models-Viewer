#version 330 core

layout (location = 0) in vec3 aPosition;
layout (location = 1) in vec3 aNormal;
layout (location = 2) in vec3 aColor;
layout (location = 3) in vec3 aPlateData;

uniform mat4 uModel;
uniform mat4 uView;
uniform mat4 uProjection;

out vec3 vNormal;
out vec3 vColor;
out vec3 vWorldPosition;
out vec2 vPlateUv;
out float vPlateMask;

void main()
{
    vec4 worldPosition = uModel * vec4(aPosition, 1.0);
    vNormal = transpose(inverse(mat3(uModel))) * aNormal;
    vColor = aColor;
    vWorldPosition = worldPosition.xyz;
    vPlateUv = aPlateData.xy;
    vPlateMask = aPlateData.z;
    gl_Position = uProjection * uView * worldPosition;
}
