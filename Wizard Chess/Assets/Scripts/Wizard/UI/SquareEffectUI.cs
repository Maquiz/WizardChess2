using UnityEngine;

/// <summary>
/// Shows an active square effect: tints the square and adds that element's particles on top.
/// Attached to each Square at match start.
/// </summary>
public class SquareEffectUI : MonoBehaviour
{
    private static readonly int Glow = Shader.PropertyToID("_Glow");

    private Square square;
    private Renderer squareRenderer;
    private SquareEffectType shown = SquareEffectType.None;
    private float pending;
    private GameObject wall;

    void Start()
    {
        square = GetComponent<Square>();
        squareRenderer = GetComponent<Renderer>();
    }

    void Update()
    {
        if (square == null || squareRenderer == null || ElementalWorld.Instance == null) return;
        SquareEffectType now = square.activeEffect != null ? square.activeEffect.effectType : SquareEffectType.None;
        if (now != shown)
        {
            shown = now;
            Color c = now == SquareEffectType.None ? Color.clear : ElementalStyle.UIColor(ElementOf(now));
            c.a = now == SquareEffectType.None ? 0f : .4f;
            squareRenderer.material.SetColor(Glow, c);
            if (wall != null) Destroy(wall);
            if (now == SquareEffectType.StoneWall)
                wall = ElementalWorld.Instance.BuildWall(new Vector3(transform.position.x, ElementalWorld.Instance.GroundY, transform.position.z));
        }
        if (now != SquareEffectType.None) Animate(now);
    }

    private static int ElementOf(SquareEffectType type)
    {
        switch (type)
        {
            case SquareEffectType.Fire: return ChessConstants.ELEMENT_FIRE;
            case SquareEffectType.StoneWall: return ChessConstants.ELEMENT_EARTH;
            case SquareEffectType.LightningField: return ChessConstants.ELEMENT_LIGHTNING;
            case SquareEffectType.Ice: return ChessConstants.ELEMENT_ICE;
            case SquareEffectType.ShadowVeil:
            case SquareEffectType.ShadowDecoy: return ChessConstants.ELEMENT_SHADOW;
            default: return ChessConstants.ELEMENT_NONE;
        }
    }

    private void Animate(SquareEffectType type)
    {
        ElementalWorld w = ElementalWorld.Instance;
        pending += Time.deltaTime * (type == SquareEffectType.Fire ? 60f : type == SquareEffectType.LightningField ? 3f : 9f);
        for (; pending >= 1f; pending -= 1f)
        {
            Vector3 p = new Vector3(transform.position.x + Random.Range(-.38f, .38f), w.GroundY + .05f, transform.position.z + Random.Range(-.38f, .38f));
            switch (type)
            {
                case SquareEffectType.Fire:
                    w.Particles.Emit(ElementalParticle.Flame, p + Vector3.up * .1f, Vector3.up * Random.Range(.5f, 1.1f), ElementalStyle.Flame[Random.Range(0, 3)], Random.Range(.4f, .7f), Random.Range(.3f, .48f), .08f, .75f);
                    break;
                case SquareEffectType.StoneWall:
                    w.Particles.Emit(ElementalParticle.Smoke, p, Vector3.up * .12f, ElementalStyle.Dust[Random.Range(0, 3)], 1.6f, .2f, .5f, .3f);
                    break;
                case SquareEffectType.LightningField:
                    w.Strike(p, p + new Vector3(Random.Range(-.4f, .4f), Random.Range(.1f, .45f), Random.Range(-.4f, .4f)), .007f, .09f, .2f, false);
                    break;
                case SquareEffectType.Ice:
                    w.Particles.Emit(ElementalParticle.Smoke, p, Vector3.up * .1f, Color.white, 1.8f, .22f, .6f, .25f);
                    break;
                default:
                    w.Particles.Emit(ElementalParticle.Mote, p, Vector3.up * Random.Range(.2f, .6f), ElementalStyle.Violet[Random.Range(0, 3)], 1f, Random.Range(.03f, .07f), .01f);
                    break;
            }
        }
    }
}
