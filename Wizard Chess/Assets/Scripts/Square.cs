using UnityEngine;
using System.Collections;

//The Square where only one piece can reside
public class Square : MonoBehaviour {
	private AudioSource hit;
	//Sound when piece hits the square
	public bool taken = false;
	public PieceMove piece;
	public int x, y;
	public bool showMove;
	public GameObject showMoveSquare;
	public SquareEffect activeEffect;
	

	//This should be a ascii calc so it can have a length of N char 0 - A ...
	public string[] letters = { "A", "B", "C", "D", "E", "F", "G", "H", "I", "J", "K" };

	void Start () {
		//Find Hit Sound
		hit = GameObject.Find ("HitBoard").GetComponent<AudioSource> () as AudioSource;
		piece = null;
		showMoveSquare.SetActive(false);
	}

	void OnCollisionEnter (Collision collision) {
		//Play Hit Sound (elemental pieces bring their own landing sound)
		ElementalPieceVisual visual = collision.gameObject.GetComponent<ElementalPieceVisual>();
		if (visual == null || !visual.Ready) hit.Play ();
		taken = true;
		piece = collision.gameObject.GetComponent<PieceMove>();
	}

	void OnTriggerEnter (Collider other) {
		PieceMove p = other.GetComponent<PieceMove> ();
		if (!p.getIsSet()) {
			// Initial piece placement only
			p.setIntitialPiece(x, y, this.gameObject);
			p.moves.Clear();
			p.createPieceMoves(p.piece);
		}
		// Note: Regular moves are handled by GameMaster click handler
		// Don't duplicate move logic here to avoid state corruption

		/*
		if (s.taken) {
			s.piece.transform.DOJump (new Vector3 (-100.0f, -100.0f),1000,1,0.0f,false);
			Transform t = other.transform;
			t.DOPause ();
			t.DOMove (new Vector3 (this.transform.position.x, this.transform.position.y, this.transform.position.z), .3f);
			Debug.Log(p.color.ToString() + p.piece.ToString() + " to " + x.ToString() + y);
			p.last = s.gameObject;
			s.piece = other.gameObject;
			p.checkMove (x,y);
		} else {

		}*/
	}
}