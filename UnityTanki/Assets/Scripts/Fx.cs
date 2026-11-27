using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Материалы, работающие и в Built-in RP, и в URP.
public static class Mats
{
    static Dictionary<int, Material> cache = new Dictionary<int, Material>();
    static Shader lit, unlit;
    static bool init;
    static Material trail;

    static Shader F(params string[] names)
    {
        foreach (var n in names) { var s = Shader.Find(n); if (s != null) return s; }
        return Shader.Find("Sprites/Default");
    }

    static void Init()
    {
        if (init) return;
        init = true;
        var rp = GraphicsSettings.currentRenderPipeline;
        if (rp != null && rp.GetType().Name.Contains("HD"))
        {
            lit = F("HDRP/Lit", "Standard");
            unlit = F("HDRP/Unlit", "Sprites/Default");
        }
        else if (rp != null)
        {
            lit = F("Universal Render Pipeline/Lit", "Standard");
            unlit = F("Universal Render Pipeline/Unlit", "Sprites/Default");
        }
        else
        {
            lit = F("Standard", "Diffuse", "Sprites/Default");
            unlit = F("Unlit/Color", "Sprites/Default");
        }
    }

    static Material Make(Shader s, Color c, bool isLit, float smooth, float metal)
    {
        var m = new Material(s);
        m.color = c;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (isLit)
        {
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
        }
        return m;
    }

    static int Key(Color c, int kind)
    {
        Color32 q = c;
        return q.r | (q.g << 8) | (q.b << 16) | (kind << 24);
    }

    static Material Get(Color c, int kind, bool isLit, float smooth, float metal)
    {
        Init();
        int k = Key(c, kind);
        Material m;
        if (!cache.TryGetValue(k, out m)) { m = Make(isLit ? lit : unlit, c, isLit, smooth, metal); cache[k] = m; }
        return m;
    }

    public static Material Lit(Color c) { return Get(c, 1, true, .3f, 0f); }
    public static Material Metal(Color c) { return Get(c, 3, true, .6f, .4f); }
    public static Material Unlit(Color c) { return Get(c, 2, false, 0, 0); }

    public static Material LitTex(Texture2D tex, Vector2 tiling, float smooth, Color? tint = null)
    {
        Init();
        var m = Make(lit, tint ?? Color.white, true, smooth, 0f);
        m.mainTexture = tex;
        m.mainTextureScale = tiling;
        return m;
    }

    // материал для трассеров (учитывает vertex color)
    public static Material Trail()
    {
        if (trail == null) trail = new Material(Shader.Find("Sprites/Default"));
        return trail;
    }

    // куб с UV, пропорциональными размеру: текстура ложится плиткой, а не растягивается
    public static Transform Box(Transform parent, Vector3 lp, Vector3 ls, Material m, float tile = 4f, bool shadow = true)
    {
        var tr = Prim(PrimitiveType.Cube, parent, lp, ls, m, shadow);
        var mf = tr.GetComponent<MeshFilter>();
        var mesh = Object.Instantiate(mf.sharedMesh);
        var uv = mesh.uv; var nm = mesh.normals;
        Vector2 off = new Vector2((lp.x * 0.137f) % 1f, (lp.z * 0.211f) % 1f);
        for (int i = 0; i < uv.Length; i++)
        {
            float ax = Mathf.Abs(nm[i].x), ay = Mathf.Abs(nm[i].y);
            Vector2 sz = ax > .5f ? new Vector2(ls.z, ls.y) : ay > .5f ? new Vector2(ls.x, ls.z) : new Vector2(ls.x, ls.y);
            uv[i] = new Vector2(uv[i].x * sz.x / tile, uv[i].y * sz.y / tile) + off;
        }
        mesh.uv = uv;
        mf.sharedMesh = mesh;
        return tr;
    }

    public static Transform Prim(PrimitiveType t, Transform parent, Vector3 lp, Vector3 ls, Material m, bool shadow = true)
    {
        var g = GameObject.CreatePrimitive(t);
        var col = g.GetComponent<Collider>();
        if (col != null) Object.Destroy(col);
        var tr = g.transform;
        tr.SetParent(parent, false);
        tr.localPosition = lp;
        tr.localScale = ls;
        var r = g.GetComponent<Renderer>();
        r.sharedMaterial = m;
        if (!shadow) r.shadowCastingMode = ShadowCastingMode.Off;
        return tr;
    }
}

