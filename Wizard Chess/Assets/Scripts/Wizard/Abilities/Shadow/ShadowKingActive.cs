using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Shadow Swap: Swap positions with any friendly piece within range, both become Veiled.
/// </summary>
public class ShadowKingActive : IActiveAbility
{
    private readonly ShadowKingActiveParams _params;

    public ShadowKingActive() { _params = new ShadowKingActiveParams(); }
    public ShadowKingActive(ShadowKingActiveParams p) { _params = p; }

    public bool CanActivate(PieceMove piece, BoardState bs, SquareEffectManager sem)
    {
        return GetTargetSquares(piece, bs).Count > 0;
    }

    public List<Square> GetTargetSquares(PieceMove piece, BoardState bs)
    {
        List<Square> targets = new List<Square>();

        for (int dx = -_params.swapRange; dx <= _params.swapRange; dx++)
        {
            for (int dy = -_params.swapRange; dy <= _params.swapRange; dy++)
            {
                if (dx == 0 && dy == 0) continue;

                // Chebyshev distance
                int distance = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy));
                if (distance > _params.swapRange) continue;

                int nx = piece.curx + dx;
                int ny = piece.cury + dy;

                if (!bs.IsInBounds(nx, ny)) continue;

                // Must have a friendly piece (not the king itself)
                PieceMove target = bs.GetPieceAt(nx, ny);
                if (target != null && target.color == piece.color && target != piece)
                {
                    targets.Add(piece.getSquare(nx, ny));
                }
            }
        }
        return targets;
    }

    public bool Execute(PieceMove piece, Square target, BoardState bs, SquareEffectManager sem)
    {
        PieceMove targetPiece = bs.GetPieceAt(target.x, target.y);
        if (targetPiece == null || targetPiece.color != piece.color) return false;

        // Store original positions
        int kingX = piece.curx;
        int kingY = piece.cury;
        int allyX = targetPiece.curx;
        int allyY = targetPiece.cury;

        // Get squares
        Square kingSquare = piece.getSquare(kingX, kingY);
        Square allySquare = piece.getSquare(allyX, allyY);

        // Lift both before placing either. Two movePiece calls would make the ally take the king's square while the king
        // still stands on it, and a king moving two columns would castle.
        piece.removePieceFromSquare();
        targetPiece.removePieceFromSquare();
        bs.RemovePiece(kingX, kingY);
        bs.RemovePiece(allyX, allyY);
        Place(targetPiece, kingSquare, bs);
        Place(piece, allySquare, bs);
        piece.gm.enPassantTarget = null;
        bs.RecalculateAttacks();

        // Both become Veiled
        if (piece.elementalPiece != null)
        {
            piece.elementalPiece.AddStatusEffect(StatusEffectType.Veiled, _params.veilDuration);
        }
        if (targetPiece.elementalPiece != null)
        {
            targetPiece.elementalPiece.AddStatusEffect(StatusEffectType.Veiled, _params.veilDuration);
        }

        return true;
    }

    private static void Place(PieceMove p, Square square, BoardState bs)
    {
        p.setLastPieceLocation(p.curx, p.cury);
        p.setPieceLocation(square.x, square.y);
        p.curSquare = square;
        p.last = square.gameObject;
        p.firstMove = false;
        square.piece = p;
        square.taken = true;
        bs.SetPieceAt(square.x, square.y, p);
        p.AnimateToSquare(square);
    }
}
