using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Change = AbilityExample.Change;

/// <summary>Plays an AbilityExample on a small board, again and again: who moves, what is taken, and what is left on the squares.</summary>
public class AbilityExampleView : MonoBehaviour
{
    private const int N = AbilityExampleSet.Size;
    private static readonly Color Dark = new Color(.115f, .09f, .19f), Light = new Color(.235f, .2f, .34f);
    private static readonly Color Enemy = new Color(.36f, .33f, .46f);

    private class Man { public RectTransform rt; public Image icon, ring; public Text tag; public CanvasGroup fade; public List<int> states = new List<int>(); }
    private class Tile { public Image wash, icon, frame; public Text hp; }

    private AbilityExample example;
    private RectTransform board;
    private float cell;
    private Tile[,] tiles;
    private readonly List<Man> men = new List<Man>();
    private Text label;

    /// <summary>Create the board, side units wide, with a line of text under it.</summary>
    public static AbilityExampleView Create(Transform parent, float side)
    {
        RectTransform r = UIKit.Item(parent, "Example", side + 36, side); r.sizeDelta = new Vector2(side, side + 36);
        AbilityExampleView v = r.gameObject.AddComponent<AbilityExampleView>(); v.cell = side / N;
        v.board = UIKit.Rect(r, "Board", new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(.5f, 1), Vector2.zero, new Vector2(side, side));
        v.label = UIKit.Label(r, "Label", "", 23, UIKit.Muted, TextAnchor.MiddleCenter); v.label.horizontalOverflow = HorizontalWrapMode.Overflow;
        RectTransform l = v.label.rectTransform; l.anchorMin = Vector2.zero; l.anchorMax = new Vector2(1, 0); l.pivot = new Vector2(.5f, 0); l.sizeDelta = new Vector2(0, 32); l.anchoredPosition = Vector2.zero;
        v.BuildTiles(); return v;
    }

    public void Show(AbilityExample e)
    {
        StopAllCoroutines(); example = e; gameObject.SetActive(e != null);
        if (e != null && isActiveAndEnabled) StartCoroutine(Loop());
    }

    void OnEnable() { if (example != null) { StopAllCoroutines(); StartCoroutine(Loop()); } }

    // ---------- drawing ----------

    private Vector2 At(int x, int y) { return new Vector2((x + .5f) * cell, -(y + .5f) * cell); }

    private Image Pic(string n, Transform parent, Vector2 pos, float size, Sprite s, Color c)
    {
        RectTransform r = UIKit.Rect(parent, n, new Vector2(0, 1), new Vector2(0, 1), new Vector2(.5f, .5f), pos, new Vector2(size, size));
        Image i = r.gameObject.AddComponent<Image>(); i.sprite = s; i.color = c; i.raycastTarget = false; i.preserveAspect = s != null; return i;
    }

    private void BuildTiles()
    {
        tiles = new Tile[N, N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                Tile t = new Tile(); tiles[x, y] = t;
                Pic("Square", board, At(x, y), cell - 1, null, (x + y) % 2 == 0 ? Light : Dark);
                t.wash = Pic("Wash", board, At(x, y), cell - 1, null, Color.clear);
                t.icon = Pic("Mark", board, At(x, y), cell * .6f, null, Color.white); t.icon.enabled = false;
                t.frame = UIKit.Edge(UIKit.Rect(board, "Frame", new Vector2(0, 1), new Vector2(0, 1), new Vector2(.5f, .5f), At(x, y), Vector2.one * (cell - 3)), Color.clear);
                t.hp = UIKit.Label(board, "Hp", "", 19, UIKit.Ink, TextAnchor.LowerRight, true); RectTransform r = t.hp.rectTransform; r.anchorMin = r.anchorMax = new Vector2(0, 1); r.sizeDelta = Vector2.one * (cell - 6); r.anchoredPosition = At(x, y);
            }
    }

    private void Reset()
    {
        foreach (Man m in men) Destroy(m.rt.gameObject);
        men.Clear();
        foreach (Tile t in tiles) { t.wash.color = Color.clear; t.icon.enabled = false; t.frame.color = Color.clear; t.hp.text = ""; }
        foreach (Change c in example.before) Apply(c);
        foreach (AbilityExample.Actor a in example.actors)
        {
            Man m = new Man(); bool mine = a.color == ChessConstants.WHITE;
            m.rt = UIKit.Rect(board, "Man", new Vector2(0, 1), new Vector2(0, 1), new Vector2(.5f, .5f), At(a.x, a.y), Vector2.one * cell); m.fade = m.rt.gameObject.AddComponent<CanvasGroup>();
            m.ring = Pic("Ring", m.rt, new Vector2(cell * .5f, -cell * .82f), cell * .72f, UIKit.Disc, mine ? ElementalStyle.WhiteArmy : ElementalStyle.BlackArmy); m.ring.preserveAspect = false; m.ring.rectTransform.sizeDelta = new Vector2(cell * .74f, cell * .26f);
            Color tone = a.element > 0 ? ElementalStyle.UIColor(a.element) : mine ? new Color(.93f, .88f, .78f) : Enemy;
            if (!mine && a.element > 0) tone *= new Color(.55f, .55f, .55f, 1); // enemies are the dark pieces, whatever their element
            m.icon = Pic("Icon", m.rt, new Vector2(cell * .5f, -cell * .48f), cell * .9f, UIKit.PieceIcon(a.piece), Color.Lerp(Color.white, tone, mine ? .78f : .95f));
            m.tag = UIKit.Label(m.rt, "Tag", "", 17, UIKit.Ink, TextAnchor.UpperCenter, true); m.tag.horizontalOverflow = HorizontalWrapMode.Overflow; UIKit.Stretch(m.tag); Outline o = m.tag.gameObject.AddComponent<Outline>(); o.effectColor = new Color(.03f, .01f, .06f, 1); o.effectDistance = new Vector2(1.6f, -1.6f);
            men.Add(m);
        }
        label.text = "";
    }

