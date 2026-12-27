using System.Numerics;
using System.Globalization;
using static System.MathF;
using V = System.Numerics.Vector3;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
var dir = Path.GetFullPath("Models");
if (!File.Exists("ModelsViewer.csproj")) throw new Exception("Run from the viewer directory.");
string[] names = ["Страж", "Дуэлянтка", "Кузнец", "Отряд"];
for (int i = 0; i < 4; i++)
{
    using var file = new StreamWriter(Path.Combine(dir, $"Rovekarn Gold - {names[i]}.obj"));
    var mesh = new Forge(file);
    if (i < 3) mesh.Warrior(i, 0);
    else for (int j = 0; j < 3; j++) mesh.Warrior(j, (j - 1) * 3.25f);
}

class Forge(TextWriter output)
{
    const string Ink = "182032", Bronze = "B46132", Gold = "F4B955", Steel = "9DB5C8", Edge = "E5F5FB",
        Leather = "552E2A", Dark = "302133", Gem = "57F3DF";
    int count;
    float offset;
    void Part(string name) => output.WriteLine($"o {name}");
    void Face(string hex, params V[] points)
    {
        int c = Convert.ToInt32(hex, 16);
        string rgb = $"{(c >> 16) / 255f:F4} {((c >> 8) & 255) / 255f:F4} {(c & 255) / 255f:F4}";
        foreach (var p in points) output.WriteLine($"v {p.X + offset:F5} {p.Y:F5} {p.Z:F5} {rgb}");
        for (int i = 2; i < points.Length; i++) output.WriteLine($"f {count + 1} {count + i} {count + i + 1}");
        count += points.Length;
    }

    // Sections along a joint axis. Radii are measured across and in depth.
    void Tube(V a, V b, string color, int sides, params (float t, float x, float z)[] profile)
    {
        V axis = V.Normalize(b - a);
        V u = V.Normalize(V.Cross(axis, Abs(axis.Z) > .95f ? V.UnitX : V.UnitZ));
        V v = V.Cross(axis, u);
        V[] last = null;
        foreach (var (t, rx, rz) in profile)
        {
            V[] ring = new V[sides];
            for (int i = 0; i < sides; i++)
            {
                float angle = Tau * (i + .5f) / sides;
                ring[i] = V.Lerp(a, b, t) + u * (rx * Cos(angle)) + v * (rz * Sin(angle));
            }
            if (last == null) Face(color, ring.Reverse().ToArray());
            else for (int i = 0; i < sides; i++)
                {
                    int j = (i + 1) % sides;
                    Face(color, last[i], last[j], ring[j], ring[i]);
                }
            last = ring;
        }
        Face(color, last);
    }
    void Rod(V a, V b, float r, string c, float k = 1, int n = 10) =>
        Tube(a, b, c, n, (0, r, r), (1, r * k, r * k));
    void Oval(V p, float w, float h, float d, string c, int n = 10) =>
        Tube(p - V.UnitY * h, p + V.UnitY * h, c, n, (0, w * .35f, d * .35f), (.23f, w * .86f, d * .86f),
             (.52f, w, d), (.8f, w * .81f, d * .81f), (1, w * .32f, d * .32f));

