using UnityEngine;

/// <summary>Gold frame on a square you can move to, red when an enemy stands there.</summary>
public class MoveMarkerColor : MonoBehaviour
{
    private Square square;
    private Material move, take;
    private MeshRenderer body;

    public void Init(Square sq, Material moveMat, Material takeMat)
    {
        square = sq; move = moveMat; take = takeMat; body = GetComponent<MeshRenderer>();
        OnEnable();
    }

    void OnEnable() { if (square != null) body.sharedMaterial = square.taken && square.piece != null ? take : move; }
}
