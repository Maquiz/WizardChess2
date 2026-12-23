using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public enum ButtonStyle { Plain, Primary, Cool, Danger }

/// <summary>
/// The one place UI gets its look from: fonts, colours, panels, buttons and text. Every screen is built with these helpers.
/// Sizes are in units of a 1920x1080 screen (960x1706 in portrait menus, 860x1528 in portrait matches).
/// </summary>
public static class UIKit
{
    public static readonly Color Ink = new Color(1f, .965f, .9f);
    public static readonly Color Muted = new Color(.80f, .75f, .88f);
    public static readonly Color Gold = new Color(1f, .914f, .72f);
    public static readonly Color PanelFill = new Color(.05f, .032f, .098f, .93f);
    public static readonly Color FireEdge = new Color(1f, .478f, .165f);
    public static readonly Color IceEdge = new Color(.56f, .90f, 1f);
    public static readonly Color PlainEdge = new Color(.55f, .47f, .72f);
    public static readonly Color DangerEdge = new Color(1f, .38f, .36f);
    public static readonly Color Good = new Color(.5f, .93f, .66f);
    public static readonly Color Bad = new Color(1f, .56f, .5f);

    private static Font title, body, bold;
    private static Sprite fill, edge, fade, vignette, disc;
    private static readonly Sprite[] elementIcons = new Sprite[6];
    private static readonly Sprite[] pieceIcons = new Sprite[7];
    private static Canvas hud;

    /// <summary>Lets the playtest tool check any screen shape. Null in normal play.</summary>
    public static Vector2? ScreenOverride;
    public static Vector2 ScreenSize { get { return ScreenOverride ?? new Vector2(Screen.width, Screen.height); } }
    public static float Aspect { get { Vector2 s = ScreenSize; return s.x / Mathf.Max(1f, s.y); } }
    public const float HudPortraitWidth = 860f;
    public static bool Portrait { get { return Aspect < 1f; } }

    /// <summary>A phone held sideways: little height, so text is larger and long screens scroll.</summary>
    public static bool Compact { get { return PlatformDetector.IsMobile && Aspect > 1.5f; } }

    public static Font TitleFont { get { return title != null ? title : title = LoadFont("CinzelDecorative-Black"); } }
    public static Font BodyFont { get { return body != null ? body : body = LoadFont("AlegreyaSans-Medium"); } }
    public static Font BoldFont { get { return bold != null ? bold : bold = LoadFont("AlegreyaSans-Bold"); } }

    private static Font LoadFont(string n)
    {
        Font f = Resources.Load<Font>("Elemental/Fonts/" + n);
        return f != null ? f : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }

    public static string Hex(Color c) { return ColorUtility.ToHtmlStringRGB(c); }

    public static Sprite ElementIcon(int element)
    {
        string[] names = { null, "fire", "earth", "lightning", "ice", "shadow" };
        if (element < 1 || element > 5) return null;
        if (elementIcons[element] == null) elementIcons[element] = LoadSprite("Elemental/UI/" + names[element]);
        return elementIcons[element];
    }

    public static Sprite PieceIcon(int pieceType)
    {
        if (pieceType < 1 || pieceType > 6) return null;
        if (pieceIcons[pieceType] == null) pieceIcons[pieceType] = Resources.Load<Sprite>(PieceIndexHelper.GetIconResourcePath(pieceType));
        return pieceIcons[pieceType];
    }

