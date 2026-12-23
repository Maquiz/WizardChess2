using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Plays the real scenes from the command line and saves screenshots, so visual changes can be checked without opening the editor.
/// Unity.exe -batchmode -projectPath ... -executeMethod PlaytestCapture.Run -captureDir DIR [-captureSize 1600x900] [-whiteElement 1] [-blackElement 4] [-mobile 1] [-tour match|hud|menu|castle|soak|takedowns|mate|shapes|examples]
/// Exits 0 on success, 1 when any exception was logged. Never saves a scene.
/// </summary>
public static class PlaytestCapture
{
    private const string Key = "PlaytestCapture.active";
    private static IEnumerator script;
    private static int errors;
    private static double wakeAt, deadline;
    private static string dir;
    private static int width = 1600, height = 900;

    public static void Run()
    {
        SessionState.SetBool(Key, true);
        EditorSceneManager.OpenScene(Arg("-tour", "match") == "menu" ? "Assets/Scenes/MainMenu.unity" : "Assets/Scenes/Board.unity");
        EditorApplication.EnterPlaymode();
    }

    /// <summary>One-time project setting: glow and lighting need linear colour.</summary>
    public static void UseLinearColor()
    {
        PlayerSettings.colorSpace = ColorSpace.Linear;
        AssetDatabase.SaveAssets();
        Debug.Log("[Playtest] COLOR " + PlayerSettings.colorSpace);
    }