// Процедурные текстуры (все бесшовные)
public static class Tex
{
    static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            int h = x * 374761393 + y * 668265263 + seed * 1442695041;
            h = (h ^ (h >> 13)) * 1274126177; h ^= h >> 16;
            return (h & 0xffff) / 65535f;
        }
    }
    // бесшовный value-noise с периодом per
    static float VN(float x, float y, int per, int seed)
    {
        int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
        float fx = x - x0, fy = y - y0;
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        int xa = ((x0 % per) + per) % per, xb = (xa + 1) % per, ya = ((y0 % per) + per) % per, yb = (ya + 1) % per;
        float v00 = Hash(xa, ya, seed), v10 = Hash(xb, ya, seed), v01 = Hash(xa, yb, seed), v11 = Hash(xb, yb, seed);
        return Mathf.Lerp(Mathf.Lerp(v00, v10, fx), Mathf.Lerp(v01, v11, fx), fy);
    }
    static float FBM(int x, int y, int n, int basePer, int oct, int seed)
    {
        float v = 0, amp = .5f, tot = 0; int per = basePer;
        for (int o = 0; o < oct; o++)
        {
            v += VN((float)x / n * per, (float)y / n * per, per, seed + o) * amp; tot += amp; amp *= .5f; per *= 2;
        }
        return v / tot;
    }
    static Texture2D Make(Color[] px, int n, int aniso = 8)
    {
        var t = new Texture2D(n, n, TextureFormat.RGBA32, true);
        t.SetPixels(px);
        t.wrapMode = TextureWrapMode.Repeat; t.filterMode = FilterMode.Trilinear; t.anisoLevel = aniso;
        t.Apply();
        return t;
    }

    public static Texture2D Floor()
    {
        int n = 256; var px = new Color[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float nz = FBM(x, y, n, 4, 4, 1);
                float v = .15f + nz * .09f + (Hash(x, y, 9) - .5f) * .012f;
                int qx = x % 128, qy = y % 128;
                bool panel = ((x / 128) + (y / 128)) % 2 == 0;
                if (panel) v += .02f;
                // швы плит + фаска
                int ed = Mathf.Min(Mathf.Min(qx, 127 - qx), Mathf.Min(qy, 127 - qy));
                if (ed < 2) v = .05f; else if (ed < 4) v += .045f;
                // мелкая рифлёная сетка внутри плиты
                if (qx % 32 == 0 || qy % 32 == 0) v *= .82f;
                // потёртости и масляные пятна
                float st = FBM(x, y, n, 2, 3, 40);
                if (st > .62f) v *= 1f - (st - .62f) * 1.8f;
                // заклёпки в углах плит
                int rx = Mathf.Min(qx, 127 - qx), ry = Mathf.Min(qy, 127 - qy);
                if ((rx - 9) * (rx - 9) + (ry - 9) * (ry - 9) < 9) v += .07f;
                v = Mathf.Max(.03f, v);
                px[y * n + x] = new Color(v * .92f, v * 1.0f, v * 1.16f, 1f);
            }
        return Make(px, n);
    }

    // бетон: пятна, поры, швы панелей (светлый, тонируется цветом карты)
    public static Texture2D Concrete()
    {
        int n = 256; var px = new Color[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float v = .72f + (FBM(x, y, n, 4, 5, 3) - .5f) * .34f + (Hash(x, y, 5) - .5f) * .05f;
                float stain = FBM(x, y, n, 3, 3, 21);
                if (stain > .58f) v *= 1f - (stain - .58f) * 1.3f;
                // разводы от стока сверху вниз
                float drip = VN(x / (float)n * 24f, 0, 24, 77);
                if (drip > .7f) v *= 1f - (drip - .7f) * (1f - y / (float)n) * .9f;
                if (Hash(x / 2, y / 2, 11) > .985f) v *= .55f;   // поры
                int qx = x % 128, qy = y % 64;
                if (qy < 2) v *= .55f; else if (qy == 2) v *= 1.12f;
                if (qx < 2) v *= .7f;
                v = Mathf.Clamp01(v);
                px[y * n + x] = new Color(v, v, v * 1.02f, 1f);
            }
        return Make(px, n);
    }

    // рифлёный металл с заклёпками и царапинами (светлый, тонируется)
    public static Texture2D Plate()
    {
        int n = 256; var px = new Color[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float v = .74f + (FBM(x, y, n, 8, 3, 8) - .5f) * .16f;
                // горизонтальная шлифовка
                v += (Hash(0, y, 4) - .5f) * .05f;
                int qx = x % 128, qy = y % 128;
                int ed = Mathf.Min(Mathf.Min(qx, 127 - qx), Mathf.Min(qy, 127 - qy));
                if (ed < 2) v *= .5f; else if (ed < 4) v *= 1.1f;
                int rx = Mathf.Min(qx, 127 - qx), ry = Mathf.Min(qy, 127 - qy);
                float rd = (rx - 12) * (rx - 12) + (ry - 12) * (ry - 12);
                if (rd < 11) v *= rd < 4 ? 1.25f : .6f;
                // диагональные царапины
                if (Hash((x + y) / 3, (x * 7 + y * 3) / 61, 6) > .992f) v *= 1.3f;
                px[y * n + x] = new Color(Mathf.Clamp01(v), Mathf.Clamp01(v), Mathf.Clamp01(v * 1.03f), 1f);
            }
        return Make(px, n);
    }
}

