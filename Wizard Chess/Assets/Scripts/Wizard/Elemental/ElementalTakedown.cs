using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Type = ElementalParticle;

/// <summary>
/// How a captured piece goes, with a different finish for every pairing of attacker and victim element (25 in all).
/// Before the hit the victim reacts while the attacker winds up; at the hit it is gone from the square within a moment, so the attacker
/// always lands in the clear. Runs on a copy of the victim, never on the real piece.
/// </summary>
public class ElementalTakedown : MonoBehaviour
{
    private const int F = ChessConstants.ELEMENT_FIRE, E = ChessConstants.ELEMENT_EARTH, L = ChessConstants.ELEMENT_LIGHTNING, I = ChessConstants.ELEMENT_ICE, S = ChessConstants.ELEMENT_SHADOW;
    private const float SoundLead = .10f; // every takedown sound has its impact this far in

    private enum End { Burst, Melt, Halves, Sink, Dissolve, Implode, Crush, Topple }

    public Vector3 At { get; private set; }
    public bool HasHit { get; private set; }

    private ElementalWorld w;
    private int attacker, victim;
    private float hit, clock, height, size;
    private bool sounded;
    private Transform body, twin;
    private Material mat, twinMat;
    private Vector3 dir = Vector3.forward, side;
    private readonly List<Transform> extras = new List<Transform>();
    private readonly List<Chunk> chunks = new List<Chunk>();
    private readonly List<Object> owned = new List<Object>();
    private class Chunk { public Transform t; public Vector3 v, spin; public float life; }

    /// <summary>Start a takedown. hitIn is when the blow lands; Reschedule can still move it once the attacker's move is known.</summary>
    public static ElementalTakedown Play(ElementalWorld world, Mesh mesh, Vector3 bodyPos, Vector3 foot, float height, int victim, int attacker, float hitIn, float size = 1f)
    {
        ElementalTakedown t = new GameObject("Takedown").AddComponent<ElementalTakedown>(); t.transform.SetParent(world.transform, false);
        t.w = world; t.At = foot; t.height = height; t.victim = Mathf.Clamp(victim, 1, 5); t.attacker = Mathf.Clamp(attacker, 1, 5); t.hit = hitIn; t.size = size;
        t.body = t.Copy(mesh, bodyPos, out t.mat);
        t.StartCoroutine(t.Run());
        return t;
    }

    public void Reschedule(int attackerElement, float hitIn, Vector3 from)
    {
        if (HasHit) return;
        attacker = Mathf.Clamp(attackerElement, 1, 5); hit = clock + hitIn;
        Vector3 d = At - from; d.y = 0; if (d.sqrMagnitude > .01f) dir = d.normalized;
    }

    private Transform Copy(Mesh mesh, Vector3 pos, out Material m)
    {
        GameObject o = new GameObject("Victim"); o.transform.SetParent(transform, false); o.transform.position = pos; o.transform.localScale = Vector3.one * size;
        o.AddComponent<MeshFilter>().sharedMesh = mesh; m = ElementalWorld.BodyMaterial(victim, Random.value * 20f); owned.Add(m);
        o.AddComponent<MeshRenderer>().sharedMaterial = m; return o.transform;
    }

    void OnDestroy() { foreach (Object o in owned) if (o != null) Destroy(o); }

    // ---------- small helpers ----------