    /// <summary>Build a Windows player into -captureDir. Add -release 1 for a player without debug support.</summary>
    public static void BuildPlayer()
    {
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = Arg("-boardFirst", "0") == "1" ? new[] { "Assets/Scenes/Board.unity", "Assets/Scenes/MainMenu.unity" } : new[] { "Assets/Scenes/MainMenu.unity", "Assets/Scenes/Board.unity" }, target = BuildTarget.StandaloneWindows64, targetGroup = BuildTargetGroup.Standalone, locationPathName = Path.Combine(Arg("-captureDir", "Temp/build"), "WizardChess.exe"), options = Arg("-release", "0") == "1" ? BuildOptions.None : BuildOptions.Development });
        Debug.Log("[Playtest] BUILD " + r.summary.result + " errors=" + r.summary.totalErrors + " size=" + r.summary.totalSize / 1048576 + "MB");
    }

    [InitializeOnLoadMethod]
    private static void Hook()
    {
        if (!SessionState.GetBool(Key, false)) return;
        EditorApplication.playModeStateChanged += s =>
        {
            if (s == PlayModeStateChange.EnteredPlayMode) Begin();
        };
        // Runs before the first scene Start, so the match uses the requested armies.
        if (EditorApplication.isPlayingOrWillChangePlaymode) Configure();
    }

    private static string Arg(string name, string fallback)
    {
        string[] a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, name);
        return i >= 0 && i + 1 < a.Length ? a[i + 1] : fallback;
    }

    private static void Configure()
    {
        int white = int.Parse(Arg("-whiteElement", "1")), black = int.Parse(Arg("-blackElement", "4"));
        DraftData d = new DraftData();
        for (int i = 0; i < 16; i++)
        {
            // 9 = every element in turn, to see all five together
            d.SetElement(ChessConstants.WHITE, i, white == 9 ? i % 5 + 1 : white);
            d.SetElement(ChessConstants.BLACK, i, black == 9 ? (i + 2) % 5 + 1 : black);
        }
        string[] wh = Arg("-captureSize", "1600x900").Split('x'); UIKit.ScreenOverride = new Vector2(int.Parse(wh[0]), int.Parse(wh[1]));
        PlatformDetector.SetMobileInEditor(Arg("-mobile", "0") == "1");
        if (Arg("-tour", "match") == "menu") return;
        MatchConfig.draftData = d;
        if (Arg("-tour", "match") == "soak") { MatchConfig.isAIMatch = true; MatchConfig.aiDifficulty = 2; MatchConfig.aiColor = ChessConstants.BLACK; }
        MatchConfig.useDeckSystem = true;
    }

    private static string Decks { get { return Path.Combine(Application.persistentDataPath, "decks.json"); } }
    private static byte[] decksBefore;

    private static void Begin()
    {
        decksBefore = File.Exists(Decks) ? File.ReadAllBytes(Decks) : null;
        dir = Arg("-captureDir", "Temp/capture");
        string[] wh = Arg("-captureSize", "1600x900").Split('x');
        width = int.Parse(wh[0]); height = int.Parse(wh[1]);
        Directory.CreateDirectory(dir);
        Application.logMessageReceived += (m, st, t) =>
        {
            if (t != LogType.Exception && t != LogType.Error) return;
            errors++;
            Debug.Log("[Playtest] PROBLEM " + m + "\n" + st);
        };
        deadline = EditorApplication.timeSinceStartup + 200;
        string tour = Arg("-tour", "match");
        script = tour == "menu" ? MenuTour() : tour == "hud" ? HudTour() : tour == "castle" ? CastleTour() : tour == "soak" ? SoakTour() : tour == "takedowns" ? TakedownTour() : tour == "mate" ? MateTour() : tour == "shapes" ? ShapesTour() : tour == "examples" ? ExamplesTour() : Script();
        EditorApplication.update += Tick;
    }

    private static void Tick()
    {
        if (EditorApplication.timeSinceStartup > deadline) { Debug.Log("[Playtest] TIMEOUT"); errors++; Finish(); return; }
        if (Time.timeAsDouble < wakeAt) return;
        try
        {
            if (!script.MoveNext()) { Finish(); return; }
            wakeAt = Time.timeAsDouble + (script.Current is float f ? f : 0f);
        }
        catch (Exception e) { errors++; Debug.Log("[Playtest] EXCEPTION " + e); Finish(); }
    }

    private static void Finish()
    {
        EditorApplication.update -= Tick;
        // The tour saves a deck; put the player's own file back exactly as it was
        if (decksBefore != null) File.WriteAllBytes(Decks, decksBefore); else if (File.Exists(Decks)) File.Delete(Decks);
        SessionState.SetBool(Key, false);
        Debug.Log("[Playtest] FINISHED errors=" + errors);
        EditorApplication.Exit(errors == 0 ? 0 : 1);
    }

    // ---------- tours ----------

    private static UnityEngine.UI.Button Find(string name)
    {
        foreach (UnityEngine.UI.Button b in UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None))
            if (b.name == name && b.isActiveAndEnabled) return b;
        return null;
    }

    private static void Click(string name)
    {
        UnityEngine.UI.Button b = Find(name);
        if (b == null) { errors++; Debug.Log("[Playtest] MISSING BUTTON " + name); return; }
        if (!b.interactable) { errors++; Debug.Log("[Playtest] DISABLED BUTTON " + name); return; }
        b.onClick.Invoke();
    }

    private static void Expect(bool ok, string what) { if (!ok) errors++; Debug.Log("[Playtest] " + (ok ? "OK " : "WRONG ") + what); }

    private static bool Shows(string text)
    {
        foreach (UnityEngine.UI.Text t in UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Text>(FindObjectsSortMode.None))
            if (t.isActiveAndEnabled && t.text.Contains(text)) return true;
        return false;
    }

    private static IEnumerator MenuTour()
    {
        yield return .5f; Shot("m1_title");
        Click("PlaymatchButton"); yield return .3f;
        Expect(!Find("StartMatch").interactable, "start is locked until both decks are picked");
        Click("Deck_8"); yield return .1f; Expect(Shows("is empty"), "empty deck slot explains itself");
        Click("Deck_0"); Click("Deck_1"); yield return .1f; Expect(Find("StartMatch").interactable, "start unlocks with two decks");
        Click("White"); Click("Deck_2"); yield return .1f; Shot("m2_play"); Click("BackButton"); yield return .2f;
        Click("PlayvsAIButton"); yield return .2f; Click("Hard"); Click("Deck_0"); yield return .1f; Shot("m3_ai"); Click("BackButton"); yield return .2f;
        Click("ManagedecksButton"); yield return .3f; Click("Piece_14"); Click("Element_4"); Click("Piece_10"); Click("Element_5"); yield return .1f; Shot("m4_decks");
        Click("SaveButton"); yield return .1f; Expect(Shows("Saved"), "saving a deck confirms it"); Click("Examine"); yield return .2f; Shot("m5_examine");
        Click("BackButton"); yield return .1f; Expect(Find("SaveButton") != null, "details returns to the deck editor"); Click("BackButton"); yield return .2f;
        Click("ExaminepiecesButton"); yield return .2f; Click("Tab_6"); yield return .2f; Shot("m6_effects"); Click("BackButton"); yield return .2f;
        // Watch examples play, not only their starting position
        Click("ExaminepiecesButton"); yield return .1f;
        foreach (string s in new[] { "1Rook", "1Knight", "2King", "3Pawn", "4Rook", "5King", "5Rook" })
        {
            Click("Tab_" + s[0]); foreach (UnityEngine.UI.Button b in UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None)) if (b.isActiveAndEnabled && b.GetComponentInChildren<UnityEngine.UI.Text>() != null && b.GetComponentInChildren<UnityEngine.UI.Text>().text == s.Substring(1)) { b.onClick.Invoke(); break; }
            yield return 1.5f; Shot("x_" + s + "_a"); yield return 1.6f; Shot("x_" + s + "_b");
        }
        Click("BackButton"); yield return .2f;
        Click("HowtoplayButton"); yield return .2f; Shot("m7_howto"); Click("BackButton"); yield return .2f;
        Click("SettingsButton"); yield return .2f; Shot("m8_settings"); Click("BackButton"); yield return .2f;
        Expect(Find("PlaymatchButton") != null, "back on the title");
        Click("PlayonlineButton"); yield return 1f; Shot("m9_online"); Click("BackButton"); yield return .3f;
    }

    private static IEnumerator HudTour()
    {
        GameMaster gm = UnityEngine.Object.FindFirstObjectByType<GameMaster>();
        while (!gm.isSetupComplete) yield return .1f;
        yield return .6f;
        yield return Play(gm, 4, 6, 4, 4, "x"); pending.Clear();
        GameLogUI.LogPieceMove(0, ChessConstants.WHITE, gm.boardState.GetPieceAt(4, 4), 4, 4);
        yield return Play(gm, 5, 1, 5, 2, "x"); pending.Clear();
        GameLogUI.LogPieceMove(1, ChessConstants.BLACK, gm.boardState.GetPieceAt(5, 2), 5, 2);
        PieceMove q = gm.boardState.GetPieceAt(3, 7); if (q.piece != ChessConstants.QUEEN) q = gm.boardState.GetPieceAt(4, 7);
        gm.selectPiece(q.transform, q); q.showMovesHelper(); yield return .3f; Shot("h1_selected");
        Expect(Find("CastButton") != null, "cast button shows for the selected piece");
        Click("CastButton"); yield return .2f; Shot("h2_casting"); Expect(gm.abilityExecutor.isInAbilityMode, "Cast enters targeting"); Click("CastButton"); yield return .1f; Expect(!gm.abilityExecutor.isInAbilityMode, "Cancel leaves targeting");
        q.hideMovesHelper(); gm.deSelectPiece();
        gm.currentGameState = GameState.WhiteInCheck; TurnBannerUI.Notice("That knight is frozen and can't move"); yield return .2f; Shot("h3_notice"); gm.currentGameState = GameState.Playing;
        Click("PauseMenuButton"); yield return .2f; Shot("h4_pause"); Click("SettingsButton"); yield return .2f; Shot("h5_settings"); Click("BackButton"); yield return .1f;
        Click("ResignButton"); yield return .2f; Shot("h6_resign"); Click("Resign"); yield return 1.6f; Shot("h7_result");
        Expect(Shows("Black wins") && Shows("White resigned") && !Shows("Checkmate"), "resigning names the resignation, not a checkmate");
        UnityEngine.UI.Button a = Find("RematchButton"), b = Find("MainMenuButton");
        Rect ra = Bounds(a), rb = Bounds(b); Expect(!ra.Overlaps(rb), "result buttons do not overlap");
        Click("RematchButton"); yield return .5f; gm = UnityEngine.Object.FindFirstObjectByType<GameMaster>();
        float t0 = Time.time; while (!gm.isSetupComplete && Time.time < t0 + 10) yield return .1f;
        Expect(gm.isSetupComplete && !gm.IsGameOver && gm.currentMove == ChessConstants.WHITE, "rematch deals a fresh board");
    }

    /// <summary>All 25 takedowns at once: columns are the attacker (fire, earth, lightning, ice, shadow), rows the victim from the front.</summary>
    private static IEnumerator TakedownTour()
    {
        GameMaster gm = UnityEngine.Object.FindFirstObjectByType<GameMaster>();
        while (!gm.isSetupComplete) yield return .1f;
        yield return .5f; ElementalWorld w = ElementalWorld.Instance;
        MeshFilter model = null; foreach (MeshFilter m in w.GetComponentsInChildren<MeshFilter>()) if (m.name.StartsWith("Body_") && m.name.ToLower().Contains("queen")) model = m;
        if (model == null) foreach (MeshFilter m in w.GetComponentsInChildren<MeshFilter>()) if (m.name.StartsWith("Body_")) model = m;
        foreach (PieceMove p in UnityEngine.Object.FindObjectsByType<PieceMove>(FindObjectsSortMode.None)) p.gameObject.SetActive(false);
        foreach (MeshRenderer m in w.GetComponentsInChildren<MeshRenderer>()) if (m.name.StartsWith("Body_") || m.name == "ArmyRing") m.enabled = false;
        float h = model.sharedMesh.bounds.max.y; Mesh mesh = model.sharedMesh; float lift = -mesh.bounds.min.y;
        for (int a = 1; a <= 5; a++) for (int v = 1; v <= 5; v++)
        {
            Vector3 at = new Vector3(8.0f - a * 1.5f, w.GroundY, 7.9f - v * 1.42f);
            ElementalTakedown.Play(w, mesh, at + Vector3.up * lift, at, h, v, a, .8f);
        }
        float[] when = { .7f, .16f, .2f, .3f, .45f };
        for (int i = 0; i < when.Length; i++) { yield return when[i]; Shot("t" + (i + 1)); }
        yield return 1.5f; Expect(UnityEngine.Object.FindObjectsByType<ElementalTakedown>(FindObjectsSortMode.None).Length == 0, "every takedown cleans up after itself");
    }

    private static readonly (string, int, int, bool)[] Shapes = {
        ("phone_tall", 1080, 2400, true), ("phone_short", 1080, 1920, true), ("tablet_tall", 1536, 2048, true), ("tablet_wide", 2048, 1536, true),
        ("phone_wide", 2400, 1080, true), ("desktop", 1920, 1080, false), ("ultrawide", 2560, 1080, false), ("superwide", 3840, 1080, false) };

    private static void Become((string, int, int, bool) s) { width = s.Item2; height = s.Item3; UIKit.ScreenOverride = new Vector2(width, height); if (PlatformDetector.IsMobile != s.Item4) PlatformDetector.SetMobileInEditor(s.Item4); }

    /// <summary>Every main screen on eight screen shapes, including turning the device in the middle of a match.</summary>
    private static IEnumerator ShapesTour()
    {
        GameMaster gm = UnityEngine.Object.FindFirstObjectByType<GameMaster>();
        while (!gm.isSetupComplete) yield return .1f;
        yield return Play(gm, 4, 6, 4, 4, "x"); pending.Clear(); yield return Play(gm, 5, 1, 5, 2, "x"); pending.Clear();
        GameLogUI.LogPieceMove(0, ChessConstants.WHITE, gm.boardState.GetPieceAt(4, 4), 4, 4);
        foreach (var s in Shapes)
        {
            Become(s); gm.GetComponent<HudLayout>().Rebuild(); yield return .25f;
            PieceMove q = gm.boardState.GetPieceAt(4, 7); gm.selectPiece(q.transform, q); q.showMovesHelper(); yield return .3f;
            Expect(Find("CastButton") != null && Find("PauseMenuButton") != null, s.Item1 + " has its match controls"); BoardVisible(s.Item1); Shot("b_" + s.Item1);
            q.hideMovesHelper(); gm.deSelectPiece();
            Click("PauseMenuButton"); yield return .1f; Shot("p_" + s.Item1); Click("ResumeButton"); yield return .1f;
        }
        MatchConfig.Clear();
        foreach (var s in Shapes)
        {
            Become(s); UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu"); yield return .5f; Shot("m1_" + s.Item1);
            Click("PlaymatchButton"); yield return .15f; Click("Deck_0"); Click("Deck_1"); yield return .1f; Shot("m2_" + s.Item1); Reachable("StartMatch", s.Item1); Click("BackButton"); yield return .1f;
            Click("ManagedecksButton"); yield return .15f; Shot("m3_" + s.Item1); Click("BackButton"); yield return .1f;
            Click("ExaminepiecesButton"); yield return .15f; Shot("m4_" + s.Item1); Click("BackButton"); yield return .1f;
            Click("SettingsButton"); yield return .1f; Shot("m5_" + s.Item1); Click("BackButton"); yield return .1f;
        }
    }

    /// <summary>The main button of a page must be visible without scrolling.</summary>
    private static void Reachable(string button, string shape)
    {
        UnityEngine.UI.Button b = Find(button); Vector3[] c = new Vector3[4], v = new Vector3[4]; ((RectTransform)b.transform).GetWorldCorners(c);
        ((RectTransform)b.GetComponentInParent<UnityEngine.UI.ScrollRect>().viewport).GetWorldCorners(v); Expect(c[0].y >= v[0].y - 2, shape + " shows " + button + " without scrolling");
    }

    /// <summary>The whole board must be in view and clear of the panels.</summary>
    private static void BoardVisible(string shape)
    {
        Camera c = Camera.main; float keep = c.aspect; c.aspect = (float)width / height; bool ok = true;
        for (int i = 0; i < 4; i++) { Vector3 v = c.WorldToViewportPoint(new Vector3((i & 1) == 0 ? -.5f : 7.5f, .5f, (i & 2) == 0 ? -.5f : 7.5f)); if (v.x < 0 || v.x > 1 || v.y < 0 || v.y > 1 || v.z < 0) ok = false; }
        c.aspect = keep; c.ResetAspect(); Expect(ok, shape + " shows the whole board");
    }

    /// <summary>Scholar's mate, so check, capture and checkmate all come from real moves.</summary>
    private static IEnumerator MateTour()
    {
        GameMaster gm = UnityEngine.Object.FindFirstObjectByType<GameMaster>();
        while (!gm.isSetupComplete) yield return .1f;
        yield return .5f;
        // e4 e5, Bc4 Nc6, Qh5 Nf6, Qxf7 mate (king on column 3, queen on 4)
        int[,] m = { { 3, 6, 3, 4 }, { 3, 1, 3, 3 }, { 2, 7, 5, 4 }, { 6, 0, 5, 2 }, { 4, 7, 0, 3 }, { 1, 0, 2, 2 } };
        for (int i = 0; i < m.GetLength(0); i++) { yield return Play(gm, m[i, 0], m[i, 1], m[i, 2], m[i, 3], "x"); pending.Clear(); }
        yield return Play(gm, 0, 3, 2, 1, "x") - 1.55f; pending.Clear();
        Expect(gm.currentGameState == GameState.WhiteWins, "queen takes and mates");
        float[] when = { .3f, .5f, 1.15f, .35f, .35f, .5f, .8f }; for (int i = 0; i < when.Length; i++) { yield return when[i]; Shot("k" + (i + 1)); }
        yield return 2f; Shot("k8"); Expect(Shows("White wins") && Shows("Checkmate in"), "result screen follows the checkmate");
        Click("RematchButton"); yield return .5f; gm = UnityEngine.Object.FindFirstObjectByType<GameMaster>(); while (!gm.isSetupComplete) yield return .1f;
        yield return .4f;
        int[,] c = { { 3, 6, 3, 4 }, { 2, 1, 2, 3 } }; for (int i = 0; i < 2; i++) { yield return Play(gm, c[i, 0], c[i, 1], c[i, 2], c[i, 3], "x"); pending.Clear(); }
        yield return Play(gm, 4, 7, 0, 3, "x") - .75f; pending.Clear();
        Expect(gm.currentGameState == GameState.BlackInCheck, "queen gives check"); Shot("k9_check"); yield return .3f; Shot("k9_check2");
    }

    /// <summary>Record the ability examples shown in the menu, or check that the stored ones still match the rules.</summary>
    private static IEnumerator ExamplesTour()
    {
        GameMaster gm = UnityEngine.Object.FindFirstObjectByType<GameMaster>();
        while (!gm.isSetupComplete) yield return .1f;
        yield return .3f;
        IEnumerator run = AbilityExampleRecorder.Run(gm, Arg("-write", "0") == "1", Expect);
        while (run.MoveNext()) yield return run.Current;
    }

    private static IEnumerator CastleTour()
    {
        GameMaster gm = UnityEngine.Object.FindFirstObjectByType<GameMaster>();
        while (!gm.isSetupComplete) yield return .1f;
        yield return .5f;
        int[,] m = { { 3, 6, 3, 5 }, { 7, 1, 7, 2 }, { 2, 7, 3, 6 }, { 7, 2, 7, 3 }, { 1, 7, 0, 5 }, { 7, 3, 7, 4 } };
        for (int i = 0; i < m.GetLength(0); i++) { yield return Play(gm, m[i, 0], m[i, 1], m[i, 2], m[i, 3], "x"); pending.Clear(); }
        yield return Play(gm, 3, 7, 1, 7, "c1_castle");
        PieceMove king = gm.boardState.GetPieceAt(1, 7), rook = gm.boardState.GetPieceAt(2, 7);
        Expect(king != null && king.piece == ChessConstants.KING && rook != null && rook.piece == ChessConstants.ROOK, "castling puts king and rook side by side");
        Expect(rook != null && Mathf.Abs(rook.transform.position.x - 2) < .05f && Mathf.Abs(king.transform.position.x - 1) < .05f, "both pieces stand where the board says");
    }

    /// <summary>A long match: random legal moves for White, the hard AI for Black, checking that pieces and board always agree.</summary>
    private static IEnumerator SoakTour()
    {
        GameMaster gm = UnityEngine.Object.FindFirstObjectByType<GameMaster>();
        while (!gm.isSetupComplete) yield return .1f;
        Time.timeScale = 4f; UnityEngine.Random.InitState(int.Parse(Arg("-seed", "5")));
        int moves = 0, casts = 0; float quiet = Time.time;
        for (; moves < 90 && !gm.IsGameOver && EditorApplication.timeSinceStartup < deadline - 15;)
        {
            if (gm.currentMove != ChessConstants.WHITE) { if (Time.time - quiet > 40) { Expect(false, "AI answers within 40 s"); break; } yield return .1f; continue; }
            while (gm.BoardBusy) yield return .1f;
            yield return .4f; quiet = Time.time;
            Agree(gm, moves);
            List<(PieceMove, Square)> all = new List<(PieceMove, Square)>();
            foreach (PieceMove p in gm.boardState.GetAllPieces(ChessConstants.WHITE))
            {
                if (p.elementalPiece != null && p.elementalPiece.CannotMove()) continue;
                p.createPieceMoves(p.piece); foreach (Square q in p.moves) all.Add((p, q));
            }
            if (all.Count == 0) break;
            (PieceMove a, Square to) = all[UnityEngine.Random.Range(0, all.Count)];
            gm.selectPiece(a.transform, a);
            // Cast instead of moving now and then
            if (moves % 3 == 2 && a.elementalPiece != null)
            {
                gm.HandleAbilityActivation();
                if (gm.abilityExecutor.isInAbilityMode)
                {
                    Square hit = a.elementalPiece.active.GetTargetSquares(a, gm.boardState)[0];
                    if (gm.abilityExecutor.TryExecuteOnSquare(hit.x, hit.y)) { casts++; moves++; gm.deSelectPiece(); gm.EndTurn(); continue; }
                    gm.abilityExecutor.ExitAbilityMode();
                }
            }
            PieceMove v = gm.boardState.GetPieceAt(to.x, to.y);
            if (v != null && !gm.TryCapture(a, v)) { gm.deSelectPiece(); moves++; continue; }
            a.movePiece(to.x, to.y, to); gm.deSelectPiece(); gm.EndTurn(); moves++;
        }
        yield return 3f; Agree(gm, moves); Shot("s1_end");
        Expect(moves > 8, "soak played " + moves + " white moves with " + casts + " casts, ended as " + gm.currentGameState);
    }

    private static void Agree(GameMaster gm, int move)
    {
        foreach (int c in new[] { ChessConstants.WHITE, ChessConstants.BLACK })
            foreach (PieceMove p in gm.boardState.GetAllPieces(c))
            {
                Vector3 at = p.transform.position;
                if (gm.boardState.GetPieceAt(p.curx, p.cury) != p || Mathf.Abs(at.x - p.curx) > .1f || Mathf.Abs(at.z - p.cury) > .1f || at.y < -.2f || at.y > 1.4f)
                    Expect(false, "move " + move + ": " + p.printPieceName() + " drawn at " + at + ", board says " + p.curx + "," + p.cury);
            }
    }

    private static Rect Bounds(Component c) { Vector3[] v = new Vector3[4]; ((RectTransform)c.transform).GetWorldCorners(v); return Rect.MinMaxRect(v[0].x, v[0].y, v[2].x, v[2].y); }

    private static IEnumerator Script()
    {
        GameMaster gm = UnityEngine.Object.FindFirstObjectByType<GameMaster>();
        while (!gm.isSetupComplete) yield return 0.1f;
        yield return 1.5f;
        foreach (Camera c in Camera.allCameras)
            Debug.Log("[Playtest] CAM " + c.name + " tag=" + c.tag + " rect=" + c.rect + " depth=" + c.depth + " pos=" + c.transform.position + " rot=" + c.transform.eulerAngles + " mask=" + c.cullingMask + " ortho=" + c.orthographic + " hdr=" + c.allowHDR + " clear=" + c.clearFlags);
        foreach (CameraMove v in UnityEngine.Object.FindObjectsByType<CameraMove>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Debug.Log("[Playtest] CAM mover on " + v.name + " active=" + v.isActiveAndEnabled + " enabled=" + v.enabled + " C=" + v.C + " top=" + CameraMove.IsTopView);
        foreach (Canvas c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            Debug.Log("[Playtest] CANVAS " + c.name + " mode=" + c.renderMode + " cam=" + c.worldCamera + " kids=" + c.transform.childCount);
        foreach (Light l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            Debug.Log("[Playtest] LIGHT " + l.name + " " + l.type + " " + l.intensity + " " + l.color + " mode=" + l.lightmapBakeType);
        PieceMove q = gm.boardState.GetAllPieces(ChessConstants.WHITE).Find(p => p.piece == ChessConstants.KNIGHT);
        Rigidbody rb = q.GetComponent<Rigidbody>();
        Debug.Log("[Playtest] PIECE pos=" + q.transform.position + " rot=" + q.transform.eulerAngles + " scale=" + q.transform.lossyScale + " bounds=" + q.GetComponent<Renderer>().bounds + " rb=" + (rb ? "kin=" + rb.isKinematic + " grav=" + rb.useGravity + " cons=" + rb.constraints : "none") + " cols=" + string.Join(",", Array.ConvertAll(q.GetComponents<Collider>(), c => c.GetType().Name + (c.isTrigger ? "T" : ""))));
        foreach (int col in new[] { ChessConstants.WHITE, ChessConstants.BLACK })
            Debug.Log("[Playtest] PIECE row " + col + ": " + string.Join(" ", gm.boardState.GetAllPieces(col).FindAll(p => p.piece != ChessConstants.PAWN).ConvertAll(p => PieceIndexHelper.GetPieceTypeName(p.piece) + p.curx + "," + p.cury)));
        Square sq = q.getSquare(0, 0);
        Debug.Log("[Playtest] SQUARE pos=" + sq.transform.position + " bounds=" + sq.GetComponent<Renderer>().bounds + " mat=" + sq.GetComponent<Renderer>().sharedMaterial.name + " space=" + PlayerSettings.colorSpace + " screen=" + Screen.width + "x" + Screen.height);
        Shot("01_start");
        yield return Play(gm, 6, 7, 5, 5, "02_knight");
        yield return Play(gm, 4, 1, 4, 3, "03_pawn");
        yield return Play(gm, 5, 5, 4, 3, "04_capture");
        yield return Play(gm, 1, 0, 2, 2, "05_reply");
        PieceMove q2 = gm.boardState.GetPieceAt(3, 6);
        gm.selectPiece(q2.transform, q2); q2.showMovesHelper();
        yield return .1f;
        Shot("06_selected");
        q2.hideMovesHelper(); gm.deSelectPiece();
        SquareEffectType[] fx = { SquareEffectType.Fire, SquareEffectType.StoneWall, SquareEffectType.LightningField, SquareEffectType.Ice, SquareEffectType.ShadowVeil };
        for (int i = 0; i < fx.Length; i++) gm.squareEffectManager.CreateEffect(i + 1, 4, fx[i], 9, ChessConstants.WHITE);
        yield return 1.2f;
        Shot("07_square_effects");
        UnityEngine.Object.FindFirstObjectByType<CameraMove>().TopMove();
        yield return 1f;
        Shot("08_top");
        Debug.Log("[Playtest] PARTICLES " + ElementalWorld.Instance.Particles.Count + " frame=" + (Time.smoothDeltaTime * 1000).ToString("F1") + "ms");
    }

    /// <summary>Moves a piece the way GameMaster does after a click, with shots during and after.</summary>
    private static float Play(GameMaster gm, int fx, int fy, int tx, int ty, string name)
    {
        PieceMove p = gm.boardState.GetPieceAt(fx, fy);
        gm.selectPiece(p.transform, p);
        if (!p.IsMoveValid(tx, ty)) { errors++; Debug.Log("[Playtest] ILLEGAL " + name); return 0; }
        Square s = p.getSquare(tx, ty);
        PieceMove victim = gm.boardState.GetPieceAt(tx, ty);
        if (victim != null && !gm.TryCapture(p, victim)) { errors++; Debug.Log("[Playtest] CAPTURE REFUSED " + name); return 0; }
        p.movePiece(tx, ty, s);
        gm.deSelectPiece();
        gm.EndTurn();
        pending.Enqueue((Time.time + 0.25f, name + "_a"));
        pending.Enqueue((Time.time + 0.75f, name + "_b"));
        if (!watching) { watching = true; EditorApplication.update += Watch; }
        return 1.6f;
    }

    private static readonly Queue<(float, string)> pending = new Queue<(float, string)>();
    private static bool watching;
    private static void Watch() { while (pending.Count > 0 && Time.time >= pending.Peek().Item1) Shot(pending.Dequeue().Item2); }

    /// <summary>Every button and text must be on screen, and buttons must not overlap. Catches layouts that break on unusual screen shapes.</summary>
    private static void CheckLayout(string shot, Camera ui)
    {
        List<(string, Rect)> buttons = new List<(string, Rect)>(); bool dialog = false;
        foreach (Transform t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) if (t.name.EndsWith("Overlay") && t.gameObject.activeInHierarchy) dialog = true;
        foreach (UnityEngine.UI.Graphic g in UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Graphic>(FindObjectsSortMode.None))
        {
            bool button = g.GetComponent<UnityEngine.UI.Button>() != null; UnityEngine.UI.Text text = g as UnityEngine.UI.Text;
            if (!g.isActiveAndEnabled || g.canvas == null || g.canvas.worldCamera != ui || (!button && (text == null || text.text.Length == 0)) || g.name == "BigWord") continue;
            Vector3[] c = new Vector3[4]; g.rectTransform.GetWorldCorners(c); Vector2 a = ui.WorldToViewportPoint(c[0]), b = ui.WorldToViewportPoint(c[2]); Rect r = Rect.MinMaxRect(a.x, a.y, b.x, b.y);
            string who = shot + ": " + g.name + (text != null ? " \"" + text.text.Substring(0, Math.Min(24, text.text.Length)) + "\"" : "");
            bool scrolls = g.GetComponentInParent<UnityEngine.UI.ScrollRect>() != null;
            if (r.xMin < -.001f || r.xMax > 1.001f || (!scrolls && (r.yMin < -.001f || r.yMax > 1.001f))) Expect(false, who + " is off screen " + r);
            if (text != null && text.transform.parent.GetComponent<UnityEngine.UI.Button>() != null && text.preferredWidth > g.rectTransform.rect.width * Mathf.Max(1, Mathf.Floor(g.rectTransform.rect.height / text.fontSize)) * 1.25f + 3) Expect(false, who + " does not fit its button");
            if (button && !scrolls) foreach ((string n, Rect o) in buttons) if (!dialog && o.Overlaps(r)) Expect(false, who + " overlaps " + n);
            if (button && !scrolls) buttons.Add((g.name, r));
        }
    }

    // CanvasScaler only reacts once a frame; switching it off and on applies the new size at once
    private static void Rescale(Canvas c)
    {
        UnityEngine.UI.CanvasScaler s = c.GetComponent<UnityEngine.UI.CanvasScaler>();
        if (s != null && s.enabled) { s.enabled = false; s.enabled = true; }
    }

    private static void Shot(string name)
    {
        // Overlay canvases never reach a render texture, so hand them to the top camera while the shot is taken.
        RenderTexture rt = new RenderTexture(width, height, 24) { antiAliasing = 4 };
        List<Camera> cams = new List<Camera>(Camera.allCameras);
        cams.Sort((a, b) => a.depth.CompareTo(b.depth));
        List<Canvas> moved = new List<Canvas>();
        foreach (Camera c in cams) c.targetTexture = rt;
        GameObject uiObj = new GameObject("CaptureUICamera");
        Camera ui = uiObj.AddComponent<Camera>();
        ui.clearFlags = CameraClearFlags.Depth; ui.cullingMask = 1 << 5; ui.targetTexture = rt; ui.orthographic = true; ui.transform.position = new Vector3(0, 500, 0);
        List<(GameObject, int)> layers = new List<(GameObject, int)>();
        foreach (Canvas c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
        {
            if (c.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            foreach (Transform t in c.GetComponentsInChildren<Transform>(true)) { layers.Add((t.gameObject, t.gameObject.layer)); t.gameObject.layer = 5; }
            c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = ui; c.planeDistance = 5; moved.Add(c);
            Rescale(c);
        }
        foreach (Camera c in cams) c.Render();
        foreach (Canvas c in moved) foreach (UnityEngine.UI.Text t in c.GetComponentsInChildren<UnityEngine.UI.Text>()) t.SetAllDirty(); // redraw letters at the capture size
        for (int i = 0; i < 3; i++) { foreach (FrameLimiter l in UnityEngine.Object.FindObjectsByType<FrameLimiter>(FindObjectsSortMode.None)) l.Apply(); Canvas.ForceUpdateCanvases(); }
        CheckLayout(name, ui);
        ui.Render();
        RenderTexture.active = rt;
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, width, height), 0, 0); tex.Apply();
        File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
        RenderTexture.active = null;
        foreach (Canvas c in moved) { c.worldCamera = null; c.renderMode = RenderMode.ScreenSpaceOverlay; Rescale(c); }
        foreach ((GameObject o, int l) in layers) if (o) o.layer = l;
        foreach (Camera c in cams) c.targetTexture = null;
        UnityEngine.Object.DestroyImmediate(uiObj); UnityEngine.Object.DestroyImmediate(tex); rt.Release();
        Debug.Log("[Playtest] SHOT " + name);
    }
}
