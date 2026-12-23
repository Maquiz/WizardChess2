using NUnit.Framework;

[TestFixture]
public class IceCaptureTests
{
    private ChessBoardBuilder builder;

    [SetUp]
    public void SetUp()
    {
        builder = new ChessBoardBuilder();
        builder.Build();
        builder.PlacePiece(ChessConstants.KING, ChessConstants.BLACK, 7, 0);
    }

    [TearDown]
    public void TearDown() { builder.Cleanup(); }

    private PieceMove Enemy(int x, int y) { return builder.PlaceElementalPiece(ChessConstants.PAWN, ChessConstants.BLACK, x, y, ChessConstants.ELEMENT_NONE); }

    [Test]
    public void Frostbite_ChillsAroundTheCaptureSquare_NotTheOneLeft()
    {
        PieceMove pawn = builder.PlaceElementalPiece(ChessConstants.PAWN, ChessConstants.WHITE, 2, 4, ChessConstants.ELEMENT_ICE);
        PieceMove victim = Enemy(3, 3), near = Enemy(4, 2), behind = Enemy(1, 5);

        Assert.IsTrue(builder.GM.TryCapture(pawn, victim));

        Assert.IsTrue(near.elementalPiece.HasStatusEffect(StatusEffectType.Chilled));
        Assert.IsFalse(behind.elementalPiece.HasStatusEffect(StatusEffectType.Chilled));
    }

    [Test]
    public void FrozenHoof_CapturingFreezesOnlyOneEnemy_WhereTheKnightLands()
    {
        PieceMove knight = builder.PlaceElementalPiece(ChessConstants.KNIGHT, ChessConstants.WHITE, 2, 5, ChessConstants.ELEMENT_ICE);
        PieceMove victim = Enemy(3, 3), near = Enemy(3, 2), behind = Enemy(1, 5);

        Assert.IsTrue(builder.GM.TryCapture(knight, victim));
        knight.movePiece(3, 3, builder.GetSquare(3, 3));

        Assert.IsTrue(near.elementalPiece.HasStatusEffect(StatusEffectType.Frozen));
        Assert.IsFalse(behind.elementalPiece.HasStatusEffect(StatusEffectType.Frozen));
    }
}
