using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

//Moves the UI with the corresponding piece and updates the icon on promotion
public class PieceUI : MonoBehaviour {
	public Transform target;
	public bool isPieceUI;
	public char color;

	private Image image;
	private PieceMove pieceMove;
	private int currentPieceType = -1;

	// Shared lookup built at startup: "W_1" (White Pawn) → sprite, "B_5" (Black Queen) → sprite, etc.
	private static Dictionary<string, Sprite> spriteLookup = new Dictionary<string, Sprite>();

	void Start() {
		if (!isPieceUI) return;

		image = GetComponent<Image>();
		if (target != null)
			pieceMove = target.GetComponent<PieceMove>();

		// Register this piece's sprite in the shared lookup
		if (pieceMove != null && image != null && image.sprite != null) {
			currentPieceType = pieceMove.piece;
			string key = color + "_" + currentPieceType;
			spriteLookup[key] = image.sprite;
		}
	}

	// Update is called once per frame
	void Update () {
		if (isPieceUI) {
			// Flat icons are for the top-down view; the angled view shows the real pieces
			if (image != null && image.enabled != CameraMove.IsTopView) image.enabled = CameraMove.IsTopView;
			if (CameraMove.IsTopView) followTarget (target.position);

			// Detect piece type change (e.g. pawn promotion) and swap icon
			if (pieceMove != null && pieceMove.piece != currentPieceType) {
				currentPieceType = pieceMove.piece;
				string key = color + "_" + currentPieceType;
				Sprite newSprite;
				if (spriteLookup.TryGetValue(key, out newSprite) && image != null) {
					image.sprite = newSprite;
				}
			}
		}
	}

	public void setTarget (Transform target) {
		this.target = target;
	}

	public void followTarget (Vector3 target) {
		this.transform.position = ToScreen (target);
	}

	public void setTransformPosition (Vector3 t) {
		this.transform.position = ToScreen (t);
	}

	// Points behind the camera project onto the screen mirrored, so park those well outside it
	// (hidden cursors wait far below the board and must not show either)
	private static Vector3 ToScreen (Vector3 world) {
		if (world.y < -100f) return new Vector3 (-5000f, -5000f, 0f);
		Vector3 p = Camera.main.WorldToScreenPoint (world);
		return p.z < 0f ? new Vector3 (-5000f, -5000f, 0f) : p;
	}
}
