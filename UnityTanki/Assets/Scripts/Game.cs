using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;


public enum GState { Lobby, Play, Paused, Ended }

public class Settings
{
    public string wk = "smoky", hk = "hunter";
    public int diff = 0, bots = 9, limit = 15, map = 0;
    public float sens = 2.2f;
    public GameMode mode = GameMode.DM;

    public static int[] Limits(GameMode m)
    {
        if (m == GameMode.CTF) return new[] { 2, 3, 5 };
        if (m == GameMode.CP) return new[] { 100, 200, 300 };
        return new[] { 10, 15, 25 };
    }
    public static string LimitLabel(GameMode m)
    {
        if (m == GameMode.CTF) return "Захватов флага до победы";
        if (m == GameMode.CP) return "Очков до победы";
        return "Фрагов до победы";
    }
    public void Load()
    {
        wk = PlayerPrefs.GetString("mt_wk", wk);
        hk = PlayerPrefs.GetString("mt_hk", hk);
        diff = Mathf.Clamp(PlayerPrefs.GetInt("mt_diff2", diff), 0, 2);
        bots = Mathf.Clamp(PlayerPrefs.GetInt("mt_bots2", 9), 2, 12);
        mode = (GameMode)Mathf.Clamp(PlayerPrefs.GetInt("mt_mode", (int)mode), 0, 2);
        limit = PlayerPrefs.GetInt("mt_limit", limit);
        sens = Mathf.Clamp(PlayerPrefs.GetFloat("mt_sens", sens), .8f, 4.5f);
        map = Mathf.Clamp(PlayerPrefs.GetInt("mt_map", map), 0, Arena.Maps.Length - 1);
        FixLimit();
    }
    public void FixLimit()
    {
        var l = Limits(mode);
        if (System.Array.IndexOf(l, limit) < 0) limit = l[1];
    }
    public void Save()
    {
        PlayerPrefs.SetString("mt_wk", wk); PlayerPrefs.SetString("mt_hk", hk);
        PlayerPrefs.SetInt("mt_diff2", diff); PlayerPrefs.SetInt("mt_bots2", bots);
        PlayerPrefs.SetInt("mt_mode", (int)mode); PlayerPrefs.SetInt("mt_limit", limit); PlayerPrefs.SetInt("mt_map", map); PlayerPrefs.SetFloat("mt_sens", sens);
        PlayerPrefs.Save();
    }
}

public class Proj
{
    public Vector2 p, v;
    public float life, dmg, r;
    public Tank owner;
    public WeaponDef w;
    public Tank homeT;
    public bool weave, power;
    public float hue;
    public Vector2 a0, tgt;
    public float el, flight, arcH;
    public float turn, maxLife;
    public List<Tank> hit;
    public int bnc;
    public bool crit;
    public Color col;
    public Transform vis;
}
public class BeamVis { public LineRenderer a, b; public float life, max, w; }
public class Pickup { public PUT type; public Vector2 pos; public float t, y = 1.4f; public bool landed = true; public GameObject go, chute, beam; }
public class Flag
{
    public int team; public Vector2 home, pos; public Tank carrier; public bool atHome = true; public float dropT;
    public GameObject go; public Transform cloth;
}
public class CPoint
{
    public Vector2 pos; public float r = 5.25f, val; public int owner = -1; public string label; public bool contested;
    public Renderer disc, pillar;
}
public class FeedItem { public string a, v, w, msg; public Color ca, cv; public float t; }
public class Popup { public Vector3 pos; public string txt; public Color col; public float life; public bool big; }
class HitRec { public Tank o; public float d; }

public partial class Game : MonoBehaviour
{
    public static Game I;
    public GState state = GState.Lobby;
    public Settings S = new Settings();
    public List<Tank> tanks = new List<Tank>();
    public List<Proj> projs = new List<Proj>();
    public List<Pickup> pus = new List<Pickup>();
    public List<Flag> flags = new List<Flag>();
    public List<CPoint> cps = new List<CPoint>();
    public int[] score = new int[2];
    public Tank player;
    public float time, matchT;
    public bool ended, muted;
    public Camera cam;
    AudioSource[] pool;
    AudioSource musicSrc;
    int pi;
    public AudioSource NextSource() { pi = (pi + 1) % pool.Length; return pool[pi]; }

    List<BeamVis> beams = new List<BeamVis>();
    List<FeedItem> feed = new List<FeedItem>();
    List<Popup> pops = new List<Popup>();
    float cpAcc, puTimer, shake;
    string medal; float medalT;
    float camYaw, camPitch = 34f, camDist = 13f;
    Transform hangar, tanksRoot, modeRoot;
    ModelParts preview;
    Stack<Transform> ballPool = new Stack<Transform>();
    const float TIME_LIMIT = 360f;
    public static readonly Color Enemy_Red = new Color(1f, .16f, .14f);
    public static readonly Color Ally_Green = new Color(.2f, 1f, .35f);

    // ================= инициализация =================
    void Awake()
    {
        I = this;
        gameObject.AddComponent<Fx>();
        pool = new AudioSource[18];
        for (int i = 0; i < pool.Length; i++)
        {
            pool[i] = gameObject.AddComponent<AudioSource>();
            pool[i].spatialBlend = 0f;
            pool[i].playOnAwake = false;
        }
        Sfx.Init();
        Music.Init();
        musicSrc = gameObject.AddComponent<AudioSource>();
        musicSrc.spatialBlend = 0f;
        musicSrc.loop = true;
        musicSrc.playOnAwake = false;
        musicSrc.volume = .3f;
        SetupWorld();
        S.Load();
        BuildHangar();
        EnterLobby();
    }

    void SetupWorld()
    {
        cam = Camera.main;
        if (cam == null)
        {
            var g = new GameObject("Main Camera");
            g.tag = "MainCamera";
            cam = g.AddComponent<Camera>();
        }
        if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
        cam.nearClipPlane = .3f;
        cam.farClipPlane = 700f;

        var skySh = Shader.Find("Skybox/Procedural");
        if (skySh != null)
        {
            var sk = new Material(skySh);
            if (sk.HasProperty("_SkyTint")) sk.SetColor("_SkyTint", new Color(.28f, .36f, .62f));
            if (sk.HasProperty("_GroundColor")) sk.SetColor("_GroundColor", new Color(.10f, .12f, .18f));
            if (sk.HasProperty("_Exposure")) sk.SetFloat("_Exposure", .85f);
            if (sk.HasProperty("_AtmosphereThickness")) sk.SetFloat("_AtmosphereThickness", 1.15f);
            RenderSettings.skybox = sk;
            cam.clearFlags = CameraClearFlags.Skybox;
        }
        else { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.07f, .09f, .13f); }

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(.42f, .52f, .72f);
        RenderSettings.ambientEquatorColor = new Color(.28f, .31f, .40f);
        RenderSettings.ambientGroundColor = new Color(.12f, .13f, .17f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(.09f, .12f, .19f);
        RenderSettings.fogDensity = .0028f;

        QualitySettings.antiAliasing = 4;
        QualitySettings.shadowDistance = 160f;
        QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
        QualitySettings.shadowCascades = 4;
        QualitySettings.pixelLightCount = 6;
        QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;

        var sun = new GameObject("MiniTanki Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
        sun.color = new Color(1f, .94f, .84f);
        sun.intensity = 1.0f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = .9f;
        var fill = new GameObject("MiniTanki Fill").AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.transform.rotation = Quaternion.Euler(30f, 145f, 0f);
        fill.color = new Color(.45f, .6f, 1f);
        fill.intensity = .35f;
        fill.shadows = LightShadows.None;
    }

    void BuildHangar()
    {
        hangar = new GameObject("Hangar").transform;
        hangar.position = new Vector3(0, 0, -200);
        Mats.Prim(PrimitiveType.Cylinder, hangar, new Vector3(0, -.2f, 0), new Vector3(14f, .2f, 14f), Mats.Lit(new Color(.16f, .18f, .22f)));
        Mats.Prim(PrimitiveType.Cylinder, hangar, new Vector3(0, -.05f, 0), new Vector3(14.6f, .05f, 14.6f), Mats.Unlit(new Color(1f, .6f, .12f)), false);
        Mats.Prim(PrimitiveType.Cube, hangar, new Vector3(0, 10, 16), new Vector3(70, 30, 1), Mats.Lit(new Color(.10f, .12f, .17f)));
        Mats.Prim(PrimitiveType.Cube, hangar, new Vector3(0, -.6f, 0), new Vector3(200, .2f, 200), Mats.Lit(new Color(.07f, .08f, .10f)), false);
    }

    public void RebuildPreview()
    {
        if (preview != null) Destroy(preview.root.gameObject);
        preview = Tank.BuildModel(Data.Hull(S.hk), Data.Weapon(S.wk), Data.TeamBlue, hangar);
        preview.root.localPosition = Vector3.zero;
    }

    public void EnterLobby()
    {
        ClearMatch();
        state = GState.Lobby;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        hangar.gameObject.SetActive(true);
        if (Arena.root != null) Arena.root.SetActive(false);
        RebuildPreview();
        cam.fieldOfView = 42f;
        PlayMusic(false);
    }

    void ClearMatch()
    {
        foreach (var t in tanks) t.Destroy();
        tanks.Clear();
        foreach (var p in projs) if (p.vis != null) FreeBall(p.vis);
        projs.Clear();
        foreach (var b in beams) { if (b.a != null) Destroy(b.a.gameObject); if (b.b != null) Destroy(b.b.gameObject); }
        beams.Clear();
        foreach (var p in pus) { if (p.go != null) Destroy(p.go); if (p.beam != null) Destroy(p.beam); }
        pus.Clear();
        flags.Clear(); cps.Clear();
        if (modeRoot != null) Destroy(modeRoot.gameObject);
        if (tanksRoot != null) Destroy(tanksRoot.gameObject);
        modeRoot = null; tanksRoot = null;
        if (Fx.I != null) Fx.I.Clear();
        feed.Clear(); pops.Clear();
        player = null;
    }

    // ================= старт матча =================
    public void StartMatch()
    {
        S.Save();
        ClearMatch();
        Arena.SelectMap(S.map);
        Arena.Build();
        Arena.root.SetActive(true);
        hangar.gameObject.SetActive(false);
        if (preview != null) { Destroy(preview.root.gameObject); preview = null; }

        time = 0; matchT = TIME_LIMIT; puTimer = 3f; ended = false; score[0] = score[1] = 0; cpAcc = 0;
        bool team = S.mode != GameMode.DM;
        tanksRoot = new GameObject("Tanks").transform;
        modeRoot = new GameObject("Mode").transform;

        player = new Tank("Ты", Data.Weapon(S.wk), Data.Hull(S.hk), true, Data.TeamBlue, team ? 0 : -1);
        tanks.Add(player);

        var names = new List<string>(Data.BotNames);
        for (int i = names.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); var tmp = names[i]; names[i] = names[j]; names[j] = tmp; }
        int nb = S.bots;
        if (team && nb % 2 == 0) nb++;   // составы команд равны
        for (int i = 0; i < nb; i++)
        {
            int tm = team ? (i % 2 == 0 ? 1 : 0) : -1;
            Color col;
            if (tm < 0) col = Color.HSVToRGB((i * .13f + .03f) % 1f, .7f, .85f);
            else if (tm == 1) col = Color.HSVToRGB((.98f + i * .01f) % 1f, .75f, .8f);
            else col = Color.HSVToRGB(.56f + (i % 4) * .015f, .7f, .85f);
            var b = new Tank(names[i % names.Count], Data.Weapons[Random.Range(0, Data.Weapons.Length)],
                Data.Hulls[Random.Range(0, Data.Hulls.Length)], false, col, tm);
            b.ai = new Bot { idx = i, role = ((i >> 1) % 2 == 0) ? "atk" : "def", D = Data.Diffs[S.diff] };
            tanks.Add(b);
        }

        BuildModeObjects();
        foreach (var t in tanks)
        {
            t.Build(tanksRoot);
            t.SetRing(Enemy(player, t) ? Enemy_Red : Ally_Green, t != player);
            Spawn(t);
        }
        for (int i = 0; i < 4; i++) inv[i] = 50;
        for (int i = 0; i < 5; i++) SpawnPU(false);
        player.fxInv = 3f;

        state = GState.Play;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        cam.fieldOfView = 60f;
        cam.transform.position = M.V3(player.pos, 6f);
        startHint = 9f;
        PlayMusic(true);
    }

