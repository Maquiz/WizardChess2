using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Rendering;
using Type = ElementalParticle;

/// <summary>
/// What a piece looks like and how it moves. Sits beside PieceMove and draws a separate body, so the real piece (collider, board logic)
/// only ever travels flat across the board while the body lunges, glides, slams, blinks or melts.
/// Rule: effects never cover the front of a piece. Idle effects stay behind it, above its head or at its feet.
/// </summary>
public class ElementalPieceVisual : MonoBehaviour
{
    private static readonly Dictionary<string, Mesh> upright = new Dictionary<string, Mesh>();

    private PieceMove piece;
    private int element;
    private Transform body;
    private MeshFilter bodyFilter;
    private Material bodyMat, ringMat;
    private Mesh sourceMesh;
    private Transform ring;
    private float height = 1f, footY, scale = 1f;
    private float idleAcc, moveAcc, ringGlow;
    private bool moving, landed, captured;
    private Vector3 from, to, offset, squash = Vector3.one;
    private Quaternion lean = Quaternion.identity;
    private int lastStep;
    private object pool;
    private Tween tween;
    private Rigidbody rb;

    /// <summary>Set while this piece is selected: its ring grows and turns white.</summary>
    public bool Selected { get; set; }

    /// <summary>Set while this king is in check: it trembles inside a pulsing red ring.</summary>
    public bool Threatened { get; set; }

    public bool Ready { get { return body != null; } }

    private ElementalWorld W { get { return ElementalWorld.Instance; } }
    private ElementalParticles FX { get { return W.Particles; } }

    public void Init(PieceMove pm, int elementId)
    {
        piece = pm; element = elementId; rb = GetComponent<Rigidbody>();
        bodyMat = ElementalWorld.BodyMaterial(element, Random.value * 20f);
        MeshFilter mf = GetComponent<MeshFilter>();
        if (bodyMat == null || mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) return; // keep the plain piece
        GameObject o = new GameObject("Body_" + name); o.transform.SetParent(W.transform, false);
        body = o.transform; bodyFilter = o.AddComponent<MeshFilter>();
        o.AddComponent<MeshRenderer>().sharedMaterial = bodyMat;
        RefreshMesh();
        GetComponent<MeshRenderer>().enabled = false;

        ringMat = new Material(Shader.Find("Elemental/Decal"));
        ringMat.SetFloat("_Kind", 6); ringMat.SetFloat("_Seed", Random.value * 6f); ringMat.SetColor("_Color", ElementalStyle.ArmyColor(pm.color));
        ring = W.DecalObject("ArmyRing", ringMat, W.transform); ring.localScale = Vector3.one * .47f;
    }

    /// <summary>Rebuild the body after the piece changes type (promotion).</summary>
    public void RefreshMesh()
    {
        if (bodyFilter == null) return;
        sourceMesh = GetComponent<MeshFilter>().sharedMesh;
        GetComponent<MeshRenderer>().enabled = false;
        // Bake rotation and scale into the mesh, so shaders and squash work in plain upright space. One bake per mesh and facing.
        Mesh baked; string key = sourceMesh.GetInstanceID() + "/" + transform.eulerAngles.ToString("F0") + transform.lossyScale.x.ToString("F2");
        bool plain = !upright.TryGetValue(key, out baked) || baked == null;
        if (plain)
        {
            Vector3[] v = sourceMesh.vertices; int[] t = sourceMesh.triangles; List<Vector3> tri = new List<Vector3>(t.Length);
            // Knights turn partly side-on, or their head cannot be recognised from the front
            Quaternion turn = piece.piece == ChessConstants.KNIGHT ? Quaternion.Euler(0, 52f, 0) : Quaternion.identity;
            Matrix4x4 m = Matrix4x4.TRS(Vector3.zero, turn * transform.rotation, transform.lossyScale);
            foreach (int i in t) tri.Add(m.MultiplyPoint3x4(v[i]));
            baked = ElementalWorld.Flat(tri);
            upright[key] = baked;
        }
        bodyFilter.sharedMesh = baked;
        footY = baked.bounds.min.y; height = baked.bounds.max.y; scale = piece.piece == ChessConstants.PAWN ? .72f : 1f;
    }

    private Vector3 Foot { get { Vector3 p = transform.position; return new Vector3(p.x, W.GroundY, p.z); } }

