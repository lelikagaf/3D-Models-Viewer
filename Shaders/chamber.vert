#version 330 core
layout(location = 0) in vec3 aPosition;
layout(location = 1) in vec3 aNormal;
layout(location = 2) in vec3 aColor;
layout(location = 3) in vec3 aExtra;
uniform mat4 uClip;
uniform vec3 uEye;
out vec3 eyeRay;
out vec3 p;
out vec3 n;
out vec3 albedo;
flat out int surface;
void main()
{
    gl_Position = uClip * vec4(aPosition, 1.0);
    p = aPosition / 0.015 + vec3(160,95,-32);
    eyeRay = uEye - aPosition;
    n = aNormal;
    albedo = aColor;
    surface = int(aExtra.x + 0.5);
}
