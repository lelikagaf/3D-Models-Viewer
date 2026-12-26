#version 330 core
in vec3 p;
in vec3 n;
in vec3 albedo;
flat in int surface;
uniform sampler2D uStone;
in vec3 eyeRay;
uniform bool uWire;
out vec4 FragColor;

float saturate(float k) { return clamp(k, 0., 1.); }
float bell(vec2 x) { return exp(-dot(x,x)); }

vec3 limestone(inout vec3 normal)
{
    vec3 a = abs(normal);
    vec3 tangent, bitangent;
    if (a.z >= a.y && a.z >= a.x) {
        tangent = vec3(1,0,0);
        bitangent = vec3(0,1,0);
    } else if (a.x > a.y) {
        tangent = vec3(0,0,1);
        bitangent = vec3(0,1,0);
    } else {
        tangent = vec3(1,0,0);
        bitangent = vec3(0,0,1);
    }
    vec2 uv = vec2(dot(p,tangent),dot(p,bitangent));
    // Offset successive courses so neighboring blocks do not share the same fractures.
    if (surface != 2 && abs(n.z) > .84) uv.x += floor((p.y-1.)/21.) * 17.73;
    vec4 rock = texture(uStone,uv / 83.);
    vec4 noise = texture(uStone,(uv.yx + vec2(15.,7.)) / 19.);
    vec2 bump = rock.rg - .5 + .32 * (noise.gr - .5);
    normal = normalize(normal + (tangent*bump.x + bitangent*bump.y)*1.62);
    float grain = .941 + (rock.b-.5)*.736 + (noise.b-.5)*.35;
    return albedo * grain * (.78 + .45 * rock.a);
}

vec3 torch(vec3 center, vec3 normal, vec3 diffuse, vec3 toCamera)
{
    vec3 d = center - p;
    float dist = length(d);
    float warm = 1. / (1. + .0055 * dist * dist);
    float falloff = warm * (1.-smoothstep(27.,49.,dist));
    float facing = .15 + .85 * max(dot(d/max(dist,.001),normal),0.);
    float along = max(dot(d,toCamera),0.);
    vec3 delta = d - toCamera * along;
    float halo = exp(-.014*dot(delta,delta)) * smoothstep(-1.,1.,dot(d,toCamera));
    return vec3(1.,.427,.118) * (diffuse*falloff*facing*2.7 + .30*halo);
}

void main()
{
    if (uWire) { FragColor=vec4(.008,.015,.045,.58); return; }
    vec3 toCamera = normalize(eyeRay);
    if (surface==5) {
        float t = smoothstep(96.,112.,p.y);
        float edge = 1.-abs(dot(normalize(n),toCamera));
        vec3 hot = mix(albedo,vec3(1.,.945,.389),.36*(1.-t));
        hot.g += .091*sin(p.y*1.41+p.x*.72)*t-.121*edge;
        FragColor=vec4(hot,1); return;
    }
    vec3 normal = normalize(n);
    if (!gl_FrontFacing) normal = -normal;
    vec3 base = albedo;
    if (surface <= 2) base = limestone(normal);
    vec3 light = normalize(vec3(-.43,.67,1.));
    float key = max(dot(normal,light),0.);
    float sky = .5+.5*normal.y;
    vec3 result = base * (vec3(.27,.296,.425)+.17*sky+vec3(.66,.65,.622)*key);
    if (surface == 0) {
        result *= vec3(.967, .991, 1.) * (1.-.196*saturate(-p.z/29.));
        result *= .92+.099*smoothstep(0.,25.,p.y);
        float recess = 1.-smoothstep(-2.,0.,p.z);
        float ceiling = (1.-smoothstep(0.,14.,abs(p.y-64.))) * step(159.,p.x)
                      + (1.-smoothstep(0.,14.,abs(p.y-124.))) * step(95.,p.x)*step(p.x,128.);
        result *= 1.-.39*ceiling*recess;
    }
    if (surface==1 && p.z > -35.) {
        float pool = .35+.65*bell((p.xy-vec2(151,118))/vec2(165,105));
        float joints = max(bell((p.xy-vec2(151,168))/13.),
            max(bell((p.xy-vec2(213,161))/14.),bell((p.xy-vec2(248,34))/16.)));
        result *= (vec3(.112,.101,.186)*pool+vec3(.09,.118,.185)*joints);
        result *= .5+.5*smoothstep(0.,8.,abs(mod(p.y-1.+31.5,63.)-31.5));
        if (p.y > 189.4 || p.x > 319.5 || p.x < .5) result = base*.42;
    } else if (surface==2) {
        result *= mix(vec3(1.02,1.04,1.09),vec3(.62,.691,.747),saturate(normal.y));
        float postX = p.y > 30. ? 111. : 175.;
        float post = 1.-smoothstep(5.,17.,abs(p.x-postX));
        if (p.y < 65.) result *= 1.-.67*post;
        float seam = min(abs(p.x-256.),abs(p.x-288.));
        if (p.x > 220. && (abs(p.y-127.) < .75 || abs(p.y-1.) < .75))
            result *= .62+.38*smoothstep(0.,13.,seam);
        float feet=bell((p.xz-vec2(22.5,-16))/vec2(6.7,5.1));
        result *= 1.-.81*feet*smoothstep(63.,64.,p.y)*(1.-smoothstep(64.,65.,p.y));
    } else if (surface==3) {
        float glint = pow(max(dot(normal,normalize(light+toCamera)),0.),33.);
        result += .44*glint + .073;
    } else if (surface==6) {
        result=base*(vec3(.51,.514,.599)+key*vec3(.53,.515,.48)+.084*sky);
    }
    if(surface<=2 && p.z>=-32.) {
        result *= .70+.30*smoothstep(-32.,-21.,p.z);
    }
    if (p.x < 113. && p.y < 151. && p.y > 50. && p.z > -36.) {
        vec3 firelight = torch(vec3(28.65,101,-25.5),normal,base,toCamera)
                       + torch(vec3(60.65,101,-25.5),normal,base,toCamera);
        result += firelight * (surface == 6 ? .50 : 1.);
    }
    FragColor=vec4(result,1);
}