    private static float R(float a, float b) { return Random.Range(a, b); }
    private static Vector3 Ring(float a, float r) { return new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r); }
    private static Color Pick(Color[] c) { return c[Random.Range(0, c.Length)]; }
    private Vector3 Up(float y) { return At + Vector3.up * y * size; }
    private bool Every(float perSecond) { return Random.value < perSecond * Time.deltaTime; }
    private void Tint(Color c, float amount, float glow = 0) { mat.SetColor("_Over", new Color(c.r, c.g, c.b, glow > 0 && clock < hit ? amount * .62f : amount)); mat.SetFloat("_OverGlow", glow * .7f); } // keep the piece's own detail showing through
    private void Dissolve(float x, Color edge) { mat.SetFloat("_Dissolve", x); mat.SetColor("_EdgeCol", edge); }

    private void Puff(int n, Color c, float speed, float rise, float s0 = .3f, float s1 = .8f, float life = 1.1f, float alpha = .45f)
    { for (int i = 0; i < n; i++) { float a = R(0, 6.28f); w.Particles.Emit(Type.Smoke, Up(R(.05f, height * .7f)) + Ring(a, .15f), Ring(a, R(.2f, 1) * speed) + Vector3.up * R(.3f, 1) * rise, c, R(.6f, 1) * life, s0 * size, s1 * size, alpha, 0, 1.6f); } }

    private void Spray(int n, Type type, Color[] c, float speed, float up, float gravity, float s = .1f, float life = .9f)
    { for (int i = 0; i < n; i++) w.Particles.Emit(type, Up(R(.05f, height)) + Ring(R(0, 6.28f), .12f), Ring(R(0, 6.28f), R(.3f, 1) * speed) + Vector3.up * R(.2f, 1) * up, Pick(c), R(.5f, 1) * life, R(.5f, 1) * s * size, type == Type.Mote ? .01f : s * .3f, 1, gravity, .4f, R(-10, 10)); }

    private void Flames(int n, float speed, Color[] c, float s = .5f)
    { for (int i = 0; i < n; i++) { float a = i * 6.28f / n; w.Particles.Emit(Type.Flame, Up(R(.1f, .5f)) + Ring(a, .15f), Ring(a, speed * R(.6f, 1)) + Vector3.up * R(.6f, 1.6f), Pick(c), R(.35f, .65f), s * size, .1f, .85f, 0, 2.6f); } }

    private void Rubble(int n, Material m, float speed, float up, float s)
    {
        for (int i = 0; i < n; i++)
        {
            Transform t = Stone(m, Up(R(.1f, height * .8f)) + Ring(R(0, 6.28f), .1f), R(.6f, 1) * s);
            float a = R(0, 6.28f); Vector3 v = Ring(a, R(.4f, 1) * speed) + dir * speed * .5f + Vector3.up * R(.4f, 1) * up;
            chunks.Add(new Chunk { t = t, v = v, spin = Random.insideUnitSphere * 500, life = R(.8f, 1.25f) });
        }
    }

    private Transform Stone(Material m, Vector3 at, float s)
    {
        GameObject o = new GameObject("Chunk"); o.transform.SetParent(transform, false); Mesh mesh = ElementalWorld.Shard(); owned.Add(mesh);
        o.AddComponent<MeshFilter>().sharedMesh = mesh; o.AddComponent<MeshRenderer>().sharedMaterial = m;
        o.transform.position = at; o.transform.rotation = Random.rotation; o.transform.localScale = Vector3.one * s * size; return o.transform;
    }

    private Material Extra(int element) { Material m = ElementalWorld.BodyMaterial(element, Random.value * 9f); owned.Add(m); return m; }

    private void Tendril(Color c, float reach)
    {
        float a = R(0, 6.28f); w.Strike(At + Ring(a, reach) + Vector3.up * .02f, Up(R(.25f, height * .9f)) + Ring(a + 1.2f, .08f), .014f, .11f, .2f, false, c);
    }

    // ---------- the run ----------

    private IEnumerator Run()
    {
        side = Vector3.Cross(Vector3.up, dir);
        End end = Ending();
        while (clock < hit)
        {
            yield return null; clock += Time.deltaTime;
            if (!sounded && clock >= hit - SoundLead) { sounded = true; w.PlayClip("take_" + ElementalStyle.Sound(attacker) + "_" + ElementalStyle.Sound(victim), At, .85f); }
            React(Mathf.Clamp01(clock / Mathf.Max(.05f, hit)));
        }
        HasHit = true; side = Vector3.Cross(Vector3.up, dir); w.AddShake(.55f * size);
        Impact(); Begin(end);
        float length = end == End.Burst || end == End.Crush ? .12f : end == End.Implode ? .3f : end == End.Topple ? .55f : end == End.Dissolve ? .5f : end == End.Halves ? .75f : .6f;
        for (float q = 0; q < Mathf.Max(length, 1.4f); q += Time.deltaTime)
        {
            Finish(end, Mathf.Clamp01(q / length), q); Aftermath(q); MoveChunks(q);
            yield return null;
        }
        Destroy(gameObject);
    }

    private int Pair { get { return attacker * 10 + victim; } }

    private End Ending()
    {
        switch (Pair)
        {
            case F * 10 + F: return End.Implode; case F * 10 + E: return End.Burst; case F * 10 + L: return End.Melt; case F * 10 + I: return End.Melt; case F * 10 + S: return End.Dissolve;
            case E * 10 + F: return End.Crush; case E * 10 + E: return End.Crush; case E * 10 + L: return End.Topple; case E * 10 + I: return End.Burst; case E * 10 + S: return End.Implode;
            case L * 10 + F: return End.Dissolve; case L * 10 + E: return End.Halves; case L * 10 + L: return End.Dissolve; case L * 10 + I: return End.Burst; case L * 10 + S: return End.Dissolve;
            case I * 10 + F: return End.Burst; case I * 10 + E: return End.Halves; case I * 10 + L: return End.Topple; case I * 10 + I: return End.Dissolve; case I * 10 + S: return End.Sink;
            case S * 10 + F: return End.Sink; case S * 10 + E: return End.Sink; case S * 10 + L: return End.Implode; case S * 10 + I: return End.Burst; default: return End.Implode;
        }
    }

    /// <summary>What the victim does while the attacker is on its way. p runs 0 to 1.</summary>
    private void React(float p)
    {
        float k = p * p, shake = k * .035f * size; Vector3 jolt = new Vector3(R(-shake, shake), 0, R(-shake, shake));
        body.localPosition = new Vector3(At.x, body.position.y, At.z) + jolt;
        switch (Pair)
        {
            case F * 10 + F: Tint(new Color(1, .75f, .3f), k * .8f, 2.4f); body.localScale = Vector3.one * size * (1 + .13f * k); break;                         // swells with borrowed fire
            case F * 10 + E: Tint(new Color(1, .22f, .02f), k * .85f, 1.8f); break;                                                                               // stone glows red-hot
            case F * 10 + L: Tint(new Color(1, .35f, .05f), k * .7f, 1.2f); body.localScale = new Vector3(1 + k * .08f, 1 - k * .1f, 1 + k * .08f) * size; break;  // silver softens
            case F * 10 + I: if (Every(60)) Puff(1, Color.white, .3f, .9f, .2f, .5f, .8f, .4f); Tint(Color.white, k * .25f); break;                                // starts to steam
            case F * 10 + S: if (Every(50)) w.Particles.Emit(Type.Mote, Up(R(0, height)), Vector3.up * .8f, ElementalStyle.Flame[1], .5f, .05f); break;
            case E * 10 + F: Tint(new Color(.2f, .13f, .08f), k * .7f); if (Every(70)) w.Particles.Emit(Type.Smoke, Up(height + .7f), Vector3.down * 2.4f + Ring(R(0, 6.28f), .3f), Pick(ElementalStyle.Dust), .5f, .25f, .4f, .6f); break; // dirt pours down
            case E * 10 + E: Tint(new Color(.25f, .2f, .14f), k * .3f); break;
            case E * 10 + L: if (Every(26 * p)) w.Strike(Up(R(.2f, height)), At + Ring(R(0, 6.28f), .55f) + Vector3.up * .02f, .009f, .07f, .2f, false); break;   // sparks leak into the ground
            case E * 10 + I: Tint(Color.white, k * .4f); break;
            case E * 10 + S: Grow(E, 7, .5f, p, .62f, 14); break;                                                                                                 // stones rise around it
            case L * 10 + F: if (Every(70)) Swirl(ElementalStyle.Flame, Type.Flame, .3f, p); break;
            case L * 10 + E: if (Every(20 * p)) w.Strike(Up(height + R(.4f, 1.4f)) + Ring(R(0, 6.28f), .4f), Up(height), .008f, .06f, .2f, false); break;
            case L * 10 + L: if (Every(34)) { float a = R(0, 6.28f); w.Strike(Up(R(.2f, height)), At + Ring(a, .6f) + Vector3.up * R(.1f, 1.2f), .008f, .06f, .22f, false); } Tint(Color.white, k * .6f, 1.4f); break;
            case L * 10 + I: Tint(new Color(.9f, 1, .6f), k * .6f, 1.5f); break;                                                                                  // light builds inside
            case L * 10 + S: Tint(Color.black, k * .5f); break;
            case I * 10 + F: Tint(new Color(.35f, .55f, .68f), Mathf.Min(1, p * 1.3f)); if (Every(40)) Puff(1, Color.white, .3f, .7f, .2f, .5f, .8f, .35f); break;  // flames go out, frost climbs
            case I * 10 + E: Grow(I, 6, .42f, Mathf.InverseLerp(.35f, 1, p), .12f, 48); break;                                                                    // ice splits it from inside
            case I * 10 + L: Tint(new Color(.55f, .85f, 1), Mathf.Min(.92f, p * 1.2f)); jolt *= 1 - p; break;                                                     // frozen mid-spark
            case I * 10 + I: Tint(Color.white, k * .7f); break;
            case I * 10 + S: Tint(new Color(.02f, .05f, .16f), k * .85f); break;
            case S * 10 + F: Tint(new Color(.45f, .08f, 1), k * .85f, 1.6f); if (Every(40)) w.Particles.Emit(Type.Flame, Up(R(.1f, height)), Vector3.up * .8f, ElementalStyle.Violet[0], .5f, .36f, .08f, .7f); break; // fire turns violet
            case S * 10 + E: case S * 10 + L: if (Every(40)) Tendril(ElementalStyle.Violet[1], .55f); Tint(Color.black, k * (victim == L ? .85f : .35f)); break;
            case S * 10 + I: Tint(new Color(.2f, .02f, .4f), k * .9f, .5f); break;                                                                                // darkness fills the ice
            case S * 10 + S: if (Every(90)) Swirl(ElementalStyle.Violet, Type.Mote, .07f, p); body.localRotation = Quaternion.Euler(0, k * 160, 0); break;
        }
    }

    private void Swirl(Color[] c, Type type, float s, float p)
    {
        float a = Time.time * 9 + R(0, .6f), r = .62f - .2f * p;
        w.Particles.Emit(type, At + Ring(a, r) + Vector3.up * R(0, height), new Vector3(-Mathf.Sin(a), .5f, Mathf.Cos(a)) * 2.2f, Pick(c), .5f, s, s * .3f, .8f, 0, 1);
    }

    /// <summary>Raise shards of an element around or out of the victim.</summary>
    private void Grow(int element, int n, float s, float p, float radius, float tilt)
    {
        if (extras.Count == 0) { Material m = Extra(element); for (int i = 0; i < n; i++) extras.Add(Stone(m, At, .01f)); }
        for (int i = 0; i < extras.Count; i++)
        {
            float a = i * 6.28f / extras.Count, g = Mathf.SmoothStep(0, 1, p) * (.75f + .25f * Mathf.Sin(i * 7)); Vector3 outward = Ring(a, 1);
            extras[i].position = At + outward * radius * size + Vector3.up * (radius < .3f ? height * (.25f + .1f * i) : -.02f);
            extras[i].rotation = Quaternion.AngleAxis(tilt, Vector3.Cross(Vector3.up, outward)) * Quaternion.Euler(0, i * 50, 0);
            extras[i].localScale = new Vector3(s * 1.3f, s * 1.7f, s * 1.3f) * g * size;
        }
    }

    /// <summary>The instant of the blow.</summary>
    private void Impact()
    {
        w.Flash(Up(.7f), ElementalStyle.LightColor(attacker), 4f);
        switch (Pair)
        {
            case F * 10 + F: Spray(20, Type.Mote, ElementalStyle.Flame, .8f, 1, 0, .08f, .3f); break;
            case F * 10 + E: Rubble(9, Glow(E), 2.2f, 3.4f, .2f); Flames(14, 1.6f, ElementalStyle.Flame); Spray(26, Type.Mote, ElementalStyle.Flame, 2.6f, 3.4f, -7, .09f); break;
            case F * 10 + L: Spray(26, Type.Mote, ElementalStyle.Spark, 1.8f, 2.4f, -7, .06f); w.AddMark(F, At, .7f * size, 2.4f); break;
            case F * 10 + I: Puff(size > 1.2f ? 18 : 34, Color.white, 1.5f, 1.9f, .4f, size > 1.2f ? .9f : 1.3f, 1.5f, size > 1.2f ? .28f : .5f); w.AddMark(I, At, .85f * size, 2f); break;
            case F * 10 + S: Flames(10, 1.1f, ElementalStyle.Flame, .4f); break;
            case E * 10 + F: Puff(26, new Color(.2f, .17f, .16f), 1.4f, .9f, .4f, 1.1f, 1.6f, .6f); Rubble(5, Extra(E), 1.2f, 1.8f, .15f); break;
            case E * 10 + E: Rubble(12, Extra(E), 1.7f, 3.2f, .22f); Puff(20, ElementalStyle.Dust[0], 1.8f, .5f, .35f, .9f); w.AddMark(E, At, 1f * size, 2.6f); break;
            case E * 10 + L: for (int i = 0; i < 7; i++) w.Strike(At + Vector3.up * .05f, At + Ring(i * .9f, R(.9f, 1.3f) * size) + Vector3.up * .03f, .016f, .22f, .2f, false); break;
            case E * 10 + I: Rubble(14, Extra(I), 2.4f, 3.6f, .22f); Spray(30, Type.Shard, ElementalStyle.Mist, 2.8f, 3, -8, .12f); break;
            case E * 10 + S: Puff(16, ElementalStyle.Dust[1], 1.2f, .5f); break;
            case L * 10 + F: Bolt(); break;
            case L * 10 + E: Bolt(); Puff(12, ElementalStyle.Dust[0], 1.4f, .5f); w.AddMark(L, At, .8f * size, 1.2f); break;
            case L * 10 + L: Bolt(); for (int i = 0; i < 9; i++) w.Strike(Up(height * .6f), Up(R(.1f, 1.2f)) + Ring(i * .7f, 1.1f * size), .014f, .16f, .2f, false); break;
            case L * 10 + I:
                for (int i = 0; i < 46; i++) { float a = i * 6.28f / 46; w.Particles.Emit(Type.Shard, Up(height * .5f), Ring(a, 3f * R(.7f, 1)) + Vector3.up * R(-.4f, 1.6f), Color.HSVToRGB(i / 46f, .55f, 1), .8f, .13f * size, .03f, 1, -2, 1.4f, R(-8, 8)); }
                Bolt(); break;                                                                                                                                    // light splits into colours
            case L * 10 + S: w.Flash(Up(.8f), Color.white, 11f); Tint(Color.white, 1, 3f); break;
            case I * 10 + F: Spray(34, Type.Shard, new[] { new Color(.4f, .5f, .56f), new Color(.6f, .75f, .82f) }, 1.4f, 1.8f, -7, .13f); Puff(18, Color.white, .9f, .9f); break;
            case I * 10 + E: Puff(12, Color.white, 1, .4f); Spray(18, Type.Shard, ElementalStyle.Mist, 1.8f, 2.2f, -7, .1f); break;
            case I * 10 + L: break;
            case I * 10 + I: w.AddMark(I, At, .9f * size, 2.6f); break;
            case I * 10 + S: w.AddMark(I, At, .95f * size, 2.8f); Spray(16, Type.Shard, new[] { new Color(.05f, .05f, .16f), new Color(.2f, .3f, .55f) }, 1.4f, 2, -7, .12f); break;
            case S * 10 + F: case S * 10 + E: extras.Clear(); pool = w.AddMark(S, At, .1f, 1, true); break;
            case S * 10 + L: Puff(10, new Color(.2f, .05f, .4f), .8f, .6f); break;
            case S * 10 + I: Rubble(8, Extra(S), 2, 2.8f, .18f); Spray(34, Type.Shard, new[] { ElementalStyle.Violet[1], new Color(.3f, .1f, .5f) }, 2.4f, 2.6f, -7, .12f); break;
            case S * 10 + S: Spray(10, Type.Mote, ElementalStyle.Violet, .6f, .8f, 0, .1f, .3f); break;
        }
    }

    private object pool;
    private Material Glow(int e) { Material m = Extra(e); m.SetColor("_Over", new Color(1, .2f, .02f, .7f)); m.SetFloat("_OverGlow", 1.6f); return m; }
    private void Bolt() { w.Strike(At + new Vector3(R(-.6f, .6f), 4.8f, 0), Up(height * .5f), .034f, .16f, .09f); }

    private void Begin(End end)
    {
        if (end == End.Burst) body.gameObject.SetActive(false);
        if (end != End.Halves) return;
        twin = Instantiate(body.gameObject, body.position, body.rotation, transform).transform;
        twinMat = new Material(mat); owned.Add(twinMat); twin.GetComponent<MeshRenderer>().sharedMaterial = twinMat;
        mat.SetVector("_Cut", new Vector4(side.x, side.y, side.z, 1)); twinMat.SetVector("_Cut", new Vector4(-side.x, -side.y, -side.z, 1));
    }

    private Color EdgeColor { get { return attacker == F ? new Color(3, .9f, .1f) : attacker == L ? new Color(2.4f, 2.6f, .8f) : attacker == I ? new Color(1.2f, 2f, 2.4f) : attacker == S ? new Color(1.4f, .3f, 2.6f) : new Color(.8f, .6f, .3f); } }

    /// <summary>How the body leaves the square. x runs 0 to 1 over the ending, q is seconds since the hit.</summary>
    private void Finish(End end, float x, float q)
    {
        float e = 1 - (1 - x) * (1 - x);
        switch (end)
        {
            case End.Melt:
                body.localScale = new Vector3(1 + e * .9f, Mathf.Max(.02f, 1 - e), 1 + e * .9f) * size; Ground(1 - e); if (x >= 1) body.gameObject.SetActive(false); break;
            case End.Crush:
                body.localScale = new Vector3(1 + e * .5f, Mathf.Max(.02f, 1 - e), 1 + e * .5f) * size; Ground(1 - e); if (x >= 1) body.gameObject.SetActive(false); break;
            case End.Dissolve:
                Dissolve(Mathf.Lerp(.25f, 1.05f, x), EdgeColor); if (x >= 1) body.gameObject.SetActive(false); break;
            case End.Sink:
                if (pool != null) w.MoveMark(pool, At, .85f * size * Mathf.Sin(Mathf.PI * Mathf.Clamp01(q / .9f)) + .01f);
                body.localPosition = new Vector3(At.x + R(-.02f, .02f) * (1 - x), At.y - height * 1.15f * e * size, At.z); body.localRotation = Quaternion.Euler(0, e * 140, 0);
                if (x >= 1) { body.gameObject.SetActive(false); if (pool != null && q > .9f) { w.EndMark(pool); pool = null; } }
                break;
            case End.Implode:
                float s = Mathf.Max(.01f, 1 - e); body.localScale = Vector3.one * s * size; body.position = Vector3.Lerp(body.position, Up(height * .45f), x); body.localRotation = Quaternion.Euler(0, e * 540, 0);
                foreach (Transform t in extras) { Vector3 p = t.position; p.x = Mathf.Lerp(p.x, At.x, x * .2f); p.z = Mathf.Lerp(p.z, At.z, x * .2f); p.y = At.y - x * .7f * size; t.position = p; }
                if (x >= 1) { body.gameObject.SetActive(false); foreach (Transform t in extras) t.gameObject.SetActive(false); }
                break;
            case End.Topple:                                                                                                                                      // pushed over, away from the attacker
                body.position = At + (dir * .75f + Vector3.up * .3f * Mathf.Sin(Mathf.PI * x)) * e * size; body.rotation = Quaternion.AngleAxis(88 * x * x, Vector3.Cross(Vector3.up, dir));
                if (x >= 1 && body.gameObject.activeSelf)
                {
                    body.gameObject.SetActive(false); Vector3 keep = At; At += dir * .9f;
                    if (attacker == I) { Rubble(8, Extra(I), 1.3f, 2, .15f); Spray(26, Type.Shard, ElementalStyle.Mist, 1.6f, 2, -7, .11f, .7f); } else { Puff(14, ElementalStyle.Dust[0], 1.2f, .5f); Spray(18, Type.Mote, ElementalStyle.Spark, 1.8f, 1.6f, -7, .05f, .5f); }
                    At = keep; w.AddShake(.35f);
                }
                break;
            case End.Halves:
                Half(body, mat, side, x, e); Half(twin, twinMat, -side, x, e);
                foreach (Transform t in extras) { t.position += (t.position - Up(height * .5f)).normalized * Time.deltaTime * 2.4f; t.localScale *= Mathf.Exp(-Time.deltaTime * 5); }
                if (x >= 1) { body.gameObject.SetActive(false); twin.gameObject.SetActive(false); foreach (Transform t in extras) t.gameObject.SetActive(false); }
                break;
        }
    }

    private void Ground(float keep) { Vector3 p = body.position; p.y = At.y + (p.y - At.y) * Mathf.Max(0, keep); body.position = p; }

    private void Half(Transform h, Material m, Vector3 away, float x, float e)
    {
        h.position = At + away * .55f * e * size; h.rotation = Quaternion.AngleAxis(84 * Mathf.Min(1, x * x * 1.5f), Vector3.Cross(Vector3.up, away));
        if (x > .6f) { m.SetFloat("_Dissolve", (x - .6f) * 2.6f); m.SetColor("_EdgeCol", EdgeColor); }
    }

    /// <summary>What lingers on the square afterwards.</summary>
    private void Aftermath(float q)
    {
        switch (Pair)
        {
            case F * 10 + F: if (!late && q > .2f) { late = true; Flames(30, 3f, ElementalStyle.Flame, .8f); Spray(30, Type.Mote, ElementalStyle.Flame, 3.4f, 3, -5, .1f); w.Flash(Up(.7f), ElementalStyle.LightColor(F), 9); w.AddShake(.9f); w.AddMark(F, At, .95f * size, 2.8f); } break;
            case F * 10 + I: if (q < .8f && Every(size > 1.2f ? 18 : 50)) Puff(1, Color.white, .3f, 1.7f, .4f, size > 1.2f ? .7f : 1.1f, 1.3f, size > 1.2f ? .25f : .4f); break;
            case F * 10 + S: if (q < .7f && Every(90)) w.Particles.Emit(Type.Mote, Up(R(0, height)) + Ring(R(0, 6.28f), .15f), Vector3.up * R(.6f, 1.5f), Color.Lerp(ElementalStyle.Violet[0], ElementalStyle.Flame[1], q * 1.6f), .9f, .07f, .01f); break;
            case E * 10 + E: if (q < .5f && Every(20)) Puff(1, ElementalStyle.Dust[1], .4f, .3f); break;
            case L * 10 + F:
                if (q < .9f) for (int i = 0; i < 3; i++) { float a = q * 16 + i * 2.09f, y = q * 2.1f + i * .1f; w.Particles.Emit(Type.Flame, At + Ring(a, .25f + y * .22f) + Vector3.up * y, new Vector3(-Mathf.Sin(a), .8f, Mathf.Cos(a)) * 1.6f, Pick(ElementalStyle.Flame), .45f, .42f * size, .1f, .7f); }
                if (q < .8f && Every(16)) w.Strike(Up(R(.1f, .5f)), Up(R(1.2f, 2.2f)) + Ring(R(0, 6.28f), .4f), .014f, .08f, .2f, false); break;                 // burning whirlwind
            case L * 10 + S: if (q > .06f) Tint(Color.black, 1); break;
            case I * 10 + I: if (q < .9f && Every(80)) w.Particles.Emit(Type.Mote, Up(R(.3f, height * 1.2f)) + Ring(R(0, 6.28f), R(0, .5f)), Vector3.down * R(.2f, .5f), Color.white, 1.3f, .05f, .01f, .9f, 0, 0, 0, .7f); break; // drifts away as snow
            case S * 10 + E: if (q < .5f && Every(40)) Tendril(ElementalStyle.Violet[0], .6f); break;
            case S * 10 + L: if (!late && q > .5f) { late = true; w.Strike(At + Vector3.up * .3f, At + Vector3.up * .3f + Ring(R(0, 6.28f), .35f), .008f, .06f, .25f, false); } break; // one last spark
            case S * 10 + S: if (!late && q > .32f) { late = true; for (int i = 0; i < 44; i++) { float a = i * 6.28f / 44; w.Particles.Emit(Type.Mote, Up(height * .45f), Ring(a, 2.6f), ElementalStyle.Violet[i % 3], .7f, .1f * size, .02f, 1, 0, 2.2f); } } break;
        }
    }

    private bool late;

    private void MoveChunks(float q)
    {
        foreach (Chunk c in chunks)
        {
            if (c.t == null) continue;
            c.v += Vector3.down * 9.5f * Time.deltaTime; Vector3 p = c.t.position + c.v * Time.deltaTime;
            if (p.y < At.y + .04f && c.v.y < 0) { p.y = At.y + .04f; c.v = new Vector3(c.v.x * .55f, -c.v.y * .32f, c.v.z * .55f); c.spin *= .5f; }
            c.t.position = p; c.t.Rotate(c.spin * Time.deltaTime, Space.World);
            if (q > c.life) { c.t.localScale *= Mathf.Exp(-Time.deltaTime * 12); }
        }
    }
}
