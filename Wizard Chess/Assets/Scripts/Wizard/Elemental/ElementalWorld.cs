using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Turns the Board scene into the elemental world at runtime: sky, lights, reflections, glow, board squares and scenery.
/// Also owns what pieces share: particles, bolts, marks on the board, camera shake and move sounds.
/// Nothing here changes game rules.
/// </summary>
public class ElementalWorld : MonoBehaviour
{
    public static ElementalWorld Instance { get; private set; }

    public ElementalParticles Particles { get; private set; }
    public float Shake { get; private set; }
    public float GroundY { get; private set; }
    public Vector3 Center { get; private set; }
    public Material LineMaterial { get { return boltMat; } }

    private class Mark { public Transform t; public Material m; public float age, life, grow; public bool held; }
    private class Bolt { public LineRenderer line; public float left; }

    private readonly List<Mark> marks = new List<Mark>();
    private readonly List<Bolt> bolts = new List<Bolt>();
    private readonly List<AudioSource> voices = new List<AudioSource>();
    private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    private readonly List<Square> moveMarkers = new List<Square>();
    private Material moveMat, takeMat;
    private Mesh quad;
    private Material boltMat;
    private Shader decalShader;
    private Light flash, sun;
    private float sunFull, dim = 1, dimTarget = 1, dimSpeed;
    private Color ambientFull;
    private Cubemap reflections;

    /// <summary>Build the world for a match. Safe to call once per scene.</summary>
    public static ElementalWorld Create(GameMaster gm, int whiteElement, int blackElement)
    {
        if (Instance != null) return Instance;
        ElementalWorld w = new GameObject("ElementalWorld").AddComponent<ElementalWorld>();
        Instance = w;
        w.Build(gm, whiteElement, blackElement);
        return w;
    }

    /// <summary>The element most of an army carries, used for its half of the board.</summary>
    public static int Dominant(List<PieceMove> army)
    {
        int[] n = new int[6]; int best = 0;
        foreach (PieceMove p in army)
            if (p.elementalPiece != null && ++n[p.elementalPiece.elementId] > n[best]) best = p.elementalPiece.elementId;
        return best;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (reflections != null) Destroy(reflections);
        foreach (Mark m in marks) if (m.m != null) Destroy(m.m);
    }

    // ---------- set-up ----------

    private void Build(GameMaster gm, int white, int black)
    {
        if (Lite) { Shader.EnableKeyword("ELEMENTAL_LITE"); Application.targetFrameRate = 60; } else Shader.DisableKeyword("ELEMENTAL_LITE");
        decalShader = Shader.Find("Elemental/Decal");
        boltMat = new Material(Shader.Find("Elemental/Bolt"));
        quad = new Mesh { name = "Decal" };
        quad.vertices = new[] { new Vector3(-1, 0, -1), new Vector3(-1, 0, 1), new Vector3(1, 0, 1), new Vector3(1, 0, -1) };
        quad.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
        quad.triangles = new[] { 0, 1, 2, 0, 2, 3 }; quad.RecalculateNormals();

        PaintBoard(gm, white, black);

        GameObject po = new GameObject("Particles"); po.transform.SetParent(transform, false);
        Particles = po.AddComponent<ElementalParticles>(); Particles.Init(GroundY);

        LightScene(gm, white, black);
        Scenery(gm, white, black);
        foreach (Camera c in Camera.allCameras) if (c.GetComponent<ElementalCamera>() == null) c.gameObject.AddComponent<ElementalCamera>();
        for (int i = 0; i < 8; i++) { AudioSource a = gameObject.AddComponent<AudioSource>(); a.playOnAwake = false; voices.Add(a); }
    }