    void BuildModeObjects()
    {
        var mt = modeRoot;
        if (S.mode == GameMode.CTF)
        {
            for (int tm = 0; tm < 2; tm++)
            {
                var f = new Flag { team = tm, home = new Vector2(tm == 0 ? 5.5f : Arena.W - 5.5f, 40f) };
                f.pos = f.home;
                Color c = Data.TeamCol(tm);
                Mats.Prim(PrimitiveType.Cylinder, mt, new Vector3(f.home.x, .03f, f.home.y), new Vector3(9f, .03f, 9f), Mats.Unlit(M.Shade(c, .45f)), false);
                Mats.Prim(PrimitiveType.Cylinder, mt, new Vector3(f.home.x, .05f, f.home.y), new Vector3(9.6f, .02f, 9.6f), Mats.Unlit(c), false);
                f.go = new GameObject("Flag" + tm);
                f.go.transform.SetParent(mt, false);
                Mats.Prim(PrimitiveType.Cylinder, f.go.transform, new Vector3(0, 1.6f, 0), new Vector3(.18f, 1.6f, .18f), Mats.Lit(new Color(.85f, .85f, .9f)));
                f.cloth = Mats.Prim(PrimitiveType.Cube, f.go.transform, new Vector3(.75f, 2.7f, 0), new Vector3(1.5f, 1f, .08f), Mats.Unlit(c), false);
                flags.Add(f);
            }
        }
        else if (S.mode == GameMode.CP)
        {
            Vector2[] pts = Arena.CpPts;
            for (int i = 0; i < 4; i++)
            {
                var p = new CPoint { pos = pts[i], label = "ABCD".Substring(i, 1) };
                var d = Mats.Prim(PrimitiveType.Cylinder, mt, new Vector3(pts[i].x, .04f, pts[i].y), new Vector3(p.r * 2f, .04f, p.r * 2f), Mats.Unlit(new Color(.4f, .42f, .46f)), false);
                var pl = Mats.Prim(PrimitiveType.Cylinder, mt, new Vector3(pts[i].x, 4f, pts[i].y), new Vector3(.5f, 4f, .5f), Mats.Unlit(new Color(.4f, .42f, .46f)), false);
                p.disc = d.GetComponent<Renderer>(); p.pillar = pl.GetComponent<Renderer>();
                cps.Add(p);
            }
        }
    }

    // ================= утилиты =================
    public bool Enemy(Tank a, Tank b) { return a != b && (a.team < 0 || a.team != b.team); }
    public bool Carrying(Tank t) { for (int i = 0; i < flags.Count; i++) if (flags[i].carrier == t) return true; return false; }
    Vector2[] SpawnList(Tank t) { return S.mode == GameMode.DM || t.team < 0 ? Arena.Spawns : t.team == 0 ? Arena.TsBlue : Arena.TsRed; }

    void Spawn(Tank t)
    {
        var list = SpawnList(t);
        Vector2 best = list[0]; float bd = -1f;
        foreach (var s in list)
        {
            float md = 1e9f;
            foreach (var o in tanks) if (o.alive && Enemy(t, o)) md = Mathf.Min(md, (o.pos - s).magnitude);
            md += Random.value * 12f;
            if (md > bd) { bd = md; best = s; }
        }
        t.pos = best; t.vel = Vector2.zero; t.spd = 0;
        t.hull = M.AngTo(best, new Vector2(Arena.W / 2, Arena.H / 2)); t.tur = t.hull; t.inAim = t.hull;
        t.hp = t.maxhp; t.alive = true; t.cd = .8f; t.cdMax = .8f; t.charge = 0; t.rc = 0; t.spin = 0; t.beamT = null; t.ammo = t.w.mag; t.freeze = 0;
        t.fxDD = t.fxArmor = t.fxSpeed = t.fxSlow = t.fxBurn = 0; t.over = t.fxOD = t.fxRage = 0; t.sup = .3f; t.fxInv = 2.5f;
        if (t.ai != null) t.ai.Reset();
        if (t == player) camYaw = t.hull;
        Fx.I.Burst(M.V3(t.pos, 1f), 14, new Color(.6f, .9f, 1f), 9f, .6f, .4f);
    }

    void Pop(Vector2 pos, string txt, Color col, bool big = false)
    {
        pops.Add(new Popup { pos = M.V3(pos, 3f), txt = txt, col = col, life = 1f, big = big });
    }
    void Msg(string s, Color c) { feed.Insert(0, new FeedItem { msg = s, cv = c, t = 6f }); if (feed.Count > 6) feed.RemoveAt(6); }

