using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using System.Collections.Generic;

[TestFixture]
public class EarthKingTests
{
    private ChessBoardBuilder builder;

    [SetUp]
    public void SetUp()
    {
        builder = new ChessBoardBuilder();
        builder.Build();
    }

    [TearDown]
    public void TearDown()
    {
        builder.Cleanup();
    }

    // ========== King Capture Prevention ==========
    // In standard chess, kings can NEVER be captured - the game ends at checkmate.
    // The TryCapture safety guard enforces this rule before any passives are checked.

    [Test]
    public void KingCapture_AlwaysBlocked()
    {
        // Any king (Earth or otherwise) should never be capturable
        var earthKing = builder.PlaceElementalPiece(ChessConstants.KING, ChessConstants.WHITE, 4, 4, ChessConstants.ELEMENT_EARTH);
        builder.PlacePiece(ChessConstants.KING, ChessConstants.BLACK, 4, 0);
        var attacker = builder.PlacePiece(ChessConstants.QUEEN, ChessConstants.BLACK, 4, 5);

        builder.BoardState.RecalculateAttacks();

        // Expect the error log from the safety guard
        LogAssert.Expect(LogType.Error, "[TryCapture] Attempted to capture a king! This should never happen.");

        bool captureAllowed = builder.GM.TryCapture(attacker, earthKing);

        Assert.IsFalse(captureAllowed, "King capture should always be blocked");
        // King survives
        PieceMove kingOnBoard = builder.BoardState.GetPieceAt(4, 4);
        Assert.AreEqual(earthKing, kingOnBoard, "King should survive - capture is never allowed");
    }

    [Test]
    public void KingCapture_NonEarthKing_AlsoBlocked()
    {
        // Normal (non-earth) king - capture should also be blocked
        var normalKing = builder.PlacePiece(ChessConstants.KING, ChessConstants.WHITE, 4, 4);
        builder.PlacePiece(ChessConstants.KING, ChessConstants.BLACK, 4, 0);
        var attacker = builder.PlacePiece(ChessConstants.QUEEN, ChessConstants.BLACK, 4, 5);

        builder.BoardState.RecalculateAttacks();

        LogAssert.Expect(LogType.Error, "[TryCapture] Attempted to capture a king! This should never happen.");

        bool captureAllowed = builder.GM.TryCapture(attacker, normalKing);
        Assert.IsFalse(captureAllowed, "Non-earth king capture should also be blocked");
    }

    // ========== EarthKingPassive (Stone Shield) ==========
    // Note: Stone Shield never actually triggers in normal gameplay because:
    // 1. Kings can never be captured (TryCapture blocks before passive check)
    // 2. Checkmate detection ends the game before capture is attempted
    // These tests verify the passive WOULD work if somehow invoked directly.

    [Test]
    public void StoneShield_FlagStartsFalse()
    {
        var earthKing = builder.PlaceElementalPiece(ChessConstants.KING, ChessConstants.WHITE, 4, 4, ChessConstants.ELEMENT_EARTH);
        builder.PlacePiece(ChessConstants.KING, ChessConstants.BLACK, 4, 0);

        Assert.IsFalse(earthKing.elementalPiece.hasUsedStoneShield, "Shield flag should start false");
    }

    [Test]
    public void StoneShield_CheckStillWorks()
    {
        // Earth King should still be able to be put in check (the shield stuns, it does not block check)
        var earthKing = builder.PlaceElementalPiece(ChessConstants.KING, ChessConstants.WHITE, 4, 4, ChessConstants.ELEMENT_EARTH);
        builder.PlacePiece(ChessConstants.KING, ChessConstants.BLACK, 4, 0);

        // Rook attacks the king's square
        builder.PlacePiece(ChessConstants.ROOK, ChessConstants.BLACK, 4, 2);

        builder.BoardState.RecalculateAttacks();
        bool inCheck = builder.BoardState.IsKingInCheck(ChessConstants.WHITE);

        Assert.IsTrue(inCheck, "Earth King should still be in check (the shield stuns, it does not block check)");
    }

