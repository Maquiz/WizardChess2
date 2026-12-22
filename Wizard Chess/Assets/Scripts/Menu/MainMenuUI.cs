using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Root of the MainMenu scene. Owns the title, how-to-play, deck, reference, AI and online screens and shows one at a time.
/// Everything is created at runtime with UIKit.
/// </summary>
public class MainMenuUI : MonoBehaviour
{
    private Canvas canvas;
    private Image shade;
    private GameObject titlePanel, howToPlayPanel;
    private DeckSelectPanel deckSelectPanel;
    private DeckEditorPanel deckEditorPanel;
    private PieceExaminePanel pieceExaminePanel;
    private AIMatchPanel aiMatchPanel;
    private OnlineMatchPanel onlineMatchPanel;
    private SettingsUI settingsUI;
    private Button firstButton;
    private DeckSaveData deckData;

    private bool builtPortrait;

    void Update()
    {
        // Turning a phone needs a different arrangement of every screen
        if (canvas != null && UIKit.Portrait != builtPortrait) UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
    }

    void Start()
    {
        builtPortrait = UIKit.Portrait; ScreenOrientationLock.Initialize();
        deckData = DeckPersistence.Load();
        canvas = UIKit.NewCanvas("MenuCanvas", 100);
        CreateBackdrop();
        CreateTitlePanel();
        CreateHowToPlayPanel();
        deckSelectPanel = AddPanel<DeckSelectPanel>(); deckSelectPanel.Init(this);
        deckEditorPanel = AddPanel<DeckEditorPanel>(); deckEditorPanel.Init(this);
        pieceExaminePanel = AddPanel<PieceExaminePanel>(); pieceExaminePanel.Init(this);
        aiMatchPanel = AddPanel<AIMatchPanel>(); aiMatchPanel.Init(this);
        onlineMatchPanel = AddPanel<OnlineMatchPanel>(); onlineMatchPanel.Init(this);
        settingsUI = gameObject.AddComponent<SettingsUI>(); settingsUI.Init(canvas, ReturnFromSettings);
        ShowTitlePanel();
    }

    private T AddPanel<T>() where T : MonoBehaviour
    {
        RectTransform r = UIKit.Fill(canvas.transform, typeof(T).Name); r.gameObject.SetActive(false);
        return r.gameObject.AddComponent<T>();
    }

    // ========== Showing screens ==========

    /// <summary>Show one screen and hide the rest. The artwork stays behind all of them, dimmed except on the title.</summary>
    private void Only(GameObject shown)
    {
        foreach (GameObject g in new[] { titlePanel, howToPlayPanel, deckSelectPanel.gameObject, deckEditorPanel.gameObject, pieceExaminePanel.gameObject, aiMatchPanel.gameObject, onlineMatchPanel.gameObject })
            g.SetActive(g == shown);
        shade.enabled = shown != titlePanel;
    }

    public void ShowTitlePanel()
    {
        Only(titlePanel);
        if (settingsUI != null) settingsUI.Hide();
        UIKit.Focus(firstButton);
    }

    public void ShowHowToPlayPanel() { Only(howToPlayPanel); UIKit.Focus(howToPlayPanel.GetComponentInChildren<Button>()); }
    public void ShowDeckSelectPanel() { Only(deckSelectPanel.gameObject); deckSelectPanel.Open(deckData); }
    public void ShowDeckEditorPanel(int slotIndex) { Only(deckEditorPanel.gameObject); deckEditorPanel.Open(slotIndex, deckData); }
    public void ShowAIMatchPanel() { Only(aiMatchPanel.gameObject); aiMatchPanel.Open(deckData); }
    public void ShowOnlineMatchPanel() { Only(onlineMatchPanel.gameObject); onlineMatchPanel.Open(deckData); }
    public void ShowPieceExaminePanel(int element = -1, int pieceType = -1) { Only(pieceExaminePanel.gameObject); pieceExaminePanel.Open(element, pieceType); }

    public void ShowPieceExamineFromEditor(int element, int pieceType)
    {
        pieceExaminePanel.SetReturnToEditor(true);
        ShowPieceExaminePanel(element, pieceType);
    }

    public void ReturnToDeckEditor() { Only(deckEditorPanel.gameObject); }
    public void ShowSettings() { settingsUI.Show(); }
    public void ReturnFromSettings() { UIKit.Focus(firstButton); }
    public void ReturnFromHowToPlay() { ShowTitlePanel(); }
    public void ReturnFromDeckSelect() { ShowTitlePanel(); }
    public void ReturnFromPieceExamine() { ShowTitlePanel(); }
    public void ReturnFromAIMatch() { ShowTitlePanel(); }
    public void ReturnFromOnlineMatch() { ShowTitlePanel(); }

    public void ReturnFromDeckEditor()
    {
        deckData = DeckPersistence.Load();
        ShowTitlePanel();
    }

