using NUnit.Framework;

[TestFixture]
public class ShadowKingTests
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

    // Two columns apart matters: a king moved that far by movePiece would castle.
    [TestCase(3, 5)]
    [TestCase(2, 4)]
    [TestCase(1, 7)]
    public void ShadowSwap_BothPiecesStayOnTheBoard(int allyX, int allyY)
    {
        PieceMove king = builder.PlaceElementalPiece(ChessConstants.KING, ChessConstants.WHITE, 4, 7, ChessConstants.ELEMENT_SHADOW);
        PieceMove rook = builder.PlaceElementalPiece(ChessConstants.ROOK, ChessConstants.WHITE, allyX, allyY, ChessConstants.ELEMENT_NONE);

        Assert.IsTrue(king.elementalPiece.active.Execute(king, builder.GetSquare(allyX, allyY), builder.BoardState, builder.SEM));

        Assert.AreSame(king, builder.BoardState.GetPieceAt(allyX, allyY));
        Assert.AreSame(rook, builder.BoardState.GetPieceAt(4, 7));
        Assert.AreEqual(2, builder.BoardState.GetAllPieces(ChessConstants.WHITE).Count);
        Assert.AreSame(king, builder.GetSquare(allyX, allyY).piece);
        Assert.AreSame(rook, builder.GetSquare(4, 7).piece);
        Assert.IsTrue(builder.GetSquare(allyX, allyY).taken && builder.GetSquare(4, 7).taken);
        Assert.IsTrue(king.elementalPiece.HasStatusEffect(StatusEffectType.Veiled) && rook.elementalPiece.HasStatusEffect(StatusEffectType.Veiled));
    }
}
