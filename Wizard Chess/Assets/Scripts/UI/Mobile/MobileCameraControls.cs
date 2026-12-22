using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// On-screen camera view buttons for mobile devices.
/// Shows 3 buttons in the bottom-left corner (White/Black/Top views).
/// Only visible when PlatformDetector.IsMobile is true.
/// </summary>
public class MobileCameraControls : MonoBehaviour, IHudPart
{
    private GameObject container;
    private CameraMove cameraMove;
    private bool isInitialized;

    void Start()
    {
        // Only show on mobile platforms
        if (!PlatformDetector.IsMobile)
        {
            enabled = false;
            return;
        }

        // Don't show in online matches (camera is locked to player perspective)
        if (MatchConfig.isOnlineMatch)
        {
            enabled = false;
            return;
        }

        Initialize();
    }

    private void Initialize()
    {
        if (isInitialized) return;

        cameraMove = FindFirstObjectByType<CameraMove>();
        if (cameraMove == null)
        {
            Debug.LogWarning("[MobileCameraControls] CameraMove not found, disabling controls");
            enabled = false;
            return;
        }

        CreateUI();
        isInitialized = true;
    }

    public void BuildHud() { if (isInitialized) CreateUI(); }

    private void CreateUI()
    {
        RectTransform r = UIKit.Pin(UIKit.HudRoot, "MobileCameraControls", UIKit.Portrait ? Vector2.zero : new Vector2(1, 0), new Vector2(UIKit.Portrait ? 28 : -28, UIKit.Portrait ? 28 : 104), new Vector2(UIKit.Portrait ? 456 : 420, 72)); container = r.gameObject;
        UIKit.Row(r, 12).childForceExpandWidth = true;
        string[] names = { "White", "Black", "Top" };
        for (int i = 0; i < 3; i++) { int view = i + 1; UIKit.Size(UIKit.Button(r, names[i] + "View", names[i], ButtonStyle.Plain, () => OnCameraViewClicked(view), 0, 27, 72), 72, -1, 1); }
    }

    // On wide screens the buttons sit on the right, above the log or its button, so they never cover the board
    void Update()
    {
        if (container == null || UIKit.Portrait) return;
        ((RectTransform)container.transform).anchoredPosition = new Vector2(-28, GameLogUI.LogShown ? 374 : 104);
    }

    private void OnCameraViewClicked(int viewIndex)
    {
        // Trigger haptic feedback
        HapticFeedback.SelectionVibrate();

        // Call camera move directly (since we have a reference)
        switch (viewIndex)
        {
            case 1:
                cameraMove.Player1Move();
                break;
            case 2:
                cameraMove.Player2Move();
                break;
            case 3:
                cameraMove.TopMove();
                break;
        }
    }

    /// <summary>
    /// Show or hide the camera controls.
    /// </summary>
    public void SetVisible(bool visible)
    {
        if (container != null)
        {
            container.SetActive(visible);
        }
    }

    void OnDestroy()
    {
        if (container != null)
        {
            Destroy(container);
        }
    }
}
