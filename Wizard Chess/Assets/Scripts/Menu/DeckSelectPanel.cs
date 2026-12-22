using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Two players on one screen: White picks a deck, then Black. Either pick can be changed before starting.</summary>
public class DeckSelectPanel : MonoBehaviour
{
    private MainMenuUI menuUI;
    private DeckSaveData deckData;
    private readonly int[] pick = { -1, -1 };
    private int turn; // whose pick the next click sets: 0 White, 1 Black
    private GameObject page;
    private readonly Button[] sides = new Button[2];
    private DeckGrid grid;
    private Button startButton;
    private Text hint;

    public void Init(MainMenuUI menu) { menuUI = menu; }

    public void Open(DeckSaveData data)
    {
        deckData = data; pick[0] = pick[1] = -1; turn = 0;
        if (page != null) Destroy(page);
        RectTransform c = MainMenuUI.Page(transform, "Play match", () => menuUI.ReturnFromDeckSelect()); page = c.parent.gameObject;
        UIKit.Column(c, 20);
        RectTransform row = UIKit.Item(c, "Sides", 88); UIKit.Row(row, 16).childForceExpandWidth = true;
        for (int i = 0; i < 2; i++) { int s = i; sides[i] = UIKit.Button(row, i == 0 ? "White" : "Black", "", ButtonStyle.Plain, () => { turn = s; Refresh(); }, 0, 31, 88); UIKit.Size(sides[i], 88, -1, 1); }
        grid = new DeckGrid(c, deckData, OnPick, i => hint.text = "Slot " + (i + 1) + " is empty. Build a deck in Manage decks first.");
        hint = UIKit.Label(c, "Hint", "", 28, UIKit.Muted, TextAnchor.MiddleCenter); UIKit.Size(hint, 38);
        startButton = UIKit.Button(c, "StartMatch", "Start match", ButtonStyle.Primary, OnStartMatch, 0, 34, 76);
        Refresh(); UIKit.Focus(grid.First);
    }

    private void OnPick(int slot)
    {
        pick[turn] = slot;
        if (pick[1 - turn] < 0) turn = 1 - turn;
        Refresh();
    }

    private void Refresh()
    {
        for (int i = 0; i < 2; i++)
        {
            string who = i == 0 ? "White" : "Black";
            UIKit.LabelOf(sides[i]).text = who + ": " + (pick[i] < 0 ? "choose a deck" : DeckGrid.Name(deckData.slots[pick[i]], pick[i]));
            UIKit.Mark(sides[i], i == turn, i == 0 ? ElementalStyle.WhiteArmy : ElementalStyle.BlackArmy);
        }
        grid.Select(pick[0], pick[1]);
        bool ready = pick[0] >= 0 && pick[1] >= 0;
        startButton.interactable = ready;
        hint.text = ready ? "Ready. Click a side to change its deck." : (turn == 0 ? "White" : "Black") + ", pick your deck.";
    }

    private void OnStartMatch()
    {
        if (pick[0] < 0 || pick[1] < 0) return;
        DraftData draft = new DraftData();
        for (int s = 0; s < 2; s++)
            for (int i = 0; i < 16; i++)
            {
                int e = deckData.slots[pick[s]].elements[i];
                draft.SetElement(s == 0 ? ChessConstants.WHITE : ChessConstants.BLACK, i, e == ChessConstants.ELEMENT_NONE ? ChessConstants.ELEMENT_FIRE : e);
            }
        MatchConfig.Clear(); // a finished AI or online match must not carry over
        MatchConfig.useDeckSystem = true; MatchConfig.draftData = draft;
        SceneManager.LoadScene("Board");
    }
}
