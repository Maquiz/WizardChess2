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
        lastAspect = (float)Screen.width / Screen.height;

        // Subscribe to camera view events from input service
        inputService = InputServiceLocator.Current;
        if (inputService != null)
        {
            inputService.OnCameraViewRequested += OnCameraViewRequested;
        }

        // Portrait phones start top-down, everything else starts behind the local player's army
        if (IsPortrait && !MatchConfig.isOnlineMatch)
        {
            currentView = 3;
            SetTopPosition(false);
        }
        else
        {
            ShowSide(MatchConfig.isOnlineMatch ? MatchConfig.localPlayerColor : ChessConstants.WHITE);
        }
    }

    void Update()
    {
        // Check for aspect ratio changes (e.g., device rotation)
        float currentAspect = (float)Screen.width / Screen.height;
        if (Mathf.Abs(currentAspect - lastAspect) > 0.1f)
        {
            lastAspect = currentAspect;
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
    /// Backs away on narrow screens so the whole board always fits.
    /// </summary>
    private void SetSideView(float side, bool animate)
    {
        IsTopView = false;
        const float fov = 31f;
        float aspect = UIKit.PortraitOverride == true ? .5625f : (float)Screen.width / Mathf.Max(1, Screen.height);
        float back = Mathf.Max(1f, 1.5f / aspect);
        // On wide screens slide the board left, clear of the panels on the right
        Vector3 aside = new Vector3(IsPortrait ? 0f : -.95f * side, 0f, 0f);
        Vector3 pos = BoardCenter + aside + new Vector3(0f, 8.4f, 11.6f * side) * back;
        Quaternion rot = Quaternion.LookRotation(BoardCenter + aside + new Vector3(0f, 0f, .35f * side) - pos);
        if (cam != null)
        {
            cam.orthographic = false;
            cam.fieldOfView = fov;
        }
        Place(pos, rot, animate);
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
        IsTopView = true;
        if (cam != null)
        {
            float aspect = UIKit.PortraitOverride == true ? .5625f : (float)Screen.width / Mathf.Max(1, Screen.height);
            cam.orthographic = true;
            cam.orthographicSize = Mathf.Max(4.9f, 4.5f / aspect);
        }
        // White at the bottom of the screen
        Place(BoardCenter + Vector3.up * 11.5f, Quaternion.LookRotation(Vector3.down, Vector3.back), animate);
    }
}