    public void Warrior(int id, float x)
    {
        offset = x;
        bool swift = id == 1, smith = id == 2;
        float hip = smith ? 1.13f : swift ? 2.03f : 2.18f;
        float y = hip + (smith ? 1.04f : 1.29f);
        float w = swift ? .74f : smith ? 1.09f : 1;
        string cloth = new[] { "245BA6", "C83246", "188579" }[id];
        string trim = new[] { "67BFE0", "FF8864", "81CC84" }[id];
        string metal = smith ? Bronze : swift ? "57334A" : "354970";
        V P(float x, float y, float z = 0) => new(x, y, z);
        V Y(float y) => V.UnitY * y;
        Part($"body_{id}");
        Tube(Y(hip - .19f), Y(y), Ink, 12, (0, .47f * w, .32f), (.39f, .35f * w, .255f), (.86f, .62f * w, .32f), (1, .42f * w, .24f));
        Tube(Y(hip + .22f), Y(y + .07f), metal, 10, (0, .41f * w, .3f), (.35f, .48f * w, .34f),
             (.74f, .68f * w, .4f), (1, .49f * w, .265f));
        Tube(Y(hip + .02f), Y(hip + .3f), Leather, 12, (0, .47f * w, .34f), (1, .435f * w, .322f));
        Oval(P(0, hip + .16f, .335f), .165f, .14f, .055f, Gold, 6);
        Oval(P(0, hip + .16f, .38f), .092f, .085f, .024f, cloth, 6);
        // Split coat panels leave the centre free for a saddle.
        for (int s = -1; s <= 1; s += 2)
        {
            V top = P(.29f * s * w, hip + .11f, -.21f);
            V hem = P(s * (swift ? .67f : .49f) * w, hip - (smith ? .39f : swift ? 1.12f : .79f), swift ? -.82f : -.53f);
            Tube(hem, top, cloth, 6, (0, .21f, .048f), (.47f, .24f, .064f), (1, .19f, .07f));
            Tube(hem, V.Lerp(hem, top, .09f), trim, 6, (0, .221f, .056f), (1, .23f, .063f));
            V pin = P(s * .48f * w, y - .1f, .225f), jewel = P(0, y - (smith ? .49f : .55f), .41f);
            Rod(pin, jewel, smith ? .062f : .04f, Gold, 1, 6);
            Rod(P(s * .33f * w, y - .08f, -.208f), P(0, hip + .26f, -.31f), .064f, Leather);
            for (int i = 0; i < 3; i++)
            {
                float depth = .31f + i * .022f;
                Rod(P(0, hip + .33f + i * .106f, depth), P(s * .32f * w, hip + .43f + i * .106f, depth - .068f),
                    .055f, i == 0 ? Bronze : metal, .76f, 6);
            }
        }
        Oval(P(0, y - (smith ? .49f : .55f), .42f), .128f, .175f, .071f, Gold, 5);
        Oval(P(0, y - (smith ? .49f : .55f), .47f), .084f, .12f, .052f, Gem, 5);
        for (int s = -1; s <= 1; s += 2)
        {
            Part($"leg_{id}_{s}");
            V root = P(s * .24f * w, hip), knee = P(s * .424f * w, hip * .53f, .12f - s * .18f);
            V foot = P(s * .51f * w, .19f, -s * .24f);
            float r = swift ? .17f : .22f * w;
            Rod(root, knee, r * 1.14f, Dark, .78f);
            Tube(foot, knee, Leather, 10, (0, r * .76f, r * .78f), (.62f, r, r), (1, r * .84f, r * .87f));
            Rod(V.Lerp(foot, knee, .18f), V.Lerp(foot, knee, .78f), r * .89f, metal, 1.22f);
            Rod(V.Lerp(foot, knee, .72f), V.Lerp(foot, knee, .8f), r * 1.12f, Gold);
            Oval(knee + P(0, 0, r * .55f), r, r * 1.18f, r * .71f, metal, 7);
            Tube(foot + P(0, -.19f, .12f), foot + P(0, .14f, .08f), Ink, 10,
                (0, r * 1.07f, .355f), (.42f, r * 1.09f, .35f), (1, r * .78f, .21f));
            Rod(root + Y(.05f), V.Lerp(root, knee, .44f), r * 1.27f, cloth, 1.17f);
            Part($"arm_{id}_{s}");
            V shoulder = P(s * .61f * w, y - .08f);
            V elbow = P(s * .86f * w, y - (smith ? .49f : .64f), s < 0 ? .02f : .14f);
            V fist = s < 0 ? P((smith ? -1.21f : -1.07f) * w, y - (swift ? .69f : .91f), swift ? .85f : .47f)
                       : P((swift ? 1.39f : .66f) * w, y - (swift ? .85f : .39f), swift ? -.22f : .74f);
            if (swift && s > 0) elbow = P(.77f, y - .54f, -.24f);
            float ar = swift ? .137f : smith ? .215f : .19f;
            Rod(shoulder, elbow, ar * 1.12f, cloth, .89f);
            Oval(elbow, ar, ar, ar, Ink);
            Rod(elbow, fist, ar, Leather, .72f);
            Rod(V.Lerp(elbow, fist, .12f), V.Lerp(elbow, fist, .79f), ar * 1.21f, metal, .78f);
            Rod(V.Lerp(elbow, fist, .71f), V.Lerp(elbow, fist, .83f), ar, Gold);
            Oval(fist, ar, ar * 1.15f, ar, Dark);
            for (int i = -1; i <= 1; i++)
                Oval(fist + P(.02f, i * ar * .47f, ar * .71f), ar * .78f, ar * .268f, ar * .43f, Leather, 7);
            Oval(fist + P(-s * .71f * ar, .36f * ar, ar * .5f), ar * .52f, ar * .59f, ar * .46f, Leather);
            float pad = (s > 0 ? 1.65f : 1.34f) * ar;
            Tube(shoulder - Y(.15f), shoulder + Y(pad), metal, 9, (0, pad * 1.17f, pad * 1.2f),
                (.51f, pad * 1.04f, pad * 1.07f), (.9f, pad * .63f, pad * .66f), (1, pad * .25f, pad * .34f));
            Rod(shoulder - Y(.165f), shoulder - Y(.104f), pad * 1.22f, Gold, .96f, 9);
            if (!swift && s > 0)
                for (int i = 0; i < 3; i++)
                    Rod(shoulder + P(.07f * i, .18f, .18f - i * .17f), shoulder + P(.23f + .093f * i, .46f - i * .041f, .18f - i * .17f), .093f, Gold, .08f, 6);
            if (s < 0) Weapon(fist, id);
        }
        Part($"helm_{id}");
        Oval(Y(y + .065f), .42f * w, .206f, .365f, cloth);
        V head = Y(y + .435f);
        float h = smith ? 1.14f : swift ? .91f : 1;
        Oval(head, .308f * h, .37f * h, .309f * h, Ink, 12);
        Tube(head, head + Y(.41f * h), metal, 12, (0, .347f * h, .361f * h), (.51f, .31f * h, .32f * h), (1, .112f, .135f));
        Rod(head, head + Y(.055f), .36f * h, Gold, .99f, 12);
        for (int s = -1; s <= 1; s += 2)
        {
            Rod(head + P(.035f * s, -.067f, .312f) * h, head + P(.21f * s, -.022f, .233f) * h, .024f, Gem);
            Rod(head + P(.29f * s, 0, .139f) * h, head + P(.208f * s, -.28f, .213f) * h, .095f, metal, .55f, 6);
        }
        Rod(head + P(0, .06f, .351f) * h, head + P(0, -.208f, .317f) * h, .063f, Gold, .24f, 5);
        if (smith)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                Rod(head + P(s * .33f, .03f, 0), head + P(s * .55f, .29f, -.2f), .129f, Bronze, .14f, 5);
                Rod(head + P(s * .16f, -.16f, .24f), head + P(s * .09f, -.47f, .405f), .125f, Gold, .36f, 6);
            }
            Rod(head + P(0, -.17f, .31f), head + P(0, -.54f, .438f), .108f, Bronze, .2f, 6);
        }
        else if (swift)
        {
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 3; i++)
                    Rod(head + P(s * .26f, .04f + i * .062f, 0), head + P(s * (.55f - i * .043f), .16f + .15f * i, -.24f), .072f, Gold, .045f, 5);
            Rod(head + P(0, .15f, -.21f), head + P(.21f, -.68f, -.74f), .156f, cloth, .38f);
        }
        else
        {
            V crest = head + P(0, .49f, -.17f);
            Rod(head + Y(.28f), crest, .104f, trim, 1.31f);
            Rod(crest, head + P(0, swift ? -.38f : .17f, swift ? -.76f : -.61f), .15f, cloth, .12f);
        }
    }
    void Weapon(V grip, int id)
    {
        Part($"weapon_{id}");
        bool axe = id == 2;
        V d = V.Normalize(new V(id == 1 ? -.83f : -.36f, 1, id == 1 ? .86f : .21f)), side = V.Normalize(new V(d.Y, -d.X, 0));
        V At(float t) => grip + t * d;
        Rod(At(axe ? -.81f : -.41f), At(axe ? 1.31f : .34f), .065f, Leather);
        Oval(At(axe ? -.81f : -.41f), .094f, .098f, .094f, Gold);
        if (axe)
        {
            Rod(At(.81f), At(1.34f), .111f, Gold);
            for (int s = -1; s <= 1; s += 2)
            {
                V last = default;
                for (int i = 0; i <= 10; i++)
                {
                    float a = (i - 5) * .167f;
                    V rim = At(1.09f + .73f * Sin(a)) + side * (s * .67f * Cos(a));
                    V mid = At(1.09f);
                    if (i > 0) foreach (int f in new[] { -1, 1 })
                        {
                            V hub = mid + V.UnitZ * (f * .115f);
                            V l = V.Lerp(hub, last, .79f), r = V.Lerp(hub, rim, .79f);
                            Face(Steel, hub, l, r);
                            Face(Edge, l, last, rim, r);
                        }
                    if (i == 0 || i == 10) Face(Gold, mid + V.UnitZ * .115f, rim, mid - V.UnitZ * .115f);
                    last = rim;
                }
            }
        }
        else
        {
            float length = id == 0 ? 2.45f : 2.09f;
            float width = id == 0 ? .158f : .094f;
            for (int s = -1; s <= 1; s += 2)
            {
                Rod(At(.32f), At(.41f) + side * (s * .341f), .086f, Gold, .43f, 6);
                foreach (int f in new[] { -1, 1 })
                {
                    V a = At(.33f), b = At(length - .41f) + (id == 1 ? side * .15f : V.Zero);
                    V ridge = V.UnitZ * (f * .057f), edge = side * (s * width);
                    Face(s == f ? Steel : Edge, a + ridge, a + edge, b + edge * .72f, b + ridge * .63f);
                    Face(s == f ? Steel : Edge, b + ridge * .63f, b + edge * .72f, At(length) + (id == 1 ? side * .28f : V.Zero));
                }
            }
        }
    }
}