    private static int ElementOf(SquareEffectType t)
    {
        return t == SquareEffectType.Fire ? 1 : t == SquareEffectType.StoneWall ? 2 : t == SquareEffectType.LightningField ? 3 : t == SquareEffectType.Ice ? 4 : 5;
    }

    private static bool Inside(Change c) { return c.x >= 0 && c.y >= 0 && c.x < N && c.y < N; }

    private void Apply(Change c)
    {
        Tile t = Inside(c) ? tiles[c.x, c.y] : null; Man m = c.actor >= 0 && c.actor < men.Count ? men[c.actor] : null;
        switch (c.kind)
        {
            case "effect":
                if (t == null) break;
                SquareEffectType type = (SquareEffectType)c.value; Color col = ElementalStyle.UIColor(ElementOf(type)); bool wall = type == SquareEffectType.StoneWall;
                t.wash.color = wall ? new Color(.42f, .38f, .29f, 1) : new Color(col.r, col.g, col.b, .42f);
                t.icon.sprite = UIKit.ElementIcon(ElementOf(type)); t.icon.enabled = true; t.icon.color = wall ? new Color(.2f, .17f, .12f, .9f) : new Color(col.r, col.g, col.b, .85f); t.hp.text = wall && c.extra > 1 ? c.extra + " HP" : "";
                break;
            case "clear": if (t != null) { t.wash.color = Color.clear; t.icon.enabled = false; t.hp.text = ""; } break;
            case "option": if (t != null) t.frame.color = ElementalStyle.WhiteArmy; break;
            case "target": if (t != null) t.frame.color = UIKit.FireEdge; break;
            case "status":
                if (m == null) break;
                StatusEffectType s = (StatusEffectType)c.value; Color sc; ColorUtility.TryParseHtmlString("#" + AbilityInfo.GetStatusEffectColor(s), out sc);
                m.tag.text = AbilityInfo.GetStatusEffectName(s); m.tag.color = sc; m.icon.color = Color.Lerp(m.icon.color, sc, .55f); if (s == StatusEffectType.Veiled) m.fade.alpha = .55f; break;
        }
    }

    // ---------- playing ----------

    private IEnumerator Loop()
    {
        while (true)
        {
            Reset(); yield return new WaitForSecondsRealtime(.9f);
            foreach (AbilityExample.Step s in example.steps)
            {
                label.text = s.label;
                bool aimed = s.changes.Exists(c => c.kind == "option" || c.kind == "target");
                if (aimed) { foreach (Change c in s.changes) if (c.kind == "option" || c.kind == "target") Apply(c); yield return new WaitForSecondsRealtime(.75f); }
                foreach (Change c in s.changes)
                    if (c.kind == "move") { men[c.actor].rt.SetAsLastSibling(); yield return Slide(men[c.actor], At(c.x, c.y), .38f); Take(s, c); }
                    else if (c.kind == "refuse") yield return Bounce(men[c.actor], At(c.x, c.y));
                foreach (Change c in s.changes) if (c.kind == "take") StartCoroutine(Vanish(men[c.actor]));
                foreach (Change c in s.changes) if (c.kind == "effect" || c.kind == "clear" || c.kind == "status") { Apply(c); if (c.kind != "status") yield return new WaitForSecondsRealtime(.06f); }
                yield return new WaitForSecondsRealtime(1.05f);
                foreach (Tile t in tiles) t.frame.color = Color.clear;
            }
            yield return new WaitForSecondsRealtime(1f);
        }
    }

    // A piece standing where another arrives goes at that moment, so chains read one capture at a time
    private void Take(AbilityExample.Step s, Change move)
    {
        foreach (Change c in s.changes) if (c.kind == "take" && c.x == move.x && c.y == move.y) StartCoroutine(Vanish(men[c.actor]));
    }

    private IEnumerator Slide(Man m, Vector2 to, float seconds)
    {
        Vector2 from = m.rt.anchoredPosition;
        for (float t = 0; t < 1; t += Time.unscaledDeltaTime / seconds) { m.rt.anchoredPosition = Vector2.Lerp(from, to, Mathf.SmoothStep(0, 1, t)); m.icon.rectTransform.localScale = Vector3.one * (1 + .14f * Mathf.Sin(t * Mathf.PI)); yield return null; }
        m.rt.anchoredPosition = to; m.icon.rectTransform.localScale = Vector3.one;
    }

    private IEnumerator Bounce(Man m, Vector2 to)
    {
        Vector2 home = m.rt.anchoredPosition, near = Vector2.MoveTowards(to, home, cell * .8f); m.rt.SetAsLastSibling();
        yield return Slide(m, near, .3f);
        Image shield = Pic("Shield", board, to, cell * 1.05f, UIKit.Disc, new Color(.6f, 1f, .7f, .5f));
        for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .45f) { shield.rectTransform.localScale = Vector3.one * (1 + t * .45f); shield.color = new Color(.6f, 1f, .7f, .55f * (1 - t)); yield return null; }
        Destroy(shield.gameObject); yield return Slide(m, home, .3f);
    }

    private IEnumerator Vanish(Man m)
    {
        if (m.fade.alpha < .05f) yield break;
        for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .3f) { if (m.rt == null) yield break; m.fade.alpha = 1 - t; m.icon.rectTransform.localScale = Vector3.one * (1 + t * .5f); yield return null; }
        if (m.rt != null) m.fade.alpha = 0;
    }
}