    public DeckSaveData GetDeckData() { return deckData; }
    public void ReloadDeckData() { deckData = DeckPersistence.Load(); }

    // ========== Building ==========

    /// <summary>Page frame shared by every screen but the title: heading, Back button, and the content area it returns.</summary>
    public static RectTransform Page(Transform parent, string heading, UnityEngine.Events.UnityAction onBack)
    {
        RectTransform page = UIKit.Fill(UIKit.SafePage(parent), "Page"); page.gameObject.AddComponent<FrameLimiter>().maxAspect = 1.95f;
        float side = UIKit.Portrait ? 28 : UIKit.Compact ? 60 : 110;
        float lift = UIKit.Compact ? 34 : 0; // a sideways phone has no height to spare
        Text h = UIKit.Label(page, "Heading", heading, UIKit.Portrait ? 48 : UIKit.Compact ? 50 : 60, UIKit.Gold, TextAnchor.MiddleLeft, false, true);
        RectTransform hr = (RectTransform)h.transform; hr.anchorMin = new Vector2(0, 1); hr.anchorMax = Vector2.one; hr.pivot = new Vector2(.5f, 1); hr.offsetMin = new Vector2(side, -140 + lift); hr.offsetMax = new Vector2(-side - 200, -44 + lift);
        h.resizeTextForBestFit = true; h.resizeTextMaxSize = h.fontSize; h.resizeTextMinSize = 28;
        Button b = UIKit.Button(page, "BackButton", "Back", ButtonStyle.Plain, onBack);
        RectTransform r = (RectTransform)b.transform; r.anchorMin = r.anchorMax = r.pivot = Vector2.one; r.anchoredPosition = new Vector2(-side, -58 + lift); r.sizeDelta = new Vector2(170, 66);
        return UIKit.ScrollArea(UIKit.Fill(page, "Area", side, UIKit.Compact ? 14 : 40, side, UIKit.Compact ? 112 : 164));
    }

    private void CreateBackdrop()
    {
        RectTransform r = UIKit.Fill(canvas.transform, "Backdrop");
        Image i = r.gameObject.AddComponent<Image>(); i.sprite = UIKit.LoadSprite("Elemental/UI/menu"); i.color = i.sprite != null ? Color.white : new Color(.05f, .03f, .1f);
        AspectRatioFitter f = r.gameObject.AddComponent<AspectRatioFitter>(); f.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; f.aspectRatio = 16f / 9f;
        r.pivot = UIKit.Portrait ? new Vector2(.72f, .5f) : new Vector2(.5f, .66f); // keep the king and knight in frame on tall and on very wide screens
        shade = UIKit.Fill(canvas.transform, "Shade").gameObject.AddComponent<Image>(); shade.color = new Color(.028f, .016f, .062f, .86f); shade.raycastTarget = false;
    }

    private void CreateTitlePanel()
    {
        bool tall = UIKit.Portrait;
        RectTransform p = UIKit.Fill(canvas.transform, "TitlePanel"); titlePanel = p.gameObject;
        RectTransform band = tall ? UIKit.Fill(p, "Band") : UIKit.Rect(p, "Band", Vector2.zero, new Vector2(.52f, 1), new Vector2(0, .5f), Vector2.zero, Vector2.zero);
        Image dark = band.gameObject.AddComponent<Image>(); dark.color = new Color(.028f, .016f, .062f, tall ? .42f : .94f); dark.raycastTarget = false; if (!tall) dark.sprite = UIKit.FadeRight;

        bool compact = UIKit.Compact;
        RectTransform safe = UIKit.SafePage(p);
        RectTransform col = tall ? UIKit.Rect(safe, "Menu", new Vector2(.5f, 0), new Vector2(.5f, 1), new Vector2(.5f, .5f), Vector2.zero, new Vector2(760, -120))
            : UIKit.Rect(safe, "Menu", Vector2.zero, new Vector2(0, 1), new Vector2(0, .5f), new Vector2(compact ? 70 : 104, 0), new Vector2(compact ? 640 : 486, compact ? -40 : -90));
        UIKit.Column(col, compact ? 10 : 13, 0, TextAnchor.MiddleLeft);
        int big = tall ? 124 : compact ? 78 : 104;
        Glow(UIKit.Label(col, "TitleA", compact ? "Wizard Chess" : "Wizard", big, new Color(1f, .914f, .72f), TextAnchor.MiddleLeft, false, true), UIKit.FireEdge);
        if (!compact) Glow(UIKit.Label(col, "TitleB", "Chess", big, new Color(.89f, .97f, 1f), TextAnchor.MiddleLeft, false, true), new Color(.2f, .55f, 1f));
        UIKit.Label(col, "Tagline", "Choose your elements", 34, UIKit.Ink);
        UIKit.Item(col, "Gap", 6);
        if (compact)
        {
            RectTransform g = UIKit.Item(col, "Buttons"); GridLayoutGroup two = g.gameObject.AddComponent<GridLayoutGroup>();
            two.constraint = GridLayoutGroup.Constraint.FixedColumnCount; two.constraintCount = 2; two.cellSize = new Vector2(313, 96); two.spacing = new Vector2(14, 14); col = g;
        }
        firstButton = Entry(col, "Play match", ButtonStyle.Primary, ShowDeckSelectPanel, ChessConstants.ELEMENT_FIRE);
        Entry(col, "Play vs AI", ButtonStyle.Plain, ShowAIMatchPanel, ChessConstants.ELEMENT_LIGHTNING);
        Entry(col, "Play online", ButtonStyle.Cool, ShowOnlineMatchPanel, ChessConstants.ELEMENT_ICE);
        Entry(col, "Manage decks", ButtonStyle.Plain, () => ShowDeckEditorPanel(0), ChessConstants.ELEMENT_EARTH);
        Entry(col, "Examine pieces", ButtonStyle.Plain, () => ShowPieceExaminePanel(), ChessConstants.ELEMENT_SHADOW);
        Entry(col, "How to play", ButtonStyle.Plain, ShowHowToPlayPanel, 0);
        Entry(col, "Settings", ButtonStyle.Plain, ShowSettings, 0);
        Entry(col, "Quit", ButtonStyle.Danger, Quit, 0);
    }