    private void PaintBoard(GameMaster gm, int white, int black)
    {
        Shader tile = Shader.Find("Elemental/Tile");
        Bounds all = new Bounds(); bool first = true;
        for (int y = 0; y < 8; y++)
            for (int x = 0; x < 8; x++)
            {
                Renderer r = gm.boardRows[y].transform.GetChild(x).GetComponent<Renderer>();
                if (r == null) continue;
                Material m = new Material(tile);
                m.SetFloat("_Kind", y >= 4 ? white : black);          // White starts on rows 6-7
                m.SetFloat("_Light", (x + y) % 2 == 0 ? 0 : 1);
                r.material = m;
                Square sq = r.GetComponent<Square>();
                if (sq != null && sq.showMoveSquare != null) moveMarkers.Add(sq);
                if (first) { all = r.bounds; first = false; } else all.Encapsulate(r.bounds);
            }
        GroundY = all.max.y; Center = new Vector3(all.center.x, all.max.y, all.center.z);
        foreach (Square sq in moveMarkers) MoveMarker(sq);
        GameObject rim = GameObject.CreatePrimitive(PrimitiveType.Cube);
        rim.name = "BoardRim"; rim.transform.SetParent(transform, false); Destroy(rim.GetComponent<Collider>());
        rim.transform.position = new Vector3(all.center.x, all.max.y - .3f, all.center.z);
        rim.transform.localScale = new Vector3(all.size.x + .7f, .5f, all.size.z + .7f);
        rim.GetComponent<Renderer>().material = new Material(tile);
    }

    /// <summary>Replace the square's plain highlight with a gold frame; the game still switches it on and off as before.</summary>
    private void MoveMarker(Square sq)
    {
        foreach (Renderer old in sq.showMoveSquare.GetComponentsInChildren<Renderer>(true)) old.enabled = false;
        if (moveMat == null)
        {
            moveMat = new Material(decalShader); moveMat.SetFloat("_Kind", 7); moveMat.SetColor("_Color", ElementalStyle.WhiteArmy);
            takeMat = new Material(moveMat); takeMat.SetColor("_Color", new Color(1f, .16f, .1f));
        }
        Transform t = DecalObject("MoveMarker", moveMat, transform);
        t.gameObject.AddComponent<MoveMarkerColor>().Init(sq, moveMat, takeMat);
        t.position = new Vector3(sq.transform.position.x, GroundY + .01f, sq.transform.position.z); t.localScale = Vector3.one * .5f;
        t.SetParent(sq.showMoveSquare.transform, true);
    }

