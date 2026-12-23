using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Change = AbilityExample.Change;

/// <summary>
/// Sets up a small situation for each ability on the live board, lets the real rules play it, and records what happened.
/// With write off it compares against Resources/AbilityExamples.json, so a rule change without a new recording is caught.
/// Run through PlaytestCapture: -tour examples [-write 1]
/// </summary>
public static class AbilityExampleRecorder
{
    private const int F = 1, E = 2, L = 3, I = 4, S = 5;
    private const string File_ = "Assets/Resources/AbilityExamples.json";

    // element, piece letter, active, "hero x,y [@origin x,y]", other pieces (a ally, e enemy, #element), effects already there, script
    // Squares are 0-5 in a corner of the board; White moves toward 0. Actor 0 is the hero, the rest follow in order.
    private static readonly (int, char, bool, string, string, string, string)[] Situations =
    {
        (F,'P',false,"2,3","eR2,0","","move 1 2,3"),                                (F,'P',true,"2,5","","","cast 2,2"),
        (F,'R',false,"1,4","","","move 0 4,4"),                                    (F,'R',true,"0,3","eN3,3 eP4,3","","cast 4,3"),
        (F,'N',false,"1,4","eP2,2 eB3,2 eP2,1 eR5,4","","move 0 2,2"),             (F,'N',true,"2,3","","","cast 2,3"),
        (F,'B',false,"0,5","","","move 0 4,1"),                                    (F,'B',true,"2,3","","","cast 2,3"),
        (F,'Q',false,"2,5","aR4,5","f2,3 f4,3","move 0 2,3;try 1 4,3"),             (F,'Q',true,"0,5","eP3,1 eN4,2","","cast 3,2"),
        (F,'K',false,"2,4","","","move 0 2,3"),                                    (F,'K',true,"0,5","eN4,1 eP2,2 eR5,5","f3,2 f3,3","cast 0,5"),
        (E,'P',false,"2,3","aP3,3 eQ2,0","","try 2 2,3"),                          (E,'P',true,"2,4","","","cast 2,3"),
        (E,'R',false,"5,5 @2,2","eQ5,1","","try 1 5,5"),                           (E,'R',true,"0,3","","","cast 3,3"),
        (E,'N',false,"1,4","eR3,1 eP5,5","","move 0 2,2"),                         (E,'N',true,"2,3","eP2,1 eR4,3 eB3,2 eN5,0","","cast 2,3"),
        (E,'B',false,"2,3","eR2,0","","move 1 2,3"),                               (E,'B',true,"0,5","eN3,2","","cast 3,2"),
        (E,'Q',false,"4,5","aP2,4#2","","cast 1 2,3"),                             (E,'Q',true,"0,5","","","cast 5,0"),
        (E,'K',false,"2,4","eR5,0","","move 1 2,0;turn"),                       (E,'K',true,"2,3","","","cast 2,3"),
        (L,'P',false,"2,4","","","options 0;move 0 2,2"),                          (L,'P',true,"1,4","eP2,2 eN3,1 eB4,2","","cast 1,3"),
        (L,'R',false,"1,5","aP1,3 eN1,1","","options 0;move 0 1,1"),               (L,'R',true,"1,5","eP1,3","","cast 1,1"),
        (L,'N',false,"1,5","","","options 0;move 0 3,3"),                          (L,'N',true,"1,4","eR2,3","","cast 3,3"),
        (L,'B',false,"0,5","eP4,2 eN3,1","","move 0 3,2"),                         (L,'B',true,"0,5","aR4,1","","cast 4,1"),
        (L,'Q',false,"2,4","","","options 0;move 0 3,2"),                          (L,'Q',true,"1,3 @0,0","eP1,2 eN2,3 eB0,4","","cast 1,3"),
        (L,'K',false,"2,4","eR2,0","","options 0;move 0 4,3"),                     (L,'K',true,"2,3","","","cast 2,3"),
        (I,'P',false,"2,3","eP3,2 eR4,2 eN3,1","","move 0 3,2"),                   (I,'P',true,"2,4","eN3,2","","cast 3,2"),
        (I,'R',false,"1,4","","","move 0 4,4"),                                    (I,'R',true,"0,3","eN3,3","","cast 2,3"),
        (I,'N',false,"1,4","eR3,1 eP5,5","","move 0 2,2"),                         (I,'N',true,"1,4","","","cast 2,2"),
        (I,'B',false,"0,5","","","move 0 4,1"),                                    (I,'B',true,"0,5","eN3,2 eP4,2 eP3,1","","cast 3,2"),
        (I,'Q',false,"3,3","aR1,3 eP2,1#4","","trycast 2 1,3;trycast 2 3,3"),      (I,'Q',true,"0,5","eN4,1 eP4,3","","cast 3,2"),
        (I,'K',false,"2,4","eR2,0","","turn"),                                     (I,'K',true,"2,3","","","cast 2,3"),
        (S,'P',false,"2,4","","","move 0 2,3"),                                    (S,'P',true,"2,4","eN2,2","","cast 2,2"),
        (S,'R',false,"2,3","eP2,2 eN3,2 eR5,3","","turn"),                         (S,'R',true,"0,4","eP2,2","","cast 3,1"),
        (S,'N',false,"1,4","eP2,2","","move 0 2,2"),                               (S,'N',true,"2,4","","","cast 3,2"),
        (S,'B',false,"0,5","","","move 0 3,2"),                                    (S,'B',true,"0,5","aR3,2 aN2,3 aP5,4","","cast 2,2"),
        (S,'Q',false,"2,3","","","turn"),                                          (S,'Q',true,"0,4","eP3,2 eN4,1","","cast 3,1"),
        (S,'K',false,"2,3","","","turn"),                                          (S,'K',true,"1,5","aR3,3","","cast 3,3"),
    };