    [Test]
    public void StoneShield_CheckmateStillWorks()
    {
        // Classic back-rank mate position: King trapped by own pawns
        var earthKing = builder.PlaceElementalPiece(ChessConstants.KING, ChessConstants.WHITE, 0, 7, ChessConstants.ELEMENT_EARTH);
        builder.PlacePiece(ChessConstants.KING, ChessConstants.BLACK, 0, 0);

        // Own pawns blocking escape
        builder.PlacePiece(ChessConstants.PAWN, ChessConstants.WHITE, 0, 6);
        builder.PlacePiece(ChessConstants.PAWN, ChessConstants.WHITE, 1, 6);

        // Rook delivers mate on back rank
        builder.PlacePiece(ChessConstants.ROOK, ChessConstants.BLACK, 7, 7);

        builder.BoardState.RecalculateAttacks();

        bool inCheck = builder.BoardState.IsKingInCheck(ChessConstants.WHITE);
        Assert.IsTrue(inCheck, "Earth King should be in check in this position");

        // Generate king's moves - should have none (checkmate)
        earthKing.createPieceMoves(earthKing.piece);
        Assert.AreEqual(0, earthKing.moves.Count, "Checkmated Earth King should have no legal moves");
    }

    /// <summary>Start a side's turn the way GameMaster does: White's pieces first, then Black's.</summary>
    private void StartTurn(int color)
    {
        builder.BoardState.RecalculateAttacks();
        var all = new List<PieceMove>(builder.BoardState.GetAllPieces(ChessConstants.WHITE));
        all.AddRange(builder.BoardState.GetAllPieces(ChessConstants.BLACK));
        foreach (var p in all) if (p.elementalPiece != null) p.elementalPiece.OnTurnStart(color);
    }

    [TestCase(ChessConstants.WHITE)]
    [TestCase(ChessConstants.BLACK)]
    public void StoneShield_StunsTheCheckerForExactlyItsNextTurn(int color)
    {
        int other = color == ChessConstants.WHITE ? ChessConstants.BLACK : ChessConstants.WHITE;
        var king = builder.PlaceElementalPiece(ChessConstants.KING, color, 4, 4, ChessConstants.ELEMENT_EARTH);
        builder.PlacePiece(ChessConstants.KING, other, 0, 0);
        var checker = builder.PlaceElementalPiece(ChessConstants.ROOK, other, 4, 1, ChessConstants.ELEMENT_NONE);
        var bystander = builder.PlaceElementalPiece(ChessConstants.ROOK, other, 7, 1, ChessConstants.ELEMENT_NONE);
        king.createPieceMoves(king.piece);

        StartTurn(color);
        Assert.IsTrue(checker.elementalPiece.IsStunned(), "stunned when the check is given");
        Assert.IsFalse(bystander.elementalPiece.IsStunned(), "only pieces giving check are stunned");
        StartTurn(other);
        Assert.IsTrue(checker.elementalPiece.IsStunned(), "still stunned on its own next turn");
        StartTurn(color);
        Assert.IsFalse(checker.elementalPiece.IsStunned(), "free again after one turn, and the shield works only once");
        Assert.IsTrue(king.elementalPiece.hasUsedStoneShield);
    }

    [Test]
    public void StoneShield_IsNotSpentWithoutACheck()
    {
        var king = builder.PlaceElementalPiece(ChessConstants.KING, ChessConstants.WHITE, 4, 4, ChessConstants.ELEMENT_EARTH);
        builder.PlacePiece(ChessConstants.KING, ChessConstants.BLACK, 0, 0);
        king.createPieceMoves(king.piece);
        StartTurn(ChessConstants.WHITE);
        Assert.IsFalse(king.elementalPiece.hasUsedStoneShield);
    }

    // ========== EarthKingActive (Sanctuary) ==========

    [Test]
    public void Sanctuary_CreatesAdjacentStoneWalls()
    {
        var earthKing = builder.PlaceElementalPiece(ChessConstants.KING, ChessConstants.WHITE, 4, 4, ChessConstants.ELEMENT_EARTH);
        builder.PlacePiece(ChessConstants.KING, ChessConstants.BLACK, 4, 0);

        var active = earthKing.elementalPiece.active as EarthKingActive;
        Assert.IsNotNull(active);

        Square target = earthKing.curSquare;
        active.Execute(earthKing, target, builder.BoardState, builder.SEM);

        // KingDirections: (0,-1),(0,1),(1,0),(1,1),(1,-1),(-1,0),(-1,1),(-1,-1)
        // All 8 adjacent squares from (4,4)
        Assert.IsNotNull(builder.SEM.GetEffectAt(4, 3), "Wall at (4,3)");
        Assert.IsNotNull(builder.SEM.GetEffectAt(4, 5), "Wall at (4,5)");
        Assert.IsNotNull(builder.SEM.GetEffectAt(5, 4), "Wall at (5,4)");
        Assert.IsNotNull(builder.SEM.GetEffectAt(5, 5), "Wall at (5,5)");
        Assert.IsNotNull(builder.SEM.GetEffectAt(5, 3), "Wall at (5,3)");
        Assert.IsNotNull(builder.SEM.GetEffectAt(3, 4), "Wall at (3,4)");
        Assert.IsNotNull(builder.SEM.GetEffectAt(3, 5), "Wall at (3,5)");
        Assert.IsNotNull(builder.SEM.GetEffectAt(3, 3), "Wall at (3,3)");
    }