// Пул мелких кубиков-частиц, кольца взрывов и вспышки света.
public class Fx : MonoBehaviour
{
    public static Fx I;

    class P { public Transform t; public Vector3 v; public float life, max, size; }
    List<P> act = new List<P>();
    Stack<Transform> pool = new Stack<Transform>();

    class Ring { public Transform t; public float life, max, radius; }
    List<Ring> rings = new List<Ring>();

    class FL { public Light l; public float life, max, inten; }
    List<FL> flashes = new List<FL>();

    void Awake()
    {
        I = this;
        for (int i = 0; i < 5; i++)
        {
            var g = new GameObject("Flash");
            g.transform.SetParent(transform, false);
            var l = g.AddComponent<Light>();
            l.type = LightType.Point;
            l.shadows = LightShadows.None;
            l.enabled = false;
            flashes.Add(new FL { l = l });
        }
    }

    // короткая вспышка света (выстрел/взрыв)
    public void Flash(Vector3 pos, Color c, float intensity, float range, float dur)
    {
        FL best = null;
        foreach (var f in flashes) { if (f.life <= 0) { best = f; break; } if (best == null || f.life < best.life) best = f; }
        if (best == null) return;
        best.l.transform.position = pos;
        best.l.color = c; best.l.range = range; best.l.intensity = intensity; best.l.enabled = true;
        best.life = best.max = dur; best.inten = intensity;
    }

    Transform Get()
    {
        Transform t;
        if (pool.Count > 0) { t = pool.Pop(); t.gameObject.SetActive(true); return t; }
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(g.GetComponent<Collider>());
        g.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        t = g.transform;
        t.SetParent(transform, false);
        return t;
    }

    public void Spawn(Vector3 pos, Vector3 vel, Color c, float life, float size)
    {
        if (act.Count > 800) return;
        var t = Get();
        t.position = pos;
        t.rotation = Random.rotation;
        t.GetComponent<Renderer>().sharedMaterial = Mats.Unlit(c);
        t.localScale = Vector3.one * size;
        act.Add(new P { t = t, v = vel, life = life, max = life, size = size });
    }

    public void Burst(Vector3 pos, int n, Color c, float speed, float life, float size)
    {
        for (int i = 0; i < n; i++)
        {
            Vector3 d = Random.onUnitSphere;
            d.y = Mathf.Abs(d.y) * .8f + .1f;
            Spawn(pos, d * speed * Random.Range(.2f, 1f), c, life * Random.Range(.5f, 1f), size * Random.Range(.6f, 1.4f));
        }
    }