    private static GameMaster gm;
    private static AbilityExample now;
    private static readonly List<PieceMove> cast = new List<PieceMove>();
    private static Vector2Int origin;
    private static readonly List<(bool, int, int, string)> men = new List<(bool, int, int, string)>();
    private static Dictionary<Vector2Int, (int, int)> effects;

    public static IEnumerator Run(GameMaster master, bool write, Action<bool, string> expect)
    {
        gm = master; AbilityExampleSet set = new AbilityExampleSet();
        gm.isSetupComplete = false; gm.currentGameState = GameState.Draw; // the match itself stands still
        List<PieceMove> all = new List<PieceMove>(UnityEngine.Object.FindObjectsByType<PieceMove>(FindObjectsSortMode.InstanceID));
        foreach (PieceMove p in all) { Rigidbody rb = p.GetComponent<Rigidbody>(); rb.isKinematic = true; rb.detectCollisions = false; UnityEngine.Object.DestroyImmediate(p.GetComponent<ElementalPieceVisual>()); }
        Time.timeScale = 3f;
        foreach (var s in Situations)
        {
            string name = AbilityInfo.GetElementName(s.Item1) + " " + PieceIndexHelper.GetPieceTypeName(Kind(s.Item2)) + (s.Item3 ? " active" : " passive");
            SetUp(all, s);
            yield return .05f;
            foreach (string line in s.Item7.Split(';'))
            {
                string[] w = line.Split(' '); int who = w.Length > 2 ? int.Parse(w[1]) : 0; Vector2Int at = w.Length > 1 && w[w.Length - 1].Contains(",") ? Point(w[w.Length - 1]) : Vector2Int.zero;
                if (w[0] == "options") who = int.Parse(w[1]);
                AbilityExample.Step step = new AbilityExample.Step(); now.steps.Add(step); string problem = Act(w[0], who, at, step);
                if (problem != null) { expect(false, name + ": " + problem); break; }
                for (float t = 0; t < .7f || gm.BoardBusy; t += .02f) { Record(step); yield return .02f; }
                Record(step);
            }
            bool shows = now.steps.Exists(x => x.changes.Exists(c => c.kind != "option" && c.kind != "target"));
            if (!shows) expect(false, name + ": nothing happened"); set.examples.Add(now);
        }
        Time.timeScale = 1f;
        string json = JsonUtility.ToJson(set, false).Replace("{\"element\"", "\n{\"element\"");
        if (write) { File.WriteAllText(File_, json); expect(true, "recorded " + set.examples.Count + " examples"); }
        else expect(File.Exists(File_) && File.ReadAllText(File_).Replace("\r", "") == json, "all " + set.examples.Count + " ability examples still match the rules");
    }

    private static int Kind(char c) { return " PRNBQK".IndexOf(c); }
    private static Vector2Int Point(string s) { string[] a = s.Split(','); return new Vector2Int(int.Parse(a[0]), int.Parse(a[1])); }
    private static Square Sq(Vector2Int local) { Vector2Int b = local + origin; return gm.boardRows[b.y].transform.GetChild(b.x).GetComponent<Square>(); }

