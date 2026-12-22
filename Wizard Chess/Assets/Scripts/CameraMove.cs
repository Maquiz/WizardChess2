using UnityEngine;
using System.Collections;
using DG.Tweening;

/// <summary>
/// Handles camera movement between different viewpoints.
/// Input: Keyboard 1/2/3 on desktop, on-screen buttons on mobile.
/// Camera switching is disabled in online matches (each player sees their own perspective).
/// Adjusts camera position for portrait vs landscape aspect ratios.
/// </summary>
public class CameraMove : MonoBehaviour
{
    public Transform C; // Camera transform

    private IInputService inputService;
    private Camera cam;
    private int currentView = 1; // Track current view for aspect ratio changes

    // Portrait mode requires camera further back to fit the board
    private bool IsPortrait => UIKit.Portrait;
    private float lastAspect;

    void Start()
    {
        // Initialize DOTween (needs to be done only once).
        DOTween.Init(false, true, LogBehaviour.ErrorsOnly);

        // Always drive the camera the player looks through, whatever C was set to in the scene
        if (Camera.main != null) C = Camera.main.transform;
        cam = C.GetComponent<Camera>();
        lastAspect = UIKit.Aspect;

        // Subscribe to camera view events from input service
        inputService = InputServiceLocator.Current;
        if (inputService != null)
        {
            inputService.OnCameraViewRequested += OnCameraViewRequested;
        }

        ShowSide(MatchConfig.isOnlineMatch ? MatchConfig.localPlayerColor : ChessConstants.WHITE);
    }

    void Update()
    {
        // Window resized or device turned
        if (Mathf.Abs(UIKit.Aspect - lastAspect) > .01f)
        {
            lastAspect = UIKit.Aspect;
            RefreshCameraPosition();
        }
    }

    /// <summary>
    /// Refresh camera position for current aspect ratio without animation.
    /// </summary>
    private void RefreshCameraPosition()
    {
        switch (currentView)
        {
            case 1: SetPlayer1Position(false); break;
            case 2: SetPlayer2Position(false); break;
            case 3: SetTopPosition(false); break;
        }
    }

    void OnDestroy()
    {
        // Unsubscribe from input events
        if (inputService != null)
        {
            inputService.OnCameraViewRequested -= OnCameraViewRequested;
        }
    }

    /// <summary>
    /// Handle camera view request from input service.
    /// </summary>
    private void OnCameraViewRequested(int viewIndex)
    {
        // Block camera switching in online matches
        if (MatchConfig.isOnlineMatch) return;

        switch (viewIndex)
        {
            case 1:
                Player1Move();
                break;
            case 2:
                Player2Move();
                break;
            case 3:
                TopMove();
                break;
        }
    }

    /// <summary>
    /// Move camera to White player's perspective.
    /// </summary>
    public void Player1Move()
    {
        if (MatchConfig.isOnlineMatch) return;
        currentView = 1;
        SetPlayer1Position(true);
    }

    private void SetPlayer1Position(bool animate) { SetSideView(1f, animate); }

    /// <summary>
    /// Move camera to Black player's perspective.
    /// </summary>
    public void Player2Move()
    {
        if (MatchConfig.isOnlineMatch) return;
        currentView = 2;
        SetPlayer2Position(true);
    }

    private void SetPlayer2Position(bool animate) { SetSideView(-1f, animate); }

    // Centre of the 8x8 board: squares sit at 0-7 on x and z
    private static readonly Vector3 BoardCenter = new Vector3(3.5f, .5f, 3.5f);

    /// <summary>
    /// Angled view from one player's side. side is +1 for White (rows 6-7, high z) and -1 for Black.
    /// Moves in as close as it can while the whole board stays inside the part of the screen the panels leave free.
    /// </summary>
    private void SetSideView(float side, bool animate)
    {
        IsTopView = false;
        const float fov = 31f;
        float lift = (IsPortrait ? 56f : 36f) * Mathf.Deg2Rad; // steeper on tall screens, where there is height to use
        Quaternion rot = Quaternion.LookRotation(new Vector3(0f, -Mathf.Sin(lift), -Mathf.Cos(lift) * side));
        Rect free = FreeArea(); float near = 6f, far = 90f; Vector3 pos = Vector3.zero;
        for (int i = 0; i < 22; i++)
        {
            float d = (near + far) * .5f; bool fits; pos = Frame(d, rot, free, fov, out fits);
            if (fits) far = d; else near = d;
        }
        bool ok; pos = Frame(far, rot, free, fov, out ok);
        if (cam != null)
        {
            cam.orthographic = false;
            cam.fieldOfView = fov;
        }
        Place(pos, rot, animate);
    }

