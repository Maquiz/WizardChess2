using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Check, checkmate and resignation. Check: horns, a red pulse, and lines of threat from every attacker to a trembling king.
/// Checkmate: the light dies down, the camera closes in, and the attacker's element brings the king down.
/// </summary>
public class KingDrama : MonoBehaviour, IHudPart
{
    /// <summary>True once any ending has played, so the result screen can open.</summary>
    public bool Finished { get; private set; }

    private static readonly Color Threat = new Color(1f, .13f, .08f);
    private GameMaster gm;
    private GameState seen = GameState.Playing;
    private int seenTurn = -1;
    private Image vignette;
    private Text banner;
    private ElementalPieceVisual threatened;

    void Start()
    {
        gm = GetComponent<GameMaster>(); BuildHud();
    }

    public void BuildHud()
    {
        vignette = UIKit.Fill(UIKit.Hud.transform, "DangerFlash").gameObject.AddComponent<Image>(); vignette.sprite = UIKit.Vignette; vignette.raycastTarget = false; vignette.color = Color.clear; vignette.transform.SetAsFirstSibling();
        banner = UIKit.Label(UIKit.HudRoot, "BigWord", "", UIKit.Portrait ? 118 : UIKit.Compact ? 120 : 150, UIKit.Gold, TextAnchor.MiddleCenter, false, true); UIKit.Stretch(banner, 40); banner.rectTransform.anchorMin = new Vector2(0, .56f);
        Outline o = banner.gameObject.AddComponent<Outline>(); o.effectColor = new Color(.5f, .02f, .02f, .8f); o.effectDistance = new Vector2(3, -3); banner.gameObject.SetActive(false);
    }

    void Update()
    {
        if (gm == null || !gm.isSetupComplete || ElementalWorld.Instance == null || Finished) return;
        GameState now = gm.currentGameState;
        if (now == seen && gm.turnNumber == seenTurn) return;
        bool check = now == GameState.WhiteInCheck || now == GameState.BlackInCheck;
        if ((check || gm.IsGameOver) && gm.BoardBusy) return;   // let the move land first
        bool fresh = now != seen || gm.turnNumber != seenTurn; seen = now; seenTurn = gm.turnNumber;
        Calm();
        if (!fresh) return;
        if (check) StartCoroutine(Check(now == GameState.WhiteInCheck ? ChessConstants.WHITE : ChessConstants.BLACK));
        else if (now == GameState.WhiteWins || now == GameState.BlackWins)
        {
            int loser = now == GameState.WhiteWins ? ChessConstants.BLACK : ChessConstants.WHITE;
            StartCoroutine(gm.endedByResignation ? Resign(loser) : Checkmate(loser));
        }
        else if (gm.IsGameOver) Finished = true;
    }

    private void Calm() { if (threatened != null) threatened.Threatened = false; threatened = null; }

    private PieceMove King(int color) { return color == ChessConstants.WHITE ? gm.boardState.whiteKing : gm.boardState.blackKing; }
    private static ElementalPieceVisual Look(PieceMove p) { return p != null ? p.GetComponent<ElementalPieceVisual>() : null; }
    private static Vector3 Heart(PieceMove p) { return new Vector3(p.transform.position.x, ElementalWorld.Instance.GroundY + .55f, p.transform.position.z); }

    private IEnumerator Check(int color)
    {
        ElementalWorld w = ElementalWorld.Instance; PieceMove king = King(color); if (king == null) yield break;
        threatened = Look(king); if (threatened != null) threatened.Threatened = true;
        List<PieceMove> from = Attackers(king);
        w.PlayClip("check", Heart(king), .85f); Word("Check", 1.05f, false);
        for (int beat = 0; beat < 2; beat++)
        {
            w.AddShake(.3f + .25f * beat); w.AddRing(king.transform.position, Threat, 1.5f + beat * .5f, .8f);
            vignette.color = new Color(.85f, .03f, .02f, .5f + .25f * beat); vignette.DOFade(0, .8f).SetLink(gameObject);
            foreach (PieceMove p in from) for (int i = 0; i < 2; i++) w.Strike(Heart(p), Heart(king), .016f, .2f, .05f, false, Threat);
            yield return new WaitForSeconds(.24f);
        }
    }