    private static void SetUp(List<PieceMove> all, (int, char, bool, string, string, string, string) s)
    {
        foreach (SquareEffect f in gm.squareEffectManager.GetAllEffects()) gm.squareEffectManager.RemoveEffect(f);
        gm.squareEffectManager.stoneWallBonusHP = 0; gm.boardState = new BoardState(); gm.enPassantTarget = null; gm.currentMove = ChessConstants.WHITE; gm.selectedPiece = null;
        for (int y = 0; y < 8; y++) for (int x = 0; x < 8; x++) { Square q = gm.boardRows[y].transform.GetChild(x).GetComponent<Square>(); q.taken = false; q.piece = null; }
        foreach (PieceMove p in all) { DG.Tweening.ShortcutExtensions.DOKill(p.transform); ElementalPiece ep = p.GetComponent<ElementalPiece>(); if (ep != null) UnityEngine.Object.DestroyImmediate(ep); p.elementalPiece = null; p.transform.position = new Vector3(0, -60, 0); }

        string[] h = s.Item4.Split('@'); origin = h.Length > 1 ? Point(h[1]) : new Vector2Int(1, 1);
        now = new AbilityExample { element = s.Item1, piece = Kind(s.Item2), active = s.Item3 }; cast.Clear(); men.Clear();
        List<PieceMove> free = new List<PieceMove>(all);
        Put(free, now.piece, ChessConstants.WHITE, s.Item1, Point(h[0]));
        foreach (string a in s.Item5.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
        {
            string[] e = a.Substring(2).Split('#');
            Put(free, Kind(a[1]), a[0] == 'a' ? ChessConstants.WHITE : ChessConstants.BLACK, e.Length > 1 ? int.Parse(e[1]) : 0, Point(e[0]));
        }
        foreach (string f in s.Item6.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
        {
            Vector2Int p = Point(f.Substring(1)); gm.squareEffectManager.CreateEffect(p.x + origin.x, p.y + origin.y, SquareEffectType.Fire, 9, ChessConstants.WHITE);
            now.before.Add(new Change { kind = "effect", x = p.x, y = p.y, value = (int)SquareEffectType.Fire, extra = 1 });
        }
        gm.boardState.RecalculateAttacks();
        foreach (PieceMove p in cast) if (p.elementalPiece.passive != null) p.elementalPiece.passive.ModifyMoveGeneration(new List<Square>(), p, gm.boardState); // some passives learn their piece here
        effects = Effects(); foreach (PieceMove p in cast) men.Add(Look(p));
    }

    private static void Put(List<PieceMove> free, int type, int color, int element, Vector2Int at)
    {
        PieceMove p = free.Find(q => q.piece == type && q.color == color); free.Remove(p); Square sq = Sq(at);
        p.transform.position = new Vector3(sq.transform.position.x, .5f, sq.transform.position.z); p.curx = p.lastx = sq.x; p.cury = p.lasty = sq.y; p.curSquare = sq; p.last = sq.gameObject; p.firstMove = false;
        sq.taken = true; sq.piece = p; gm.boardState.SetPieceAt(sq.x, sq.y, p);
        ElementalPiece ep = p.gameObject.AddComponent<ElementalPiece>(); bool plain = element == 0;
        ep.Init(element, plain ? null : AbilityFactory.CreatePassive(element, type), plain ? null : AbilityFactory.CreateActive(element, type), plain ? 0 : AbilityFactory.GetCooldown(element, type));
        if (element == F && type == ChessConstants.QUEEN) ep.AddImmunity(SquareEffectType.Fire);                                                   // as DeckBasedSetup does
        if (element == E && type == ChessConstants.QUEEN) gm.squareEffectManager.stoneWallBonusHP = AbilityBalanceConfig.Instance != null ? AbilityBalanceConfig.Instance.earth.queenPassive.bonusHP : 1;
        cast.Add(p); now.actors.Add(new AbilityExample.Actor { piece = type, color = color, element = element, x = at.x, y = at.y });
    }

    private static string Who(int i)
    {
        AbilityExample.Actor a = now.actors[i]; string n = PieceIndexHelper.GetPieceTypeName(a.piece).ToLower();
        return a.color == ChessConstants.BLACK ? "Enemy " + n : a.element > 0 ? AbilityInfo.GetElementName(a.element) + " " + n : "Your " + n;
    }

    private static bool CanGo(PieceMove p, Square to) { p.createPieceMoves(p.piece); return p.moves.Exists(m => m.x == to.x && m.y == to.y); }

    /// <summary>Do one thing the way the game does it. Returns what went wrong, or null.</summary>
    private static string Act(string what, int who, Vector2Int at, AbilityExample.Step step)
    {
        PieceMove p = cast[who]; Square to = what == "options" || what == "turn" ? null : Sq(at);
        switch (what)
        {
            case "move":
                if (!CanGo(p, to)) return "move to " + at + " is not legal";
                KnightMoveData jump = LightningKnightPassive.GetMoveData(p, to.x, to.y); PieceMove victim = gm.boardState.GetPieceAt(to.x, to.y);
                step.label = Who(who) + (victim != null ? " takes" : " moves");
                if (victim != null && !gm.TryCapture(p, victim)) return "capture was refused";
                if (p.elementalPiece.elementId == L && jump != null && jump.IsDoubleJump) gm.multiStepController.ExecuteSteps(MultiStepMoveController.CreateDoubleMove(p, jump.IntermediateSquare, to), false, null);
                else p.movePiece(to.x, to.y, to);
                return null;
            case "try":
                step.label = "Blocked"; if (CanGo(p, to)) return "expected to be refused at " + at;
                step.label = gm.boardState.GetPieceAt(to.x, to.y) != null ? "Can't be taken" : "Your " + PieceIndexHelper.GetPieceTypeName(p.piece).ToLower() + " can't enter";
                step.changes.Add(new Change { kind = "refuse", actor = who, x = at.x, y = at.y }); return null;
            case "cast":
            case "trycast":
                IActiveAbility a = p.elementalPiece.active; if (!a.GetTargetSquares(p, gm.boardState).Contains(to)) return "can't target " + at;
                step.label = what == "cast" ? AbilityInfo.GetActiveName(p.elementalPiece.elementId, p.piece) : "Enemy " + AbilityInfo.GetActiveName(p.elementalPiece.elementId, p.piece);
                step.changes.Add(new Change { kind = "target", x = at.x, y = at.y }); int n = step.changes.Count;
                if (!a.Execute(p, to, gm.boardState, gm.squareEffectManager)) return "ability refused";
                Record(step); if (what == "trycast" && step.changes.Count == n) { step.label = "No effect on the " + Who(0); step.changes.Add(new Change { kind = "refuse", actor = who, x = at.x, y = at.y }); }
                return null;
            case "turn":
                step.label = "Your next turn begins"; foreach (PieceMove q in cast) if (q.elementalPiece.passive != null) q.elementalPiece.passive.OnTurnStart(ChessConstants.WHITE); return null;
            case "options":
                step.label = "Where this passive lets it go"; IPassiveAbility keep = p.elementalPiece.passive; p.elementalPiece.passive = null; p.createPieceMoves(p.piece);
                HashSet<Square> plain = new HashSet<Square>(p.moves); p.elementalPiece.passive = keep; p.createPieceMoves(p.piece); int extra = 0;
                foreach (Square m in p.moves) if (!plain.Contains(m)) { extra++; Vector2Int o = new Vector2Int(m.x, m.y) - origin; if (o.x >= 0 && o.y >= 0 && o.x < 6 && o.y < 6) step.changes.Add(new Change { kind = "option", x = o.x, y = o.y }); }
                return extra == 0 ? "the passive adds no moves" : null;
        }
        return "unknown step " + what;
    }

    private static (bool, int, int, string) Look(PieceMove p)
    {
        List<string> st = new List<string>(); foreach (StatusEffectType t in Enum.GetValues(typeof(StatusEffectType))) if (p.elementalPiece.HasStatusEffect(t)) st.Add(((int)t).ToString());
        return (gm.boardState.GetPieceAt(p.curx, p.cury) == p, p.curx - origin.x, p.cury - origin.y, string.Join(",", st));
    }

    private static Dictionary<Vector2Int, (int, int)> Effects()
    {
        Dictionary<Vector2Int, (int, int)> d = new Dictionary<Vector2Int, (int, int)>();
        for (int y = 0; y < 8; y++) for (int x = 0; x < 8; x++) { SquareEffect e = gm.squareEffectManager.GetEffectAt(x, y); if (e != null) d[new Vector2Int(x, y) - origin] = ((int)e.effectType, e.hitPoints); }
        return d;
    }

    /// <summary>Note everything that changed since the last look.</summary>
    private static void Record(AbilityExample.Step step)
    {
        for (int i = 0; i < cast.Count; i++)
        {
            var was = men[i]; var isNow = Look(cast[i]);
            if (was.Item1 && !isNow.Item1) step.changes.Add(new Change { kind = "take", actor = i, x = was.Item2, y = was.Item3 });
            else if (isNow.Item1 && (was.Item2 != isNow.Item2 || was.Item3 != isNow.Item3)) step.changes.Add(new Change { kind = "move", actor = i, x = isNow.Item2, y = isNow.Item3 });
            if (isNow.Item1) foreach (string t in isNow.Item4.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)) if (!("," + was.Item4 + ",").Contains("," + t + ",")) step.changes.Add(new Change { kind = "status", actor = i, x = isNow.Item2, y = isNow.Item3, value = int.Parse(t) });
            men[i] = isNow;
        }
        var fx = Effects();
        foreach (var k in fx) if (!effects.ContainsKey(k.Key) || effects[k.Key] != k.Value) step.changes.Add(new Change { kind = "effect", x = k.Key.x, y = k.Key.y, value = k.Value.Item1, extra = k.Value.Item2 });
        foreach (var k in effects) if (!fx.ContainsKey(k.Key)) step.changes.Add(new Change { kind = "clear", x = k.Key.x, y = k.Key.y });
        effects = fx;
    }
}
