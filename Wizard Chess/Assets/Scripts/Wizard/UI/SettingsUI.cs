using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

/// <summary>
/// Reusable settings panel with resolution selector and fullscreen/windowed toggle.
/// Created at runtime and shown as a fullscreen overlay. Used by both MainMenuUI and InGameMenuUI.
/// On mobile: hides resolution/fullscreen options (locked to device), shows haptic feedback toggle instead.
/// </summary>
public class SettingsUI : MonoBehaviour
{
    private GameObject overlay;
    private Text resolutionText, volumeText;
    private Button fullscreenBtn, windowedBtn, hapticOnBtn, hapticOffBtn, backBtn;
    private System.Action onClose;

    private List<Resolution> uniqueResolutions;
    private int currentResolutionIndex;

    private const string VolumeKey = "SoundVolume";

    /// <summary>Apply the saved sound volume. Runs once when the game starts.</summary>
    [RuntimeInitializeOnLoadMethod]
    private static void LoadVolume() { AudioListener.volume = PlayerPrefs.GetFloat(VolumeKey, .8f); }

    public bool IsVisible => overlay != null && overlay.activeSelf;

    public void Init(Canvas canvas, System.Action closeCallback)
    {
        onClose = closeCallback;
        CollectResolutions();
        CreateUI(canvas);
        overlay.SetActive(false);
    }

    public void Show()
    {
        RefreshState();
        overlay.transform.SetAsLastSibling();
        overlay.SetActive(true);
        UIKit.Focus(backBtn);
    }

    public void Hide()
    {
        if (overlay != null) overlay.SetActive(false);
    }

    // ========== Resolution Collection ==========

    private void CollectResolutions()
    {
        uniqueResolutions = new List<Resolution>();

        // Skip on mobile - resolution is locked
        if (PlatformDetector.IsMobile) return;

        HashSet<string> seen = new HashSet<string>();

        Resolution[] all = Screen.resolutions;
        for (int i = 0; i < all.Length; i++)
        {
            string key = all[i].width + "x" + all[i].height;
            if (!seen.Contains(key))
            {
                seen.Add(key);
                uniqueResolutions.Add(all[i]);
            }
        }

        // Find current resolution
        currentResolutionIndex = uniqueResolutions.Count - 1;
        for (int i = 0; i < uniqueResolutions.Count; i++)
        {
            if (uniqueResolutions[i].width == Screen.width
                && uniqueResolutions[i].height == Screen.height)
            {
                currentResolutionIndex = i;
                break;
            }
        }
    }

    // ========== UI Creation ==========

    private void CreateUI(Canvas canvas)
    {
        RectTransform p = UIKit.Dialog(canvas.transform, "SettingsOverlay", "Settings", UIKit.Portrait ? 880 : 720, UIKit.PlainEdge); overlay = p.parent.gameObject;
        volumeText = Stepper(p, "Sound volume", () => ChangeVolume(-.1f), () => ChangeVolume(.1f));
        if (PlatformDetector.IsMobile) Choice(p, "Vibration", "On", OnHapticOnClicked, "Off", OnHapticOffClicked, out hapticOnBtn, out hapticOffBtn);
        else
        {
            resolutionText = Stepper(p, "Resolution", OnResolutionLeft, OnResolutionRight);
            Choice(p, "Display", "Fullscreen", OnFullscreenClicked, "Windowed", OnWindowedClicked, out fullscreenBtn, out windowedBtn);
        }
        UIKit.Item(p, "Gap", 8);
        backBtn = UIKit.Button(p, "BackButton", "Done", ButtonStyle.Primary, OnBackClicked);
    }

    private static Text Stepper(Transform p, string label, UnityEngine.Events.UnityAction less, UnityEngine.Events.UnityAction more)
    {
        UIKit.Label(p, label, label, 28, UIKit.Muted, TextAnchor.MiddleCenter);
        RectTransform row = UIKit.Item(p, label + "Row", 64); UIKit.Row(row, 14);
        UIKit.Size(UIKit.Button(row, "Less", "<", ButtonStyle.Plain, less, 0, 32, 64), 64, 84);
        Text t = UIKit.Label(row, "Value", "", 32, UIKit.Ink, TextAnchor.MiddleCenter, true); UIKit.Size(t, -1, -1, 1);
        UIKit.Size(UIKit.Button(row, "More", ">", ButtonStyle.Plain, more, 0, 32, 64), 64, 84);
        return t;
    }

