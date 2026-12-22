using UnityEngine;
using UnityEngine.Rendering;

public enum ElementalParticle { Smoke = 0, Flame = 1, Leaf = 2, Mote = 3, Shard = 4 }

/// <summary>
/// Every elemental particle on the board, drawn as one pooled mesh in a single draw call. No allocations after start.
/// </summary>
public class ElementalParticles : MonoBehaviour
{
    public struct P
    {
        public ElementalParticle type;
        public Vector3 pos, vel;
        public float gravity, drag, life, size, endSize, alpha, spin, sway;
        public Color color;
        internal float age, rot;
    }

    private const int Max = 4000;
    private readonly P[] items = new P[Max];
    private readonly float[] depth = new float[Max];
    private readonly int[] order = new int[Max];
    private readonly Vector3[] verts = new Vector3[Max * 4];
    private readonly Color[] cols = new Color[Max * 4];
    private readonly Vector4[] uvs = new Vector4[Max * 4];
    private int count;
    private Mesh mesh;
    private float ground;

    public int Count { get { return count; } }

    public void Init(float groundY)
    {
        ground = groundY;
        mesh = new Mesh { name = "ElementalParticles", indexFormat = IndexFormat.UInt32 };
        mesh.MarkDynamic();
        int[] tris = new int[Max * 6];
        for (int i = 0; i < Max; i++)
        {
            int v = i * 4, t = i * 6;
            tris[t] = v; tris[t + 1] = v + 1; tris[t + 2] = v + 2; tris[t + 3] = v; tris[t + 4] = v + 2; tris[t + 5] = v + 3;
        }
        mesh.vertices = verts;
        mesh.SetIndices(tris, MeshTopology.Triangles, 0, false);
        gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer r = gameObject.AddComponent<MeshRenderer>();
        r.sharedMaterial = new Material(Shader.Find("Elemental/Particle"));
        r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1000);
    }

    /// <summary>Add a particle. endSize below 0 keeps the size constant. alpha 0 means fully opaque.</summary>
    public void Emit(ElementalParticle type, Vector3 pos, Vector3 vel, Color color, float life, float size, float endSize = -1f,
        float alpha = 1f, float gravity = 0f, float drag = 0f, float spin = 0f, float sway = 0f)
    {
        if (count >= Max) return;
        items[count++] = new P { type = type, pos = pos, vel = vel, color = color, life = life, size = size, endSize = endSize < 0 ? size : endSize,
            alpha = alpha, gravity = gravity, drag = drag, spin = spin, sway = sway, rot = Random.value * 60f };
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        for (int i = count - 1; i >= 0; i--)
        {
            P p = items[i];
            p.age += dt;
            if (p.age >= p.life) { items[i] = items[--count]; continue; }
            float f = Mathf.Exp(-p.drag * dt);
            p.vel.x *= f; p.vel.z *= f; p.vel.y = p.vel.y * f + p.gravity * dt;
            p.pos += p.vel * dt;
            if (p.sway > 0) p.pos.x += Mathf.Sin(p.age * 3.2f + p.rot) * p.sway * .5f * dt;
            if (p.gravity < 0 && p.pos.y < ground + .03f) { p.pos.y = ground + .03f; p.vel.y *= -.3f; p.vel.x *= .7f; p.vel.z *= .7f; }
            p.rot += (p.type == ElementalParticle.Flame ? 1.6f : p.spin) * dt;
            items[i] = p;
        }
        Build();
    }

    private void Build()
    {
        Camera cam = Camera.main;
        if (cam == null || mesh == null) return;
        Transform ct = cam.transform;
        Vector3 fwd = ct.forward, cp = ct.position;
        Vector3 up = ct.up, right = ct.right;
        for (int i = 0; i < count; i++) { order[i] = i; depth[i] = -Vector3.Dot(items[i].pos - cp, fwd); }
        System.Array.Sort(depth, order, 0, count);
        for (int n = 0; n < count; n++)
        {
            P p = items[order[n]];
            float u = p.age / p.life, s = Mathf.Lerp(p.size, p.endSize, u) * .5f;
            float a = p.alpha * Mathf.Min(1f, u * 7f) * (1f - Mathf.Pow(u, p.type == ElementalParticle.Leaf ? 6f : 1.7f));
            Color c = p.color; c.a = a;
            Vector3 x = right * s, y = up * s;
            int v = n * 4;
            verts[v] = p.pos - x - y; verts[v + 1] = p.pos - x + y; verts[v + 2] = p.pos + x + y; verts[v + 3] = p.pos + x - y;
            cols[v] = cols[v + 1] = cols[v + 2] = cols[v + 3] = c;
            float t = (int)p.type;
            uvs[v] = new Vector4(-1, -1, t, p.rot); uvs[v + 1] = new Vector4(-1, 1, t, p.rot); uvs[v + 2] = new Vector4(1, 1, t, p.rot); uvs[v + 3] = new Vector4(1, -1, t, p.rot);
        }
        mesh.SetVertices(verts); mesh.SetColors(cols); mesh.SetUVs(0, uvs);
        mesh.SetSubMesh(0, new SubMeshDescriptor(0, count * 6), MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices);
    }

    void OnDestroy() { if (mesh != null) Destroy(mesh); }
}