    /// <summary>Screen area not covered by panels, in viewport units.</summary>
    private Rect FreeArea()
    {
        float a = UIKit.Aspect;
        if (IsPortrait) { float tall = Mathf.Max(UIKit.HudPortraitWidth / a, 1528f); return Rect.MinMaxRect(.015f, 440f / tall, .985f, 1f - 150f / tall); }
        float high = UIKit.Compact ? 832f : 1080f, wide = high * a, least = UIKit.Compact ? 1480f : 1920f;
        if (wide < least) { wide = least; high = wide / a; }
        float gutter = Mathf.Max(0f, wide - high * 2.2f) * .5f;               // matches the HUD's FrameLimiter
        return Rect.MinMaxRect(.012f, .03f, 1f - (gutter + 474f) / wide, UIKit.Compact ? .93f : .97f);
    }

    /// <summary>Camera position at a distance, slid sideways and up so the board sits in the free area.</summary>
    private Vector3 Frame(float d, Quaternion rot, Rect free, float fov, out bool fits)
    {
        float t = Mathf.Tan(fov * .5f * Mathf.Deg2Rad), a = UIKit.Aspect; Quaternion inv = Quaternion.Inverse(rot);
        Vector3 pos = BoardCenter - rot * Vector3.forward * d; Vector2 min = Vector2.zero, max = Vector2.one;
        for (int pass = 0; pass < 5; pass++)
        {
            min = Vector2.one * 99f; max = Vector2.one * -99f;
            for (int i = 0; i < 8; i++)
            {
                // The rim's four corners, and the tops of the pieces on the outer squares
                bool top = i >= 4; float e = top ? 3.9f : 4.4f;
                Vector3 p = inv * (new Vector3(3.5f + ((i & 1) == 0 ? -e : e), top ? 1.95f : .3f, 3.5f + ((i & 2) == 0 ? -e : e)) - pos);
                Vector2 v = new Vector2(p.x / (p.z * t * a), p.y / (p.z * t)) * .5f + Vector2.one * .5f;
                min = Vector2.Min(min, v); max = Vector2.Max(max, v);
            }
            float half = (max.x - min.x) * .5f;
            float wantX = Mathf.Clamp(.5f, Mathf.Min(free.xMin + half, free.center.x), Mathf.Max(free.xMax - half, free.center.x)); // centred when there is room
            Vector2 off = (min + max) * .5f - new Vector2(wantX, free.center.y);
            pos += rot * new Vector3(off.x * 2f * d * t * a, off.y * 2f * d * t, 0f);
        }
        fits = max.x - min.x <= free.width && max.y - min.y <= free.height;
        return pos;
    }

    private void Place(Vector3 pos, Quaternion rot, bool animate)
    {
        C.DOKill();
        if (animate)
        {
            C.DOMove(pos, .7f).SetEase(Ease.InOutQuad);
            C.DORotateQuaternion(rot, .7f).SetEase(Ease.InOutQuad);
        }
        else
        {
            C.SetPositionAndRotation(pos, rot);
        }
    }

    /// <summary>True while looking straight down. The flat piece icons only show in this view.</summary>
    public static bool IsTopView { get; private set; }

    /// <summary>Snap to a player's side without animating. Used at match start and online.</summary>
    public void ShowSide(int color)
    {
        if (Camera.main != null) C = Camera.main.transform;
        if (cam == null) cam = C.GetComponent<Camera>();
        currentView = color == ChessConstants.BLACK ? 2 : 1;
        SetSideView(color == ChessConstants.BLACK ? -1f : 1f, false);
    }

    /// <summary>
    /// Move camera to top-down perspective.
    /// </summary>
    public void TopMove()
    {
        if (MatchConfig.isOnlineMatch) return;
        currentView = 3;
        SetTopPosition(true);
    }

    private void SetTopPosition(bool animate)
    {
        IsTopView = true; Vector3 shift = Vector3.zero;
        if (cam != null)
        {
            Rect free = FreeArea(); float a = UIKit.Aspect;
            float size = Mathf.Max(4.75f / free.height, 4.75f / (free.width * a)), half = 4.7f / (2f * size * a);
            float x = Mathf.Clamp(.5f, Mathf.Min(free.xMin + half, free.center.x), Mathf.Max(free.xMax - half, free.center.x));
            cam.orthographic = true;
            cam.orthographicSize = size;
            // Screen right is -x and screen up is -z in this view
            shift = new Vector3((x - .5f) * 2f * size * a, 0f, (free.center.y - .5f) * 2f * size);
        }
        // White at the bottom of the screen
        Place(BoardCenter + shift + Vector3.up * 11.5f, Quaternion.LookRotation(Vector3.down, Vector3.back), animate);
    }
}
