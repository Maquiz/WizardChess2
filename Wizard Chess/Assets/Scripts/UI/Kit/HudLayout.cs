using UnityEngine;

/// <summary>A match UI component that can build its part of the HUD again, after a phone is turned.</summary>
public interface IHudPart { void BuildHud(); }

/// <summary>Watches for the screen turning between portrait and landscape and rebuilds the match HUD for the new shape.</summary>
public class HudLayout : MonoBehaviour
{
    private bool portrait;

    void Start() { portrait = UIKit.Portrait; }

    void Update() { if (UIKit.Portrait != portrait) Rebuild(); }

    public void Rebuild()
    {
        portrait = UIKit.Portrait;
        InGameMenuUI menu = GetComponent<InGameMenuUI>(); if (menu != null) menu.CloseMenu();
        UIKit.DropHud();
        foreach (IHudPart p in GetComponents<IHudPart>()) p.BuildHud();
    }
}