    public void Ring3(Vector3 pos, float radius, float life, Color c)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Destroy(g.GetComponent<Collider>());
        g.GetComponent<Renderer>().sharedMaterial = Mats.Unlit(c);
        g.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        g.transform.SetParent(transform, false);
        g.transform.position = new Vector3(pos.x, .08f, pos.z);
        g.transform.localScale = new Vector3(.1f, .02f, .1f);
        rings.Add(new Ring { t = g.transform, life = life, max = life, radius = radius });
    }

    void Update()
    {
        float dt = Time.deltaTime;
        for (int i = act.Count - 1; i >= 0; i--)
        {
            var p = act[i];
            p.life -= dt;
            if (p.life <= 0)
            {
                p.t.gameObject.SetActive(false);
                pool.Push(p.t);
                act.RemoveAt(i);
                continue;
            }
            p.t.position += p.v * dt;
            p.v *= Mathf.Max(0f, 1f - 2.2f * dt);
            p.t.localScale = Vector3.one * p.size * (p.life / p.max);
        }
        for (int i = rings.Count - 1; i >= 0; i--)
        {
            var r = rings[i];
            r.life -= dt;
            if (r.life <= 0) { Destroy(r.t.gameObject); rings.RemoveAt(i); continue; }
            float k = 1f - r.life / r.max;
            float d = r.radius * 2f * k;
            r.t.localScale = new Vector3(d, .02f * (1f - k) + .005f, d);
        }
        foreach (var f in flashes)
        {
            if (f.life <= 0) continue;
            f.life -= dt;
            if (f.life <= 0) { f.l.enabled = false; continue; }
            f.l.intensity = f.inten * (f.life / f.max);
        }
    }

    public void Clear()
    {
        for (int i = act.Count - 1; i >= 0; i--) { act[i].t.gameObject.SetActive(false); pool.Push(act[i].t); }
        act.Clear();
        foreach (var r in rings) if (r.t != null) Destroy(r.t.gameObject);
        rings.Clear();
        foreach (var f in flashes) { f.life = 0; f.l.enabled = false; }
    }
}

// Процедурные звуки: слоёный синтез (удар + шум + тональная «дека» + эхо), у каждого орудия свой.
public static class Sfx
{
    const int SR = 44100;
    struct L
    {
        public float f0, f1, amp, decay, noise, lp, delay, curve;
        public int wave;
    }

    static L Tone(float f0, float f1, float amp, float decay, int wave = 0, float delay = 0f, float curve = 1f)
    {
        return new L { f0 = f0, f1 = f1, amp = amp, decay = decay, wave = wave, delay = delay, noise = 0f, lp = 1f, curve = curve };
    }
    static L Noise(float amp, float decay, float lp, float delay = 0f)
    {
        return new L { f0 = 0, f1 = 0, amp = amp, decay = decay, wave = 0, delay = delay, noise = 1f, lp = lp, curve = 1f };
    }

    static Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    static Dictionary<string, float> last = new Dictionary<string, float>();
    static bool init;

    static AudioClip Synth(string name, float dur, float echo, params L[] layers)
    {
        int n = (int)(SR * dur);
        var buf = new float[n];
        foreach (var l in layers)
        {
            int start = (int)(l.delay * SR);
            float ph = 0f, y = 0f;
            for (int i = start; i < n; i++)
            {
                float t = (i - start) / (float)SR;
                float k = (i - start) / (float)(n - start);
                float f = Mathf.Lerp(l.f0, l.f1, Mathf.Pow(k, l.curve));
                ph += f / SR;
                float o;
                switch (l.wave)
                {
                    case 1: o = Mathf.Repeat(ph, 1f) * 2f - 1f; break;
                    case 2: o = Mathf.Sin(ph * 6.2832f) >= 0 ? 1f : -1f; break;
                    case 3: o = Mathf.Abs(Mathf.Repeat(ph, 1f) - .5f) * 4f - 1f; break;
                    default: o = Mathf.Sin(ph * 6.2832f); break;
                }
                float s = o * (1f - l.noise) + (Random.value * 2f - 1f) * l.noise;
                y += (s - y) * l.lp;
                float env = Mathf.Exp(-l.decay * t) * Mathf.Min(1f, t * 400f);
                buf[i] += y * env * l.amp;
            }
        }
        if (echo > 0f)
            for (int tap = 1; tap <= 3; tap++)
            {
                int d = (int)(SR * .07f * tap * 1.3f);
                float g = echo / tap;
                for (int i = n - 1; i >= d; i--) buf[i] += buf[i - d] * g;
            }
        float peak = .001f;
        for (int i = 0; i < n; i++) peak = Mathf.Max(peak, Mathf.Abs(buf[i]));
        float norm = .9f / peak;
        for (int i = 0; i < n; i++)
        {
            float fade = Mathf.Min(1f, (n - i) / (SR * .03f));
            buf[i] = buf[i] * norm * fade;
        }
        var c = AudioClip.Create(name, n, 1, SR, false);
        c.SetData(buf, 0);
        return c;
    }