    private IEnumerator Checkmate(int loser)
    {
        ElementalWorld w = ElementalWorld.Instance; PieceMove king = King(loser); if (king == null) { Finished = true; yield break; }
        List<PieceMove> from = Attackers(king); PieceMove killer = from.Count > 0 ? from[0] : null;
        int element = killer != null && killer.elementalPiece != null ? killer.elementalPiece.elementId : ChessConstants.ELEMENT_FIRE;
        ElementalPieceVisual look = Look(king); threatened = look; if (look != null) look.Threatened = true;
        foreach (string n in new[] { "GameLogPanel", "FloatingLogToggle" }) { Transform t = UIKit.HudRoot.Find(n); if (t != null) t.gameObject.SetActive(false); } // a clear stage
        const float blow = 1.1f;                         // the sound rises for this long, then strikes
        w.PlayClip("checkmate", Heart(king), 1f); w.Dim(.3f, .8f);
        Transform cam = Camera.main.transform; Vector3 camAt = cam.position; Quaternion camRot = cam.rotation; bool angled = !Camera.main.orthographic;
        if (angled)
        {
            Vector3 goal = Vector3.Lerp(camAt, Heart(king), .52f); cam.DOKill();
            cam.DOMove(goal, blow).SetEase(Ease.InOutSine).SetLink(cam.gameObject); cam.DORotateQuaternion(Quaternion.LookRotation(Heart(king) - goal), blow).SetEase(Ease.InOutSine).SetLink(cam.gameObject);
        }
        vignette.color = Color.clear; vignette.DOColor(new Color(.35f, 0, .02f, .7f), blow).SetLink(gameObject);
        if (look != null) look.Shatter(element, blow, 1.5f);
        for (float t = 0; t < blow; t += Time.deltaTime)
        {
            if (Random.value < Time.deltaTime * (6 + 26 * t)) foreach (PieceMove p in from) w.Strike(Heart(p), Heart(king), .012f, .09f, .07f, false, ElementalStyle.UIColor(element));
            if (Random.value < Time.deltaTime * 60) { float a = Random.value * 6.28f; Vector3 o = new Vector3(Mathf.Cos(a), .1f, Mathf.Sin(a)) * 1.6f; w.Particles.Emit(ElementalParticle.Mote, Heart(king) + o, -o * 2f, ElementalStyle.UIColor(element), .5f, .07f, .02f); }
            yield return null;
        }
        w.AddShake(1.8f); w.AddRing(king.transform.position.y > -50 ? king.transform.position : Heart(king), ElementalStyle.UIColor(element), 3.6f, 1.2f); Word("Checkmate", 2.4f, true);
        yield return new WaitForSeconds(.5f);
        // The winning army answers
        int winner = loser == ChessConstants.WHITE ? ChessConstants.BLACK : ChessConstants.WHITE;
        foreach (PieceMove p in gm.boardState.GetAllPieces(winner))
        {
            ElementalPieceVisual v = Look(p); if (v != null) v.Selected = true;
            for (int i = 0; i < 7; i++) w.Particles.Emit(ElementalParticle.Mote, Heart(p), new Vector3(Random.Range(-.5f, .5f), Random.Range(1.4f, 3f), Random.Range(-.5f, .5f)), ElementalStyle.ArmyColor(winner), Random.Range(.8f, 1.5f), .07f, .01f, 1, -1.4f);
        }
        yield return new WaitForSeconds(1f);
        if (angled) { cam.DOMove(camAt, .9f).SetEase(Ease.InOutSine).SetLink(cam.gameObject); cam.DORotateQuaternion(camRot, .9f).SetEase(Ease.InOutSine).SetLink(cam.gameObject); }
        w.Dim(.75f, .9f); vignette.DOFade(0, .9f).SetLink(gameObject);
        yield return new WaitForSeconds(.9f);
        Finished = true;
    }

    private IEnumerator Resign(int loser)
    {
        PieceMove king = King(loser); ElementalPieceVisual look = Look(king);
        if (look != null) { ElementalWorld.Instance.PlayClip("king_fall", Heart(king), .8f); look.LayDown(.42f); }
        yield return new WaitForSeconds(1.1f);
        Finished = true;
    }

    private void Word(string text, float hold, bool big)
    {
        banner.text = text; banner.gameObject.SetActive(true); banner.color = big ? UIKit.Gold : UIKit.Bad; Transform t = banner.transform; t.DOKill(); banner.DOKill();
        t.localScale = Vector3.one * (big ? 2.4f : 1.7f); t.DOScale(big ? 1.1f : .8f, big ? .28f : .16f).SetEase(Ease.InQuad).SetLink(gameObject);
        banner.DOFade(0, .35f).SetDelay(hold).SetLink(gameObject).OnComplete(() => banner.gameObject.SetActive(false));
    }

    /// <summary>Enemy pieces giving check, by plain chess movement. Falls back to the nearest enemy for ability-made checks.</summary>
    private List<PieceMove> Attackers(PieceMove king)
    {
        List<PieceMove> r = new List<PieceMove>(); PieceMove near = null; float best = 1e9f;
        foreach (PieceMove p in gm.boardState.GetAllPieces(king.color == ChessConstants.WHITE ? ChessConstants.BLACK : ChessConstants.WHITE))
        {
            int dx = king.curx - p.curx, dy = king.cury - p.cury, ax = Mathf.Abs(dx), ay = Mathf.Abs(dy); bool hits = false;
            if (ax + ay < best) { best = ax + ay; near = p; }
            if (p.piece == ChessConstants.KNIGHT) hits = ax * ay == 2;
            else if (p.piece == ChessConstants.PAWN) hits = ax == 1 && dy == (p.color == ChessConstants.WHITE ? -1 : 1);
            else if ((ax == ay && p.piece != ChessConstants.ROOK) || ((ax == 0 || ay == 0) && p.piece != ChessConstants.BISHOP))
            {
                hits = p.piece != ChessConstants.KING; int sx = System.Math.Sign(dx), sy = System.Math.Sign(dy);
                for (int x = p.curx + sx, y = p.cury + sy; hits && (x != king.curx || y != king.cury); x += sx, y += sy) if (!gm.boardState.IsSquareEmpty(x, y)) hits = false;
            }
            if (hits) r.Add(p);
        }
        if (r.Count == 0 && near != null) r.Add(near);
        return r;
    }
}
