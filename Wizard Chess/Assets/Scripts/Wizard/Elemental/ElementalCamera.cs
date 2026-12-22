using UnityEngine;

/// <summary>Glow and filmic colour for a camera, plus the small shake when a heavy piece lands.</summary>
[RequireComponent(typeof(Camera))]
public class ElementalCamera : MonoBehaviour
{
    public float threshold = 1f, strength = .28f;
    private Material mat;
    private Vector3 rest;
    private bool shifted;
    private readonly RenderTexture[] chain = new RenderTexture[5];

    void OnEnable() { GetComponent<Camera>().allowHDR = true; }

    void OnPreCull()
    {
        ElementalWorld w = ElementalWorld.Instance;
        if (w == null || w.Shake < .01f) return;
        float t = Time.time * 60f, k = w.Shake * .07f;
        rest = transform.position; shifted = true;
        transform.position = rest + transform.right * Mathf.Sin(t * 1.7f) * k + transform.up * Mathf.Sin(t * 2.3f + 1f) * k;
    }

    void OnPostRender() { if (shifted) { transform.position = rest; shifted = false; } }

    void OnRenderImage(RenderTexture src, RenderTexture dst)
    {
        if (mat == null)
        {
            Shader s = Shader.Find("Hidden/Elemental/Bloom");
            if (s == null || !s.isSupported) { Graphics.Blit(src, dst); return; }
            mat = new Material(s) { hideFlags = HideFlags.DontSave };
        }
        mat.SetFloat("_Threshold", threshold); mat.SetFloat("_Strength", strength);
        int w = src.width / 2, h = src.height / 2, n = 0;
        RenderTexture last = src;
        for (; n < (ElementalWorld.Lite ? 3 : chain.Length) && w > 8 && h > 8; n++, w /= 2, h /= 2)
        {
            chain[n] = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.DefaultHDR);
            chain[n].filterMode = FilterMode.Bilinear;
            Graphics.Blit(last, chain[n], mat, n == 0 ? 0 : 1);
            last = chain[n];
        }
        for (int i = n - 2; i >= 0; i--) Graphics.Blit(chain[i + 1], chain[i], mat, 2);
        mat.SetTexture("_Bloom", n > 0 ? chain[0] : Texture2D.blackTexture);
        Graphics.Blit(src, dst, mat, 3);
        for (int i = 0; i < n; i++) { RenderTexture.ReleaseTemporary(chain[i]); chain[i] = null; }
    }

    void OnDestroy() { if (mat != null) Destroy(mat); }
}
