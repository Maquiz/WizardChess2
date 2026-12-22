using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Set up a match against the AI: pick a difficulty and your deck (you play White).</summary>
public class AIMatchPanel : MonoBehaviour
{
    private static readonly string[] Names = { "Easy", "Medium", "Hard" };
    private static readonly string[] About = { "Plays at random", "Takes what it can", "Plans ahead" };
    private static readonly Color[] Tones = { UIKit.Good, UIKit.Gold, UIKit.DangerEdge };

    private MainMenuUI menuUI;
    private DeckSaveData deckData;
    private int selectedDifficulty = 1, selectedSlot = -1;
    private GameObject page;
    private readonly Button[] difficulty = new Button[3];
    private DeckGrid grid;
    private Button startButton;
    private Text hint;

    public void Init(MainMenuUI menu) { menuUI = menu; }

    public void Open(DeckSaveData data)
    {
        deckData = data; selectedDifficulty = 1; selectedSlot = -1;
        if (page != null) Destroy(page);
        RectTransform c = MainMenuUI.Page(transform, "Play vs AI", () => menuUI.ReturnFromAIMatch()); page = c.parent.gameObject;
        UIKit.Column(c, 18);
        UIKit.Label(c, "L1", "Difficulty", 30, UIKit.Muted);
        RectTransform row = UIKit.Item(c, "Difficulty", 112); HorizontalLayoutGroup g = UIKit.Row(row, 16); g.childForceExpandWidth = true;
        for (int i = 0; i < 3; i++)
        {
            int d = i; RectTransform t = UIKit.Item(row, Names[i], 112, -1, 1); t.gameObject.AddComponent<Image>(); UIKit.Tile(t);
            difficulty[i] = t.gameObject.AddComponent<Button>(); difficulty[i].targetGraphic = t.GetComponent<Image>(); UIKit.Tint(difficulty[i]);
            difficulty[i].onClick.AddListener(() => { selectedDifficulty = d; Refresh(); });
            UIKit.Column(t, 2, 12, TextAnchor.MiddleCenter);
            UIKit.Label(t, "Name", Names[i], 34, Tones[i], TextAnchor.MiddleCenter, true); UIKit.Label(t, "About", About[i], 25, UIKit.Muted, TextAnchor.MiddleCenter);
        }
        UIKit.Label(c, "L2", "Your deck", 30, UIKit.Muted);
        grid = new DeckGrid(c, deckData, i => { selectedSlot = i; Refresh(); }, i => hint.text = "Slot " + (i + 1) + " is empty. Build a deck in Manage decks first.");
        hint = UIKit.Label(c, "Hint", "", 28, UIKit.Muted, TextAnchor.MiddleCenter); UIKit.Size(hint, 38);
        startButton = UIKit.Button(c, "StartMatch", "Start match", ButtonStyle.Primary, OnStartMatch, 0, 34, 76);
        Refresh(); UIKit.Focus(grid.First);
    }

    private void Refresh()
    {
        for (int i = 0; i < 3; i++) UIKit.Mark(difficulty[i], i == selectedDifficulty, Tones[i]);
        grid.Select(selectedSlot);
        startButton.interactable = selectedSlot >= 0;
        hint.text = selectedSlot < 0 ? "Pick a deck to play with." : "You play White with " + DeckGrid.Name(deckData.slots[selectedSlot], selectedSlot) + ".";
    }

    private void OnStartMatch()
    {
        if (selectedSlot < 0) return;
        DraftData draft = new DraftData();
        DeckSlot deck = deckData.slots[selectedSlot];
        for (int i = 0; i < 16; i++)
        {
            draft.SetElement(ChessConstants.WHITE, i, deck.elements[i] == ChessConstants.ELEMENT_NONE ? ChessConstants.ELEMENT_FIRE : deck.elements[i]);
            draft.SetElement(ChessConstants.BLACK, i, Random.Range(ChessConstants.ELEMENT_FIRE, ChessConstants.ELEMENT_SHADOW + 1));
        }
        MatchConfig.Clear();
        MatchConfig.isAIMatch = true; MatchConfig.aiDifficulty = selectedDifficulty; MatchConfig.aiColor = ChessConstants.BLACK;
        MatchConfig.useDeckSystem = true; MatchConfig.draftData = draft;
        SceneManager.LoadScene("Board");
    }
}