    static void Add(string id, float dur, float echo, params L[] layers) { clips[id] = Synth(id, dur, echo, layers); }

    public static void Init()
    {
        if (init) return;
        init = true;
        Add("smoky", .4f, .15f, Tone(210, 50, 1f, 9), Noise(.9f, 38, .55f), Tone(1400, 300, .3f, 60, 2));
        Add("twins", .18f, 0f, Tone(1500, 480, .6f, 24), Tone(720, 260, .4f, 32, 1), Noise(.3f, 90, .8f));
        Add("vulcan", .11f, 0f, Noise(.9f, 48, .6f), Tone(280, 110, .5f, 40, 1));
        Add("thunder", 1.0f, .3f, Tone(95, 28, 1f, 4.2f), Noise(.8f, 5f, .12f), Tone(320, 80, .4f, 12, 1), Noise(.6f, 30, .6f));
        Add("ricochet", .28f, .1f, Tone(1700, 650, .6f, 14), Tone(2500, 1100, .3f, 20, 3), Noise(.25f, 80, .8f));
        Add("ping", .3f, .1f, Tone(2600, 2150, .5f, 11), Noise(.3f, 90, .9f), Tone(3900, 3300, .2f, 16));
        Add("rail", .75f, .2f, Tone(3400, 120, .6f, 4.5f, 1, 0f, .5f), Noise(.5f, 8, .3f), Tone(85, 40, .9f, 6), Tone(900, 5200, .2f, 10, 0, 0f, 2f));
        Add("shaft", .7f, .25f, Noise(1f, 32, .7f), Tone(170, 42, .9f, 6), Tone(1900, 220, .3f, 16, 1));
        Add("hammer", .55f, .2f, Noise(1f, 11, .35f), Tone(135, 45, .9f, 8), Noise(.5f, 40, .8f));
        Add("boom", 1.2f, .35f, Noise(1f, 4f, .1f), Tone(75, 24, 1f, 3.5f), Noise(.6f, 26, .5f), Tone(200, 50, .3f, 9, 1));
        Add("pickup", .55f, .1f, Tone(660, 660, .5f, 9), Tone(880, 880, .5f, 9, 0, .07f), Tone(1320, 1320, .5f, 8, 0, .14f));
        Add("flag", 1.1f, .15f, Tone(523, 523, .5f, 5, 3), Tone(659, 659, .5f, 5, 3, .11f), Tone(784, 784, .5f, 5, 3, .22f), Tone(1046, 1046, .6f, 4, 3, .33f));
        Add("hit", .08f, 0f, Tone(1900, 1200, .8f, 50));
        Add("kill", .4f, .1f, Tone(880, 880, .6f, 12, 3), Tone(1320, 1320, .6f, 10, 3, .08f));
        Add("fire", .24f, 0f, Noise(.9f, 8, .22f), Tone(75, 62, .4f, 6, 1));
        Add("freeze", .24f, 0f, Noise(.7f, 10, .8f), Tone(2500, 2700, .15f, 12));
        Add("isida", .24f, 0f, Tone(165, 185, .6f, 6), Tone(330, 350, .2f, 6, 1));
        Add("use", .45f, .1f, Tone(380, 1300, .6f, 6, 0, 0f, .7f), Tone(760, 2600, .2f, 8, 3));
        Add("pump", .4f, .05f, Noise(.9f, 45, .5f), Noise(.9f, 45, .5f, .16f), Tone(300, 150, .3f, 30, 2, .16f));
        Add("spinup", .6f, 0f, Tone(90, 420, .5f, 3, 1, 0f, 1.5f), Noise(.3f, 4, .3f));
        Add("railcharge", 1.15f, 0f, Tone(260, 3400, .55f, .6f, 0, 0f, 1.7f), Tone(130, 1700, .3f, .8f, 3, 0f, 1.7f), Noise(.12f, .5f, .5f));
        Add("scope", .18f, 0f, Tone(1200, 2200, .4f, 20), Noise(.3f, 60, .8f));
        Add("tsunami", .22f, .05f, Tone(1100, 380, .6f, 22), Tone(700, 260, .5f, 26, 1, .03f), Noise(.25f, 80, .7f));
        Add("striker", .6f, .2f, Noise(.8f, 8f, .3f), Tone(300, 1100, .4f, 5, 1, 0f, .7f), Tone(110, 60, .6f, 9));
        Add("scorpion", .9f, .25f, Tone(95, 38, 1f, 6), Noise(.7f, 12f, .18f), Tone(900, 240, .35f, 5, 0, .05f, .6f));
        Add("tesla", .18f, 0f, Noise(.18f, 120f, .6f), Tone(1400, 900, .3f, 30), Tone(90, 70, .3f, 8));
        Add("gauss", .8f, .25f, Tone(180, 40, 1f, 6), Noise(.5f, 15f, .3f), Tone(1600, 300, .5f, 10, 0, 0f, .6f));
        Add("sledge", .45f, .05f, Tone(70, 30, 1f, 7), Noise(.4f, 20f, .35f), Tone(220, 90, .5f, 14));
        Add("lock", .12f, 0f, Tone(1600, 1600, .6f, 25));
        Add("thud", .35f, .1f, Tone(110, 40, 1f, 10), Noise(.5f, 30, .3f));
        Add("harpoon", .45f, .1f, Noise(.7f, 25f, .5f), Tone(600, 160, .5f, 9, 1), Tone(1800, 900, .25f, 18, 3));
        Add("plasma", .7f, .25f, Tone(220, 70, .9f, 5), Tone(880, 180, .4f, 7, 3, 0f, .6f), Noise(.35f, 14f, .25f));
        Add("laser", .2f, 0f, Tone(2200, 2350, .35f, 6, 3), Tone(1100, 1170, .25f, 6, 1), Noise(.1f, 40f, .9f));
        Add("saw", .2f, 0f, Tone(180, 200, .5f, 3, 1), Tone(1400, 1500, .25f, 5, 1), Noise(.45f, 9f, .55f));
        Add("swarm", .55f, .15f, Tone(500, 1400, .4f, 6, 2, 0f, .7f), Tone(520, 1500, .3f, 7, 2, .08f, .7f), Noise(.4f, 12f, .4f));
    }