    [Test]
    public void Sanctuary_WallsHaveCorrectDefaultProperties()
    {
        var earthKing = builder.PlaceElementalPiece(ChessConstants.KING, ChessConstants.WHITE, 4, 4, ChessConstants.ELEMENT_EARTH);
        builder.PlacePiece(ChessConstants.KING, ChessConstants.BLACK, 4, 0);

        var active = earthKing.elementalPiece.active as EarthKingActive;
        active.Execute(earthKing, earthKing.curSquare, builder.BoardState, builder.SEM);

        var effect = builder.SEM.GetEffectAt(4, 3);
        Assert.IsNotNull(effect);
        Assert.AreEqual(SquareEffectType.StoneWall, effect.effectType);
        // Default wallHP = 1, wallDuration = 2 from EarthKingActiveParams
        Assert.AreEqual(1, effect.hitPoints, "Sanctuary wall should have default HP of 1");
        Assert.AreEqual(2, effect.remainingTurns, "Sanctuary wall should have default duration of 2");
    }

    [Test]
    public void Sanctuary_StunsKing()
    {
        var earthKing = builder.PlaceElementalPiece(ChessConstants.KING, ChessConstants.WHITE, 4, 4, ChessConstants.ELEMENT_EARTH);
        builder.PlacePiece(ChessConstants.KING, ChessConstants.BLACK, 4, 0);

        var active = earthKing.elementalPiece.active as EarthKingActive;
        active.Execute(earthKing, earthKing.curSquare, builder.BoardState, builder.SEM);

        Assert.IsTrue(earthKing.elementalPiece.IsStunned(), "King should be stunned after activating Sanctuary");
    }

    [Test]
    public void Sanctuary_KingSelfStunDuration_DefaultIs2()
    {
        var earthKing = builder.PlaceElementalPiece(ChessConstants.KING, ChessConstants.WHITE, 4, 4, ChessConstants.ELEMENT_EARTH);
        builder.PlacePiece(ChessConstants.KING, ChessConstants.BLACK, 4, 0);

        var active = earthKing.elementalPiece.active as EarthKingActive;
        active.Execute(earthKing, earthKing.curSquare, builder.BoardState, builder.SEM);

        Assert.IsTrue(earthKing.elementalPiece.IsStunned());

        // Default selfStunDuration = 2
        earthKing.elementalPiece.TickStatusEffects(); // tick 1
        Assert.IsTrue(earthKing.elementalPiece.IsStunned(), "King should still be stunned after 1 tick (duration 2)");

        earthKing.elementalPiece.TickStatusEffects(); // tick 2
        Assert.IsFalse(earthKing.elementalPiece.IsStunned(), "King stun should expire after 2 ticks");
    }

    [Test]
    public void Sanctuary_StunsAdjacentFriendlyPieces()
    {
        var earthKing = builder.PlaceElementalPiece(ChessConstants.KING, ChessConstants.WHITE, 4, 4, ChessConstants.ELEMENT_EARTH);
        builder.PlacePiece(ChessConstants.KING, ChessConstants.BLACK, 4, 0);

        // Place friendly piece adjacent at (5,4)
        var friendly = builder.PlacePiece(ChessConstants.PAWN, ChessConstants.WHITE, 5, 4);

        var active = earthKing.elementalPiece.active as EarthKingActive;
        active.Execute(earthKing, earthKing.curSquare, builder.BoardState, builder.SEM);

        Assert.IsNotNull(friendly.elementalPiece, "Friendly should get elementalPiece for stun tracking");
        Assert.IsTrue(friendly.elementalPiece.IsStunned(), "Adjacent friendly should be stunned by Sanctuary");
    }