    /// <summary>Load a texture as a sprite, however it was imported.</summary>
    public static Sprite LoadSprite(string path)
    {
        Sprite s = Resources.Load<Sprite>(path);
        if (s != null) return s;
        Texture2D t = Resources.Load<Texture2D>(path);
        return t == null ? null : Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(.5f, .5f), 100);
    }

    // ---------- canvases ----------

    public static void Scale(Canvas canvas)
    {
        CanvasScaler s = canvas.GetComponent<CanvasScaler>();
        if (s == null) s = canvas.gameObject.AddComponent<CanvasScaler>();
        s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        // Expand keeps every layout at least this large in both directions, whatever the screen shape
        s.referenceResolution = Portrait ? (canvas.name == "HudCanvas" ? new Vector2(HudPortraitWidth, 1528) : new Vector2(960, 1706)) : Compact ? new Vector2(1480, 832) : new Vector2(1920, 1080);
        s.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
    }

    public static Canvas NewCanvas(string name, int order)
    {
        GameObject o = new GameObject(name);
        Canvas c = o.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = order;
        Scale(c); o.AddComponent<GraphicRaycaster>();
        if (EventSystem.current == null && Object.FindFirstObjectByType<EventSystem>() == null)
        {
            GameObject e = new GameObject("EventSystem"); e.AddComponent<EventSystem>(); e.AddComponent<InputSystemUIInputModule>();
        }
        return c;
    }

    /// <summary>The canvas for everything on screen during a match. Created on first use in each scene.</summary>
    public static Canvas Hud { get { return hud != null ? hud : hud = NewCanvas("HudCanvas", 50); } }

    /// <summary>Throw the match canvas away; it is created afresh on next use.</summary>
    public static void DropHud() { if (hud != null) Object.DestroyImmediate(hud.gameObject); hud = null; }

    /// <summary>Parent for match UI, kept clear of notches and rounded corners.</summary>
    public static RectTransform HudRoot
    {
        get
        {
            Transform t = Hud.transform.Find("SafeArea/Frame");
            if (t != null) return (RectTransform)t;
            RectTransform safe = Fill(Hud.transform, "SafeArea"); safe.gameObject.AddComponent<SafeAreaHandler>();
            RectTransform r = Fill(safe, "Frame"); r.gameObject.AddComponent<FrameLimiter>(); return r;
        }
    }

    /// <summary>True when the pointer is over a match button or panel, so the click must not also reach the board.</summary>
    public static bool PointerOverHud(Vector2 screen)
    {
        if (hud == null || EventSystem.current == null) return false;
        var hits = new System.Collections.Generic.List<RaycastResult>();
        hud.GetComponent<GraphicRaycaster>().Raycast(new PointerEventData(EventSystem.current) { position = screen }, hits);
        return hits.Count > 0;
    }

    /// <summary>Child of a full-screen menu page that stays clear of notches.</summary>
    public static RectTransform SafePage(Transform parent) { RectTransform r = Fill(parent, "Safe"); r.gameObject.AddComponent<SafeAreaHandler>(); return r; }

    /// <summary>The object to destroy to remove a page made with MainMenuUI.Page.</summary>
    public static GameObject PageRoot(Transform content)
    {
        while (content.name != "Safe") content = content.parent;
        return content.gameObject;
    }

    // ---------- layout ----------

    public static RectTransform Rect(Transform parent, string name, Vector2 min, Vector2 max, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        GameObject o = new GameObject(name, typeof(RectTransform)); o.transform.SetParent(parent, false);
        RectTransform r = (RectTransform)o.transform; r.anchorMin = min; r.anchorMax = max; r.pivot = pivot; r.anchoredPosition = pos; r.sizeDelta = size;
        return r;
    }

    /// <summary>Fixed-size box whose anchor and pivot are the same point of the parent, such as (1,0) for bottom right.</summary>
    public static RectTransform Pin(Transform parent, string name, Vector2 at, Vector2 pos, Vector2 size) { return Rect(parent, name, at, at, at, pos, size); }

    public static RectTransform Fill(Transform parent, string name, float left = 0, float bottom = 0, float right = 0, float top = 0)
    {
        RectTransform r = Rect(parent, name, Vector2.zero, Vector2.one, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
        r.offsetMin = new Vector2(left, bottom); r.offsetMax = new Vector2(-right, -top);
        return r;
    }

    public static VerticalLayoutGroup Column(RectTransform r, float gap, int pad = 0, TextAnchor align = TextAnchor.UpperLeft)
    {
        VerticalLayoutGroup g = r.gameObject.AddComponent<VerticalLayoutGroup>(); Setup(g, gap, pad, align); return g;
    }

    public static HorizontalLayoutGroup Row(RectTransform r, float gap, int pad = 0, TextAnchor align = TextAnchor.MiddleLeft)
    {
        HorizontalLayoutGroup g = r.gameObject.AddComponent<HorizontalLayoutGroup>(); Setup(g, gap, pad, align); return g;
    }

    private static void Setup(HorizontalOrVerticalLayoutGroup g, float gap, int pad, TextAnchor align)
    {
        g.spacing = gap; g.padding = new RectOffset(pad, pad, pad, pad); g.childAlignment = align;
        g.childControlWidth = g.childControlHeight = true; g.childForceExpandWidth = g is VerticalLayoutGroup; g.childForceExpandHeight = false;
    }

    /// <summary>Empty layout child, usually turned into a row or column.</summary>
    public static RectTransform Item(Transform parent, string name, float height = -1, float width = -1, float flex = -1)
    {
        RectTransform r = Rect(parent, name, Vector2.zero, Vector2.one, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
        Size(r, height, width, flex); return r;
    }

    public static void Size(Component c, float height = -1, float width = -1, float flexWidth = -1)
    {
        LayoutElement e = c.GetComponent<LayoutElement>(); if (e == null) e = c.gameObject.AddComponent<LayoutElement>();
        if (height >= 0) e.minHeight = e.preferredHeight = height;
        if (width >= 0) e.minWidth = e.preferredWidth = width;
        if (flexWidth >= 0) e.flexibleWidth = flexWidth;
    }

    public static void FitHeight(RectTransform r) { r.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize; }

    // ---------- pieces of UI ----------

    public static Image Panel(RectTransform r, Color edgeColor, float alpha = -1)
    {
        Image i = r.gameObject.AddComponent<Image>(); i.sprite = FillSprite; i.type = Image.Type.Sliced;
        Color c = PanelFill; if (alpha >= 0) c.a = alpha; i.color = c;
        Edge(r, edgeColor); return i;
    }

    /// <summary>Give an existing Image the tile look; Mark() then switches its selected state.</summary>
    public static void Tile(RectTransform r)
    {
        Image i = r.GetComponent<Image>(); i.sprite = FillSprite; i.type = Image.Type.Sliced; Edge(r, PlainEdge);
    }

    public static Image Edge(RectTransform r, Color c)
    {
        RectTransform e = Fill(r, "Edge"); e.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        Image i = e.gameObject.AddComponent<Image>(); i.sprite = EdgeSprite; i.type = Image.Type.Sliced; i.color = c; i.raycastTarget = false; i.fillCenter = false;
        return i;
    }

    public static Text Label(Transform parent, string name, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleLeft, bool strong = false, bool heading = false)
    {
        GameObject o = new GameObject(name, typeof(RectTransform)); o.transform.SetParent(parent, false);
        Text t = o.AddComponent<Text>(); t.font = heading ? TitleFont : strong ? BoldFont : BodyFont; t.fontSize = size; t.color = color; t.alignment = align;
        t.text = text; t.supportRichText = true; t.raycastTarget = false; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.lineSpacing = .95f;
        return t;
    }

    public static void Stretch(Component c, float x = 0, float y = 0)
    {
        RectTransform r = (RectTransform)c.transform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(x, y); r.offsetMax = new Vector2(-x, -y);
    }

    public static Image Icon(Transform parent, Sprite sprite, float size, Color color)
    {
        RectTransform r = Item(parent, "Icon", size, size); r.sizeDelta = new Vector2(size, size);
        Image i = r.gameObject.AddComponent<Image>(); i.sprite = sprite; i.color = color; i.preserveAspect = true; i.raycastTarget = false; i.enabled = sprite != null;
        return i;
    }

    public static Color EdgeOf(ButtonStyle s) { return s == ButtonStyle.Primary ? FireEdge : s == ButtonStyle.Cool ? IceEdge : s == ButtonStyle.Danger ? DangerEdge : PlainEdge; }

    /// <summary>A button. Pass an element id to show its icon beside the label.</summary>
    public static Button Button(Transform parent, string name, string label, ButtonStyle style, UnityAction onClick, int element = 0, int size = 30, float height = 66)
    {
        RectTransform r = Item(parent, name, height); r.sizeDelta = new Vector2(260, height);
        Color e = EdgeOf(style);
        Image bg = r.gameObject.AddComponent<Image>(); bg.sprite = FillSprite; bg.type = Image.Type.Sliced;
        bg.color = style == ButtonStyle.Plain ? new Color(.115f, .078f, .19f, .97f) : Color.Lerp(new Color(.06f, .035f, .1f), e, .22f);
        Edge(r, e);
        Button b = r.gameObject.AddComponent<Button>(); b.targetGraphic = bg; Tint(b);
        if (onClick != null) b.onClick.AddListener(onClick);
        HorizontalLayoutGroup g = Row(r, 14, 0, TextAnchor.MiddleCenter); g.padding = new RectOffset(22, 22, 4, 4);
        if (element > 0) Icon(r, ElementIcon(element), size * 1.05f, ElementalStyle.UIColor(element));
        Label(r, "Label", label, size, Ink, TextAnchor.MiddleCenter, true).horizontalOverflow = HorizontalWrapMode.Overflow;
        return b;
    }

    public static void Tint(Button b)
    {
        ColorBlock c = b.colors; c.colorMultiplier = 2f; c.normalColor = new Color(.5f, .5f, .5f); c.highlightedColor = new Color(.82f, .82f, .82f);
        c.selectedColor = new Color(.74f, .74f, .74f); c.pressedColor = new Color(.36f, .36f, .36f); c.disabledColor = new Color(.26f, .26f, .26f, .55f); c.fadeDuration = .08f;
        b.colors = c;
    }

    public static Text LabelOf(Button b) { return b.GetComponentInChildren<Text>(true); }

    /// <summary>Show or clear the selected look on a button or tile.</summary>
    public static void Mark(Component c, bool on, Color color)
    {
        Transform t = c.transform.Find("Edge"); if (t == null) return;
        Image i = t.GetComponent<Image>(); i.color = on ? color : new Color(PlainEdge.r, PlainEdge.g, PlainEdge.b, .45f);
        Image bg = c.GetComponent<Image>(); if (bg != null) bg.color = on ? Color.Lerp(new Color(.06f, .035f, .1f, .97f), color, .3f) : new Color(.09f, .06f, .155f, .94f);
    }

    public static InputField Input(Transform parent, string name, string hint, int limit, int size = 28)
    {
        RectTransform r = Item(parent, name, 64); Panel(r, PlainEdge);
        InputField f = r.gameObject.AddComponent<InputField>(); f.characterLimit = limit;
        Text t = Label(r, "Text", "", size, Ink); Stretch(t, 20, 6); t.supportRichText = false; f.textComponent = t;
        Text h = Label(r, "Hint", hint, size, new Color(Muted.r, Muted.g, Muted.b, .75f)); Stretch(h, 20, 6); f.placeholder = h;
        f.caretColor = Gold; f.customCaretColor = true; f.selectionColor = new Color(1, .6f, .2f, .4f);
        return f;
    }

    /// <summary>Vertical scroll area. Returns the content column to fill.</summary>
    public static RectTransform Scroll(RectTransform area, float gap, int pad, out ScrollRect scroll)
    {
        scroll = area.gameObject.AddComponent<ScrollRect>(); scroll.horizontal = false; scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 40;
        RectTransform view = Fill(area, "View", 0, 0, 16); view.gameObject.AddComponent<RectMask2D>(); Image hit = view.gameObject.AddComponent<Image>(); hit.color = Color.clear;
        RectTransform c = Rect(view, "Content", new Vector2(0, 1), Vector2.one, new Vector2(.5f, 1), Vector2.zero, Vector2.zero);
        Column(c, gap, pad); FitHeight(c);
        RectTransform bar = Rect(area, "Bar", new Vector2(1, 0), Vector2.one, new Vector2(1, .5f), new Vector2(-3, 0), new Vector2(8, -12));
        bar.gameObject.AddComponent<Image>().color = new Color(1, 1, 1, .06f);
        RectTransform knob = Fill(bar, "Knob"); Image k = knob.gameObject.AddComponent<Image>(); k.color = new Color(PlainEdge.r, PlainEdge.g, PlainEdge.b, .85f);
        Scrollbar sb = bar.gameObject.AddComponent<Scrollbar>(); sb.direction = Scrollbar.Direction.BottomToTop; sb.handleRect = knob; sb.targetGraphic = k;
        scroll.viewport = view; scroll.content = c; scroll.verticalScrollbar = sb; scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        return c;
    }

    /// <summary>Scrolling area whose content the caller lays out. Scrolls only when the content is taller than the screen.</summary>
    public static RectTransform ScrollArea(RectTransform area)
    {
        ScrollRect s = area.gameObject.AddComponent<ScrollRect>(); s.horizontal = false; s.movementType = ScrollRect.MovementType.Clamped; s.scrollSensitivity = 40;
        RectTransform view = Fill(area, "View"); view.gameObject.AddComponent<RectMask2D>().padding = new Vector4(-8, -8, -8, -8); view.gameObject.AddComponent<Image>().color = Color.clear;
        RectTransform c = Rect(view, "Content", new Vector2(0, 1), Vector2.one, new Vector2(.5f, 1), Vector2.zero, Vector2.zero); FitHeight(c);
        s.viewport = view; s.content = c; return c;
    }

    /// <summary>Dimmed full screen with a centred panel. Returns the panel's column; the overlay itself is its parent.</summary>
    public static RectTransform Dialog(Transform parent, string name, string heading, float width, Color edgeColor)
    {
        RectTransform o = Fill(parent, name); o.gameObject.AddComponent<Image>().color = new Color(.02f, .01f, .05f, .72f);
        RectTransform p = Pin(o, "Panel", new Vector2(.5f, .5f), Vector2.zero, new Vector2(Mathf.Min(width, Portrait ? 800 : 1400), 100)); Panel(p, edgeColor, 1f);
        Column(p, 16, 40, TextAnchor.UpperCenter); FitHeight(p);
        if (!string.IsNullOrEmpty(heading)) Label(p, "Heading", heading, 46, Gold, TextAnchor.MiddleCenter, false, true);
        return p;
    }

    /// <summary>Put a top-left pivoted box beside the pointer and keep all of it on screen, at any resolution.</summary>
    public static void PlaceNearPointer(RectTransform box, Vector2 pointer)
    {
        LayoutRebuilder.ForceRebuildLayoutImmediate(box);
        float s = box.lossyScale.x, w = box.rect.width * s, h = box.rect.height * s, gap = 22f * s;
        float x = pointer.x + gap + w > Screen.width ? pointer.x - gap - w : pointer.x + gap;
        float y = pointer.y - gap;
        box.position = new Vector3(Mathf.Max(4, x), Mathf.Clamp(y, h + 4, Screen.height - 4), 0);
    }

    /// <summary>Put keyboard and gamepad focus on a control when its screen opens.</summary>
    public static void Focus(Component c)
    {
        if (c != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(c.gameObject);
    }

    // ---------- generated sprites ----------

    private static Sprite FillSprite { get { return fill != null ? fill : fill = Rounded(false); } }
    private static Sprite EdgeSprite { get { return edge != null ? edge : edge = Rounded(true); } }

    /// <summary>White fading from solid on the left to clear on the right.</summary>
    public static Sprite FadeRight
    {
        get
        {
            if (fade != null) return fade;
            Texture2D t = new Texture2D(128, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            for (int x = 0; x < 128; x++) t.SetPixel(x, 0, new Color(1, 1, 1, Mathf.SmoothStep(1, 0, x / 127f)));
            t.Apply();
            return fade = Sprite.Create(t, new Rect(0, 0, 128, 1), new Vector2(.5f, .5f));
        }
    }

    /// <summary>White edges fading to a clear centre, for danger flashes.</summary>
    public static Sprite Vignette
    {
        get
        {
            if (vignette != null) return vignette;
            const int n = 96; Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float u = (x + .5f) / n * 2 - 1, v = (y + .5f) / n * 2 - 1; t.SetPixel(x, y, new Color(1, 1, 1, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.55f, 1.35f, Mathf.Sqrt(u * u + v * v))))); }
            t.Apply(); return vignette = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(.5f, .5f));
        }
    }

    /// <summary>Soft-edged white circle.</summary>
    public static Sprite Disc
    {
        get
        {
            if (disc != null) return disc;
            const int n = 64; Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01((n * .5f - 1 - Vector2.Distance(new Vector2(x + .5f, y + .5f), Vector2.one * n * .5f)) * .5f)));
            t.Apply(); return disc = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(.5f, .5f));
        }
    }

    private static Sprite Rounded(bool outline)
    {
        const int n = 48; const float r = 11f, w = 2.6f;
        Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = Mathf.Max(0, Mathf.Abs(x + .5f - n / 2f) - (n / 2f - r - .5f)), dy = Mathf.Max(0, Mathf.Abs(y + .5f - n / 2f) - (n / 2f - r - .5f));
                float inX = n / 2f - .5f - Mathf.Abs(x + .5f - n / 2f), inY = n / 2f - .5f - Mathf.Abs(y + .5f - n / 2f);
                float d = dx > 0 && dy > 0 ? r - Mathf.Sqrt(dx * dx + dy * dy) : Mathf.Min(inX, inY); // distance inside the edge
                float a = Mathf.Clamp01(d + .5f); if (outline) a *= Mathf.Clamp01(w - d + .5f);
                t.SetPixel(x, y, new Color(1, 1, 1, a));
            }
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, Vector4.one * 16);
    }
}