    static AudioClip Clip(string id)
    {
        Init();
        AudioClip c;
        return clips.TryGetValue(id, out c) ? c : null;
    }

    static bool Throttle(string id)
    {
        float min = id == "vulcan" ? .035f : id == "fire" || id == "freeze" || id == "isida" ? .11f : .02f;
        float l;
        if (last.TryGetValue(id, out l) && Time.time - l < min) return true;
        last[id] = Time.time;
        return false;
    }

    // позиционный звук: громкость по расстоянию, стерео-панорама, лёгкий разброс высоты
    public static void Play(string id, Vector2 pos, float vol)
    {
        var g = Game.I;
        if (g == null || g.muted || g.cam == null) return;
        var c = Clip(id);
        if (c == null || Throttle(id)) return;
        Vector3 rel = M.V3(pos) - g.cam.transform.position;
        float d = Mathf.Sqrt(rel.x * rel.x + rel.z * rel.z);
        float v = vol * Mathf.Clamp01(1f - d / 95f);
        if (v < .01f) return;
        Vector3 right = g.cam.transform.right;
        float pan = d > .1f ? Mathf.Clamp((rel.x * right.x + rel.z * right.z) / d, -1f, 1f) * .7f : 0f;
        var s = g.NextSource();
        s.clip = c; s.volume = Mathf.Min(1f, v); s.pitch = 1f + Random.Range(-.07f, .07f); s.panStereo = pan;
        s.Play();
    }

    // звук интерфейса/обратной связи (без расстояния)
    public static void Play2D(string id, float vol, float pitch = 1f)
    {
        var g = Game.I;
        if (g == null || g.muted) return;
        var c = Clip(id);
        if (c == null) return;
        var s = g.NextSource();
        s.clip = c; s.volume = vol; s.pitch = pitch; s.panStereo = 0f;
        s.Play();
    }
}
