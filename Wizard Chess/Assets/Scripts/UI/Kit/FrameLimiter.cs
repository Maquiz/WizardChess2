using UnityEngine;

/// <summary>Keeps a full-screen area no wider than a given shape, centred, so ultrawide screens do not push panels to the far edges.</summary>
public class FrameLimiter : MonoBehaviour
{
    public float maxAspect = 2.2f;
    private Vector2 last;

    void OnEnable() { Apply(); }
    void Update() { Vector2 p = ((RectTransform)transform.parent).rect.size; if (p != last) Apply(); }

    public void Apply()
    {
        RectTransform r = (RectTransform)transform; last = ((RectTransform)transform.parent).rect.size;
        float spare = Mathf.Max(0, last.x - last.y * maxAspect) * .5f;
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(spare, 0); r.offsetMax = new Vector2(-spare, 0);
    }
}