    private static Button Entry(Transform parent, string label, ButtonStyle style, UnityEngine.Events.UnityAction action, int element)
    {
        Button b = UIKit.Button(parent, label.Replace(" ", "") + "Button", label, style, action, element, 31, UIKit.Portrait ? 88 : 64);
        b.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft; UIKit.LabelOf(b).alignment = TextAnchor.MiddleLeft;
        return b;
    }

    private static void Glow(Text t, Color c)
    {
        for (int i = 0; i < 2; i++) { Shadow s = t.gameObject.AddComponent<Outline>(); s.effectColor = new Color(c.r, c.g, c.b, i == 0 ? .55f : .16f); s.effectDistance = Vector2.one * (i == 0 ? 1.6f : 5f); }
        t.lineSpacing = .8f;
    }

    private static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void CreateHowToPlayPanel()
    {
        RectTransform root = UIKit.Fill(canvas.transform, "HowToPlayPanel"); howToPlayPanel = root.gameObject;
        RectTransform area = Page(root, "How to play", ReturnFromHowToPlay);
        RectTransform c = area; UIKit.Column(c, 26, 8);
        bool touch = PlatformDetector.IsMobile;
        Section(c, "Chess with elemental powers", "Normal chess rules, and checkmate still wins. Every piece also carries an element that gives it one passive and one active ability.");
        Section(c, "Build an army", "In Manage decks, give each of your 16 pieces an element. Mix them however you like and save up to nine decks.");
        Section(c, "Use abilities", "Passives work on their own. To cast an active ability, select a piece, " + (touch ? "tap Cast" : "press Q or click Cast") + ", then pick a highlighted square. Casting takes your turn, and the ability then needs a few turns to recharge.");
        UIKit.Label(c, "Head", "The five elements", 34, UIKit.Gold, TextAnchor.MiddleLeft, true);
        string[] lines = { "", "Aggressive. Sets squares on fire to block and burn.", "Defensive. Raises stone walls, shields and stuns.", "Fast. Jumps, chains and swaps places.", "Controlling. Freezes and slows the enemy.", "Tricky. Hides, marks and deceives." };
        for (int e = 1; e <= 5; e++)
        {
            RectTransform row = UIKit.Item(c, "Element", 46); UIKit.Row(row, 18);
            UIKit.Icon(row, UIKit.ElementIcon(e), 40, ElementalStyle.UIColor(e));
            UIKit.Size(UIKit.Label(row, "Name", AbilityInfo.GetElementName(e), 30, ElementalStyle.UIColor(e), TextAnchor.MiddleLeft, true), -1, 150);
            UIKit.Size(UIKit.Label(row, "Text", lines[e], 28, UIKit.Ink), -1, -1, 1);
        }
        Section(c, "Handy", touch ? "Hold a piece to see its powers. The view buttons switch between White, Black and top-down."
            : "Point at a piece to see its powers. With a piece selected, point at a square to see why it can't go there. Keys 1, 2 and 3 change the view, right-click cancels, Escape pauses.");
    }

    private static void Section(Transform parent, string head, string text)
    {
        RectTransform s = UIKit.Item(parent, "Section"); UIKit.Column(s, 4);
        UIKit.Label(s, "Head", head, 34, UIKit.Gold, TextAnchor.MiddleLeft, true); UIKit.Label(s, "Text", text, 28, UIKit.Ink);
    }
}