    private static void Choice(Transform p, string label, string a, UnityEngine.Events.UnityAction fa, string b, UnityEngine.Events.UnityAction fb, out Button ba, out Button bb)
    {
        UIKit.Label(p, label, label, 28, UIKit.Muted, TextAnchor.MiddleCenter);
        RectTransform row = UIKit.Item(p, label + "Row", 64); UIKit.Row(row, 14).childForceExpandWidth = true;
        ba = UIKit.Button(row, a, a, ButtonStyle.Plain, fa, 0, 29, 64); bb = UIKit.Button(row, b, b, ButtonStyle.Plain, fb, 0, 29, 64); UIKit.Size(ba, 64, -1, 1); UIKit.Size(bb, 64, -1, 1);
    }

    private void ChangeVolume(float by)
    {
        AudioListener.volume = Mathf.Clamp01(Mathf.Round((AudioListener.volume + by) * 10f) / 10f);
        PlayerPrefs.SetFloat(VolumeKey, AudioListener.volume);
        RefreshState();
    }

    // ========== State ==========

    private void RefreshState()
    {
        volumeText.text = AudioListener.volume < .05f ? "Off" : Mathf.RoundToInt(AudioListener.volume * 100) + "%";
        if (PlatformDetector.IsMobile)
        {
            UpdateHapticButtons();
        }
        else
        {
            // Update resolution text
            if (resolutionText != null)
            {
                if (uniqueResolutions.Count > 0)
                {
                    Resolution r = uniqueResolutions[currentResolutionIndex];
                    resolutionText.text = r.width + " x " + r.height;
                }
                else
                {
                    resolutionText.text = Screen.width + " x " + Screen.height;
                }
            }

            // Update fullscreen/windowed highlight
            UpdateModeButtons();
        }
    }

    private void UpdateModeButtons()
    {
        if (fullscreenBtn == null || windowedBtn == null) return;

        bool isFs = Screen.fullScreen;
        UIKit.Mark(fullscreenBtn, isFs, UIKit.Gold);
        UIKit.Mark(windowedBtn, !isFs, UIKit.Gold);
    }

    private void UpdateHapticButtons()
    {
        if (hapticOnBtn == null || hapticOffBtn == null) return;

        UIKit.Mark(hapticOnBtn, HapticFeedback.Enabled, UIKit.Gold);
        UIKit.Mark(hapticOffBtn, !HapticFeedback.Enabled, UIKit.Gold);
    }

    // ========== Event Handlers ==========

    private void OnResolutionLeft()
    {
        if (uniqueResolutions.Count == 0) return;
        currentResolutionIndex--;
        if (currentResolutionIndex < 0)
            currentResolutionIndex = uniqueResolutions.Count - 1;
        ApplyResolution();
    }

    private void OnResolutionRight()
    {
        if (uniqueResolutions.Count == 0) return;
        currentResolutionIndex++;
        if (currentResolutionIndex >= uniqueResolutions.Count)
            currentResolutionIndex = 0;
        ApplyResolution();
    }

    private void ApplyResolution()
    {
        Resolution r = uniqueResolutions[currentResolutionIndex];
        Screen.SetResolution(r.width, r.height, Screen.fullScreen);
        RefreshState();
    }

    private void OnFullscreenClicked()
    {
        Screen.fullScreenMode = FullScreenMode.FullScreenWindow;
        Screen.fullScreen = true;
        UpdateModeButtons();
    }

    private void OnWindowedClicked()
    {
        Screen.fullScreenMode = FullScreenMode.Windowed;
        Screen.fullScreen = false;
        UpdateModeButtons();
    }

    private void OnHapticOnClicked()
    {
        HapticFeedback.Enabled = true;
        HapticFeedback.Vibrate(); // Give feedback that it's enabled
        UpdateHapticButtons();
    }

    private void OnHapticOffClicked()
    {
        HapticFeedback.Enabled = false;
        UpdateHapticButtons();
    }

    private void OnBackClicked()
    {
        Hide();
        if (onClose != null) onClose();
    }
}