    [Test]
    public void Sanctuary_AllyStunDuration_DefaultIs2()
    {
        var earthKing = builder.PlaceElementalPiece(ChessConstants.KING, ChessConstants.WHITE, 4, 4, ChessConstants.ELEMENT_EARTH);
        builder.PlacePiece(ChessConstants.KING, ChessConstants.BLACK, 4, 0);

        var friendly = builder.PlacePiece(ChessConstants.PAWN, ChessConstants.WHITE, 5, 4);

        var active = earthKing.elementalPiece.active as EarthKingActive;
        active.Execute(earthKing, earthKing.curSquare, builder.BoardState, builder.SEM);

        Assert.IsTrue(friendly.elementalPiece.IsStunned());

        // Default allyStunDuration = 2
        friendly.elementalPiece.TickStatusEffects(); // tick 1
        Assert.IsTrue(friendly.elementalPiece.IsStunned(), "Ally should still be stunned after 1 tick (duration 2)");

        friendly.elementalPiece.TickStatusEffects(); // tick 2
        Assert.IsFalse(friendly.elementalPiece.IsStunned(), "Ally stun should expire after 2 ticks");
    }

    [Test]
    public void Sanctuary_DoesNotStunAdjacentEnemies()
    {
        var earthKing = builder.PlaceElementalPiece(ChessConstants.KING, ChessConstants.WHITE, 4, 4, ChessConstants.ELEMENT_EARTH);
        builder.PlacePiece(ChessConstants.KING, ChessConstants.BLACK, 4, 0);

        // Place enemy adjacent at (3,4)
        var enemy = builder.PlacePiece(ChessConstants.PAWN, ChessConstants.BLACK, 3, 4);

        var active = earthKing.elementalPiece.active as EarthKingActive;
        active.Execute(earthKing, earthKing.curSquare, builder.BoardState, builder.SEM);

        Assert.IsTrue(enemy.elementalPiece == null || !enemy.elementalPiece.IsStunned(),
            "Adjacent enemy should NOT be stunned by Sanctuary (only allies are stunned)");
    }

    [Test]
    public void Sanctuary_CanAlwaysActivate()
    {
        var earthKing = builder.PlaceElementalPiece(ChessConstants.KING, ChessConstants.WHITE, 4, 4, ChessConstants.ELEMENT_EARTH);
        builder.PlacePiece(ChessConstants.KING, ChessConstants.BLACK, 4, 0);

        var active = earthKing.elementalPiece.active as EarthKingActive;
        Assert.IsTrue(active.CanActivate(earthKing, builder.BoardState, builder.SEM),
            "Sanctuary should always be activatable");
    }

    [Test]
    public void Sanctuary_GetTargetSquares_ReturnsKingsOwnSquare()
    {
        var earthKing = builder.PlaceElementalPiece(ChessConstants.KING, ChessConstants.WHITE, 4, 4, ChessConstants.ELEMENT_EARTH);
        builder.PlacePiece(ChessConstants.KING, ChessConstants.BLACK, 4, 0);

        var active = earthKing.elementalPiece.active as EarthKingActive;
        List<Square> targets = active.GetTargetSquares(earthKing, builder.BoardState);

        Assert.AreEqual(1, targets.Count, "Sanctuary should have exactly 1 target (king's own square)");
        Assert.AreEqual(earthKing.curSquare, targets[0], "Target should be the king's own square");
    }

    [Test]
    public void Sanctuary_CreatesWallsAtEdge_HandlesOutOfBounds()
    {
        // King at corner (0,0) -- some adjacent squares are out of bounds
        var earthKing = builder.PlaceElementalPiece(ChessConstants.KING, ChessConstants.WHITE, 0, 0, ChessConstants.ELEMENT_EARTH);
        builder.PlacePiece(ChessConstants.KING, ChessConstants.BLACK, 4, 7);

        var active = earthKing.elementalPiece.active as EarthKingActive;
        active.Execute(earthKing, earthKing.curSquare, builder.BoardState, builder.SEM);

        // Only in-bounds adjacent squares should have walls
        // From (0,0): valid adjacent = (0,1), (1,0), (1,1)
        Assert.IsNotNull(builder.SEM.GetEffectAt(0, 1), "Wall at (0,1)");
        Assert.IsNotNull(builder.SEM.GetEffectAt(1, 0), "Wall at (1,0)");
        Assert.IsNotNull(builder.SEM.GetEffectAt(1, 1), "Wall at (1,1)");
    }
}