    void LateUpdate()
    {
        if (body == null || W == null) return;
        body.position = transform.position + offset;
        // squash around the feet, not the pivot
        body.position += Vector3.up * (footY - footY * squash.y);
        body.rotation = lean; body.localScale = squash;
        ring.gameObject.SetActive(!captured && transform.position.y > -50f);
        ring.position = Foot + Vector3.up * .006f;
        ringGlow = Mathf.MoveTowards(ringGlow, Selected ? 1f : 0f, Time.deltaTime * 7f);
        ring.localScale = Vector3.one * (.47f + ringGlow * (.09f + .015f * Mathf.Sin(Time.time * 6f)));
        ringMat.SetColor("_Color", Color.Lerp(ElementalStyle.ArmyColor(piece.color), Color.white, ringGlow * .75f));
        if (Threatened)
        {
            float beat = Mathf.Pow(Mathf.Abs(Mathf.Sin(Time.time * 4.2f)), 3); ring.localScale = Vector3.one * (.5f + .12f * beat); ringMat.SetColor("_Color", new Color(1f, .1f, .05f) * (1f + beat));
            if (!moving) body.position += new Vector3(R(-.012f, .012f), 0, R(-.012f, .012f)) * (.4f + beat);
        }
        if (!captured && transform.position.y > -50f && !(moving && element != ChessConstants.ELEMENT_FIRE)) Idle();
    }

    void OnDestroy()
    {
        if (tween != null) tween.Kill();
        if (counted && W != null) W.MoverStopped();
        if (body != null) Destroy(body.gameObject);
        if (ring != null) Destroy(ring.gameObject);
        if (bodyMat != null) Destroy(bodyMat);
        if (ringMat != null) Destroy(ringMat);
    }

    // ---------- moving ----------

    /// <summary>Travel to a square in this element's own way. The returned tween ends when the piece has settled.</summary>
    public Tween Move(Vector3 destination)
    {
        if (tween != null && tween.IsActive()) tween.Kill();
        from = transform.position; to = new Vector3(destination.x, from.y, destination.z);
        moving = true; landed = false; lastStep = -1; moveAcc = 0;
        // Pieces pass over and through each other on the way, so they must not push one another.
        if (rb != null) { rb.isKinematic = true; rb.detectCollisions = false; }
        // A capture gets a moment of wind-up, in which the victim sees it coming
        float wait = W.ClaimTakedown(element, from, to, WindUp + ElementalStyle.Hit(element)) ? WindUp : 0f, d = ElementalStyle.Duration(element) + wait, t = 0;
        bool sounded = false; W.MoverStarted(); counted = true;
        tween = DOTween.To(() => t, x =>
        {
            t = x;
            if (t < wait) { CoilUp(t / wait); return; }
            if (!sounded) { sounded = true; W.Play(element, to); }
            Step(t - wait);
        }, d, d).SetEase(Ease.Linear).SetTarget(transform).OnKill(Settle);
        return tween;
    }

    private const float WindUp = .35f;
    private bool counted;

    private void CoilUp(float u)
    {
        Along(0); float c = .1f * Mathf.SmoothStep(0, 1, u); squash = new Vector3(1 + c * .6f, 1 - c, 1 + c * .6f); Lean(-9f * u);
        offset = new Vector3(R(-.012f, .012f), 0, R(-.012f, .012f)) * u;
    }

    private void Settle()
    {
        if (counted) { counted = false; if (W != null) W.MoverStopped(); }
        if (!moving) return;
        moving = false; offset = Vector3.zero; squash = Vector3.one; lean = Quaternion.identity;
        if (body != null) body.gameObject.SetActive(true);
        if (pool != null && W != null) W.EndMark(pool);
        pool = null;
        if (rb != null) { rb.isKinematic = false; rb.detectCollisions = true; }
    }

