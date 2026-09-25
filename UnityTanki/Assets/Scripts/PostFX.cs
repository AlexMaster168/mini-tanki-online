using UnityEngine;

// Постобработка (встроенный рендер): свечение неона, тонмаппинг, цветокор, виньетка.
// Шейдер лежит в Resources/MTPost.shader; если его нет или он не поддерживается, эффект тихо отключается.
[RequireComponent(typeof(Camera))]
public class PostFX : MonoBehaviour
{
    public static PostFX I;
    Material mat;
    public float bloom = .2f, thresh = 1.05f, exposure = .92f, tone = .8f, sat = 1.08f, contrast = 1.03f, vig = 1.2f;
    public Color tint = new Color(1, 1, 1, 0), shadows = new Color(.02f, .04f, .09f, 1f);

    public static PostFX Attach(Camera cam)
    {
        var s = Resources.Load<Shader>("MTPost");
        if (s == null || !s.isSupported) { Debug.Log("PostFX: shader unavailable, skipped"); return null; }
        var p = cam.GetComponent<PostFX>();
        if (p == null) p = cam.gameObject.AddComponent<PostFX>();
        p.mat = new Material(s) { hideFlags = HideFlags.HideAndDontSave };
        cam.allowHDR = true;
        I = p;
        return p;
    }

    void OnRenderImage(RenderTexture src, RenderTexture dst)
    {
        if (mat == null) { Graphics.Blit(src, dst); return; }
        int w = Mathf.Max(8, src.width / 4), h = Mathf.Max(8, src.height / 4);
        var fmt = src.format;
        var a = RenderTexture.GetTemporary(w, h, 0, fmt);
        var t = RenderTexture.GetTemporary(w, h, 0, fmt);
        mat.SetFloat("_Thresh", thresh);
        mat.SetFloat("_Spread", 1f);
        Graphics.Blit(src, a, mat, 0);
        Graphics.Blit(a, t, mat, 1); Graphics.Blit(t, a, mat, 2);
        var b = RenderTexture.GetTemporary(w / 2, h / 2, 0, fmt);
        var u = RenderTexture.GetTemporary(w / 2, h / 2, 0, fmt);
        Graphics.Blit(a, b, mat, 3);
        mat.SetFloat("_Spread", 1.6f);
        Graphics.Blit(b, u, mat, 1); Graphics.Blit(u, b, mat, 2);
        Graphics.Blit(b, u, mat, 1); Graphics.Blit(u, b, mat, 2);
        mat.SetTexture("_Bloom", a); mat.SetTexture("_Bloom2", b);
        mat.SetFloat("_BloomI", bloom); mat.SetFloat("_Exposure", exposure); mat.SetFloat("_Tone", tone);
        mat.SetFloat("_Sat", sat); mat.SetFloat("_Contrast", contrast); mat.SetFloat("_Vig", vig);
        mat.SetColor("_Tint", tint); mat.SetColor("_Shadows", shadows);
        Graphics.Blit(src, dst, mat, 4);
        RenderTexture.ReleaseTemporary(a); RenderTexture.ReleaseTemporary(t);
        RenderTexture.ReleaseTemporary(b); RenderTexture.ReleaseTemporary(u);
    }
}