    Transform GetBall(Material m, Vector3 pos, Color c, float r)
    {
        Transform t;
        if (ballPool.Count > 0) { t = ballPool.Pop(); t.gameObject.SetActive(true); }
        else
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(g.GetComponent<Collider>());
            g.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var trn = g.AddComponent<TrailRenderer>();
            trn.sharedMaterial = Mats.Trail();
            trn.shadowCastingMode = ShadowCastingMode.Off;
            t = g.transform;
            t.SetParent(transform, false);
        }
        t.position = pos;
        var tr = t.GetComponent<TrailRenderer>();
        tr.Clear();
        tr.time = .16f;
        tr.startWidth = r * 1.5f;
        tr.endWidth = 0f;
        tr.startColor = c;
        tr.endColor = new Color(c.r, c.g, c.b, 0f);
        t.GetComponent<Renderer>().sharedMaterial = m;
        return t;
    }
    void FreeBall(Transform t) { if (t == null) return; t.gameObject.SetActive(false); ballPool.Push(t); }

    // ================= главный цикл =================
    float startHint;

    void PlayMusic(bool battle)
    {
        var c = battle ? Music.Battle : Music.Lobby;
        if (musicSrc.clip != c) { musicSrc.clip = c; musicSrc.Play(); }
    }

    void Update()
    {
        float dt = Mathf.Min(.033f, Time.deltaTime);
        musicSrc.volume = muted ? 0f : state == GState.Paused ? .1f : state == GState.Lobby ? .3f : .24f;
        if (state == GState.Lobby) { LobbyUpdate(dt); return; }
        if (state == GState.Play)
        {
            if (Inp.Down(K.Esc)) { Pause(); return; }
            if (Inp.Down(K.M)) muted = !muted;
            Step(dt);
        }
        else if (state == GState.Paused)
        {
            if (Inp.Down(K.Esc)) Resume();
        }
        else if (state == GState.Ended) Step(dt * .5f);
    }

    void OnApplicationFocus(bool focus) { if (!focus && state == GState.Play) Pause(); }

    public void Pause()
    {
        if (state != GState.Play) return;
        state = GState.Paused;
        Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
    }
    public void Resume()
    {
        if (state != GState.Paused) return;
        state = GState.Play;
        Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
    }

    void LobbyUpdate(float dt)
    {
        if (preview == null) return;
        float tt = Time.time;
        preview.hullT.rotation = Quaternion.Euler(0, tt * 18f, 0);
        preview.turT.rotation = Quaternion.Euler(0, tt * 18f + Mathf.Sin(tt * .9f) * 50f, 0);
    }

    void Step(float dt)
    {
        time += dt; startHint -= dt; medalT -= dt;
        if (!ended) { matchT -= dt; if (matchT <= 0) EndMatch(); }
        puTimer -= dt;
        if (puTimer <= 0) { puTimer = 8f + Random.value * 4f; SpawnPU(true); }
        PlayerInput(dt);

        for (int i = 0; i < tanks.Count; i++)
        {
            var t = tanks[i];
            if (!t.alive) { t.respT -= dt; if (t.respT <= 0 && !ended) Spawn(t); continue; }
            if (t.ai != null) t.ai.Think(t, dt);
            t.fxDD = Mathf.Max(0, t.fxDD - dt); t.fxArmor = Mathf.Max(0, t.fxArmor - dt);
            t.fxSpeed = Mathf.Max(0, t.fxSpeed - dt); t.fxSlow = Mathf.Max(0, t.fxSlow - dt);
            t.fxOD = Mathf.Max(0, t.fxOD - dt); t.fxRage = Mathf.Max(0, t.fxRage - dt); t.over = t.over > 0 ? Mathf.Max(0, t.over - t.maxhp * .012f * dt) : 0;
            t.sup = Mathf.Min(1f, t.sup + dt / 45f);
            t.fxBurn = Mathf.Max(0, t.fxBurn - dt); t.fxInv = Mathf.Max(0, t.fxInv - dt);
            t.freeze = Mathf.Max(0, t.freeze - dt * .35f);
            if (t.fxBurn > 0)
            {
                Hurt(t, 20f * dt, t.burnOwner, true);
                if (Random.value < .5f) Fx.I.Spawn(M.V3(t.pos, 1.5f) + Random.insideUnitSphere * .8f, new Vector3(0, 3f, 0), new Color(1f, .55f, .15f), .4f, .4f);
            }
            if (!t.alive) continue;
            t.hitFlash = Mathf.Max(0, t.hitFlash - dt);
            if (t.hp < t.maxhp * .35f && Random.value < .25f)
                Fx.I.Spawn(M.V3(t.pos, 1.6f), new Vector3(Random.Range(-.6f, .6f), 2.2f, Random.Range(-.6f, .6f)), new Color(.2f, .2f, .2f), .9f, .7f);
            MoveTank(t, dt);
            if (Mathf.Abs(t.spd) > 3f && Random.value < .35f)
            {
                Vector2 back = t.pos - M.Dir(t.hull) * (t.h.len * .5f);
                Fx.I.Spawn(M.V3(back, .3f) + Random.insideUnitSphere * .6f, new Vector3(0, 1.2f, 0), new Color(.45f, .42f, .38f), .55f, .55f);
            }
            UpdWeapon(t, dt);
            CollectPU(t);
        }
        TankCollide();
        UpdProjs(dt);
        UpdModes(dt);
        UpdVisuals(dt);

        for (int i = beams.Count - 1; i >= 0; i--)
        {
            var b = beams[i]; b.life -= dt;
            if (b.life <= 0) { Destroy(b.a.gameObject); Destroy(b.b.gameObject); beams.RemoveAt(i); continue; }
            float k = b.life / b.max;
            b.a.startWidth = b.a.endWidth = b.w * 2.6f * k;
            b.b.startWidth = b.b.endWidth = b.w * .8f * k;
        }
        for (int i = pops.Count - 1; i >= 0; i--) { pops[i].life -= dt; pops[i].pos += Vector3.up * 2.5f * dt; if (pops[i].life <= 0) pops.RemoveAt(i); }
        for (int i = feed.Count - 1; i >= 0; i--) { feed[i].t -= dt; if (feed[i].t <= 0) feed.RemoveAt(i); }
        UpdPickups(dt);

        player.accT -= dt;
        if (player.accT <= 0) { player.accT = .35f; if (player.acc >= 1f) Pop(player.accPos, Mathf.RoundToInt(player.acc).ToString(), Color.white); player.acc = 0; }
        shake = Mathf.Max(0, shake - dt * 20f);
    }

    void PlayerInput(float dt)
    {
        var p = player;
        Vector2 md = Inp.MouseDelta;
        if (!ended)
        {
            float sens = S.sens;
            if (p.alive && p.w.type == WType.Shaft) sens *= Mathf.Lerp(1f, .35f, p.charge);
            camYaw += md.x * sens * Mathf.Deg2Rad;
            camPitch = Mathf.Clamp(camPitch - md.y * sens, 6f, 60f);
        }
        if (ended || !p.alive) { p.inF = 0; p.inT = 0; p.inFire = false; return; }
        p.inF = ((Inp.Held(K.W) || Inp.Held(K.Up)) ? 1 : 0) - ((Inp.Held(K.S) || Inp.Held(K.Down)) ? 1 : 0);
        p.inT = ((Inp.Held(K.D) || Inp.Held(K.Right)) ? 1 : 0) - ((Inp.Held(K.A) || Inp.Held(K.Left)) ? 1 : 0);
        p.inAim = camYaw;
        p.inFire = Inp.Fire || Inp.Held(K.Space) || (p.w.type == WType.Shaft && Inp.Aim);
        if (Inp.Down(K.N1)) UseItem(0);
        if (Inp.Down(K.N2)) UseItem(1);
        if (Inp.Down(K.N3)) UseItem(2);
        if (Inp.Down(K.N4)) UseItem(3);
        if (Inp.Down(K.E)) UseSuper(p);
    }

    // ================= движение =================
    void MoveTank(Tank t, float dt)
    {
        var h = t.h;
        float sm = 1f;
        if (t.fxSpeed > 0) sm *= 1.5f;
        if (t.fxOD > 0) sm *= 1.7f;
        if (t.fxSlow > 0) sm *= t.freeze >= .97f ? 0f : Mathf.Lerp(.8f, .12f, t.freeze);   // полная заморозка = приморожен к месту
        if (Carrying(t)) sm *= .9f;
        float slowT = (t.w.type == WType.Shaft && t.charge > 0) ? .2f : 1f;
        if (t.w.type == WType.Vulcan && t.inFire && t.spin > .1f) slowT *= .55f;
        t.hull += t.inT * h.turn * dt * (t.fxSlow > 0 ? (t.freeze >= .97f ? 0f : Mathf.Lerp(.7f, .15f, t.freeze)) : 1f) * (t.fxSpeed > 0 ? 1.25f : 1f);
        float target = t.inF * h.spd * sm * (t.inF < 0 ? .7f : 1f) * slowT;
        t.spd += (target - t.spd) * Mathf.Min(1f, dt * 5f);
        Vector2 old = t.pos;
        t.pos += M.Dir(t.hull) * t.spd * dt;
        Arena.ResolveWalls(ref t.pos, t.R);
        Vector2 moved = t.pos - old;
        t.vel = Vector2.Lerp(t.vel, moved / Mathf.Max(dt, .0001f), .25f);
        t.trk += Vector2.Dot(moved, M.Dir(t.hull));

        float da = M.AngDiff(t.tur, t.inAim);
        float ts = t.isPlayer ? 6.5f : t.ai.D.turn;
        if (t.w.type == WType.Shaft && t.charge > 0) ts *= .45f;
        if (t.w.type == WType.Rail && t.rc > 0) ts *= .5f;
        if (t.w.type == WType.Vulcan && t.inFire && t.spin > .1f) ts *= .7f;
        t.tur += Mathf.Clamp(da, -ts * dt, ts * dt);
    }

    void TankCollide()
    {
        for (int i = 0; i < tanks.Count; i++)
            for (int j = i + 1; j < tanks.Count; j++)
            {
                var a = tanks[i]; var b = tanks[j];
                if (!a.alive || !b.alive) continue;
                Vector2 dv = b.pos - a.pos;
                float d = dv.magnitude, m = a.R + b.R;
                if (d < m && d > .01f)
                {
                    Vector2 push = dv / d * ((m - d) / 2f);
                    a.pos -= push; b.pos += push;
                    Arena.ResolveWalls(ref a.pos, a.R); Arena.ResolveWalls(ref b.pos, b.R);
                }
            }
    }

    // ================= урон =================
    public float Hurt(Tank t, float amt, Tank att, bool cont = false)
    {
        if (!t.alive || t.fxInv > 0) return 0f;
        if (att != null && att != t && !Enemy(att, t)) return 0f;
        if (att != null && att.fxDD > 0) amt *= 2f;
        if (att != null && att.ai != null) amt *= att.ai.D.dmg;
        if (t.fxArmor > 0) amt *= .5f;
        if (t.fxRage > 0) amt *= .7f;
        if (att != null && att.fxRage > 0) amt *= 2f;
        if (att != null && att != t) att.sup = Mathf.Min(1f, att.sup + amt / 9000f);
        if (t.over > 0) { float ab = Mathf.Min(t.over, amt); t.over -= ab; amt -= ab; if (amt <= 0) return ab; }
        t.hp -= amt;
        if (att != null && att != t) { t.lastAtk = att; t.lastAtkT = time; }
        if (att == player && t != player) { player.acc += amt; player.accPos = t.pos; if (!cont) Sfx.Play2D("hit", .5f); }
        if (t == player && att != null && att != t) { t.hitFrom = att.pos; t.hitT = time; }
        if (t == player) { player.hitFlash = .35f; shake = Mathf.Max(shake, Mathf.Clamp(amt / 40f, .5f, 6f)); }
        if (t.hp <= 0) Kill(t, att);
        return amt;
    }

    void Kill(Tank t, Tank att)
    {
        t.alive = false; t.deaths++; t.respT = 3f; t.killer = att; t.beamT = null; t.charge = 0; t.rc = 0; t.firing = false;
        DropFlags(t);
        bool by = att != null && att != t;
        if (by) att.kills++;
        t.streak = 0;
        if (by)
        {
            att.streak++;
            if (att == player)
            {
                Sfx.Play2D("kill", .8f);
                string[] med = { "", "", "ДВОЙНОЕ УБИЙСТВО!", "ТРОЙНОЕ УБИЙСТВО!", "СЕРИЯ x4!", "СЕРИЯ x5 — ТАК ДЕРЖАТЬ!" };
                if (att.streak >= 2) { medal = att.streak < med.Length ? med[att.streak] : "НЕУДЕРЖИМЫЙ x" + att.streak + "!"; medalT = 2.5f; }
            }
        }
        if (t == player) { medal = null; medalT = 0; }
        feed.Insert(0, new FeedItem { a = by ? att.name : null, ca = by ? att.color : Color.white, v = t.name, cv = t.color, w = by ? att.w.name : "сгорел", t = 6f });
        if (feed.Count > 6) feed.RemoveAt(6);
        Explosion(t.pos, 4.5f, t.color);
        if (Random.value < .4f && pus.Count < 14)   // лут с убитого
        {
            Vector2 q = t.pos; Arena.ResolveWalls(ref q, 1.2f);
            var lp = MakePickup(q, Bag[Random.Range(0, Bag.Length)], false);
            Fx.I.Ring3(M.V3(q), 4f, .5f, Data.PUCol[(int)lp.type]);
        }
        for (int i = 0; i < 6; i++)
            Fx.I.Spawn(M.V3(t.pos, 1f), new Vector3(Random.Range(-9f, 9f), Random.Range(4f, 10f), Random.Range(-9f, 9f)), new Color(.15f, .15f, .15f), 1.6f, .7f);
        if (by && S.mode == GameMode.DM && att.kills >= S.limit && !ended) EndMatch();
    }

    void Explosion(Vector2 p, float R, Color col)
    {
        Vector3 c = M.V3(p, 1f);
        Fx.I.Burst(c, 26, col, R * 5f, .7f, .55f);
        Fx.I.Burst(c, 12, new Color(1f, .95f, .75f), R * 3f, .4f, .45f);
        Fx.I.Burst(c, 10, new Color(.2f, .2f, .2f), R * 2f, 1f, .7f);
        Fx.I.Ring3(c, R, .35f, col);
        Fx.I.Flash(c + new Vector3(0, 1.5f, 0), Color.Lerp(col, Color.white, .5f), 5f, 24f, .28f);
        Sfx.Play("boom", p, 1f);
        if (player != null) shake = Mathf.Max(shake, Mathf.Clamp01(1f - (p - player.pos).magnitude / 35f) * R * 1.2f);
    }

    void Explode(Proj p)
    {
        float R = p.w.splash * (p.power ? 1.3f : 1f);
        Explosion(p.p, R * (p.power ? 1.1f : .8f), p.w.col);
        foreach (var o in tanks)
        {
            if (!o.alive || !Enemy(p.owner, o)) continue;
            float d = (o.pos - p.p).magnitude - o.R;
            if (d < R)
            {
                Hurt(o, p.dmg * (1f - Mathf.Clamp01(d / R) * .7f), p.owner);
                Vector2 kb = o.pos - p.p; float km = kb.magnitude;
                if (km > .01f) { o.pos += kb / km * (p.power ? 7f : 3.2f) * Mathf.Min(1f, R / 5.75f) * (1f - Mathf.Clamp01(d / R)); Arena.ResolveWalls(ref o.pos, o.R); }
            }
        }
    }

    // ================= оружие =================
    Vector2 Muzzle(Tank t) { return t.pos + M.Dir(t.tur) * (t.w.bLen + .5f); }

    void Shoot(Tank t)
    {
        var w = t.w;
        for (int i = 0; i < w.pellets; i++)
        {
            float a = t.tur + (Random.value * 2f - 1f) * w.spread;
            float off = 0f;
            if (w.alt) { t.alt = 1 - t.alt; off = t.alt == 1 ? -.45f : .45f; }
            if (w.wild) { off = i == 0 ? -.45f : .45f; if (i == 1) a += Random.Range(-.5f, .5f); }   // Цунами: 2-й заряд неуправляемый
            Vector2 d = M.Dir(t.tur), right = new Vector2(d.y, -d.x);
            float dmg = w.dmg; bool crit = false;
            if (w.crit > 0 && Random.value < w.crit) { dmg *= 1.8f; crit = true; }
            bool pw = w.id == "thunder" && (t.shots % 3 == 2);   // Гром: каждый 3-й выстрел — мощный, с отбросом
            if (pw) { dmg *= 2.2f; }
            var p = new Proj { power = pw, p = t.pos + d * (w.bLen + .5f) + right * off, v = M.Dir(a) * w.spd, life = w.life, dmg = dmg, r = pw ? w.pr * 1.6f : w.pr, owner = t, w = w, bnc = w.bnc, crit = crit, col = (crit || pw) ? Color.white : w.col, weave = w.wild && i == 1, hue = Random.value * 6f };
            p.vis = GetBall(Mats.Unlit(p.col), M.V3(p.p, 1.4f), p.col, p.r);
            projs.Add(p);
            if (pw) { Fx.I.Burst(M.V3(p.p, 1.4f), 14, w.col, 12f, .3f, .35f); Fx.I.Flash(M.V3(p.p, 1.6f), Color.white, 4f, 18f, .12f); }
            if (i == 0) { Fx.I.Burst(M.V3(p.p, 1.4f), 4, w.col, 6f, .15f, .25f); Fx.I.Flash(M.V3(p.p, 1.6f), w.col, 2.4f, 13f, .07f); }
        }
        t.recoil = w.id == "thunder" && t.shots % 3 == 2 ? 2.2f : 1f;
        Sfx.Play(w.id, t.pos, w.id == "thunder" && t.shots % 3 == 2 ? 1f : .65f);
        t.shots++;
    }

    void UpdProjs(float dt)
    {
        for (int i = projs.Count - 1; i >= 0; i--)
        {
            var p = projs[i];
            p.life -= dt;
            if (p.life <= 0) { if (p.w.splash > 0) Explode(p); FreeBall(p.vis); projs.RemoveAt(i); continue; }
            if (p.w.type == WType.Mortar)
            {
                p.el += dt;
                float s = Mathf.Clamp01(p.el / p.flight);
                p.p = Vector2.Lerp(p.a0, p.tgt, s);
                Vector3 mpos = new Vector3(p.p.x, 1.6f + p.arcH * 4f * s * (1f - s), p.p.y);
                p.vis.position = mpos;
                p.vis.localScale = Vector3.one * p.r * 2.2f;
                if (Random.value < .6f) Fx.I.Spawn(mpos, Vector3.zero, p.col, .35f, .4f);
                if (Mathf.Repeat(p.el, .4f) < dt) Fx.I.Ring3(M.V3(p.tgt), p.w.splash, .5f, p.col);
                if (s >= 1f) { Explode(p); FreeBall(p.vis); projs.RemoveAt(i); }
                continue;
            }
            if (p.weave)   // неуправляемый заряд: виляет змейкой
            {
                p.el += dt;
                float wcur = Mathf.Atan2(p.v.x, p.v.y) + Mathf.Sin(p.el * 10f + p.hue) * 3.6f * dt;
                p.v = M.Dir(wcur) * p.v.magnitude;
            }
            if (p.w.type == WType.Wave) p.r = Mathf.Lerp(.8f, 4.2f, 1f - p.life / p.maxLife);
            if (p.w.type == WType.Missile)
            {
                float cur = Mathf.Atan2(p.v.x, p.v.y), spn = Mathf.Min(p.w.spd * 1.6f, p.v.magnitude + p.w.spd * .9f * dt);
                if (p.homeT != null && p.homeT.alive)
                {
                    float da = M.AngDiff(cur, M.AngTo(p.p, p.homeT.pos));
                    cur += Mathf.Clamp(da, -p.turn * dt, p.turn * dt);
                }
                p.v = M.Dir(cur) * spn;
            }
            float sp = p.v.magnitude;
            int steps = Mathf.Max(1, Mathf.CeilToInt(sp * dt / .4f));
            float sdt = dt / steps;
            bool dead = false;
            for (int s = 0; s < steps && !dead; s++)
            {
                Vector2 old = p.p;
                p.p += p.v * sdt;
                float wr = p.w.type == WType.Wave ? .6f : p.r;
                for (int k = 0; k < (p.w.flyOver ? 0 : Arena.walls.Count); k++)
                {
                    var wl = Arena.walls[k];
                    if (p.p.x > wl.x - wr && p.p.x < wl.x + wl.w + wr && p.p.y > wl.y - wr && p.p.y < wl.y + wl.h + wr)
                    {
                        if (p.bnc > 0)
                        {
                            if (old.x <= wl.x - wr || old.x >= wl.x + wl.w + wr) p.v.x = -p.v.x; else p.v.y = -p.v.y;
                            p.p = old; p.bnc--;
                            Fx.I.Burst(M.V3(p.p, 1.4f), 5, p.col, 6f, .2f, .25f);
                            Sfx.Play("ping", p.p, .35f);
                        }
                        else
                        {
                            dead = true;
                            if (p.w.splash > 0) Explode(p); else Fx.I.Burst(M.V3(p.p, 1.4f), 5, p.col, 5f, .2f, .25f);
                        }
                        break;
                    }
                }
                if (dead) break;
                for (int k = 0; k < tanks.Count; k++)
                {
                    var t = tanks[k];
                    if (!t.alive || !Enemy(p.owner, t)) continue;
                    if (p.w.type == WType.Wave)
                    {
                        if (p.hit.Contains(t)) continue;
                        float rw = t.R + p.r;
                        if ((t.pos - p.p).sqrMagnitude < rw * rw)
                        {
                            p.hit.Add(t);
                            Hurt(t, p.dmg, p.owner);
                            Vector2 wdir = p.v / Mathf.Max(.01f, p.v.magnitude);
                            t.pos += wdir * 5f;
                            Arena.ResolveWalls(ref t.pos, t.R);
                            t.fxSlow = Mathf.Max(t.fxSlow, .9f); t.freeze = Mathf.Max(t.freeze, .3f);
                            Fx.I.Burst(M.V3(t.pos, 1.4f), 10, p.col, 9f, .35f, .4f);
                        }
                        continue;
                    }
                    float rr = t.R + p.r;
                    if ((t.pos - p.p).sqrMagnitude < rr * rr)
                    {
                        if (p.w.splash > 0) Explode(p);
                        else
                        {
                            Hurt(t, p.dmg, p.owner);
                            Fx.I.Burst(M.V3(p.p, 1.4f), 6, p.col, 7f, .25f, .25f);
                            if (p.crit && p.owner == player) Pop(t.pos, "КРИТ!", new Color(1f, .88f, .3f), true);
                        }
                        dead = true; break;
                    }
                }
            }
            if (dead) { FreeBall(p.vis); projs.RemoveAt(i); continue; }
            var vt = p.vis;
            float vy = 1.4f;
            if (p.w.flyOver) vy = (p.homeT != null && p.homeT.alive) ? Mathf.Lerp(1.6f, 7f, Mathf.Clamp01(((p.homeT.pos - p.p).magnitude - 3f) / 14f)) : 1.6f;
            vt.position = M.V3(p.p, vy);
            float sz = p.r * 2f;
            if (p.w.shape == 4)
            {
                vt.localScale = new Vector3(p.r * 2.6f, .7f, .6f);
                if (sp > .1f) vt.rotation = Quaternion.LookRotation(new Vector3(p.v.x, 0, p.v.y));
                Vector2 perp = new Vector2(p.v.y, -p.v.x) / Mathf.Max(.01f, sp);
                for (int q = 0; q < 2; q++)
                    Fx.I.Spawn(M.V3(p.p + perp * Random.Range(-p.r, p.r), 1.2f), new Vector3(Random.Range(-2f, 2f), 2f, Random.Range(-2f, 2f)), p.col, .35f, .45f);
            }
            else if (p.w.shape == 1) vt.localScale = Vector3.one * (p.w.splash > 0 ? sz : sz * 1.25f);
            else
            {
                vt.localScale = p.w.shape == 2 ? new Vector3(sz * .55f, sz * .55f, sz * 5.5f) : new Vector3(sz, sz, sz * 2.4f);
                if (sp > .1f) vt.rotation = Quaternion.LookRotation(new Vector3(p.v.x, 0, p.v.y));
            }
            if (p.w.type == WType.Missile)
            {
                Fx.I.Spawn(M.V3(p.p, 1.5f), Vector3.zero, new Color(.75f, .75f, .75f), .55f, .55f);
                Fx.I.Spawn(M.V3(p.p, 1.5f), Vector3.zero, p.col, .15f, .4f);
            }
            if (p.w.bnc > 0 && Random.value < .7f)
                Fx.I.Spawn(M.V3(p.p, 1.4f), new Vector3(Random.Range(-3f, 3f), Random.Range(0f, 3f), Random.Range(-3f, 3f)), p.col, .3f, .28f);
            if (Random.value < .5f) Fx.I.Spawn(M.V3(p.p, 1.4f), Vector3.zero, p.col, .18f, p.r * 1.2f);
        }
    }

    void UpdWeapon(Tank t, float dt)
    {
        var w = t.w;
        t.cd = Mathf.Max(0, t.cd - dt * (t.fxOD > 0 ? 2f : 1f));
        t.recoil = Mathf.Max(0, t.recoil - dt * 6f);
        bool fire = t.inFire && t.alive;
        t.firing = false;
        switch (w.type)
        {
            case WType.Proj:
                if (fire && t.cd <= 0)
                {
                    Shoot(t); t.cd = w.cd; t.cdMax = w.cd;
                    if (w.mag > 0)   // Хаммер: магазин
                    {
                        t.ammo--;
                        if (t.ammo <= 0) { t.ammo = w.mag; t.cd = w.reload; t.cdMax = w.reload; Sfx.Play("pump", t.pos, .7f); }
                    }
                }
                break;
            case WType.Vulcan:
                if (fire && t.spin <= 0f) Sfx.Play("spinup", t.pos, .6f);
                t.spin = Mathf.Clamp01(t.spin + (fire ? dt / .55f : -dt / 1f));
                if (fire && t.spin > .3f && t.cd <= 0) { Shoot(t); t.cd = Mathf.Lerp(.12f, .04f, t.spin); }
                t.firing = fire;
                break;
            case WType.Rail:
                if (t.rc > 0)
                {
                    t.rc += dt;
                    {
                        float kc = Mathf.Clamp01(t.rc / w.charge);
                        Vector3 mp = M.V3(Muzzle(t), 1.4f);
                        for (int q = 0; q < 2; q++)
                        {
                            Vector3 off = Random.onUnitSphere * Mathf.Lerp(3.2f, 1.2f, kc);
                            Fx.I.Spawn(mp + off, off * -6f, w.col, .22f, .3f + kc * .3f);
                        }
                        Fx.I.Flash(mp, w.col, .8f + kc * 3.5f, 9f, .06f);
                    }
                    if (t.rc >= w.charge) { FireHit(t, w.dmg, true, w.col, .55f, .6f); Sfx.Play("rail", t.pos, .9f); t.rc = 0; t.cd = w.cd; }
                }
                else if (fire && t.cd <= 0) { t.rc = .0001f; Sfx.Play("railcharge", t.pos, .7f); }
                break;
            case WType.Shaft:
                if (fire && t.cd <= 0) { if (t.charge <= 0) Sfx.Play("scope", t.pos, .6f); t.charge = Mathf.Min(1f, t.charge + dt / w.chargeT); }
                else if (t.charge > 0)
                {
                    float chg = t.charge;
                    float sdmg = chg >= .9f ? w.dmgMax : Mathf.Lerp(w.dmgMin, 1100f, chg / .9f);   // полный заряд = убийство с одного попадания
                    float saveTur = t.tur;
                    t.tur += Random.Range(-1f, 1f) * (1f - chg) * .06f;                              // без заряда прицел «плавает»
                    FireHit(t, sdmg, false, w.col, .15f + chg * .35f, chg >= .9f ? .6f : .35f);
                    t.tur = saveTur;
                    Sfx.Play("shaft", t.pos, .9f);
                    t.charge = 0; t.cd = w.cd;
                }
                break;
            case WType.Cone:
                if (fire) { t.firing = true; ConeTick(t, dt); }
                break;
            case WType.Isida:
                IsidaTick(t, dt, fire);
                break;
            case WType.Wave:
                if (fire && t.cd <= 0) { ShootWave(t); t.cd = w.cd; t.cdMax = w.cd; }
                break;
            case WType.Mortar:
                if (fire && t.cd <= 0) { ShootMortar(t); t.cd = w.cd; t.cdMax = w.cd; }
                break;
            case WType.Missile:
                UpdLock(t, dt);
                if (fire && t.cd <= 0) { ShootMissiles(t); t.cd = w.cd; t.cdMax = w.cd; t.lockTime = 0f; }
                break;
        }
        if (t.firing && (w.type == WType.Cone || w.type == WType.Isida))
        {
            t.tickT -= dt;
            if (t.tickT <= 0) { t.tickT = .12f; Sfx.Play(w.id, t.pos, .4f); }
        }
    }

    // Цунами: расширяющаяся волна, проходит сквозь врагов
    void ShootWave(Tank t)
    {
        var w = t.w;
        Vector2 d = M.Dir(t.tur);
        var p = new Proj { p = t.pos + d * (w.bLen + .5f), v = d * w.spd, life = w.life, maxLife = w.life, dmg = w.dmg, r = .8f, owner = t, w = w, col = w.col, hit = new List<Tank>() };
        p.vis = GetBall(Mats.Unlit(p.col), M.V3(p.p, 1.3f), p.col, .8f);
        projs.Add(p);
        Fx.I.Burst(M.V3(p.p, 1.3f), 12, w.col, 12f, .35f, .5f);
        Fx.I.Flash(M.V3(p.p, 1.6f), w.col, 3f, 14f, .1f);
        t.recoil = 1.4f;
        Sfx.Play("tsunami", t.pos, .8f);
    }

    // Скорпион: точка падения — упреждённая позиция врага в конусе прицела, иначе 30 м по прицелу
    public Vector2 MortarTarget(Tank t)
    {
        var w = t.w;
        Tank best = null; float ba = 1e9f;
        foreach (var o in tanks)
        {
            if (!o.alive || !Enemy(t, o)) continue;
            float dist = (o.pos - t.pos).magnitude;
            if (dist > w.range || dist < 8f) continue;
            float a = Mathf.Abs(M.AngDiff(t.tur, M.AngTo(t.pos, o.pos)));
            if (a < .3f && a < ba) { ba = a; best = o; }
        }
        Vector2 res;
        if (best != null)
        {
            float T = Mathf.Max(.7f, (best.pos - t.pos).magnitude / w.spd);
            res = best.pos + best.vel * T;
        }
        else res = t.pos + M.Dir(t.tur) * 30f;
        res.x = Mathf.Clamp(res.x, 1f, Arena.W - 1f);
        res.y = Mathf.Clamp(res.y, 1f, Arena.H - 1f);
        return res;
    }

    void ShootMortar(Tank t)
    {
        var w = t.w;
        Vector2 tgt = MortarTarget(t);
        float dist = (tgt - t.pos).magnitude;
        var p = new Proj
        {
            a0 = t.pos + M.Dir(t.tur) * (w.bLen + .3f), tgt = tgt, flight = Mathf.Max(.7f, dist / w.spd), arcH = 6f + dist * .12f,
            life = 99f, dmg = w.dmg, r = w.pr, owner = t, w = w, col = w.col
        };
        p.p = p.a0;
        p.vis = GetBall(Mats.Unlit(p.col), M.V3(p.p, 1.6f), p.col, p.r);
        projs.Add(p);
        Vector3 mp = M.V3(p.a0, 1.6f);
        Fx.I.Burst(mp, 14, new Color(.85f, .8f, .7f), 10f, .5f, .6f);
        Fx.I.Flash(mp, w.col, 3.5f, 16f, .12f);
        Fx.I.Ring3(M.V3(tgt), w.splash, .7f, w.col);
        t.recoil = 1.8f;
        Sfx.Play("scorpion", t.pos, .9f);
    }

    // Страйкер: захват цели в конусе прицела
    void UpdLock(Tank t, float dt)
    {
        var w = t.w;
        Tank best = null; float ba = 1e9f;
        foreach (var o in tanks)
        {
            if (!o.alive || !Enemy(t, o)) continue;
            float dist = (o.pos - t.pos).magnitude;
            if (dist > w.range || !Arena.LOS(t.pos, o.pos)) continue;
            float a = Mathf.Abs(M.AngDiff(t.tur, M.AngTo(t.pos, o.pos)));
            if (a < .22f && a < ba) { ba = a; best = o; }
        }
        if (best != null && best == t.lockT)
        {
            float prev = t.lockTime;
            t.lockTime += dt;
            if (prev < w.lockTime && t.lockTime >= w.lockTime && t.isPlayer) Sfx.Play2D("lock", .6f);
        }
        else { t.lockT = best; t.lockTime = 0f; }
    }

    void ShootMissiles(Tank t)
    {
        var w = t.w;
        bool locked = t.lockT != null && t.lockT.alive && t.lockTime >= w.lockTime;
        Vector2 d = M.Dir(t.tur), right = new Vector2(d.y, -d.x);
        int nm = w.missiles;
        for (int i = 0; i < nm; i++)
        {
            float oo = i - (nm - 1) / 2f;
            float a = t.tur + oo * .11f + (Random.value * 2f - 1f) * .03f;
            var p = new Proj
            {
                p = t.pos + d * (w.bLen + .3f) + right * (oo * .6f), v = M.Dir(a) * (w.spd * .55f), life = w.life, dmg = w.dmg, r = w.pr,
                owner = t, w = w, col = w.col, homeT = locked ? t.lockT : null, turn = locked ? w.homing : 0f
            };
            p.vis = GetBall(Mats.Unlit(p.col), M.V3(p.p, 1.6f), p.col, p.r);
            projs.Add(p);
        }
        Vector3 mp = M.V3(t.pos + d * (w.bLen + .3f), 1.6f);
        Fx.I.Burst(mp, 10, new Color(.9f, .9f, .9f), 9f, .45f, .55f);
        Fx.I.Flash(mp, w.col, 3f, 14f, .1f);
        t.recoil = 1.2f;
        Sfx.Play(w.id == "scorpion" ? "scorpion" : "striker", t.pos, .9f);
    }

    int FireHit(Tank t, float dmg, bool pierce, Color col, float width, float life)
    {
        Vector2 dir = M.Dir(t.tur), m = Muzzle(t);
        float far = 250f;
        float tw = Arena.RayWall(m, m + dir * far, 0f);
        float wd = float.IsPositiveInfinity(tw) ? far : tw * far;
        var hits = new List<HitRec>();
        foreach (var o in tanks)
        {
            if (!o.alive || !Enemy(t, o)) continue;
            float d = Arena.RayCircle(m, dir, o.pos, o.R);
            if (d >= 0 && d <= wd) hits.Add(new HitRec { o = o, d = d });
        }
        hits.Sort((a, b) => a.d.CompareTo(b.d));
        if (!pierce && hits.Count > 1) hits.RemoveRange(1, hits.Count - 1);
        float end = wd;
        if (!pierce && hits.Count > 0) end = hits[0].d;
        foreach (var h in hits)
        {
            Fx.I.Burst(M.V3(m + dir * h.d, 1.4f), 10, col, 10f, .3f, .3f);
            Hurt(h.o, dmg, t);
        }
        AddBeam(M.V3(m, 1.4f), M.V3(m + dir * end, 1.4f), col, width, life);
        Fx.I.Burst(M.V3(m + dir * end, 1.4f), 8, col, 8f, .3f, .25f);
        t.recoil = 1.6f;
        return hits.Count;
    }

    void AddBeam(Vector3 a, Vector3 b, Color col, float width, float life)
    {
        var bv = new BeamVis { life = life, max = life, w = width };
        bv.a = NewLine(col, a, b);
        bv.b = NewLine(Color.white, a, b);
        beams.Add(bv);
    }

    LineRenderer NewLine(Color c, Vector3 a, Vector3 b)
    {
        var g = new GameObject("beam");
        g.transform.SetParent(transform, false);
        var lr = g.AddComponent<LineRenderer>();
        lr.positionCount = 2;
        lr.SetPosition(0, a); lr.SetPosition(1, b);
        lr.sharedMaterial = Mats.Unlit(c);
        lr.shadowCastingMode = ShadowCastingMode.Off;
        return lr;
    }

    void ConeTick(Tank t, float dt)
    {
        var w = t.w;
        Vector2 m = Muzzle(t);
        float arc = w.arc * Mathf.Deg2Rad;
        for (int i = 0; i < 3; i++)
        {
            float a = t.tur + Random.Range(-arc, arc) * .8f, s = Random.Range(14f, 22f);
            Vector2 d = M.Dir(a);
            Color c;
            if (w.burn) { int k = Random.Range(0, 3); c = k == 0 ? new Color(1f, .35f, .1f) : k == 1 ? new Color(1f, .7f, .16f) : new Color(1f, .9f, .48f); }
            else { int k = Random.Range(0, 3); c = k == 0 ? new Color(.75f, .94f, 1f) : k == 1 ? new Color(.56f, .84f, 1f) : new Color(.9f, .98f, 1f); }
            Fx.I.Spawn(M.V3(m, 1.4f), new Vector3(d.x * s + t.vel.x, .4f, d.y * s + t.vel.y), c, w.range / s * Random.Range(.7f, 1f), Random.Range(.4f, .8f));
        }
        foreach (var o in tanks)
        {
            if (o == t || !o.alive || !Enemy(t, o)) continue;
            Vector2 dv = o.pos - t.pos;
            float d = dv.magnitude;
            if (d > w.range + o.R) continue;
            if (Mathf.Abs(M.AngDiff(t.tur, M.AngTo(t.pos, o.pos))) > arc + Mathf.Atan2(o.R, d)) continue;
            if (!Arena.LOS(t.pos, o.pos)) continue;
            Hurt(o, w.dps * dt, t, true);
            if (w.burn) { o.fxBurn = 4.5f; o.burnOwner = t; }
            if (w.slow) { o.freeze = Mathf.Min(1f, o.freeze + dt * .9f); o.fxSlow = 1.6f; }
        }
    }

    void IsidaTick(Tank t, float dt, bool fire)
    {
        var w = t.w;
        if (!fire) { t.beamT = null; return; }
        t.firing = true;
        Tank tg = t.beamT;
        if (tg != null && (!tg.alive || (tg.pos - t.pos).magnitude > w.range * 1.15f || !Arena.LOS(t.pos, tg.pos) || (!Enemy(t, tg) && tg.hp >= tg.maxhp))) tg = null;
        if (tg == null)
        {
            float bs = 1e9f;
            foreach (var o in tanks)
            {
                if (!o.alive || o == t) continue;
                bool ally = !Enemy(t, o);
                if (ally && o.hp >= o.maxhp) continue;
                float dist = (o.pos - t.pos).magnitude;
                if (dist > w.range + o.R || !Arena.LOS(t.pos, o.pos)) continue;
                float a = Mathf.Abs(M.AngDiff(t.tur, M.AngTo(t.pos, o.pos)));
                if (a < .3f + Mathf.Atan2(o.R, dist) && a < bs) { bs = a; tg = o; }
            }
        }
        t.beamT = tg;
        if (tg != null)
        {
            if (Enemy(t, tg)) { float got = Hurt(tg, w.dps * dt, t, true); t.hp = Mathf.Min(t.maxhp, t.hp + got * .55f); }
            else tg.hp = Mathf.Min(tg.maxhp, tg.hp + w.dps * .8f * dt);
            if (Random.value < .4f)
                Fx.I.Spawn(M.V3(tg.pos, 1.4f), M.V3((t.pos - tg.pos) * 1.2f, 0f), new Color(.5f, 1f, .5f), .35f, .35f);
        }
    }

    // ================= дроп и расходники =================
    public int[] inv = new int[4];
    const int INV_MAX = 99;
    static readonly PUT[] Bag = { PUT.Repair, PUT.Repair, PUT.Repair, PUT.DD, PUT.DD, PUT.Armor, PUT.Armor, PUT.Speed, PUT.Speed };

    void SpawnPU(bool fall)
    {
        if (pus.Count >= 9) return;
        for (int tries = 0; tries < 40; tries++)
        {
            Vector2 p = new Vector2(Random.Range(6f, Arena.W - 6f), Random.Range(6f, Arena.H - 6f));
            if (Arena.IsBlockedPt(p)) continue;
            bool near = false;
            foreach (var o in pus) if ((o.pos - p).magnitude < 10f) near = true;
            if (near) continue;
            p = new Vector2((Mathf.Floor(p.x / Arena.GS) + .5f) * Arena.GS, (Mathf.Floor(p.y / Arena.GS) + .5f) * Arena.GS);
            var pu = MakePickup(p, Bag[Random.Range(0, Bag.Length)], fall);
            if (fall) { Msg("Сброшен груз с припасами!", Orange); Sfx.Play2D("pickup", .4f, .7f); }
            else Fx.I.Ring3(M.V3(p), 3f, .5f, Data.PUCol[(int)pu.type]);
            return;
        }
    }

    Pickup MakePickup(Vector2 p, PUT type, bool fall)
    {
        var pu = new Pickup { type = type, pos = p, landed = !fall, y = fall ? 46f : 1.4f };
        pu.go = new GameObject("PU");
        pu.go.transform.SetParent(modeRoot, false);
        Color c = Data.PUCol[(int)type];
        Mats.Prim(PrimitiveType.Cube, pu.go.transform, Vector3.zero, Vector3.one * 1.3f, Mats.Unlit(c), false);
        Mats.Prim(PrimitiveType.Cube, pu.go.transform, Vector3.zero, Vector3.one * 1.7f, Mats.Metal(M.Shade(c, .35f)));
        if (fall)
        {
            pu.chute = new GameObject("Chute");
            pu.chute.transform.SetParent(pu.go.transform, false);
            Mats.Prim(PrimitiveType.Sphere, pu.chute.transform, new Vector3(0, 4.2f, 0), new Vector3(5.6f, 2.8f, 5.6f), Mats.Lit(Color.Lerp(Color.white, c, .55f)));
            Mats.Prim(PrimitiveType.Cylinder, pu.chute.transform, new Vector3(0, 2.2f, 0), new Vector3(.07f, 1.5f, .07f), Mats.Lit(new Color(.85f, .85f, .85f)), false);
            pu.beam = new GameObject("DropBeam");
            pu.beam.transform.SetParent(modeRoot, false);
            Mats.Prim(PrimitiveType.Cylinder, pu.beam.transform, new Vector3(p.x, 20f, p.y), new Vector3(.35f, 20f, .35f), Mats.Unlit(c), false);
        }
        pus.Add(pu);
        return pu;
    }

    void UpdPickups(float dt)
    {
        for (int i = 0; i < pus.Count; i++)
        {
            var p = pus[i];
            p.t += dt;
            Color c = Data.PUCol[(int)p.type];
            if (!p.landed)
            {
                p.y -= 9f * dt;
                if (p.chute != null) p.chute.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(p.t * 2f) * 6f);
                if (Mathf.Repeat(p.t, .9f) < dt) Fx.I.Ring3(M.V3(p.pos), 3f, .7f, c);
                if (p.y <= 1.4f)
                {
                    p.y = 1.4f; p.landed = true;
                    if (p.chute != null) { Destroy(p.chute); p.chute = null; }
                    if (p.beam != null) { Destroy(p.beam); p.beam = null; }
                    Fx.I.Ring3(M.V3(p.pos), 7f, .5f, c);
                    Fx.I.Burst(M.V3(p.pos, 1.2f), 16, c, 9f, .5f, .4f);
                    Fx.I.Flash(M.V3(p.pos, 2f), c, 2.5f, 14f, .3f);
                    Sfx.Play("thud", p.pos, .9f);
                }
            }
            if (p.go != null)
            {
                float bob = p.landed ? Mathf.Sin(p.t * 3f) * .25f : 0f;
                p.go.transform.position = new Vector3(p.pos.x, p.y + bob, p.pos.y);
                p.go.transform.rotation = Quaternion.Euler(0, p.t * 90f, 0);
            }
        }
    }

    void CollectPU(Tank t)
    {
        for (int i = pus.Count - 1; i >= 0; i--)
        {
            var p = pus[i];
            if (!p.landed || (p.pos - t.pos).magnitude >= t.R + 1.1f) continue;
            Color c = Data.PUCol[(int)p.type];
            if (t == player)
            {
                if (inv[(int)p.type] >= INV_MAX) continue;
                inv[(int)p.type]++;
                Pop(t.pos, "+ " + Data.PUName[(int)p.type] + "  [" + ((int)p.type + 1) + "]", c, true);
            }
            else if (p.type == PUT.Repair) { if (t.hp >= t.maxhp) continue; t.hp = Mathf.Min(t.maxhp, t.hp + t.maxhp * .5f); }
            else if (p.type == PUT.DD) t.fxDD = Data.PUTime[1];
            else if (p.type == PUT.Armor) t.fxArmor = Data.PUTime[2];
            else t.fxSpeed = Data.PUTime[3];
            Fx.I.Ring3(M.V3(p.pos), 4f, .45f, c);
            Fx.I.Burst(M.V3(p.pos, 1.4f), 14, c, 9f, .5f, .4f);
            Sfx.Play("pickup", p.pos, .7f);
            if (p.go != null) Destroy(p.go);
            pus.RemoveAt(i);
        }
    }

    // суперспособность корпуса (клавиша E)
    public void UseSuper(Tank t)
    {
        if (t == null || !t.alive || ended || t.sup < 1f) return;
        t.sup = 0;
        Color c = t.h.supCol;
        switch (t.h.id)
        {
            case "hornet": t.fxOD = 7f; break;
            case "hunter": t.hp = t.maxhp; t.over = t.maxhp * .6f; break;
            case "viking": t.fxRage = 8f; break;
            default:
                foreach (var o in tanks)
                {
                    if (!o.alive || o == t || !Enemy(t, o)) continue;
                    Vector2 dv = o.pos - t.pos; float d = dv.magnitude;
                    if (d > 14f) continue;
                    Hurt(o, 350f * (1f - d / 14f * .5f), t);
                    if (d > .01f) { o.pos += dv / d * 10f * (1f - d / 14f * .6f); Arena.ResolveWalls(ref o.pos, o.R); }
                }
                Fx.I.Ring3(M.V3(t.pos), 14f, .6f, c); shake = Mathf.Max(shake, 6f);
                break;
        }
        if (t == player) Pop(t.pos, t.h.sup + "!", c, true);
        Fx.I.Ring3(M.V3(t.pos), 6f, .6f, c);
        Fx.I.Burst(M.V3(t.pos, 1.5f), 30, c, 14f, .8f, .5f);
        Fx.I.Flash(M.V3(t.pos, 2f), c, 5f, 22f, .3f);
        Sfx.Play("use", t.pos, .9f);
    }

    // использовать расходник (клавиши 1-4)
    public void UseItem(int k)
    {
        var p = player;
        if (p == null || !p.alive || ended || inv[k] <= 0) return;
        Color c = Data.PUCol[k];
        if (k == 0)
        {
            if (p.hp >= p.maxhp) { Pop(p.pos, "HP полное", Gray); return; }
            float add = p.maxhp * .5f;
            p.hp = Mathf.Min(p.maxhp, p.hp + add);
            Pop(p.pos, "+" + Mathf.RoundToInt(add), c, true);
        }
        else
        {
            if (k == 1) p.fxDD = Data.PUTime[1];
            else if (k == 2) p.fxArmor = Data.PUTime[2];
            else p.fxSpeed = Data.PUTime[3];
            Pop(p.pos, Data.PUName[k], c, true);
        }
        inv[k]--;
        Fx.I.Ring3(M.V3(p.pos), 5f, .5f, c);
        Fx.I.Burst(M.V3(p.pos, 1.5f), 16, c, 10f, .6f, .4f);
        Sfx.Play2D("use", .75f, k == 0 ? 1f : k == 1 ? .85f : k == 2 ? .7f : 1.25f);
    }

    // ================= режимы: флаги и точки =================
    void DropFlags(Tank t)
    {
        foreach (var f in flags)
            if (f.carrier == t) { f.carrier = null; f.pos = t.pos; f.dropT = 15f; f.atHome = false; Msg("Флаг " + (f.team == 0 ? "синих" : "красных") + " потерян!", Data.TeamCol(1 - f.team)); }
    }

    void ReturnFlag(Flag f) { f.carrier = null; f.pos = f.home; f.atHome = true; }

    void UpdModes(float dt)
    {
        if (S.mode == GameMode.CTF)
        {
            foreach (var f in flags)
            {
                if (f.carrier != null)
                {
                    if (!f.carrier.alive) { f.carrier = null; f.dropT = 15f; f.atHome = false; }
                    else f.pos = f.carrier.pos;
                }
                else if (!f.atHome) { f.dropT -= dt; if (f.dropT <= 0) ReturnFlag(f); }
            }
            foreach (var t in tanks)
            {
                if (!t.alive) continue;
                foreach (var f in flags)
                {
                    if (f.carrier != null || (f.pos - t.pos).magnitude > t.R + 1.4f) continue;
                    if (t.team != f.team)
                    {
                        f.carrier = t; f.atHome = false;
                        Msg(t.name + " схватил флаг " + (f.team == 0 ? "синих" : "красных"), Data.TeamCol(t.team));
                        Sfx.Play("pickup", t.pos, .6f);
                    }
                    else if (!f.atHome)
                    {
                        ReturnFlag(f);
                        Msg(t.name + " вернул свой флаг", Data.TeamCol(t.team));
                    }
                }
                if (t.team < 0 || flags.Count < 2) continue;
                var own = flags[t.team]; var en = flags[1 - t.team];
                if (en.carrier == t && own.atHome && (own.home - t.pos).magnitude < t.R + 4f)
                {
                    score[t.team]++;
                    ReturnFlag(en);
                    Msg(t.name + " ЗАХВАТИЛ ФЛАГ!", Data.TeamCol(t.team));
                    Sfx.Play("flag", t.pos, .9f);
                    Fx.I.Ring3(M.V3(own.home), 8f, .6f, Data.TeamCol(t.team));
                    if (score[t.team] >= S.limit && !ended) EndMatch();
                }
            }
            foreach (var f in flags)
            {
                if (f.go == null) continue;
                Vector3 p = M.V3(f.pos);
                if (f.carrier != null) p += new Vector3(0, 1.5f, 0) - M.V3(M.Dir(f.carrier.hull) * 1.2f);
                f.go.transform.position = p;
                f.go.transform.rotation = Quaternion.Euler(0, Mathf.Sin(time * 4f) * 12f, 0);
            }
        }
        else if (S.mode == GameMode.CP)
        {
            foreach (var p in cps)
            {
                int nb = 0, nr = 0;
                foreach (var t in tanks)
                    if (t.alive && (t.pos - p.pos).magnitude < p.r) { if (t.team == 0) nb++; else nr++; }
                if (nb != nr) p.val = Mathf.Clamp(p.val + (nr > nb ? 1 : -1) * Mathf.Min(3, Mathf.Abs(nb - nr)) * .22f * dt, -1f, 1f);
                p.contested = nb > 0 && nr > 0;
                int prev = p.owner;
                if (p.val <= -1f) p.owner = 0;
                else if (p.val >= 1f) p.owner = 1;
                else if (p.owner == 0 && p.val > -.3f) p.owner = -1;
                else if (p.owner == 1 && p.val < .3f) p.owner = -1;
                if (p.owner != prev && p.owner >= 0) { Msg("Точка " + p.label + " под контролем " + (p.owner == 0 ? "синих" : "красных"), Data.TeamCol(p.owner)); Sfx.Play("pickup", p.pos, .7f); }
                Color neutral = new Color(.4f, .42f, .46f);
                float k = Mathf.Abs(p.val);
                Color col = Color.Lerp(neutral, Data.TeamCol(p.val < 0 ? 0 : 1), k);
                if (p.contested && ((int)(time * 6f) & 1) == 0) col = Color.white;
                p.disc.sharedMaterial = Mats.Unlit(M.Shade(col, .55f));
                p.pillar.sharedMaterial = Mats.Unlit(col);
            }
            cpAcc += dt;
            while (cpAcc >= 1f)
            {
                cpAcc -= 1f;
                foreach (var p in cps) if (p.owner >= 0) score[p.owner]++;
            }
            if (!ended && (score[0] >= S.limit || score[1] >= S.limit)) EndMatch();
        }
    }

    // ================= визуалы =================
    void UpdVisuals(float dt)
    {
        foreach (var t in tanks)
        {
            t.Visual(dt, time);
            if (!t.alive || t.lr == null) continue;
            var lr = t.lr;
            if (t.firing && t.w.type == WType.Isida)
            {
                lr.enabled = true;
                Vector2 m = Muzzle(t);
                Vector2 e = t.beamT != null ? t.beamT.pos : m + M.Dir(t.tur) * 4f;
                Vector2 d = e - m; float l = d.magnitude; if (l < .01f) l = .01f;
                Vector2 n = new Vector2(-d.y, d.x) / l;
                int cnt = 18;
                lr.positionCount = cnt + 1;
                lr.startWidth = lr.endWidth = .3f;
                lr.sharedMaterial = Mats.Unlit(t.beamT != null && !Enemy(t, t.beamT) ? new Color(.5f, .8f, 1f) : new Color(.5f, 1f, .45f));
                for (int i = 0; i <= cnt; i++)
                {
                    float k = i / (float)cnt;
                    float wv = Mathf.Sin(k * 18f - time * 30f) * .35f * Mathf.Sin(k * M.PI);
                    lr.SetPosition(i, M.V3(m + d * k + n * wv, 1.4f));
                }
            }
            else if (t.w.type == WType.Shaft && t.charge > 0)
            {
                lr.enabled = true;
                Vector2 m = Muzzle(t), dir = M.Dir(t.tur);
                float tw = Arena.RayWall(m, m + dir * 250f, 0f);
                float l = float.IsPositiveInfinity(tw) ? 250f : tw * 250f;
                lr.positionCount = 2;
                lr.startWidth = lr.endWidth = .04f + t.charge * .06f;
                lr.sharedMaterial = Mats.Unlit(new Color(1f, .25f, .25f));
                lr.SetPosition(0, M.V3(m, 1.4f)); lr.SetPosition(1, M.V3(m + dir * l, 1.4f));
            }
            else lr.enabled = false;
        }
    }

    void LateUpdate()
    {
        if (state == GState.Lobby)
        {
            Vector3 hp = hangar.position;
            cam.transform.position = hp + new Vector3(6.5f, 3.6f, -8f);
            cam.transform.LookAt(hp + new Vector3(0, 1.1f, 0));
            return;
        }
        if (player == null) return;
        float dt = Time.deltaTime;
        Vector2 fp = player.pos;
        if (!player.alive && player.killer != null && player.killer.alive) fp = player.killer.pos;
        Vector3 tgt = M.V3(fp, 1.4f);
        Quaternion rot = Quaternion.Euler(camPitch, camYaw * Mathf.Rad2Deg, 0);
        float sk = (player.alive && player.w.type == WType.Shaft) ? player.charge : 0f;
        Vector3 want = tgt + rot * new Vector3(0, 0, -Mathf.Lerp(camDist, 5.5f, sk));
        float tw = Arena.RayWall(fp, new Vector2(want.x, want.z), .8f);
        if (!float.IsPositiveInfinity(tw) && tw < 1f) want = Vector3.Lerp(tgt, want, Mathf.Max(.3f, tw - .05f));
        cam.transform.position = Vector3.Lerp(cam.transform.position, want, 1f - Mathf.Exp(-14f * dt));
        Vector3 look = tgt + M.V3(M.Dir(camYaw)) * (5f + sk * 22f);
        cam.transform.rotation = Quaternion.LookRotation((look - cam.transform.position).normalized, Vector3.up);
        if (shake > 0) cam.transform.position += Random.insideUnitSphere * shake * .05f;
        float tf = 60f;
        if (player.alive && player.w.type == WType.Shaft) tf = Mathf.Lerp(60f, 14f, player.charge);
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, tf, 1f - Mathf.Exp(-10f * dt));
    }

    // ================= конец матча =================
    void EndMatch()
    {
        if (ended) return;
        ended = true;
        state = GState.Ended;
        Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
    }
}