    private int Rate(float perSecond) { moveAcc += perSecond * Time.deltaTime; int n = (int)moveAcc; moveAcc -= n; return n; }
    private static float S(float a, float b, float x) { return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x)); }
    private static float R(float a, float b) { return Random.Range(a, b); }
    private static Color Pick(Color[] c) { return c[Random.Range(0, c.Length)]; }
    private static Vector3 Around(float angle, float r) { return new Vector3(Mathf.Cos(angle) * r, 0, Mathf.Sin(angle) * r); }
    private void Along(float u) { transform.position = Vector3.LerpUnclamped(from, to, u); }

    private void Lean(float degrees)
    {
        Vector3 dir = to - from; dir.y = 0;
        lean = dir.sqrMagnitude < .001f ? Quaternion.identity : Quaternion.AngleAxis(degrees, Vector3.Cross(Vector3.up, dir.normalized));
    }

    private void Step(float t)
    {
        if (W == null) { Along(1); return; }
        float hit = ElementalStyle.Hit(element);
        switch (element)
        {
            case ChessConstants.ELEMENT_FIRE: FireStep(t, hit); break;
            case ChessConstants.ELEMENT_EARTH: EarthStep(t, hit); break;
            case ChessConstants.ELEMENT_LIGHTNING: LightningStep(t, hit); break;
            case ChessConstants.ELEMENT_ICE: IceStep(t, hit); break;
            case ChessConstants.ELEMENT_SHADOW: ShadowStep(t, hit); break;
            default: Along(S(0, .4f, t)); offset.y = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / .4f)) * .5f; break;
        }
        if (!landed && t >= hit) { landed = true; Land(); }
    }

    private void Bounce(float since, float speed, float decay, float size)
    {
        float q = Mathf.Exp(-since * decay) * Mathf.Cos(since * speed) * size;
        squash = new Vector3(1 + q * .7f, 1 - q, 1 + q * .7f);
    }

    private void FireStep(float t, float hit)
    {
        float u = Mathf.InverseLerp(.07f, hit, t), e = Mathf.SmoothStep(0, 1, u) * .7f + u * .3f;
        Along(t < hit ? e : 1); offset.y = .42f * Mathf.Sin(Mathf.PI * u);
        Lean(20f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(u * 1.15f)) - 7f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / .12f)));
        if (t < hit) { float c = .1f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / .09f)); squash = new Vector3(1 + c * .6f, 1 - c, 1 + c * .6f); } else Bounce(t - hit, 38, 16, .14f);
        if (t > .05f && t < hit)
        {
            Vector3 back = -(to - from).normalized;
            for (int i = Rate(230); i > 0; i--)
                FX.Emit(Type.Flame, Foot + back * R(0, .35f) + new Vector3(R(-.18f, .18f), offset.y + R(.05f, height * .9f), R(-.1f, .1f)), back * R(.2f, 1f) + Vector3.up * R(.3f, 1f),
                    Pick(ElementalStyle.Flame), R(.25f, .5f), R(.22f, .45f), .08f, .75f);
        }
    }

    private void EarthStep(float t, float hit)
    {
        Along(S(.2f, hit, t));
        offset.y = t < hit ? (t < .36f ? S(0, .36f, t) * .8f : .8f * (1 - Mathf.Pow(Mathf.InverseLerp(.36f, hit, t), 3))) : 0;
        if (t < .2f) offset.y += .012f * Mathf.Sin(t * 170);
        Lean(t < hit ? 4f * Mathf.Sin(t * 9) : 0);
        if (t < hit) squash = Vector3.one; else Bounce(t - hit, 30, 13, .13f);
        if (t < .4f) for (int i = Rate(60); i > 0; i--)
            FX.Emit(Random.value < .6f ? Type.Smoke : Type.Shard, Foot + new Vector3(R(-.3f, .3f), offset.y + .02f, R(-.3f, .3f)), Vector3.down * R(.2f, 1f), Pick(ElementalStyle.Dust), .6f, R(.05f, .16f), -1, .7f, -3);
    }

    private void IceStep(float t, float hit)
    {
        float u = 1 - Mathf.Pow(1 - Mathf.Clamp01(t / hit), 2.4f), over = t > hit ? Mathf.Sin((t - hit) * 30) * Mathf.Exp(-(t - hit) * 15) * .05f : 0;
        Along(u + over); Lean(-7.5f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / hit)) * (1 - u * .6f));
        int step = Mathf.FloorToInt(u * Mathf.Max(3f, Vector3.Distance(from, to) * 2.6f));
        if (step != lastStep && t < hit) { lastStep = step; W.AddMark(ChessConstants.ELEMENT_ICE, transform.position, .4f, 2.4f); }
        if (t < hit) for (int i = Rate(130); i > 0; i--)
            FX.Emit(Random.value < .7f ? Type.Smoke : Type.Shard, Foot + new Vector3(R(-.36f, .36f), R(.02f, .14f), R(-.3f, .3f)), new Vector3(R(-.5f, .5f), R(.1f, .7f), R(-.3f, .3f)), Pick(ElementalStyle.Mist), R(.4f, .9f), R(.06f, .3f), R(0, .5f), .4f, 0, 1.5f);
    }

    private void LightningStep(float t, float hit)
    {
        if (t < hit)
        {
            float q = t / hit; Along(0); offset = new Vector3(R(-.03f, .03f) * q, 0, R(-.02f, .02f) * q); squash = new Vector3(1 - q * .12f, 1 + q * .1f, 1 - q * .12f);
            for (int i = Rate(70); i > 0; i--)
            {
                Vector3 o = Around(R(0, 6.28f), R(.45f, .8f));
                FX.Emit(Type.Mote, Foot + o + Vector3.up * R(.1f, height), -o * 5, Pick(ElementalStyle.Spark), .17f, .06f);
            }
            return;
        }
        Along(1); offset = Vector3.zero; Bounce(t - hit, 42, 18, .18f);
        if (Random.value < Time.deltaTime * 28) Crawl();
    }

    private void ShadowStep(float t, float hit)
    {
        float down = S(0, .32f, t), rise = S(.6f, .95f, t), s = Mathf.Max(1 - down + rise, .001f);
        Along(S(.26f, .66f, t));
        offset.y = -height * (1 - s) * 1.02f; squash = new Vector3(1 - .28f * (1 - s), 1, 1 - .28f * (1 - s));
        lean = Quaternion.AngleAxis((1 - s) * 185f * (t < .45f ? 1 : -1), Vector3.up);
        body.gameObject.SetActive(s > .02f);
        if (pool == null) pool = W.AddMark(ChessConstants.ELEMENT_SHADOW, transform.position, .1f, 1f, true);
        W.MoveMark(pool, transform.position, .08f + .62f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 1.02f)));
        for (int i = Rate(170 * (1.35f - Mathf.Abs(s * 2 - 1))); i > 0; i--)
        {
            float a = R(0, 6.28f); bool mote = Random.value < .45f;
            FX.Emit(mote ? Type.Mote : Type.Smoke, Foot + Around(a, R(.25f, .48f)) + Vector3.up * R(0, .3f), new Vector3(-Mathf.Sin(a) * 1.6f, R(.6f, 2f), Mathf.Cos(a) * 1.6f), Pick(ElementalStyle.Violet), R(.45f, 1f), mote ? R(.03f, .07f) : R(.2f, .38f), .12f, .55f, 0, 1.1f);
        }
    }

    private void Land()
    {
        Vector3 p = new Vector3(to.x, W.GroundY, to.z);
        switch (element)
        {
            case ChessConstants.ELEMENT_FIRE:
                W.AddMark(element, p, .68f, 2.6f); W.AddShake(.35f); W.Flash(p + Vector3.up * .6f, ElementalStyle.LightColor(element), 3f);
                for (int i = 0; i < 40; i++) FX.Emit(Type.Mote, p + Vector3.up * .1f, Around(R(0, 6.28f), R(1f, 3f)) + Vector3.up * R(1f, 3.2f), new Color(1f, .5f, .16f), R(.4f, .95f), R(.03f, .07f), -1, 1, -6);
                for (int i = 0; i < 18; i++) { float a = i / 18f * 6.28f; FX.Emit(Type.Flame, p + Around(a, .3f) + Vector3.up * .12f, Around(a, 1.3f) + Vector3.up * .7f, Pick(ElementalStyle.Flame), R(.3f, .5f), .38f, .1f, .8f, 0, 3); }
                break;
            case ChessConstants.ELEMENT_EARTH:
                W.AddMark(element, p, .9f, 2.8f); W.AddShake(1f);
                for (int i = 0; i < 40; i++) { float a = i / 40f * 6.28f; FX.Emit(Type.Smoke, p + Around(a, .3f) + Vector3.up * .12f, Around(a, R(1.2f, 2.3f)) + Vector3.up * R(.15f, .7f), Pick(ElementalStyle.Dust), R(.7f, 1.4f), R(.22f, .36f), R(.5f, .85f), .5f, 0, 3); }
                for (int i = 0; i < 20; i++) FX.Emit(Type.Shard, p + Vector3.up * .1f, Around(R(0, 6.28f), R(1f, 2.4f)) + Vector3.up * R(1.5f, 3.4f), Pick(ElementalStyle.Stone), .8f, R(.05f, .12f), -1, 1, -9, 0, R(-12f, 12f));
                for (int i = 0; i < 28; i++) { float a = R(0, 6.28f); FX.Emit(Type.Leaf, p + Around(a, .3f) + Vector3.up * R(.2f, height), Around(a, R(.5f, 1.6f)) + Vector3.up * R(1f, 2.4f), Pick(ElementalStyle.Leaf), R(1.3f, 2.3f), R(.09f, .15f), -1, 1, -1.7f, 1.5f, R(-5f, 5f), 1.2f); }
                break;
            case ChessConstants.ELEMENT_LIGHTNING:
                Vector3 s = new Vector3(from.x, W.GroundY, from.z), mid = Vector3.up * height * .55f;
                W.Strike(s + mid, p + mid, .024f, .17f); W.Strike(s + Vector3.up * .2f, p + Vector3.up * .3f, .016f, .2f, .22f);
                W.Strike(p + new Vector3(R(-.5f, .5f), 4.6f, 0), p + Vector3.up * height, .03f, .15f, .09f);
                W.AddShake(.5f); W.Flash(p + Vector3.up * 1.2f, ElementalStyle.LightColor(element), 7f); W.AddMark(element, p, .72f, 1.1f); W.AddMark(element, s, .5f, .7f);
                for (int i = 0; i < 38; i++) FX.Emit(Type.Mote, p + Vector3.up * R(.1f, .8f), Around(R(0, 6.28f), R(1.5f, 4.5f)) + Vector3.up * R(0, 3f), Pick(ElementalStyle.Spark), R(.2f, .55f), R(.03f, .06f), -1, 1, -7, 1);
                break;
            case ChessConstants.ELEMENT_ICE:
                W.AddMark(element, p, .78f, 2.8f);
                for (int i = 0; i < 24; i++) { float a = R(0, 6.28f); FX.Emit(Type.Shard, p + Around(a, .3f) + Vector3.up * .06f, Around(a, R(.6f, 1.8f)) + Vector3.up * R(.8f, 2.2f), ElementalStyle.Mist[1], R(.4f, .8f), R(.05f, .11f), -1, 1, -5, 0, R(-9f, 9f)); }
                for (int i = 0; i < 16; i++) { float a = i / 16f * 6.28f; FX.Emit(Type.Smoke, p + Around(a, .34f) + Vector3.up * .12f, Around(a, 1f) + Vector3.up * .12f, Color.white, R(.7f, 1.2f), .28f, .7f, .4f, 0, 2.4f); }
                break;
            case ChessConstants.ELEMENT_SHADOW:
                for (int i = 0; i < 34; i++) { float a = i / 34f * 6.28f; FX.Emit(Type.Mote, p + Around(a, .62f) + Vector3.up * .05f, new Vector3(-Mathf.Sin(a) * 2.2f - Mathf.Cos(a), R(1.2f, 2.8f), Mathf.Cos(a) * 2.2f - Mathf.Sin(a)), Pick(ElementalStyle.Violet), R(.6f, 1.1f), R(.045f, .09f), -1, 1, 0, 1); }
                break;
        }
    }

    // ---------- being captured ----------

    /// <summary>Hand the piece over to its takedown: a copy plays the ending for this pairing of elements.</summary>
    public void Shatter(int attackerElement, float hitIn = .5f, float size = 1f)
    {
        if (body == null || captured || W == null) return;
        captured = true;
        W.AddTakedown(ElementalTakedown.Play(W, bodyFilter.sharedMesh, body.position, Foot, height, element, attackerElement, hitIn, size));
        body.gameObject.SetActive(false);
    }

    /// <summary>A resigned king tips over and lies on its square.</summary>
    public void LayDown(float seconds)
    {
        if (body == null || W == null) return;
        float t = 0; moving = true; Vector3 away = Camera.main != null ? Camera.main.transform.right : Vector3.right; away.y = 0; away.Normalize();
        DOTween.To(() => t, x => { t = x; lean = Quaternion.AngleAxis(86f * x * x, Vector3.Cross(Vector3.up, away)); offset = Vector3.up * .2f * x; }, 1f, seconds).SetEase(Ease.InQuad).SetLink(gameObject)
            .OnComplete(() => { if (W == null) return; W.AddShake(.5f); for (int i = 0; i < 18; i++) FX.Emit(Type.Smoke, Foot + away * R(.1f, height), Around(R(0, 6.28f), .8f), Pick(ElementalStyle.Dust), .9f, .2f, .5f, .35f, 0, 2); });
    }

    // ---------- resting ----------

    private void Crawl()
    {
        float a = R(0, 6.28f), b = a + R(1f, 2.4f);
        W.Strike(Foot + Around(a, .34f) + Vector3.up * .03f, Foot + Around(b, .13f) + Vector3.up * R(height * .45f, height), .006f, .075f, .17f, false);
    }

    private void Idle()
    {
        float rate = element == ChessConstants.ELEMENT_FIRE ? 34f : element == ChessConstants.ELEMENT_ICE ? 8f : element == ChessConstants.ELEMENT_EARTH ? 4f : element == ChessConstants.ELEMENT_SHADOW ? 34f : 0f;
        idleAcc += rate * scale * (ElementalWorld.Lite ? .5f : 1f) * Time.deltaTime; int n = (int)idleAcc; idleAcc -= n;
        Camera cam = Camera.main; if (cam == null) return;
        Vector3 back = cam.transform.forward; back.y = 0; back = back.sqrMagnitude < .01f ? cam.transform.up : back.normalized; // away from the viewer
        Vector3 side = Vector3.Cross(Vector3.up, back), p = Foot + Vector3.up * Mathf.Max(0, offset.y);
        for (; n > 0; n--)
            switch (element)
            {
                case ChessConstants.ELEMENT_FIRE:
                {
                    bool top = Random.value < .4f; float a = R(-.1f, 3.24f);
                    Vector3 o = top ? new Vector3(R(-.05f, .05f), height * .96f, 0) + back * .05f : side * Mathf.Cos(a) * .27f * scale + back * (Mathf.Sin(a) * .2f + .1f) + Vector3.up * R(.05f, height * .45f);
                    FX.Emit(Type.Flame, p + o, Vector3.up * R(.55f, 1f) * scale, Pick(ElementalStyle.Flame), R(.4f, .7f), (top ? R(.24f, .34f) : R(.28f, .44f)) * scale, .07f, .6f);
                    break;
                }
                case ChessConstants.ELEMENT_ICE:
                {
                    float a = R(-.35f, 3.5f);
                    FX.Emit(Type.Smoke, p + side * Mathf.Cos(a) * .38f + back * Mathf.Sin(a) * .3f + Vector3.up * R(.03f, .16f), side * R(-.1f, .1f) + back * .04f + Vector3.up * R(.04f, .18f), Color.white, R(1.5f, 2.6f), .24f, R(.45f, .7f), .22f);
                    break;
                }
                case ChessConstants.ELEMENT_EARTH:
                    if (Random.value < .55f) FX.Emit(Type.Leaf, p + side * R(-.5f, .5f) + back * R(.15f, .4f) + Vector3.up * R(height * .8f, height * 1.3f), side * R(-.15f, .15f) + Vector3.down * R(.16f, .34f), Pick(ElementalStyle.Leaf), R(2f, 3.2f), R(.07f, .12f), -1, 1, 0, 0, R(-2.4f, 2.4f), .6f);
                    else FX.Emit(Type.Smoke, p + side * R(-.42f, .42f) + back * R(0, .35f) + Vector3.up * .06f, side * R(-.12f, .12f) + Vector3.up * R(.02f, .1f), Pick(ElementalStyle.Dust), 2f, .2f, .45f, .2f);
                    break;
                case ChessConstants.ELEMENT_SHADOW:
                    if (Random.value < .2f)
                    {
                        float a = R(.1f, 3f);
                        FX.Emit(Type.Smoke, p + side * Mathf.Cos(a) * .3f + back * Mathf.Sin(a) * .28f + Vector3.up * .1f, side * R(-.2f, .2f) + Vector3.up * R(.2f, .5f), new Color(.42f, .12f, .82f), 1.6f, .25f, .55f, .36f);
                    }
                    else
                    {
                        float u = (Time.time * .42f + Random.Range(0, 3) * .333f + R(0, .06f)) % 1f, r = (.5f - .22f * u) * Mathf.Lerp(1, scale, .6f), a = Time.time * 1.9f + u * 5f + Random.Range(0, 3) * 2.09f, depth = Mathf.Sin(a);
                        if (depth < -.25f && u > .2f) break;
                        FX.Emit(Type.Mote, p + side * Mathf.Cos(a) * r + back * depth * r + Vector3.up * (.05f + u * height * 1.12f), Vector3.up * .1f, Pick(ElementalStyle.Violet), .7f, R(.025f, .065f), .01f, .95f);
                    }
                    break;
            }
        if (element == ChessConstants.ELEMENT_LIGHTNING && Random.value < Time.deltaTime * 2.6f) Crawl();
    }
}
