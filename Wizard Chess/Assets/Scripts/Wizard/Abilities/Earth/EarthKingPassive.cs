using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Stone Shield: Once per game, when the Earth King is put in check, every piece giving check is Stunned for its next turn.
/// The check itself still has to be answered.
/// </summary>
public class EarthKingPassive : IPassiveAbility
{
    private PieceMove king;

    public List<Square> ModifyMoveGeneration(List<Square> moves, PieceMove piece, BoardState bs)
    {
        if (king == null) king = piece;
        return moves;
    }

    public bool OnBeforeCapture(PieceMove attacker, PieceMove defender, BoardState bs) => true;
    public void OnAfterCapture(PieceMove attacker, PieceMove defender, BoardState bs) { }
    public void OnAfterMove(PieceMove piece, int fromX, int fromY, int toX, int toY, BoardState bs) { }
    public void OnPieceCaptured(PieceMove capturedPiece, PieceMove capturer, BoardState bs) { }

    public void OnTurnStart(int currentTurnColor)
    {
        if (king == null || king.elementalPiece == null || king.color != currentTurnColor) return;
        if (king.elementalPiece.hasUsedStoneShield) return;

        BoardState bs = king.gm.boardState;
        bool white = king.color == ChessConstants.WHITE;
        List<PieceMove> checkers = bs.GetAttackers(king.curx, king.cury, white ? ChessConstants.BLACK : ChessConstants.WHITE);
        if (checkers.Count == 0) return;
        king.elementalPiece.hasUsedStoneShield = true;

        // GameMaster starts the turn for White's pieces first, then Black's. Black checkers therefore still count down
        // one turn in this same pass, White checkers already have.
        int turns = white ? 2 : 1;
        foreach (PieceMove p in checkers)
        {
            if (p.elementalPiece == null) p.gameObject.AddComponent<ElementalPiece>().Init(ChessConstants.ELEMENT_NONE, null, null, 0);
            p.elementalPiece.AddStatusEffect(StatusEffectType.Stunned, turns);
            Debug.Log("[Earth] Stone Shield stunned " + p.printPieceName());
            GameLogUI.Log("<color=#8B4513>Stone Shield! " + p.printPieceName() + " is Stunned!</color>");
        }
    }
}