    private void LightScene(GameMaster gm, int white, int black)
    {
        Color w = ElementalStyle.LightColor(white), b = ElementalStyle.LightColor(black);
        Material sky = new Material(Shader.Find("Elemental/Sky"));
        RenderSettings.skybox = sky;
        RenderSettings.ambientMode = AmbientMode.Flat;
        ambientFull = new Color(.17f, .15f, .27f); RenderSettings.ambientLight = ambientFull;
        RenderSettings.fog = false;
        BuildReflections();
        foreach (Camera c in Camera.allCameras) if (c.clearFlags != CameraClearFlags.Depth) c.clearFlags = CameraClearFlags.Skybox;

        bool main = false;
        foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (l.type != LightType.Directional || main) { l.enabled = false; continue; }
            main = true; sun = l; sunFull = 1.05f; l.intensity = sunFull; l.color = new Color(1f, .945f, .885f); l.shadows = LightShadows.Soft; l.shadowStrength = .75f;
        }
        // One coloured glow for each army, from behind and above its back row
        ArmyLight(new Vector3(Center.x, GroundY + 3.2f, Center.z + 5.5f), w);
        ArmyLight(new Vector3(Center.x, GroundY + 3.2f, Center.z - 5.5f), b);
        if (sun == null)
        {
            sun = new GameObject("Sun").AddComponent<Light>(); sun.transform.SetParent(transform, false); sun.type = LightType.Directional; sun.transform.rotation = Quaternion.Euler(50, -30, 0);
            sunFull = sun.intensity = 1.05f; sun.shadows = LightShadows.Soft;
        }
        flash = new GameObject("Flash").AddComponent<Light>(); flash.transform.SetParent(transform, false);
        flash.type = LightType.Point; flash.range = 6; flash.intensity = 0; flash.renderMode = LightRenderMode.ForcePixel;
    }

    private void ArmyLight(Vector3 at, Color c)
    {
        Light l = new GameObject("ArmyLight").AddComponent<Light>(); l.transform.SetParent(transform, false);
        l.transform.position = at; l.type = LightType.Point; l.range = 11; l.intensity = 1.5f; l.color = c; l.renderMode = LightRenderMode.ForcePixel;
    }

    /// <summary>A small studio of light panels, so silver, obsidian and ice have something to reflect.</summary>
    private void BuildReflections()
    {
        const int n = 64;
        reflections = new Cubemap(n, TextureFormat.RGBAHalf, true);
        Color[] px = new Color[n * n];
        for (int f = 0; f < 6; f++)
        {
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + .5f) / n * 2 - 1, v = 1 - (y + .5f) / n * 2;
                    Vector3 d = (f == 0 ? new Vector3(1, v, -u) : f == 1 ? new Vector3(-1, v, u) : f == 2 ? new Vector3(u, 1, -v)
                        : f == 3 ? new Vector3(u, -1, v) : f == 4 ? new Vector3(u, v, 1) : new Vector3(-u, v, -1)).normalized;
                    Color c = Color.Lerp(new Color(.02f, .015f, .05f), new Color(.1f, .06f, .2f), d.y * .5f + .5f);
                    c += Color.white * 2.6f * Panel(d, new Vector3(0, .85f, .5f), .55f);
                    c += Color.white * 2.6f * Panel(d, new Vector3(0, .85f, -.5f), .55f);
                    c += new Color(.45f, .7f, 1f) * 2.2f * Panel(d, new Vector3(.95f, .3f, 0), .35f);
                    c += new Color(.75f, .4f, 1f) * 1.8f * Panel(d, new Vector3(-.95f, .3f, 0), .35f);
                    px[y * n + x] = c;
                }
            reflections.SetPixels(px, (CubemapFace)f);
        }
        reflections.Apply(true); reflections.SmoothEdges();
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
        RenderSettings.customReflectionTexture = reflections;
        RenderSettings.reflectionIntensity = .85f;
    }

    private static float Panel(Vector3 d, Vector3 dir, float size) { return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(size, size * .7f, Vector3.Angle(d, dir) * Mathf.Deg2Rad)); }

    /// <summary>Phones get cheaper shaders, half the resting particles and a shorter glow chain.</summary>
    public static bool Lite { get { return PlatformDetector.IsMobile; } }

    /// <summary>Material for a piece or a rock of the given element.</summary>
    public static Material BodyMaterial(int element, float seed)
    {
        bool ice = element == ChessConstants.ELEMENT_ICE;
        Shader s = Shader.Find(ice ? (Lite ? "Elemental/IceLite" : "Elemental/Ice") : "Elemental/Piece");
        if (s == null || !s.isSupported) return null;
        Material m = new Material(s);
        if (!ice) m.SetFloat("_Kind", element);
        m.SetFloat("_Seed", seed);
        return m;
    }

    private void Scenery(GameMaster gm, int white, int black)
    {
        Random.State keep = Random.state; Random.InitState(11);
        for (int side = 0; side < 2; side++)
        {
            int e = side == 0 ? white : black;
            if (e == ChessConstants.ELEMENT_NONE) continue;
            float dir = side == 0 ? 1 : -1;
            Material m = BodyMaterial(e, 3f + side * 5);
            if (m == null) continue;
            m.SetFloat("_Boost", e == ChessConstants.ELEMENT_ICE ? .4f : .3f); m.SetFloat("_Scale", 3.2f);
            if (e == ChessConstants.ELEMENT_ICE) { m.SetFloat("_Rim", .45f); m.SetFloat("_Frost", .3f); }
            for (int i = 0; i < 11; i++)
            {
                float lr = i % 2 == 0 ? 1 : -1;
                GameObject o = new GameObject("Rock"); o.transform.SetParent(transform, false);
                o.AddComponent<MeshFilter>().sharedMesh = Shard();
                MeshRenderer r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off;
                float tall = Random.Range(5f, 8.5f);
                o.transform.position = Center + new Vector3(lr * Random.Range(6.6f, 11f), -6.2f, dir * Random.Range(1.5f, 8f));
                o.transform.rotation = Quaternion.Euler(Random.Range(-14f, 14f), Random.Range(0, 360f), Random.Range(-14f, 14f));
                o.transform.localScale = new Vector3(tall * .95f, tall, tall * .95f);
            }
        }
        Random.state = keep;
    }

    /// <summary>A jagged stone barrier for one square, in the same style as the scenery.</summary>
    public GameObject BuildWall(Vector3 at)
    {
        GameObject root = new GameObject("StoneWall"); root.transform.SetParent(transform, false); root.transform.position = at;
        Material m = BodyMaterial(ChessConstants.ELEMENT_EARTH, Random.value * 9f);
        for (int i = 0; i < 6; i++)
        {
            GameObject o = new GameObject("Stone"); o.transform.SetParent(root.transform, false);
            o.AddComponent<MeshFilter>().sharedMesh = Shard(); o.AddComponent<MeshRenderer>().sharedMaterial = m;
            o.transform.localPosition = new Vector3(-.36f + i * .145f, -.05f, Random.Range(-.1f, .1f));
            o.transform.localRotation = Quaternion.Euler(Random.Range(-10f, 10f), Random.Range(0, 360f), (i - 2.5f) * -5f);
            float h = Random.Range(.55f, .85f); o.transform.localScale = new Vector3(h * 1.5f, h, h * 1.5f);
        }
        return root;
    }

    public static Mesh Shard()
    {
        const int n = 6; Vector3[] lo = new Vector3[n], hi = new Vector3[n];
        for (int i = 0; i < n; i++)
        {
            float a = i * Mathf.PI * 2 / n; Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            lo[i] = d * .13f * Random.Range(.85f, 1.1f); hi[i] = d * .17f * Random.Range(.85f, 1.1f) + Vector3.up * Random.Range(.55f, .7f);
        }
        Vector3 tip = new Vector3(Random.Range(-.05f, .05f), 1, Random.Range(-.05f, .05f));
        List<Vector3> v = new List<Vector3>();
        for (int i = 0; i < n; i++) { int j = (i + 1) % n; v.AddRange(new[] { lo[i], hi[i], hi[j], lo[i], hi[j], lo[j], hi[i], tip, hi[j] }); }
        return Flat(v);
    }

    /// <summary>A mesh with one flat normal per triangle.</summary>
    public static Mesh Flat(List<Vector3> v)
    {
        Mesh m = new Mesh(); int[] t = new int[v.Count];
        for (int i = 0; i < t.Length; i++) t[i] = i;
        m.SetVertices(v); m.triangles = t; m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }

    // ---------- shared effects ----------

    public void AddShake(float amount) { Shake = Mathf.Max(Shake, amount); }

    public void Flash(Vector3 at, Color c, float power) { flash.transform.position = at; flash.color = c; flash.intensity = power; }

    /// <summary>Leave a mark on the board. kind is an element id. Returns a handle for held marks (shadow pool).</summary>
    public object AddMark(int kind, Vector3 at, float radius, float life, bool held = false)
    {
        Mark k = new Mark { m = new Material(decalShader), life = life, held = held };
        k.m.SetFloat("_Kind", kind); k.m.SetFloat("_Seed", Random.value * 50f);
        k.t = DecalObject("Mark", k.m, transform);
        k.t.position = new Vector3(at.x, GroundY + .012f + (marks.Count % 12) * .0006f, at.z);
        k.t.localScale = new Vector3(radius, 1, radius);
        marks.Add(k); return k;
    }

    public void MoveMark(object mark, Vector3 at, float radius)
    {
        Mark k = mark as Mark; if (k == null || k.t == null) return;
        k.t.position = new Vector3(at.x, k.t.position.y, at.z); k.t.localScale = new Vector3(radius, 1, radius);
    }

    public void EndMark(object mark) { Mark k = mark as Mark; if (k != null) { k.held = false; k.age = k.life; } }

    /// <summary>Flat quad lying on the board, used for marks and army rings.</summary>
    public Transform DecalObject(string name, Material m, Transform parent)
    {
        GameObject o = new GameObject(name); o.transform.SetParent(parent, false);
        o.AddComponent<MeshFilter>().sharedMesh = quad;
        MeshRenderer r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        return o.transform;
    }

    public void Strike(Vector3 a, Vector3 b, float width, float life, float jag = .16f, bool fork = true, Color? tint = null)
    {
        Vector3[] p = new Vector3[17]; p[0] = a; p[16] = b; float m = Vector3.Distance(a, b) * jag;
        for (int step = 8; step >= 1; step /= 2, m *= .52f)
            for (int i = step; i < 16; i += step * 2)
                p[i] = (p[i - step] + p[i + step]) * .5f + new Vector3(Random.Range(-m, m), Random.Range(-m, m) * .7f, Random.Range(-m, m) * .6f);
        Bolt k = bolts.Find(x => x.left <= 0);
        if (k == null)
        {
            LineRenderer l = new GameObject("Bolt").AddComponent<LineRenderer>(); l.transform.SetParent(transform, false);
            l.sharedMaterial = boltMat; l.useWorldSpace = true; l.positionCount = 17; l.shadowCastingMode = ShadowCastingMode.Off; l.textureMode = LineTextureMode.Stretch;
            k = new Bolt { line = l }; bolts.Add(k);
        }
        k.left = life; k.line.enabled = true; k.line.SetPositions(p);
        k.line.startWidth = width * 5; k.line.endWidth = width * 3; k.line.startColor = k.line.endColor = tint ?? new Color(.93f, 1f, .4f);
        if (fork && width > .012f) Strike(p[Random.Range(4, 12)], b + new Vector3(Random.Range(-.7f, .7f), Random.Range(0, .7f), Random.Range(-.4f, .4f)), width * .45f, life, jag, false, tint);
    }

    public void Play(int element, Vector3 at)
    {
        string n = ElementalStyle.Sound(element); if (n != null) PlayClip(n, at, .8f);
    }

    /// <summary>Play a sound from Resources/Elemental/Sounds, panned to where it happens.</summary>
    public void PlayClip(string n, Vector3 at, float volume)
    {
        AudioClip c;
        if (!clips.TryGetValue(n, out c)) { c = Resources.Load<AudioClip>("Elemental/Sounds/" + n); clips[n] = c; }
        if (c == null) return;
        AudioSource v = voices.Find(x => !x.isPlaying) ?? voices[0];
        v.clip = c; v.pitch = Random.Range(.985f, 1.015f); v.volume = volume;
        Camera cam = Camera.main;
        v.panStereo = cam != null ? Mathf.Clamp(cam.WorldToViewportPoint(at).x * 2 - 1, -1, 1) * .5f : 0;
        v.Play();
    }

    /// <summary>An expanding ring on the board.</summary>
    public void AddRing(Vector3 at, Color c, float radius, float life)
    {
        Mark k = (Mark)AddMark(6, at, .1f, life); k.m.SetColor("_Color", c); k.grow = radius;
    }

    /// <summary>Fade the scene lights to a fraction of normal.</summary>
    public void Dim(float level, float seconds) { dimTarget = level; dimSpeed = Mathf.Abs(dim - level) / Mathf.Max(.01f, seconds); }

    // ---------- captures ----------

    private readonly List<ElementalTakedown> takedowns = new List<ElementalTakedown>();
    private int movers;

    /// <summary>Element of the piece making the capture that is happening right now.</summary>
    public int AttackerElement { get; set; }

    /// <summary>True while any piece is travelling or being taken. Turns wait for this.</summary>
    public bool Busy
    {
        get { takedowns.RemoveAll(t => t == null); return movers > 0 || takedowns.Exists(t => !t.HasHit); }
    }

    public void MoverStarted() { movers++; }
    public void MoverStopped() { movers = Mathf.Max(0, movers - 1); }
    public void AddTakedown(ElementalTakedown t) { takedowns.Add(t); }

    /// <summary>If a piece is waiting to be taken on this square, time its fall to the attacker's landing. Returns true for a capture.</summary>
    public bool ClaimTakedown(int element, Vector3 from, Vector3 to, float hitIn)
    {
        takedowns.RemoveAll(t => t == null);
        ElementalTakedown k = takedowns.Find(t => !t.HasHit && Mathf.Abs(t.At.x - to.x) < .5f && Mathf.Abs(t.At.z - to.z) < .5f);
        if (k == null) return false;
        k.Reschedule(element, hitIn, from); return true;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dim != dimTarget)
        {
            dim = Mathf.MoveTowards(dim, dimTarget, dimSpeed * dt); sun.intensity = sunFull * dim; RenderSettings.ambientLight = ambientFull * dim;
        }
        Shake *= Mathf.Exp(-dt * 9); flash.intensity *= Mathf.Exp(-dt * 11);
        for (int i = marks.Count - 1; i >= 0; i--)
        {
            Mark k = marks[i];
            if (!k.held) k.age += dt;
            if (k.age >= k.life) { Destroy(k.t.gameObject); Destroy(k.m); marks.RemoveAt(i); continue; }
            k.m.SetFloat("_Life", k.held ? 1 : 1 - k.age / k.life);
            if (k.grow > 0) { float g = 1 - Mathf.Pow(1 - k.age / k.life, 3); k.t.localScale = new Vector3(k.grow * g, 1, k.grow * g); }
        }
        foreach (Bolt b in bolts) if (b.left > 0) { b.left -= dt; if (b.left <= 0) b.line.enabled = false; }
    }
}
