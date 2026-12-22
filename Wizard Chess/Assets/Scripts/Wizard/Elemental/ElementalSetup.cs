using System.Collections.Generic;

/// <summary>Dresses a freshly dealt board: builds the world, then gives every elemental piece its body.</summary>
public static class ElementalSetup
{
    public static void Apply(GameMaster gm)
    {
        List<PieceMove> whites = gm.boardState.GetAllPieces(ChessConstants.WHITE), blacks = gm.boardState.GetAllPieces(ChessConstants.BLACK);
        ElementalWorld.Create(gm, ElementalWorld.Dominant(whites), ElementalWorld.Dominant(blacks));
        foreach (PieceMove p in whites) Dress(p);
        foreach (PieceMove p in blacks) Dress(p);
    }

    private static void Dress(PieceMove p)
    {
        if (p.elementalPiece == null || p.elementalPiece.elementId == ChessConstants.ELEMENT_NONE) return;
        if (p.GetComponent<ElementalPieceVisual>() != null) return;
        p.gameObject.AddComponent<ElementalPieceVisual>().Init(p, p.elementalPiece.elementId);
    }
}
