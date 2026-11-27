using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;


public enum GState { Lobby, Play, Paused, Ended }

public class Settings
{
    public string wk = "smoky", hk = "hunter";
    public int diff = 0, bots = 9, limit = 15, map = 0;
    public float sens = 2.2f;
    public int paint, skin, drone, aug;
    public string prot = "";
    public GameMode mode = GameMode.DM;

    public static int[] Limits(GameMode m)
    {
        if (m == GameMode.CTF) return new[] { 2, 3, 5 };
        if (m == GameMode.CP) return new[] { 100, 200, 300 };
        if (m == GameMode.KOTH) return new[] { 60, 100, 150 };
        if (m == GameMode.TDM) return new[] { 20, 35, 50 };
        if (m == GameMode.ARMS) return new[] { 8, 11, 15 };
        if (m == GameMode.ELIM) return new[] { 2, 3, 5 };
        if (m == GameMode.SURV) return new[] { 5, 8, 12 };
        if (m == GameMode.JUGG) return new[] { 1000, 1500, 2500 };
        if (m == GameMode.JUGP) return new[] { 30, 50, 80 };
        if (m == GameMode.JTEAM) return new[] { 3, 5, 8 };
        if (m == GameMode.BOMB || m == GameMode.PAYLOAD) return new[] { 2, 3, 5 };
        if (m == GameMode.FOOTBALL) return new[] { 3, 5, 10 };
        if (m == GameMode.INFECT) return new[] { 120, 180, 240 };
        if (m == GameMode.BR) return new[] { 90, 150, 240 };
        if (m == GameMode.VIP) return new[] { 3, 5, 8 };
        if (m == GameMode.TAGS) return new[] { 15, 25, 40 };
        if (m == GameMode.DEMON) return new[] { 1500, 2500, 4000 };
        return new[] { 10, 15, 25 };
    }
    public static string LimitLabel(GameMode m)
    {
        if (m == GameMode.CTF) return "Захватов флага до победы";
        if (m == GameMode.CP || m == GameMode.KOTH) return "Очков до победы";
        if (m == GameMode.TDM) return "Убийств команды до победы";
        if (m == GameMode.ARMS) return "Уровней оружия до победы";
        if (m == GameMode.ELIM) return "Раундов до победы";
        if (m == GameMode.SURV) return "Волн для победы";
        if (m == GameMode.JUGG) return "HP джагера на каждого охотника";
        if (m == GameMode.JUGP) return "Киллов до победы";
        if (m == GameMode.JTEAM) return "Убийств вражеского джагера до победы";
        if (m == GameMode.BOMB || m == GameMode.PAYLOAD) return "Раундов до победы";
        if (m == GameMode.FOOTBALL) return "Голов до победы";
        if (m == GameMode.INFECT) return "Продержаться выжившим, с";
        if (m == GameMode.BR) return "Время сужения зоны, с";
        if (m == GameMode.VIP) return "Убитых VIP до победы";
        if (m == GameMode.TAGS) return "Жетонов до победы";
        if (m == GameMode.DEMON) return "HP демона на каждого охотника";
        return "Убийств до победы";
    }
    public static bool IsTeam(GameMode m) { return m != GameMode.DM && m != GameMode.ARMS && m != GameMode.SLEDGE && m != GameMode.BR; }
    public static readonly string[] ArmsOrder = { "smoky", "twins", "thunder", "ricochet", "vulcan", "hammer", "harpoon", "fire", "freeze", "isida", "laser", "striker", "tsunami", "swarm", "saw", "scorpion", "plasma", "miner", "rail", "shaft", "magnum" };
    public void Load()
    {
        wk = PlayerPrefs.GetString("mt_wk", wk);
        hk = PlayerPrefs.GetString("mt_hk", hk);
        diff = Mathf.Clamp(PlayerPrefs.GetInt("mt_diff2", diff), 0, 2);
        bots = Mathf.Clamp(PlayerPrefs.GetInt("mt_bots2", 9), 2, 12);
        mode = (GameMode)Mathf.Clamp(PlayerPrefs.GetInt("mt_mode", (int)mode), 0, System.Enum.GetValues(typeof(GameMode)).Length - 1);
        limit = PlayerPrefs.GetInt("mt_limit", limit);
        sens = Mathf.Clamp(PlayerPrefs.GetFloat("mt_sens", sens), .8f, 4.5f);
        map = Mathf.Clamp(PlayerPrefs.GetInt("mt_map", map), 0, Arena.Maps.Length - 1);
        paint = Mathf.Clamp(PlayerPrefs.GetInt("mt_paint", 0), 0, Data.Paints.Length - 1);
        skin = Mathf.Clamp(PlayerPrefs.GetInt("mt_skin", 0), 0, Data.SkinNames.Length - 1);
        drone = Mathf.Clamp(PlayerPrefs.GetInt("mt_drone", 0), 0, Data.DroneNames.Length - 1);
        aug = Mathf.Clamp(PlayerPrefs.GetInt("mt_aug", 0), 0, Data.AugNames.Length - 1);
        prot = PlayerPrefs.GetString("mt_prot", "");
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
        PlayerPrefs.SetInt("mt_paint", paint); PlayerPrefs.SetInt("mt_skin", skin); PlayerPrefs.SetInt("mt_drone", drone); PlayerPrefs.SetInt("mt_aug", aug); PlayerPrefs.SetString("mt_prot", prot);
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
    public float splashR, y; public bool air, init;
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
    class Wreck { public Transform tr; public Vector3 v, w; public float life; public bool rest; }
    List<Wreck> wrecks = new List<Wreck>();
    Transform marksRoot; Transform[] marks = new Transform[220]; int markIdx; Transform[] scorch = new Transform[36]; int scorchIdx;
    Dictionary<Tank, Vector2> lastMark = new Dictionary<Tank, Vector2>();
    class Bomb { public Vector2 pos; public float t; public Transform vis; public Tank owner; public bool pull; }
    List<Bomb> bombs = new List<Bomb>();
    float[] reveal = new float[3];
    int nadeAim = -1;
    class Nade { public int kind; public Vector2 a, b; public float t, dur, peak; public Transform vis; public Tank owner; }
    class Strike { public Vector2 pos; public float t, dmg, R; public Tank owner; }
    class Mine { public Vector2 pos; public float arm, life, dmg, R; public Tank owner; public Transform vis; public bool force; }
    class Orb { public Vector2 p, v; public float life, zapT, age; public Tank owner; public Transform vis; }
    List<Nade> nades = new List<Nade>(); List<Strike> strikes = new List<Strike>(); List<Mine> mines = new List<Mine>(); List<Orb> orbs = new List<Orb>();
    Tank jugg, jugg2;
    bool garage;
    // Бомба / Эскорт: атака и защита по раундам
    public int atkTeam; public Tank bombCarrier; public Vector2 bombPos; public bool bombPlanted;
    float plantProg, defuseProg, fuse, adT, cartS, cartTotal;
    List<Vector2> cartPath; List<float> cartCum;
    Transform bombGo, siteDisc, baseDisc, cartGo;
    public Vector2 SitePos { get { return new Vector2(atkTeam == 0 ? Arena.W - 5.5f : 5.5f, 40f); } }
    public Vector2 AtkBase { get { return new Vector2(atkTeam == 0 ? 5.5f : Arena.W - 5.5f, 40f); } }
    int wave, lives, round, hillIdx; float waveT, roundT, hillT; bool roundEnding, survWin;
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

        sunL = new GameObject("MiniTanki Sun").AddComponent<Light>();
        var sun = sunL;
        sun.type = LightType.Directional;
        sun.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
        sun.color = new Color(1f, .94f, .84f);
        sun.intensity = 1.0f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = .9f;
        fillL = new GameObject("MiniTanki Fill").AddComponent<Light>();
        var fill = fillL;
        fill.type = LightType.Directional;
        fill.transform.rotation = Quaternion.Euler(30f, 145f, 0f);
        fill.color = new Color(.45f, .6f, 1f);
        fill.intensity = .35f;
        fill.shadows = LightShadows.None;
        sun.shadowNormalBias = .6f; sun.shadowBias = .04f;
        RenderSettings.reflectionIntensity = .55f;
        RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Skybox;
        RenderSettings.defaultReflectionResolution = 128;
        cam.allowMSAA = true;
        PostFX.Attach(cam);
        ApplyAtmosphere(0);
    }

    Light sunL, fillL;
    class Atmo
    {
        public Color sky, ground, ambSky, ambEq, ambGnd, fog, sun, fill, tint, shadows;
        public float exp, dens, sunI, fillI, sunPitch, sunYaw, thick, bloom, sat, expo;
    }
    static Color Cl(float r, float g, float b) { return new Color(r, g, b); }
    // атмосфера каждой карты: небо, туман, свет и цветокор
    static readonly Atmo[] Atmos =
    {
        new Atmo { sky = Cl(.28f,.36f,.62f), ground = Cl(.10f,.12f,.18f), ambSky = Cl(.42f,.52f,.72f), ambEq = Cl(.28f,.31f,.40f), ambGnd = Cl(.12f,.13f,.17f), fog = Cl(.09f,.12f,.19f), sun = Cl(1f,.94f,.84f), fill = Cl(.45f,.6f,1f), tint = Cl(.9f,.97f,1.08f), shadows = Cl(.02f,.04f,.10f), exp = .85f, dens = .0028f, sunI = 1.05f, fillI = .35f, sunPitch = 50, sunYaw = -35, thick = 1.15f, bloom = .8f, sat = 1.14f, expo = 1.08f },
        new Atmo { sky = Cl(.55f,.34f,.2f), ground = Cl(.14f,.09f,.06f), ambSky = Cl(.55f,.42f,.32f), ambEq = Cl(.36f,.27f,.2f), ambGnd = Cl(.14f,.1f,.08f), fog = Cl(.2f,.13f,.08f), sun = Cl(1f,.72f,.42f), fill = Cl(.3f,.55f,.7f), tint = Cl(1.08f,.98f,.88f), shadows = Cl(.06f,.03f,.02f), exp = .8f, dens = .0042f, sunI = 1.05f, fillI = .3f, sunPitch = 38, sunYaw = 60, thick = 1.6f, bloom = .85f, sat = 1.12f, expo = 1.06f },
        new Atmo { sky = Cl(.34f,.22f,.5f), ground = Cl(.09f,.07f,.14f), ambSky = Cl(.44f,.38f,.66f), ambEq = Cl(.3f,.26f,.44f), ambGnd = Cl(.1f,.09f,.16f), fog = Cl(.12f,.08f,.2f), sun = Cl(.95f,.8f,1f), fill = Cl(1f,.4f,.6f), tint = Cl(1.04f,.95f,1.1f), shadows = Cl(.05f,.02f,.1f), exp = .75f, dens = .0034f, sunI = .95f, fillI = .5f, sunPitch = 44, sunYaw = 150, thick = 1.3f, bloom = 1f, sat = 1.16f, expo = 1.05f },
        new Atmo { sky = Cl(.7f,.45f,.28f), ground = Cl(.16f,.12f,.1f), ambSky = Cl(.6f,.5f,.42f), ambEq = Cl(.4f,.34f,.3f), ambGnd = Cl(.16f,.13f,.11f), fog = Cl(.24f,.17f,.12f), sun = Cl(1f,.78f,.5f), fill = Cl(.4f,.5f,.8f), tint = Cl(1.07f,.98f,.9f), shadows = Cl(.04f,.03f,.05f), exp = .95f, dens = .0026f, sunI = 1.15f, fillI = .3f, sunPitch = 30, sunYaw = -70, thick = 1.5f, bloom = .7f, sat = 1.1f, expo = 1.08f },
        new Atmo { sky = Cl(.45f,.6f,.85f), ground = Cl(.55f,.42f,.28f), ambSky = Cl(.66f,.66f,.72f), ambEq = Cl(.55f,.46f,.36f), ambGnd = Cl(.36f,.28f,.2f), fog = Cl(.58f,.48f,.36f), sun = Cl(1f,.93f,.78f), fill = Cl(.6f,.7f,1f), tint = Cl(1.06f,1f,.92f), shadows = Cl(.05f,.03f,.02f), exp = 1.15f, dens = .0022f, sunI = 1.3f, fillI = .35f, sunPitch = 62, sunYaw = 20, thick = .9f, bloom = .55f, sat = 1.08f, expo = 1.02f },
        new Atmo { sky = Cl(.5f,.66f,.9f), ground = Cl(.5f,.6f,.72f), ambSky = Cl(.62f,.72f,.9f), ambEq = Cl(.5f,.58f,.7f), ambGnd = Cl(.34f,.4f,.5f), fog = Cl(.55f,.66f,.8f), sun = Cl(.9f,.95f,1f), fill = Cl(.7f,.85f,1f), tint = Cl(.94f,1f,1.1f), shadows = Cl(.02f,.04f,.09f), exp = 1.1f, dens = .0034f, sunI = 1.05f, fillI = .5f, sunPitch = 36, sunYaw = -120, thick = .8f, bloom = .7f, sat = 1.05f, expo = 1.05f },
        new Atmo { sky = Cl(.15f,.28f,.22f), ground = Cl(.05f,.09f,.08f), ambSky = Cl(.26f,.42f,.36f), ambEq = Cl(.18f,.28f,.24f), ambGnd = Cl(.07f,.11f,.1f), fog = Cl(.05f,.11f,.09f), sun = Cl(.7f,1f,.85f), fill = Cl(.4f,.9f,.7f), tint = Cl(.92f,1.06f,.98f), shadows = Cl(.01f,.05f,.04f), exp = .7f, dens = .0046f, sunI = .85f, fillI = .5f, sunPitch = 55, sunYaw = 100, thick = 1f, bloom = .95f, sat = 1.12f, expo = 1.08f },
        new Atmo { sky = Cl(.75f,.34f,.2f), ground = Cl(.2f,.1f,.07f), ambSky = Cl(.62f,.42f,.34f), ambEq = Cl(.42f,.28f,.22f), ambGnd = Cl(.17f,.1f,.08f), fog = Cl(.28f,.13f,.09f), sun = Cl(1f,.6f,.32f), fill = Cl(.35f,.4f,.8f), tint = Cl(1.1f,.96f,.86f), shadows = Cl(.06f,.02f,.03f), exp = .95f, dens = .003f, sunI = 1.2f, fillI = .35f, sunPitch = 22, sunYaw = -50, thick = 1.7f, bloom = .8f, sat = 1.14f, expo = 1.06f },
        new Atmo { sky = Cl(.4f,.62f,.95f), ground = Cl(.28f,.42f,.22f), ambSky = Cl(.6f,.7f,.85f), ambEq = Cl(.44f,.52f,.4f), ambGnd = Cl(.24f,.3f,.2f), fog = Cl(.5f,.64f,.72f), sun = Cl(1f,.96f,.85f), fill = Cl(.6f,.75f,1f), tint = Cl(.97f,1.04f,.95f), shadows = Cl(.02f,.05f,.05f), exp = 1.1f, dens = .0018f, sunI = 1.2f, fillI = .35f, sunPitch = 58, sunYaw = 30, thick = .9f, bloom = .5f, sat = 1.1f, expo = 1.02f },
        new Atmo { sky = Cl(.3f,.62f,.8f), ground = Cl(.5f,.42f,.28f), ambSky = Cl(.55f,.68f,.72f), ambEq = Cl(.5f,.46f,.36f), ambGnd = Cl(.34f,.28f,.2f), fog = Cl(.5f,.6f,.55f), sun = Cl(1f,.9f,.7f), fill = Cl(.4f,.85f,.8f), tint = Cl(1.05f,1.02f,.9f), shadows = Cl(.03f,.05f,.04f), exp = 1.1f, dens = .002f, sunI = 1.25f, fillI = .35f, sunPitch = 55, sunYaw = -20, thick = 1f, bloom = .55f, sat = 1.1f, expo = 1.02f },
        new Atmo { sky = Cl(.6f,.3f,.22f), ground = Cl(.18f,.1f,.08f), ambSky = Cl(.55f,.4f,.36f), ambEq = Cl(.4f,.28f,.24f), ambGnd = Cl(.16f,.1f,.09f), fog = Cl(.3f,.16f,.12f), sun = Cl(1f,.6f,.4f), fill = Cl(.4f,.5f,.9f), tint = Cl(1.08f,.95f,.9f), shadows = Cl(.05f,.02f,.03f), exp = .9f, dens = .0024f, sunI = 1.15f, fillI = .3f, sunPitch = 26, sunYaw = 110, thick = 1.6f, bloom = .8f, sat = 1.12f, expo = 1.05f },
        new Atmo { sky = Cl(.5f,.6f,.85f), ground = Cl(.3f,.34f,.42f), ambSky = Cl(.58f,.64f,.8f), ambEq = Cl(.44f,.48f,.58f), ambGnd = Cl(.26f,.28f,.34f), fog = Cl(.52f,.58f,.72f), sun = Cl(.95f,.95f,1f), fill = Cl(.75f,.6f,1f), tint = Cl(.97f,.98f,1.06f), shadows = Cl(.03f,.03f,.09f), exp = 1.05f, dens = .0016f, sunI = 1.15f, fillI = .4f, sunPitch = 45, sunYaw = -80, thick = .9f, bloom = .6f, sat = 1.08f, expo = 1.03f },
        // Вулкан: багровое небо, дым
        new Atmo { sky = Cl(.6f,.18f,.08f), ground = Cl(.16f,.06f,.04f), ambSky = Cl(.55f,.3f,.24f), ambEq = Cl(.4f,.2f,.15f), ambGnd = Cl(.18f,.08f,.06f), fog = Cl(.25f,.08f,.05f), sun = Cl(1f,.5f,.25f), fill = Cl(1f,.3f,.1f), tint = Cl(1.12f,.92f,.82f), shadows = Cl(.08f,.02f,.01f), exp = .8f, dens = .0045f, sunI = 1.05f, fillI = .55f, sunPitch = 30, sunYaw = 70, thick = 2f, bloom = 1f, sat = 1.15f, expo = 1.06f },
        // Порт: морское утро
        new Atmo { sky = Cl(.38f,.55f,.78f), ground = Cl(.2f,.26f,.32f), ambSky = Cl(.55f,.64f,.78f), ambEq = Cl(.4f,.46f,.55f), ambGnd = Cl(.2f,.22f,.27f), fog = Cl(.45f,.55f,.66f), sun = Cl(1f,.92f,.8f), fill = Cl(.5f,.7f,1f), tint = Cl(.96f,1f,1.06f), shadows = Cl(.02f,.04f,.08f), exp = 1.05f, dens = .0028f, sunI = 1.15f, fillI = .4f, sunPitch = 34, sunYaw = -40, thick = 1f, bloom = .6f, sat = 1.08f, expo = 1.03f },
        // Руины: пыльный закат
        new Atmo { sky = Cl(.62f,.46f,.32f), ground = Cl(.18f,.14f,.1f), ambSky = Cl(.58f,.5f,.4f), ambEq = Cl(.42f,.35f,.28f), ambGnd = Cl(.17f,.14f,.11f), fog = Cl(.36f,.28f,.2f), sun = Cl(1f,.78f,.55f), fill = Cl(.45f,.55f,.8f), tint = Cl(1.06f,.99f,.9f), shadows = Cl(.05f,.03f,.02f), exp = .95f, dens = .0034f, sunI = 1.15f, fillI = .3f, sunPitch = 24, sunYaw = 120, thick = 1.5f, bloom = .7f, sat = 1.06f, expo = 1.05f },
        // Мост: прохладный день
        new Atmo { sky = Cl(.35f,.55f,.9f), ground = Cl(.18f,.24f,.34f), ambSky = Cl(.55f,.66f,.86f), ambEq = Cl(.4f,.48f,.6f), ambGnd = Cl(.18f,.22f,.28f), fog = Cl(.4f,.52f,.7f), sun = Cl(.98f,.96f,.9f), fill = Cl(.5f,.75f,1f), tint = Cl(.96f,1.01f,1.07f), shadows = Cl(.02f,.04f,.09f), exp = 1.05f, dens = .0022f, sunI = 1.2f, fillI = .4f, sunPitch = 52, sunYaw = 10, thick = .9f, bloom = .55f, sat = 1.1f, expo = 1.03f },
        // Космодром: ночь и прожекторы
        new Atmo { sky = Cl(.1f,.12f,.25f), ground = Cl(.05f,.05f,.1f), ambSky = Cl(.3f,.34f,.55f), ambEq = Cl(.22f,.24f,.36f), ambGnd = Cl(.08f,.08f,.12f), fog = Cl(.06f,.07f,.14f), sun = Cl(.75f,.82f,1f), fill = Cl(1f,.5f,.3f), tint = Cl(.95f,.98f,1.12f), shadows = Cl(.02f,.02f,.1f), exp = .6f, dens = .0026f, sunI = .85f, fillI = .55f, sunPitch = 48, sunYaw = -140, thick = .7f, bloom = 1.1f, sat = 1.12f, expo = 1.1f },
        // Джунгли: влажная зелень
        new Atmo { sky = Cl(.3f,.5f,.35f), ground = Cl(.08f,.14f,.08f), ambSky = Cl(.42f,.58f,.42f), ambEq = Cl(.3f,.42f,.28f), ambGnd = Cl(.1f,.16f,.09f), fog = Cl(.2f,.32f,.2f), sun = Cl(1f,.95f,.75f), fill = Cl(.4f,.8f,.5f), tint = Cl(.95f,1.06f,.94f), shadows = Cl(.02f,.06f,.03f), exp = .9f, dens = .0048f, sunI = 1.05f, fillI = .4f, sunPitch = 60, sunYaw = 40, thick = 1.1f, bloom = .75f, sat = 1.14f, expo = 1.05f },
    };

    void ApplyAtmosphere(int map)
    {
        var a = Atmos[Mathf.Clamp(map, 0, Atmos.Length - 1)];
        var sk = RenderSettings.skybox;
        if (sk != null)
        {
            if (sk.HasProperty("_SkyTint")) sk.SetColor("_SkyTint", a.sky);
            if (sk.HasProperty("_GroundColor")) sk.SetColor("_GroundColor", a.ground);
            if (sk.HasProperty("_Exposure")) sk.SetFloat("_Exposure", a.exp);
            if (sk.HasProperty("_AtmosphereThickness")) sk.SetFloat("_AtmosphereThickness", a.thick);
        }
        RenderSettings.ambientSkyColor = a.ambSky; RenderSettings.ambientEquatorColor = a.ambEq; RenderSettings.ambientGroundColor = a.ambGnd;
        RenderSettings.fogColor = a.fog; RenderSettings.fogDensity = a.dens;
        if (sunL != null) { sunL.color = a.sun; sunL.intensity = a.sunI; sunL.transform.rotation = Quaternion.Euler(a.sunPitch, a.sunYaw, 0f); }
        if (fillL != null) { fillL.color = a.fill; fillL.intensity = a.fillI; fillL.transform.rotation = Quaternion.Euler(30f, a.sunYaw + 180f, 0f); }
        var pf = PostFX.I;
        if (pf != null) { pf.tint = new Color(a.tint.r, a.tint.g, a.tint.b, .35f); pf.shadows = new Color(a.shadows.r, a.shadows.g, a.shadows.b, 1f); pf.bloom = a.bloom * .25f; pf.sat = 1f + (a.sat - 1f) * .8f; pf.exposure = .9f + (a.expo - 1f) * .4f; }
        DynamicGI.UpdateEnvironment();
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
        preview = Tank.BuildModel(Data.Hull(S.hk), Data.Weapon(S.wk), Data.Paints[S.paint], hangar, S.skin);
        preview.root.localPosition = Vector3.zero;
    }

    public void EnterLobby()
    {
        ClearMatch();
        state = GState.Lobby;
        garage = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        hangar.gameObject.SetActive(true);
        if (Arena.root != null) Arena.root.SetActive(false);
        RebuildPreview();
        cam.fieldOfView = 42f;
        ApplyAtmosphere(0);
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
        foreach (var wr in wrecks) if (wr.tr != null) Destroy(wr.tr.gameObject);
        wrecks.Clear(); lastMark.Clear();
        foreach (var bb in bombs) if (bb.vis != null) Destroy(bb.vis.gameObject);
        bombs.Clear();
        foreach (var nd in nades) if (nd.vis != null) Destroy(nd.vis.gameObject);
        nades.Clear(); strikes.Clear();
        foreach (var mn in mines) if (mn.vis != null) Destroy(mn.vis.gameObject);
        mines.Clear();
        foreach (var ob in orbs) if (ob.vis != null) Destroy(ob.vis.gameObject);
        orbs.Clear();
        for (int i = hooks.Count - 1; i >= 0; i--) EndHook(i);
        foreach (var ab in aresBalls) if (ab.vis != null) Destroy(ab.vis.gameObject);
        aresBalls.Clear();
        foreach (var sw in shields) if (sw.vis != null) Destroy(sw.vis.gameObject);
        shields.Clear(); tags.Clear(); demon = null;
        if (marksRoot != null) Destroy(marksRoot.gameObject);
        marksRoot = null; markIdx = 0; scorchIdx = 0; System.Array.Clear(marks, 0, marks.Length); System.Array.Clear(scorch, 0, scorch.Length);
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
        if (!selfTest && !uiAudit && !shotMode) S.Save();
        ClearMatch();
        Arena.SelectMap(S.map);
        Arena.Build();
        ApplyAtmosphere(S.map);
        Arena.root.SetActive(true);
        hangar.gameObject.SetActive(false);
        if (preview != null) { Destroy(preview.root.gameObject); preview = null; }

        time = 0; matchT = TIME_LIMIT; puTimer = 3f; ended = false; score[0] = score[1] = 0; cpAcc = 0;
        if (S.mode == GameMode.SURV) matchT = 1800f; else if (S.mode == GameMode.ELIM) matchT = 900f; else if (S.mode == GameMode.ARMS) matchT = 600f; else if (S.mode == GameMode.JUGG || S.mode == GameMode.JUGP) matchT = 300f; else if (S.mode == GameMode.JTEAM) matchT = 420f; else if (S.mode == GameMode.BOMB || S.mode == GameMode.PAYLOAD) matchT = 1500f; else if (S.mode == GameMode.FOOTBALL) matchT = 600f; else if (S.mode == GameMode.INFECT) matchT = S.limit; else if (S.mode == GameMode.BR) matchT = 900f; else if (S.mode == GameMode.VIP || S.mode == GameMode.TAGS) matchT = 600f; else if (S.mode == GameMode.DEMON) matchT = 480f;
        reveal[0] = reveal[1] = reveal[2] = 0; jugg = jugg2 = null; nadeAim = -1; ballCarrier = null; ballGo = null; atkTeam = 0; bombCarrier = null; bombPlanted = false; cartPath = null; wave = 0; lives = 12; round = 1; waveT = 4f; roundEnding = false; survWin = false; hillIdx = 0; hillT = 40f;
        bool team = Settings.IsTeam(S.mode);
        tanksRoot = new GameObject("Tanks").transform;
        marksRoot = new GameObject("Marks").transform;
        modeRoot = new GameObject("Mode").transform;

        bool jp = S.mode == GameMode.JUGP;
        player = new Tank("Ты", jp ? Data.JuggWeapon : Data.Weapon(S.wk), jp ? Data.JuggHull : Data.Hull(S.hk), true, Data.Paints[S.paint], team ? 0 : -1);
        if (jp) player.maxhp = player.hp = 15000f;
        player.skin = S.skin; player.drone = S.drone; player.aug = S.aug; player.prot = ParseProt(S.prot);
        tanks.Add(player);

        var names = new List<string>(Data.BotNames);
        for (int i = names.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); var tmp = names[i]; names[i] = names[j]; names[j] = tmp; }
        int nb = S.bots;
        if (team && S.mode != GameMode.JUGG && S.mode != GameMode.JUGP && S.mode != GameMode.INFECT && S.mode != GameMode.DEMON && nb % 2 == 0) nb++;   // составы команд равны
        if (S.mode == GameMode.JUGG) nb = Mathf.Max(2, S.bots);
        if (S.mode == GameMode.JUGP) nb = Mathf.Max(4, S.bots);
        if (S.mode == GameMode.SURV) nb = Mathf.Max(1, S.bots / 2);   // союзники; враги идут волнами
        int nz = Mathf.Max(1, (nb + 1) / 5);   // Зараза: стартовые заражённые
        for (int i = 0; i < nb; i++)
        {
            int tm = S.mode == GameMode.JUGP ? 1 : S.mode == GameMode.SURV || S.mode == GameMode.JUGG || S.mode == GameMode.DEMON ? 0 : S.mode == GameMode.INFECT ? (i < nz ? 1 : 0) : team ? (i % 2 == 0 ? 1 : 0) : -1;
            Color col;
            if (tm < 0) col = Color.HSVToRGB((i * .13f + .03f) % 1f, .7f, .85f);
            else if (tm == 1) col = Color.HSVToRGB((.98f + i * .01f) % 1f, .75f, .8f);
            else col = Color.HSVToRGB(.56f + (i % 4) * .015f, .7f, .85f);
            var b = new Tank(names[i % names.Count], Data.Weapons[Random.Range(0, Data.Weapons.Length)],
                Data.Hulls[Random.Range(0, Data.Hulls.Length)], false, col, tm);
            b.ai = new Bot { idx = i, role = ((i >> 1) % 2 == 0) ? "atk" : "def", D = Data.Diffs[S.diff] };
            Garnish(b);
            tanks.Add(b);
        }

        if (S.mode == GameMode.JUGG)
        {
            jugg = new Tank("ДЖАГЕРНАУТ", Data.JuggWeapon, Data.JuggHull, false, new Color(.9f, .15f, .1f), 1);
            jugg.maxhp = jugg.hp = S.limit * (nb + 1);
            jugg.ai = new Bot { idx = 99, role = "atk", D = Data.Diffs[Mathf.Min(2, S.diff + 1)] };
            tanks.Add(jugg);
        }
        if (S.mode == GameMode.JTEAM)
        {
            for (int tm2 = 0; tm2 < 2; tm2++)
            {
                var jg = new Tank(tm2 == 0 ? "ДЖАГЕР СИНИХ" : "ДЖАГЕР КРАСНЫХ", Data.JuggWeapon, Data.JuggHull, false, tm2 == 0 ? new Color(.2f, .45f, 1f) : new Color(.9f, .15f, .1f), tm2);
                jg.maxhp = jg.hp = 9000f;
                jg.ai = new Bot { idx = 90 + tm2, role = "atk", D = Data.Diffs[S.diff] };
                tanks.Add(jg);
                if (tm2 == 0) jugg = jg; else jugg2 = jg;
            }
        }
        if (S.mode == GameMode.SLEDGE) foreach (var t in tanks) t.w = Data.Weapon("sledge");
        if (S.mode == GameMode.ARMS) foreach (var t in tanks) t.w = Data.Weapon(Settings.ArmsOrder[0]);
        BuildModeObjects();
        ModeSetup();
        foreach (var t in tanks)
        {
            t.Build(tanksRoot);
            t.SetRing(Enemy(player, t) ? Enemy_Red : Ally_Green, t != player);
            Spawn(t);
        }
        ModePostSpawn();
        for (int i = 0; i < 4; i++) inv[i] = 50;
        for (int i = 4; i < 9; i++) inv[i] = 30;
        inv[9] = 50;
        System.Array.Clear(invCd, 0, 10);
        for (int i = 0; i < 5; i++) SpawnPU(false);
        player.fxInv = 3f;

        state = GState.Play;
        if (!uiAudit && !shotMode) Cursor.lockState = CursorLockMode.Locked;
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
        else if (S.mode == GameMode.FOOTBALL) BuildFootballObjects(mt);
        else if (S.mode == GameMode.BOMB || S.mode == GameMode.PAYLOAD)
        {
            siteDisc = Mats.Prim(PrimitiveType.Cylinder, mt, new Vector3(0, .05f, 0), new Vector3(10f, .03f, 10f), Mats.Unlit(Color.white), false);
            baseDisc = Mats.Prim(PrimitiveType.Cylinder, mt, new Vector3(0, .05f, 0), new Vector3(9f, .03f, 9f), Mats.Unlit(Color.gray), false);
            if (S.mode == GameMode.BOMB)
                bombGo = Mats.Prim(PrimitiveType.Sphere, mt, Vector3.zero, Vector3.one * .9f, Mats.Unlit(new Color(1f, .2f, .1f)), false);
            else
            {
                cartGo = new GameObject("Cart").transform;
                cartGo.SetParent(mt, false);
                Material cm = Mats.Metal(new Color(.9f, .45f, .1f)), dk = Mats.Metal(new Color(.12f, .13f, .16f));
                Mats.Prim(PrimitiveType.Cube, cartGo, new Vector3(0, 1f, 0), new Vector3(2.4f, 1.2f, 4.4f), cm);
                Mats.Prim(PrimitiveType.Cube, cartGo, new Vector3(0, 1.9f, 1.3f), new Vector3(2.2f, 1f, 1.6f), dk);
                Mats.Prim(PrimitiveType.Cube, cartGo, new Vector3(0, 1.9f, -.7f), new Vector3(1.6f, .8f, 2.2f), Mats.Metal(new Color(.4f, .42f, .46f)));
                for (int wz = -1; wz <= 1; wz += 2)
                    for (int wx = -1; wx <= 1; wx += 2)
                    {
                        var wh = Mats.Prim(PrimitiveType.Cylinder, cartGo, new Vector3(wx * 1.3f, .5f, wz * 1.4f), new Vector3(1f, .3f, 1f), dk);
                        wh.localRotation = Quaternion.Euler(0, 0, 90);
                    }
                Mats.Prim(PrimitiveType.Cube, cartGo, new Vector3(0, 2.6f, 0), new Vector3(1.2f, .25f, 1.2f), Mats.Unlit(new Color(1f, .3f, .1f)), false);
            }
            SetupADRound();
        }
        else if (S.mode == GameMode.KOTH)
        {
            var pt = Arena.CpPts[0];
            var p = new CPoint { pos = pt, label = "К", r = 7f };
            var d = Mats.Prim(PrimitiveType.Cylinder, mt, new Vector3(pt.x, .04f, pt.y), new Vector3(p.r * 2f, .04f, p.r * 2f), Mats.Unlit(new Color(.4f, .42f, .46f)), false);
            var pl = Mats.Prim(PrimitiveType.Cylinder, mt, new Vector3(pt.x, 3f, pt.y), new Vector3(.2f, 3f, .2f), Mats.Unlit(new Color(.4f, .42f, .46f)), false);
            p.disc = d.GetComponent<Renderer>(); p.pillar = pl.GetComponent<Renderer>();
            cps.Add(p);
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
    public bool Carrying(Tank t) { for (int i = 0; i < flags.Count; i++) if (flags[i].carrier == t) return true; return bombCarrier == t || ballCarrier == t; }
    Vector2[] SpawnList(Tank t) { return !Settings.IsTeam(S.mode) || t.team < 0 ? Arena.Spawns : t.team == 0 ? Arena.TsBlue : Arena.TsRed; }

    void Spawn(Tank t)
    {
        t.overdriveT = 0;
        var list = SpawnList(t);
        Vector2 best = list[0]; float bd = -1f;
        foreach (var s in list)
        {
            float md = 1e9f;
            foreach (var o in tanks) if (o.alive && Enemy(t, o)) md = Mathf.Min(md, (o.pos - s).magnitude);
            md += Random.value * 12f;
            float na = 1e9f;
            foreach (var o in tanks) if (o != t && o.alive) na = Mathf.Min(na, (o.pos - s).magnitude);
            if (na < 7f) md -= (7f - na) * 40f;   // занятую точку не берём
            if (md > bd) { bd = md; best = s; }
        }
        // ищем ближайшее свободное место: не в стене и не внутри других танков
        for (int r = 0; r <= 14; r += 2)
        {
            bool found = false;
            for (int k = 0; k < (r == 0 ? 1 : 10) && !found; k++)
            {
                Vector2 cand = best + M.Dir(k * M.TAU / 10f + r) * r;
                cand.x = Mathf.Clamp(cand.x, 4f, Arena.W - 4f); cand.y = Mathf.Clamp(cand.y, 4f, Arena.H - 4f);
                if (InWall(cand, 3.2f)) continue;
                bool free = true;
                foreach (var o in tanks) if (o != t && o.alive && (o.pos - cand).magnitude < t.R + o.R + 1f) { free = false; break; }
                if (free) { best = cand; found = true; }
            }
            if (found) break;
        }
        t.pos = best; t.vel = Vector2.zero; t.spd = 0;
        t.hull = M.AngTo(best, new Vector2(Arena.W / 2, Arena.H / 2)); t.tur = t.hull; t.inAim = t.hull;
        t.hp = t.maxhp; t.alive = true; t.cd = .8f; t.cdMax = .8f; t.charge = 0; t.rc = 0; t.spin = 0; t.beamT = null; t.ammo = t.w.mag; t.freeze = 0; t.iceT = t.iceCd = 0;
        t.fxDD = t.fxArmor = t.fxSpeed = t.fxSlow = t.fxBurn = 0; t.over = t.fxOD = t.fxRage = t.stun = t.fxImm = t.fxPierce = t.domeT = t.supLock = 0; t.sup = .3f; t.fxInv = 2.5f;
        t.lift = 0; t.jumpT = t.flyT = t.ramT = t.stealthT = 0; t.shred = t.shredT = 0; t.locks.Clear(); t.laserOn = false; t.lockT = null; t.lockTime = 0; t.lockGrace = 0;
        if (t.ai != null) t.ai.Reset();
        if (t == player) camYaw = t.hull;
        Fx.I.Burst(M.V3(t.pos, 1f), 14, new Color(.6f, .9f, 1f), 9f, .6f, .4f);
        Fx.I.Ring3(M.V3(t.pos), 4f, .7f, new Color(.5f, .9f, 1f));
        for (int k = 0; k < 10; k++) Fx.I.Spawn(M.V3(t.pos, .3f) + Random.insideUnitSphere * .8f, new Vector3(0, Random.Range(10f, 18f), 0), new Color(.6f, .95f, 1f), .7f, .35f);
    }

    void Pop(Vector2 pos, string txt, Color col, bool big = false)
    {
        pops.Add(new Popup { pos = M.V3(pos, 3f), txt = txt, col = col, life = 1f, big = big });
    }
    void Msg(string s, Color c) { Dbg(s); feed.Insert(0, new FeedItem { msg = s, cv = c, t = 6f }); if (feed.Count > 6) feed.RemoveAt(6); }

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

    int musicKey = Music.LOBBY;
    void PlayMusic(bool battle)
    {
        if (selfTest) return;
        musicKey = battle ? Music.KeyFor(S.map, S.mode == GameMode.DEMON) : Music.LOBBY;
        TickMusic();
    }
    // трек синтезируется в фоне: как только готов — включаем (до этого играет предыдущий или тишина)
    void TickMusic()
    {
        var c = Music.Get(musicKey);
        if (c != null && musicSrc.clip != c) { musicSrc.clip = c; musicSrc.Play(); }
    }

    void Update()
    {
        float dt = Mathf.Min(.033f, Time.deltaTime);
        if (selfTest) return;
        musicSrc.volume = muted ? 0f : state == GState.Paused ? .1f : state == GState.Lobby ? .3f : .26f;
        TickMusic();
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

    void OnApplicationFocus(bool focus) { if (!focus && state == GState.Play && !shotMode && !uiAudit) Pause(); }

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
        if (!uiAudit && !shotMode) Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
    }

    int prefetchKey = -1; float prefetchT;
    void LobbyUpdate(float dt)
    {
        // трек выбранной карты синтезируется заранее, когда выбор карты/режима устоялся (1 с)
        int pk = Music.KeyFor(S.map, S.mode == GameMode.DEMON);
        if (pk != prefetchKey) { prefetchKey = pk; prefetchT = 1f; }
        else if (prefetchT > 0) { prefetchT -= dt; if (prefetchT <= 0) Music.Get(pk); }
        if (preview == null) return;
        float tt = Time.time;
        preview.hullT.rotation = Quaternion.Euler(0, tt * 18f, 0);
        preview.turT.rotation = Quaternion.Euler(0, tt * 18f + Mathf.Sin(tt * .9f) * 50f, 0);
    }

    void Step(float dt)
    {
        time += dt; startHint -= dt; medalT -= dt;
        if (!ended) { matchT -= dt; if (matchT <= 0) EndMatch(); }
        for (int ri = 0; ri < 3; ri++) reveal[ri] = Mathf.Max(0, reveal[ri] - dt);
        for (int ci = 0; ci < 10; ci++) invCd[ci] = Mathf.Max(0, invCd[ci] - dt);
        puTimer -= dt;
        if (puTimer <= 0) { puTimer = S.mode == GameMode.BR ? 3.5f + Random.value * 2f : 8f + Random.value * 4f; SpawnPU(true); }
        PlayerInput(dt);

        for (int i = 0; i < tanks.Count; i++)
        {
            var t = tanks[i];
            if (!t.alive) { t.respT -= dt; if (t.respT <= 0 && CanRespawn(t)) Spawn(t); continue; }
            if (t.isDemon) DemonThink(t, dt);
            else if (t.ai != null) { t.ai.Think(t, dt); t.nadeT -= dt; if (t.nadeT <= 0) { t.nadeT = Random.Range(9f, 16f); if (!t.zombie) BotNade(t); } }
            t.fxDD = Mathf.Max(0, t.fxDD - dt); t.fxArmor = Mathf.Max(0, t.fxArmor - dt);
            t.fxSpeed = Mathf.Max(0, t.fxSpeed - dt); t.fxSlow = Mathf.Max(0, t.fxSlow - dt);
            t.stealthT = Mathf.Max(0, t.stealthT - dt); t.shredT = Mathf.Max(0, t.shredT - dt); if (t.shredT <= 0) t.shred = 0; t.stun = Mathf.Max(0, t.stun - dt); t.fxImm = Mathf.Max(0, t.fxImm - dt); t.fxPierce = Mathf.Max(0, t.fxPierce - dt); t.supLock = Mathf.Max(0, t.supLock - dt);
            if (t.domeT > 0) { t.domeT -= dt; if ((int)(time * 2f) != (int)((time - dt) * 2f)) Fx.I.Ring3(M.V3(t.pos), 12f, .6f, new Color(.7f, .8f, 1f)); }
            t.fxOD = Mathf.Max(0, t.fxOD - dt); t.fxRage = Mathf.Max(0, t.fxRage - dt); t.over = t.over > 0 ? Mathf.Max(0, t.over - t.maxhp * .012f * dt) : 0;
            t.sup = Mathf.Min(1f, t.sup + dt / 25f);
            if (t.drone == 1) t.hp = Mathf.Min(t.maxhp, t.hp + Mathf.Min(t.maxhp * .012f, 20f) * dt);
            if (t.drone == 5) { t.droneT -= dt; if (t.droneT <= 0) { t.droneT = 1.3f; DroneShot(t); } }
            t.fxBurn = Mathf.Max(0, t.fxBurn - dt); t.fxInv = Mathf.Max(0, t.fxInv - dt);
            t.freeze = Mathf.Clamp01(t.freeze - dt * .5f);
            // полная заморозка — временная: до 2 с, потом оттаивает и 7 с не замораживается намертво
            if (t.freeze >= .97f && t.iceT <= 0 && t.iceCd <= 0) { t.iceT = 2f; t.iceCd = 7f; }
            t.iceT = Mathf.Max(0, t.iceT - dt); t.iceCd = Mathf.Max(0, t.iceCd - dt);
            if (t.iceT > 0 && t.freeze < .6f) t.freeze = .6f;
            UpdateOverdrive(t, dt);
            if (t.h == Data.JuggHull || t.isDemon) t.fxImm = 1f;   // джагер и демон не горят и не замерзают
            if (t.fxImm > 0) { t.fxBurn = 0; t.fxSlow = 0; t.freeze = 0; t.iceT = 0; t.stun = 0; }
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
            UpdLift(t, dt);
            LeaveMarks(t);
            if (Mathf.Abs(t.spd) > 3f && Random.value < .35f)
            {
                Vector2 back = t.pos - M.Dir(t.hull) * (t.h.len * .5f);
                Fx.I.Spawn(M.V3(back, .3f) + Random.insideUnitSphere * .6f, new Vector3(0, 1.2f, 0), new Color(.45f, .42f, .38f), .55f, .55f);
            }
            UpdWeapon(t, dt);
            CollectPU(t);
        }
        Separate();
        UpdProjs(dt);
        UpdWrecks(dt);
        UpdBombs(dt);
        UpdNades(dt);
        UpdOrbs(dt);
        UpdHooks(dt);
        UpdOdObjects(dt);
        UpdModes(dt);
        UpdModes2(dt);
        Separate();   // после отбросов взрывами и выстрелами тоже разводим танки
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
        if (selfTest || shotMode) return;
        var p = player;
        Vector2 md = Inp.MouseDelta;
        if (!ended)
        {
            float sens = S.sens;
            if (p.alive && p.w.type == WType.Shaft) sens *= Mathf.Lerp(1f, .35f, p.charge);
            camYaw += md.x * sens * Mathf.Deg2Rad;
            // башня с клавиатуры: Z/X — крутить влево/вправо, C — вернуть башню вперёд по корпусу
            if (p.alive)
            {
                float tk = (Inp.Held(K.X) ? 1f : 0f) - (Inp.Held(K.Z) ? 1f : 0f);
                if (tk != 0f) camYaw += tk * 2.4f * dt * (p.w.type == WType.Shaft ? Mathf.Lerp(1f, .35f, p.charge) : 1f);
                if (Inp.Down(K.C)) camYaw = p.hull;
            }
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
        if (Inp.Down(K.Q)) UseCharge(p);
        p.inAlt = Inp.Aim;
        if (Inp.Down(K.F)) PassBall(p);
        for (int gk = 0; gk < 5; gk++)
        {
            K key = (K)((int)K.N5 + gk);
            if (Inp.Held(key)) nadeAim = 4 + gk;
            else if (nadeAim == 4 + gk) { UseNade(4 + gk); nadeAim = -1; }
        }
        if (nadeAim >= 0 && ((int)(time * 12f) != (int)((time - dt) * 12f)))
            Fx.I.Ring3(M.V3(NadeAim(p), .1f), NadeRadius(nadeAim - 4), .12f, Data.NadeCols[nadeAim - 4]);
    }

    // ================= движение =================
    bool CanRespawn(Tank t)
    {
        if (ended || S.mode == GameMode.ELIM || S.mode == GameMode.BR) return false;
        if ((S.mode == GameMode.SURV || S.mode == GameMode.JUGG || S.mode == GameMode.DEMON) && t.team == 1) return false;
        return true;
    }

    void TurnTurret(Tank t, float dt)
    {
        float da = M.AngDiff(t.tur, t.inAim);
        float ts = t.isPlayer ? 6.5f : t.ai.D.turn;
        if (t.w.type == WType.Shaft && t.charge > 0) ts *= .45f;
        if (t.w.type == WType.Rail && t.rc > 0) ts *= .5f;
        if (t.w.type == WType.Vulcan && t.inFire && t.spin > .1f) ts *= .7f;
        if (t.w.type == WType.Laser && t.laserOn) ts *= .75f;
        t.tur += Mathf.Clamp(da, -ts * dt, ts * dt);
    }

    void MoveTank(Tank t, float dt)
    {
        UpdateOverdrive(t, 0f);
        if (t.jumpT > 0) { JumpStep(t, dt); TurnTurret(t, dt); return; }
        var h = t.h;
        float sm = 1f;
        if (t.zombie) sm *= 1.18f;
        if (t.ramT > 0) sm *= 2.4f;
        if (t.flyT > 0) sm *= 1.35f;
        if (t.isDemon && demonPhase >= 2) sm *= 1.3f;
        if (t.ramT > 0 && t.inF <= 0) t.inF = 1f;   // таран: только вперёд
        if (t.fxSpeed > 0) sm *= 1.5f;
        if (t.fxOD > 0) sm *= 1.7f;
        if (t.drone == 4) sm *= 1.1f;
        if (t.fxSlow > 0) sm *= t.iceT > 0 ? 0f : Mathf.Lerp(.8f, .12f, t.freeze);   // полная заморозка = приморожен к месту
        if (Carrying(t)) sm *= .9f;
        if (t.stun > 0) sm = 0f;
        float slowT = ((t.w.type == WType.Shaft || t.w.type == WType.Plasma) && t.charge > 0) ? (t.w.type == WType.Plasma ? .6f : .2f) : 1f;
        if (t.w.type == WType.Vulcan && t.inFire && t.spin > .1f) slowT *= .55f;
        t.hull += t.inT * h.turn * dt * (t.stun > 0 ? 0f : 1f) * (t.fxSlow > 0 ? (t.iceT > 0 ? 0f : Mathf.Lerp(.7f, .15f, t.freeze)) : 1f) * (t.fxSpeed > 0 ? 1.25f : 1f);
        float target = t.inF * h.spd * sm * (t.inF < 0 ? .7f : 1f) * slowT;
        t.spd += (target - t.spd) * Mathf.Min(1f, dt * 5f);
        Vector2 old = t.pos;
        Shove(t, M.Dir(t.hull) * t.spd * dt);
        Vector2 moved = t.pos - old;
        t.vel = Vector2.Lerp(t.vel, moved / Mathf.Max(dt, .0001f), .25f);
        t.trk += Vector2.Dot(moved, M.Dir(t.hull));

        TurnTurret(t, dt);
    }

    // лечение: доля от максимума, но не больше cap (джагера аптечками не отхилить)
    // джагер огромный по HP: любое лечение (аптечки с дропа, медик, дрон) для него слабенькое
    float Heal(Tank t, float frac, float cap) { return t.h == Data.JuggHull ? Mathf.Min(t.maxhp * frac * .03f, 250f) : Mathf.Min(t.maxhp * frac, cap); }

    // безопасный сдвиг: мелкими шагами, с проверкой стен и границ карты (без тоннелирования)
    public void Shove(Tank o, Vector2 delta)
    {
        float len = delta.magnitude;
        if (len < .001f) return;
        int n = Mathf.Max(1, Mathf.CeilToInt(len / .35f));
        Vector2 step = delta / n;
        for (int i = 0; i < n; i++)
        {
            Vector2 old = o.pos;
            o.pos += step;
            ResolveHullWalls(o);
            if ((o.pos - old).sqrMagnitude < 1e-6f) break;
        }
    }

    bool InWall(Vector2 p, float pad)
    {
        for (int i = 0; i < Arena.walls.Count; i++)
        {
            var w = Arena.walls[i];
            if (p.x > w.x - pad && p.x < w.x + w.w + pad && p.y > w.y - pad && p.y < w.y + w.h + pad) return true;
        }
        return false;
    }

    // если танк всё же оказался внутри стены или за краем карты — вытаскиваем на свободное место
    void Unstuck(Tank t)
    {
        if (t.Airborne) return;
        bool bad = t.pos.x < 0 || t.pos.y < 0 || t.pos.x > Arena.W || t.pos.y > Arena.H || InWall(t.pos, .1f);
        if (!bad) return;
        for (int r = 1; r <= 16; r++)
            for (int k = 0; k < 16; k++)
            {
                Vector2 c = t.pos + M.Dir(k * M.TAU / 16f) * r;
                c.x = Mathf.Clamp(c.x, t.R, Arena.W - t.R); c.y = Mathf.Clamp(c.y, t.R, Arena.H - t.R);
                if (!InWall(c, t.R * .8f)) { t.pos = c; return; }
            }
        t.pos = Arena.Spawns[0];
    }

    // форма корпуса: 3 круга вдоль оси (нос, центр, корма), чтобы длинные танки не влезали носом в стены
    float HullRad(Tank t) { return Mathf.Max(.8f, t.h.wid * t.h.scale * .5f * .96f); }
    float HullOff(Tank t) { return Mathf.Max(0f, t.h.len * t.h.scale * .5f - HullRad(t)); }

    public void ResolveHullWalls(Tank t)
    {
        float rc = HullRad(t), off = HullOff(t);
        Vector2 d = M.Dir(t.hull);
        if (t.Airborne)   // летит над стенами: держим только в границах карты
        {
            t.pos.x = Mathf.Clamp(t.pos.x, rc + 1f, Arena.W - rc - 1f);
            t.pos.y = Mathf.Clamp(t.pos.y, rc + 1f, Arena.H - rc - 1f);
            return;
        }
        for (int it = 0; it < 3; it++)
        {
            float mx = 0, my = 0;
            for (int k = -1; k <= 1; k++)
            {
                if (off < .05f && k != 0) continue;
                Vector2 c0 = t.pos + d * (off * k), c = c0;
                Arena.ResolveWalls(ref c, rc);
                float dx = c.x - c0.x, dy = c.y - c0.y;
                if (Mathf.Abs(dx) > Mathf.Abs(mx)) mx = dx;
                if (Mathf.Abs(dy) > Mathf.Abs(my)) my = dy;
            }
            t.pos.x += mx; t.pos.y += my;
            if (Mathf.Abs(mx) + Mathf.Abs(my) < .001f) break;
        }
        float ex = rc + off * Mathf.Abs(d.x), ey = rc + off * Mathf.Abs(d.y);
        t.pos.x = Mathf.Clamp(t.pos.x, ex, Arena.W - ex);
        t.pos.y = Mathf.Clamp(t.pos.y, ey, Arena.H - ey);
    }

    // танки не заезжают друг в друга: круги корпусов расталкиваются в несколько проходов
    void Separate()
    {
        TankCollide();
        foreach (var ut in tanks) if (ut.alive) { ResolveHullWalls(ut); Unstuck(ut); }
    }

    void TankCollide()
    {
        for (int pass = 0; pass < 3; pass++)
        {
            bool any = false;
            for (int i = 0; i < tanks.Count; i++)
                for (int j = i + 1; j < tanks.Count; j++)
                {
                    var a = tanks[i]; var b = tanks[j];
                    if (!a.alive || !b.alive || a.NoCollide || b.NoCollide) continue;
                    float reach = a.h.len * a.h.scale * .5f + b.h.len * b.h.scale * .5f;
                    if ((b.pos - a.pos).sqrMagnitude > reach * reach) continue;
                    float ra = HullRad(a), rb = HullRad(b), oa = HullOff(a), ob = HullOff(b);
                    Vector2 da = M.Dir(a.hull), db = M.Dir(b.hull);
                    for (int ka = -1; ka <= 1; ka++)
                        for (int kb = -1; kb <= 1; kb++)
                        {
                            if ((oa < .05f && ka != 0) || (ob < .05f && kb != 0)) continue;
                            Vector2 ca = a.pos + da * (oa * ka), cb = b.pos + db * (ob * kb);
                            Vector2 dv = cb - ca; float d = dv.magnitude, m = ra + rb;
                            if (d >= m) continue;
                            Vector2 dir = d > .01f ? dv / d : M.Dir(Random.value * M.TAU);
                            Vector2 push = dir * ((m - d) * .5f + .01f);
                            a.pos -= push; b.pos += push; any = true;
                        }
                }
            if (!any) break;
            foreach (var t in tanks) if (t.alive) ResolveHullWalls(t);
        }
    }

    // ================= урон =================
    public float Hurt(Tank t, float amt, Tank att, bool cont = false, bool pierceShot = false)
    {
        if (!t.alive || t.fxInv > 0) return 0f;
        if (att != null && att != t && !Enemy(att, t)) return 0f;
        if (att != null && att.fxDD > 0) amt *= 2f;
        if (att != null && att.ai != null && att.h != Data.JuggHull) amt *= att.ai.D.dmg;
        bool pierce = pierceShot || (att != null && (att.fxPierce > 0 || att.aug == 9));
        if (att != null && att != t && att.stealthT > 0)   // удар из тени Хорнета: x3 и выход из стелса
        {
            if (!cont) { amt *= 3f; if (att == player) Pop(t.pos, "ИЗ ТЕНИ x3!", att.h.supCol, true); Fx.I.Burst(M.V3(t.pos, 1.4f), 20, att.h.supCol, 12f, .5f, .4f); }
            att.stealthT = 0;
        }
        if (t.ramT > 0) amt *= .5f;
        if (t.shredT > 0) amt *= 1f + t.shred;   // распил Пилы
        if (att != null && att.aug == 3) amt *= 1.2f; else if (att != null && att.aug == 4) amt *= .9f;
        else if (att != null && att.aug == 8) amt *= 1.6f; else if (att != null && att.aug == 12) amt *= 1.25f;
        else if (att != null && att.aug == 7 && !cont && att != t && ++att.augCnt % 3 == 0)
        {
            amt *= 3f;
            Fx.I.Burst(M.V3(t.pos, 1.4f), 14, new Color(1f, .8f, .2f), 12f, .5f, .4f);
            Sfx.Play("thud", t.pos, .7f);
        }
        if (att != null && att.drone == 2) amt *= 1.15f;
        if (t.drone == 3) amt *= .88f;
        if (!pierce && att != null && att.w != null && t.prot != null && t.prot.Contains(att.w.id)) amt *= .7f;
        if (!pierce)
        {
            if (t.fxArmor > 0) amt *= .5f;
            foreach (var dm in tanks)
                if (dm.alive && dm.domeT > 0 && dm.team == t.team && (dm.pos - t.pos).magnitude < 12f) { amt *= .4f; break; }
        }
        if (t.h == Data.JuggHull && !pierce) amt *= .5f;   // броня джагера
        if (att != null && att.fxRage > 0 && cont) amt *= 2f;
        if (att != null && att != t) att.sup = Mathf.Min(1f, att.sup + amt / 5000f);
        if (t.over > 0 && !pierce) { float ab = Mathf.Min(t.over, amt); t.over -= ab; amt -= ab; if (amt <= 0) return ab; }
        t.hp -= amt;
        if (att != null && att != t)
        {
            // Отдельные эффекты новых устройств: периодический ожог их не запускает.
            if (!cont)
            {
                if (att.aug == 13 && t.fxImm <= 0 && t.h != Data.JuggHull && t.iceCd <= 0)
                {
                    t.freeze = 1f; t.fxSlow = Mathf.Max(t.fxSlow, 2.5f);
                    t.iceT = 1.5f; t.iceCd = 7f;
                    Fx.I.Burst(M.V3(t.pos, 1.5f), 10, new Color(.55f, .85f, 1f), 7f, .5f, .3f);
                }
                if (att.aug == 14 && t.fxImm <= 0 && t.h != Data.JuggHull)
                {
                    t.fxBurn = Mathf.Max(t.fxBurn, 5f); t.burnOwner = att;
                    Fx.I.Burst(M.V3(t.pos, 1.5f), 8, new Color(1f, .4f, .1f), 7f, .4f, .3f);
                }
                if (att.aug == 15 && att.alive && time >= att.medChargeReady)
                {
                    att.medChargeReady = time + 2f;
                    foreach (var ally in tanks)
                    {
                        if (!ally.alive || (ally != att && Enemy(att, ally))) continue;
                        if (ally != att && (ally.pos - t.pos).magnitude > 10f) continue;
                        float heal = Heal(ally, .1f, 180f);
                        ally.hp = Mathf.Min(ally.maxhp, ally.hp + heal);
                        Fx.I.Burst(M.V3(ally.pos, 1.5f), 8, Data.PUCol[0], 6f, .4f, .25f);
                    }
                    Fx.I.Ring3(M.V3(t.pos), 10f, .45f, Data.PUCol[0]);
                }
            }
            if (att.aug == 2) att.hp = Mathf.Min(att.maxhp, att.hp + amt * .12f);
            else if (att.aug == 12) att.hp = Mathf.Min(att.maxhp, att.hp + amt * .35f);
            if (att.aug == 11 && !cont && t.hp > 0 && t.hp < t.maxhp * .25f && t.h != Data.JuggHull && !t.isDemon)
            {
                t.hp = 0; Fx.I.Burst(M.V3(t.pos, 1.4f), 16, new Color(1f, .15f, .15f), 12f, .6f, .4f);
            }
            if (att.aug == 10 && !cont)
            {
                int cn = 0;
                foreach (var o in tanks)
                {
                    if (cn >= 2) break;
                    if (o == t || !o.alive || !Enemy(att, o) || (o.pos - t.pos).magnitude > 14f) continue;
                    cn++;
                    Fx.I.Burst(M.V3(o.pos, 1.2f), 10, new Color(.5f, .8f, 1f), 9f, .4f, .3f);
                    Hurt(o, amt * .5f, att, true);
                }
            }
            if (!cont)
            {
                if (att.aug == 1 && Random.value < .1f) t.stun = Mathf.Max(t.stun, 1f);
                if (att.aug == 5) { t.fxBurn = Mathf.Max(t.fxBurn, 2.5f); t.burnOwner = att; }
                if (att.aug == 6) { t.fxSlow = Mathf.Max(t.fxSlow, 1f); t.freeze = Mathf.Max(t.freeze, .35f); }
            }
        }
        if (att != null && att != t) { t.lastAtk = att; t.lastAtkT = time; }
        if (att == player && t != player) { player.acc += amt; player.accPos = t.pos; if (!cont) Sfx.Play2D("hit", .5f); }
        if (t == player && att != null && att != t) { t.hitFrom = att.pos; t.hitT = time; }
        if (t == player) { player.hitFlash = .35f; shake = Mathf.Max(shake, Mathf.Clamp(amt / 40f, .5f, 6f)); }
        if (t.hp <= 0) Kill(t, att);
        return amt;
    }

    void Kill(Tank t, Tank att)
    {
        t.overdriveT = 0;
        if (t == player) System.Array.Clear(invCd, 0, 10);   // после смерти расходники откатываются сразу
        t.alive = false; t.deaths++; t.respT = 3f; t.killer = att; t.beamT = null; t.charge = 0; t.rc = 0; t.firing = false;
        t.flyT = t.jumpT = t.ramT = t.stealthT = 0; t.lift = 0; t.locks.Clear(); t.laserOn = false;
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
        SpawnWreck(t);
        if (t.h == Data.JuggHull || t.isDemon)
        {
            Explosion(t.pos, 14f, new Color(1f, .35f, .1f));
            Fx.I.Ring3(M.V3(t.pos), 15f, .8f, new Color(1f, .5f, .1f));
            Fx.I.Burst(M.V3(t.pos, 2f), 60, new Color(1f, .6f, .2f), 22f, .9f, .7f);
            shake = Mathf.Max(shake, 9f);
            foreach (var o in tanks)
            {
                if (o == t || !o.alive) continue;
                Vector2 dv = o.pos - t.pos; float d = dv.magnitude - o.R;
                if (d > 14f) continue;
                float k = 1f - Mathf.Clamp01(d / 14f);
                Hurt(o, 1800f * (.25f + .75f * k), null);
                if (o.alive && dv.magnitude > .01f) { Shove(o, dv / dv.magnitude * 12f * k); }
            }
        }
        if (Random.value < (S.mode == GameMode.BR ? 1f : .4f) && pus.Count < 14)   // лут с убитого
        {
            Vector2 q = t.pos; Arena.ResolveWalls(ref q, 1.2f);
            var lp = MakePickup(q, Bag[Random.Range(0, Bag.Length)], false);
            Fx.I.Ring3(M.V3(q), 4f, .5f, Data.PUCol[(int)lp.type]);
        }
        for (int i = 0; i < 6; i++)
            Fx.I.Spawn(M.V3(t.pos, 1f), new Vector3(Random.Range(-9f, 9f), Random.Range(4f, 10f), Random.Range(-9f, 9f)), new Color(.15f, .15f, .15f), 1.6f, .7f);
        if (by && (S.mode == GameMode.DM || S.mode == GameMode.SLEDGE) && att.kills >= S.limit && !ended) EndMatch();
        if (by && S.mode == GameMode.TDM && att.team >= 0) { score[att.team]++; if (score[att.team] >= S.limit && !ended) EndMatch(); }
        if (by && S.mode == GameMode.ARMS) LevelUp(att);
        if (S.mode == GameMode.JUGG && t == jugg && !ended) { survWin = true; Msg("ДЖАГЕРНАУТ ПОВЕРЖЕН!", Data.TeamBlue); EndMatch(); }
        if (S.mode == GameMode.JTEAM && (t == jugg || t == jugg2) && !ended)
        {
            int wt = 1 - t.team; score[wt]++; t.respT = 8f;
            Msg((t.team == 0 ? "Джагер синих" : "Джагер красных") + " повержен! +1 " + (wt == 0 ? "синим" : "красным"), Data.TeamCol(wt));
            Sfx.Play2D("flag", .8f);
            if (score[wt] >= S.limit) EndMatch();
        }
        if (S.mode == GameMode.JUGP && by && att == player && !ended && player.kills >= S.limit) EndMatch();
        if (S.mode == GameMode.SURV && t.team == 0 && !ended) { lives--; if (lives <= 0) { survWin = false; EndMatch(); } }
        ModeKill(t, att, by);
    }

    // Гонка вооружений: новое оружие за каждое убийство
    void LevelUp(Tank a)
    {
        a.lvl++;
        if (a.lvl >= S.limit) { if (!ended) EndMatch(); return; }
        SetWeapon(a, Data.Weapon(Settings.ArmsOrder[Mathf.Min(a.lvl, Settings.ArmsOrder.Length - 1)]));
        if (a == player) { Pop(a.pos, "НОВОЕ ОРУЖИЕ: " + a.w.name, a.w.col, true); Sfx.Play2D("pickup", .8f); }
        else Msg(a.name + " → " + a.w.name + " (ур. " + (a.lvl + 1) + ")", a.color);
    }

    // случайные дроны, скины, устройства и модули у ботов
    void Garnish(Tank b)
    {
        b.skin = Random.Range(0, Data.SkinNames.Length);
        b.drone = Random.value < .5f ? Random.Range(1, Data.DroneNames.Length) : 0;
        b.aug = Random.value < .5f ? Random.Range(1, 7) : 0;
        b.prot = new HashSet<string>();
        for (int i = 0; i < 2; i++) b.prot.Add(Data.Weapons[Random.Range(0, Data.Weapons.Length)].id);
    }

    public HashSet<string> ParseProt(string s)
    {
        var h = new HashSet<string>();
        if (!string.IsNullOrEmpty(s)) foreach (var x in s.Split(',')) if (x.Length > 0) h.Add(x);
        return h;
    }

    // Мститель: дрон бьёт ближайшего врага
    void DroneShot(Tank t)
    {
        if (t.droneTr == null) return;
        Tank best = null; float bd = 26f;
        foreach (var o in tanks)
        {
            if (!o.alive || !Enemy(t, o)) continue;
            float d = (o.pos - t.pos).magnitude;
            if (d < bd && Arena.LOS(t.pos, o.pos)) { bd = d; best = o; }
        }
        if (best == null) return;
        Hurt(best, 38f, t, true);
        AddBeam(t.droneTr.position, M.V3(best.pos, 1.4f), Data.DroneCols[5], .12f, .12f);
        Fx.I.Burst(M.V3(best.pos, 1.4f), 5, Data.DroneCols[5], 6f, .25f, .25f);
        Sfx.Play("ping", t.pos, .3f);
    }

    void SetWeapon(Tank t, WeaponDef w)
    {
        t.w = w; t.ammo = w.mag; t.charge = 0; t.rc = 0; t.spin = 0; t.cd = .3f; t.shots = 0; t.lockT = null; t.lockTime = 0; t.locks.Clear(); t.laserOn = false;
        t.Destroy(); t.Build(tanksRoot);
        t.SetRing(Enemy(player, t) ? Enemy_Red : Ally_Green, t != player);
    }

    int CountAlive(int team) { int n = 0; foreach (var t in tanks) if (t.alive && t.team == team) n++; return n; }

    void SpawnWave()
    {
        for (int i = tanks.Count - 1; i >= 0; i--) if (tanks[i].team == 1) { tanks[i].Destroy(); tanks.RemoveAt(i); }
        wave++;
        int n = Mathf.Min(12, 2 + wave + S.diff);
        var names = new List<string>(Data.BotNames);
        for (int i = 0; i < n; i++)
        {
            var b = new Tank(names[Random.Range(0, names.Count)], Data.Weapons[Random.Range(0, Data.Weapons.Length)], Data.Hulls[Random.Range(0, Data.Hulls.Length)], false, Color.HSVToRGB((.98f + i * .01f) % 1f, .75f, .8f), 1);
            b.ai = new Bot { idx = i, role = (i & 1) == 0 ? "atk" : "def", D = Data.Diffs[Mathf.Min(2, S.diff + (wave >= 5 ? 1 : 0))] };
            Garnish(b);
            tanks.Add(b);
            b.Build(tanksRoot);
            b.SetRing(Enemy_Red, true);
            Spawn(b);
        }
        Msg("ВОЛНА " + wave + ": " + n + " врагов!", Data.TeamRed);
        Sfx.Play2D("flag", .8f);
    }

    // следы гусениц
    void LeaveMarks(Tank t)
    {
        if (marksRoot == null || Mathf.Abs(t.spd) < 2f || t.Hover || t.Airborne) return;
        Vector2 lm;
        if (!lastMark.TryGetValue(t, out lm)) lm = t.pos - Vector2.one * 99f;
        if ((t.pos - lm).magnitude < 1.05f) return;
        lastMark[t] = t.pos;
        Vector2 d = M.Dir(t.hull), rt = new Vector2(d.y, -d.x);
        float off = t.h.wid * .5f - .3f;
        for (int s = -1; s <= 1; s += 2)
        {
            int i = markIdx++ % marks.Length;
            if (marks[i] == null)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(g.GetComponent<Collider>());
                g.GetComponent<Renderer>().sharedMaterial = Mats.Unlit(new Color(.11f, .12f, .14f));
                g.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                g.transform.SetParent(marksRoot, false);
                marks[i] = g.transform;
            }
            Vector2 mp = t.pos + rt * (s * off);
            marks[i].position = new Vector3(mp.x, .02f + (i % 5) * .002f, mp.y);
            marks[i].rotation = Quaternion.Euler(0, t.hull * Mathf.Rad2Deg, 0);
            marks[i].localScale = new Vector3(.42f, .01f, 1.15f);
        }
    }

    // подпалина от взрыва
    void Scorch(Vector2 p, float R)
    {
        if (marksRoot == null) return;
        int i = scorchIdx++ % scorch.Length;
        if (scorch[i] == null)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(g.GetComponent<Collider>());
            g.GetComponent<Renderer>().sharedMaterial = Mats.Unlit(new Color(.07f, .07f, .08f));
            g.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            g.transform.SetParent(marksRoot, false);
            scorch[i] = g.transform;
        }
        scorch[i].position = new Vector3(p.x, .03f + (i % 4) * .002f, p.y);
        scorch[i].localScale = new Vector3(R * 1.5f, .005f, R * 1.5f);
    }

    // обломки: башня отлетает, куски корпуса разлетаются
    void SpawnWreck(Tank t)
    {
        if (t.m == null) return;
        var tur = Instantiate(t.m.turT.gameObject);
        tur.SetActive(true);
        tur.transform.position = t.m.turT.position; tur.transform.rotation = t.m.turT.rotation;
        wrecks.Add(new Wreck { tr = tur.transform, v = new Vector3(Random.Range(-5f, 5f), Random.Range(9f, 13f), Random.Range(-5f, 5f)), w = new Vector3(Random.Range(-360f, 360f), Random.Range(-200f, 200f), Random.Range(-360f, 360f)), life = 5f });
        for (int i = 0; i < 5; i++)
        {
            var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(c.GetComponent<Collider>());
            c.GetComponent<Renderer>().sharedMaterial = i % 2 == 0 ? Mats.Metal(t.color) : Mats.Lit(new Color(.14f, .15f, .18f));
            c.transform.position = M.V3(t.pos, 1f) + Random.insideUnitSphere * .5f;
            c.transform.localScale = new Vector3(Random.Range(.3f, .8f), Random.Range(.2f, .5f), Random.Range(.3f, .9f));
            wrecks.Add(new Wreck { tr = c.transform, v = new Vector3(Random.Range(-9f, 9f), Random.Range(6f, 12f), Random.Range(-9f, 9f)), w = new Vector3(Random.Range(-500f, 500f), Random.Range(-500f, 500f), Random.Range(-500f, 500f)), life = 4f });
        }
    }

    void UpdWrecks(float dt)
    {
        for (int i = wrecks.Count - 1; i >= 0; i--)
        {
            var w = wrecks[i]; w.life -= dt;
            if (w.tr == null || w.life <= 0) { if (w.tr != null) Destroy(w.tr.gameObject); wrecks.RemoveAt(i); continue; }
            if (w.rest) continue;
            w.v.y -= 28f * dt;
            w.tr.position += w.v * dt;
            w.tr.Rotate(w.w * dt, Space.World);
            if (w.tr.position.y < .35f)
            {
                var p = w.tr.position; p.y = .35f; w.tr.position = p;
                if (Mathf.Abs(w.v.y) > 4f) { w.v.y = -w.v.y * .35f; w.v.x *= .6f; w.v.z *= .6f; w.w *= .5f; Fx.I.Burst(p, 4, new Color(.5f, .48f, .42f), 5f, .4f, .4f); }
                else w.rest = true;
            }
        }
    }

    void Explosion(Vector2 p, float R, Color col)
    {
        Scorch(p, R);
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
        float R = p.splashR > 0 ? p.splashR : p.w.splash * (p.power ? 1.3f : 1f);
        Explosion(p.p, R * (p.power ? 1.1f : .8f), p.w.col);
        foreach (var o in tanks)
        {
            if (!o.alive || !Enemy(p.owner, o)) continue;
            float d = (o.pos - p.p).magnitude - o.R;
            if (d < R)
            {
                Hurt(o, p.dmg * (1f - Mathf.Clamp01(d / R) * .7f), p.owner);
                Vector2 kb = o.pos - p.p; float km = kb.magnitude;
                if (km > .01f) { Shove(o, kb / km * (p.power ? 13f : 6.5f) * Mathf.Min(1f, R / 5.75f) * (1f - Mathf.Clamp01(d / R))); }
            }
        }
    }

    // ================= оружие =================
    Vector2 Muzzle(Tank t) { return t.pos + M.Dir(t.tur) * ((t.w.bLen + .5f) * t.h.scale); }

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
        if (w.id == "hammer")
        {
            Vector2 dd = M.Dir(t.tur), rr = new Vector2(dd.y, -dd.x);
            for (int k = 0; k < 2; k++)
                Fx.I.Spawn(M.V3(t.pos + dd * .6f, 1.7f), new Vector3(rr.x * 4f, 4f, rr.y * 4f) + Random.insideUnitSphere, new Color(1f, .8f, .3f), .55f, .2f);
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
            if (!p.init) { p.init = true; p.y = 1.4f + (p.owner != null ? p.owner.lift : 0f); p.air = p.owner != null && p.owner.flyT > 0; }
            p.y = Mathf.MoveTowards(p.y, 1.4f, dt * 5f);
            p.life -= dt;
            if (p.life <= 0) { if (p.w.splash > 0) Explode(p); FreeBall(p.vis); projs.RemoveAt(i); continue; }
            if (DomeBlocks(p)) { Fx.I.Burst(M.V3(p.p, 1.4f), 8, new Color(.7f, .8f, 1f), 6f, .3f, .3f); FreeBall(p.vis); projs.RemoveAt(i); continue; }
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
                if (s >= 1f)
                {
                    Explode(p);
                    for (int cb = 0; cb < 5; cb++)   // кассетные бомбы
                    {
                        Vector2 cp = p.tgt + Random.insideUnitCircle * 6.5f;
                        Arena.ResolveWalls(ref cp, .5f);
                        strikes.Add(new Strike { pos = cp, t = .25f + cb * .14f, dmg = 90f, R = 3f, owner = p.owner });
                        Fx.I.Ring3(M.V3(cp), 3f, .25f + cb * .14f, p.col);
                    }
                    FreeBall(p.vis); projs.RemoveAt(i);
                }
                continue;
            }
            if (p.weave)   // неуправляемый заряд: виляет змейкой
            {
                p.el += dt;
                float wcur = Mathf.Atan2(p.v.x, p.v.y) + Mathf.Sin(p.el * 10f + p.hue) * 3.6f * dt;
                p.v = M.Dir(wcur) * p.v.magnitude;
            }
            if (p.w.type == WType.Wave) p.r = Mathf.Lerp(.8f, 4.2f, 1f - p.life / p.maxLife);
            if (p.w.type == WType.Swarm) SwarmSteer(p, dt);
            if (p.w.type == WType.Missile)
            {
                float cur = Mathf.Atan2(p.v.x, p.v.y), spn = Mathf.Min(p.w.spd * 1.6f, p.v.magnitude + p.w.spd * .9f * dt);
                if (p.homeT != null && p.homeT.alive)
                {
                    // сведение: ракета целится в упреждённую точку
                    Vector2 lead = p.homeT.pos + p.homeT.vel * Mathf.Clamp((p.homeT.pos - p.p).magnitude / Mathf.Max(1f, spn), 0f, .8f);
                    float da = M.AngDiff(cur, M.AngTo(p.p, lead));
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
                if (shields.Count > 0)
                {
                    float st; var sw = ShieldHit(old, p.p, p.owner, out st);
                    if (sw != null)
                    {
                        sw.hp -= p.dmg;
                        Vector2 hp2 = Vector2.Lerp(old, p.p, st);
                        Fx.I.Burst(M.V3(hp2, 1.6f), 10, sw.owner.h.supCol, 8f, .3f, .3f); Fx.I.Flash(M.V3(hp2, 1.6f), sw.owner.h.supCol, 2f, 10f, .08f);
                        if (p.w.splash > 0) Explosion(hp2, (p.splashR > 0 ? p.splashR : p.w.splash) * .6f, p.col);
                        dead = true; break;
                    }
                }
                for (int k = 0; k < (p.w.flyOver || p.air ? 0 : Arena.walls.Count); k++)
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
                            Shove(t, wdir * 5f);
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
                            if (p.owner != null && p.owner.fxRage > 0) RageBlast(p.p, p.dmg * .45f, p.owner, t);
                            Fx.I.Burst(M.V3(p.p, 1.4f), 6, p.col, 7f, .25f, .25f);
                            if (p.crit && p.owner == player) Pop(t.pos, "КРИТ!", new Color(1f, .88f, .3f), true);
                        }
                        dead = true; break;
                    }
                }
            }
            if (dead) { FreeBall(p.vis); projs.RemoveAt(i); continue; }
            var vt = p.vis;
            float vy = p.y > 1.4f ? p.y : 1.4f;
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
            if (p.w.type == WType.Missile || p.w.type == WType.Swarm)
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
        t.cd = Mathf.Max(0, t.cd - dt * (t.fxOD > 0 ? 2f : 1f) * (t.fxRage > 0 ? 2.5f : 1f) * (t.aug == 4 ? 1.25f : t.aug == 3 ? .87f : t.aug == 8 ? 1.3f : 1f));
        t.recoil = Mathf.Max(0, t.recoil - dt * 6f);
        bool fire = t.inFire && t.alive;
        t.firing = false; t.laserOn = false;
        if (t.h == Data.JuggHull) JuggUlt(t, dt);
        switch (w.type)
        {
            case WType.Proj:
                if (w.id == "hammer" && t.inAlt && t.cd <= 0 && t.ammo >= 2)
                {
                    ShootSlug(t); t.ammo -= 2; t.cd = .75f; t.cdMax = .75f;
                    if (t.ammo <= 0) { t.ammo = w.mag; t.cd = w.reload; t.cdMax = w.reload; Sfx.Play("pump", t.pos, .7f); }
                }
                else if (fire && t.cd <= 0)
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
                    if (t.rc >= w.charge) { FireHit(t, w.dmg, true, w.col, .55f, .6f); Sfx.Play("rail", t.pos, .9f); t.rc = 0; t.cd = w.cd * (t.ai != null && t.h == Data.JuggHull ? 2.2f : 1f); }
                }
                else if (fire && t.cd <= 0) { t.rc = .0001f; Sfx.Play("railcharge", t.pos, .7f); }
                break;
            case WType.Shaft:
                if (fire && t.cd <= 0) { if (t.charge <= 0) Sfx.Play("scope", t.pos, .6f); t.charge = Mathf.Min(1f, t.charge + dt / w.chargeT); if (w.id == "gauss") GaussLock(t, dt); }
                else if (t.charge > 0)
                {
                    float chg = t.charge;
                    float sdmg = chg >= .9f ? w.dmgMax : Mathf.Lerp(w.dmgMin, w.id == "gauss" ? w.dmgMax : 1100f, chg / .9f);   // полный заряд = убийство с одного попадания
                    float saveTur = t.tur;
                    bool sv = chg >= .9f && GaussLocked(t) && (t.flyT > 0 || Arena.LOS(t.pos, t.lockT.pos));
                    Tank svT = sv ? t.lockT : null;
                    if (sv) t.tur = M.AngTo(t.pos, svT.pos);                                         // сведённая цель: выстрел точно в неё
                    else t.tur += Random.Range(-1f, 1f) * (1f - chg) * .06f;                         // без заряда прицел «плавает»
                    FireHit(t, sdmg, false, w.col, .15f + chg * .35f, chg >= .9f ? .6f : .35f);
                    if (sv) GaussBurst(t, svT, sdmg);
                    t.tur = saveTur; t.lockT = null; t.lockTime = 0;
                    Sfx.Play(w.id == "gauss" ? "gauss" : "shaft", t.pos, .9f);
                    t.charge = 0; t.cd = w.cd;
                }
                break;
            case WType.Cone:
                if (fire) { t.firing = true; ConeTick(t, dt); }
                break;
            case WType.Tesla:
                t.altCd = Mathf.Max(0, t.altCd - dt);
                if (t.inAlt && t.altCd <= 0) { LaunchOrb(t); t.altCd = 6f; }
                if (fire) { t.firing = true; TeslaTick(t, dt); } else t.chainN = 0;
                break;
            case WType.Melee:
                if (fire && t.cd <= 0) { Swing(t); t.cd = w.cd; t.cdMax = w.cd; }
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
            case WType.Harpoon:
                if (fire && t.cd <= 0) { ShootHook(t); t.cd = w.cd; t.cdMax = w.cd; }
                break;
            case WType.Plasma:
                PlasmaTick(t, dt, fire);
                break;
            case WType.Laser:
                if (fire) LaserTick(t, dt); else { t.charge = Mathf.Max(0f, t.charge - dt * 2f); t.beamT = null; }
                break;
            case WType.Swarm:
                if (fire && t.cd <= 0) { ShootSwarm(t); t.cd = w.cd; t.cdMax = w.cd; }
                break;
            case WType.Mines:
                t.altCd = Mathf.Max(0, t.altCd - dt);
                if (fire && t.cd <= 0) { LayMine(t); t.cd = w.cd; t.cdMax = w.cd; }
                if (t.inAlt && t.altCd <= 0 && MineCount(t) > 0) { DetonateMines(t); t.altCd = 1f; }
                break;
            case WType.Saw:
                if (fire) { t.firing = true; SawTick(t, dt); }
                break;
        }
        if (t.firing && (w.type == WType.Cone || w.type == WType.Isida || w.type == WType.Tesla || w.type == WType.Laser || w.type == WType.Saw))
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
        if (w.id == "scorpion") { UpdMultiLock(t, dt); return; }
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
            t.lockTime += dt; t.lockGrace = .7f;
            if (prev < w.lockTime && t.lockTime >= w.lockTime && t.isPlayer) Sfx.Play2D("lock", .6f);
        }
        else if (t.lockT != null && t.lockT.alive && t.lockGrace > 0 && (t.lockT.pos - t.pos).magnitude < w.range * 1.15f) t.lockGrace -= dt;   // захват не слетает мгновенно
        else { t.lockT = best; t.lockTime = 0f; t.lockGrace = .7f; }
    }

    void ShootMissiles(Tank t)
    {
        var w = t.w;
        bool multi = w.id == "scorpion" && t.locks.Count > 0;
        bool locked = multi || (t.lockT != null && t.lockT.alive && t.lockTime >= w.lockTime);
        Vector2 d = M.Dir(t.tur), right = new Vector2(d.y, -d.x);
        int nm = w.missiles;
        for (int i = 0; i < nm; i++)
        {
            float oo = i - (nm - 1) / 2f;
            float a = t.tur + oo * .11f + (Random.value * 2f - 1f) * .03f;
            var p = new Proj
            {
                p = t.pos + d * (w.bLen + .3f) + right * (oo * .6f), v = M.Dir(a) * (w.spd * .55f), life = w.life, dmg = w.dmg, r = w.pr,
                owner = t, w = w, col = w.col, homeT = multi ? t.locks[i % t.locks.Count] : locked ? t.lockT : null, turn = locked ? w.homing : 0f
            };
            p.vis = GetBall(Mats.Unlit(p.col), M.V3(p.p, 1.6f), p.col, p.r);
            projs.Add(p);
        }
        Vector3 mp = M.V3(t.pos + d * (w.bLen + .3f), 1.6f);
        Fx.I.Burst(mp, 10, new Color(.9f, .9f, .9f), 9f, .45f, .55f);
        Fx.I.Flash(mp, w.col, 3f, 14f, .1f);
        t.recoil = 1.2f;
        Sfx.Play(w.id == "scorpion" ? "scorpion" : "striker", t.pos, .9f);
        if (multi) { if (t == player) Pop(t.pos, "ЗАЛП ПО ЦЕЛЯМ: " + t.locks.Count, w.col, true); t.locks.Clear(); t.lockT = null; }
    }

    int FireHit(Tank t, float dmg, bool pierce, Color col, float width, float life)
    {
        Vector2 dir = M.Dir(t.tur), m = Muzzle(t);
        float far = 250f;
        float tw = t.flyT > 0 ? float.PositiveInfinity : Arena.RayWall(m, m + dir * far, 0f);
        float wd = float.IsPositiveInfinity(tw) ? far : tw * far;
        float sst; var swh = ShieldHit(m, m + dir * wd, t, out sst);
        if (swh != null) { wd *= sst; swh.hp -= dmg; Fx.I.Burst(M.V3(m + dir * wd, 1.6f), 14, swh.owner.h.supCol, 9f, .35f, .35f); }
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
            if (t.fxRage > 0) RageBlast(m + dir * h.d, dmg * .45f, t, h.o);
        }
        AddBeam(M.V3(m, 1.4f + t.lift), M.V3(m + dir * end, 1.4f), col, width, life);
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

    // ---------- Бомба и Эскорт: раунды атаки и защиты ----------
    Vector2 SamplePath(float s, out Vector2 dir)
    {
        dir = Vector2.right;
        if (cartPath == null || cartPath.Count < 2) return SitePos;
        s = Mathf.Clamp(s, 0f, cartTotal);
        for (int i = 1; i < cartPath.Count; i++)
            if (s <= cartCum[i] || i == cartPath.Count - 1)
            {
                float seg = Mathf.Max(.001f, cartCum[i] - cartCum[i - 1]);
                float k = Mathf.Clamp01((s - cartCum[i - 1]) / seg);
                Vector2 dv = cartPath[i] - cartPath[i - 1];
                if (dv.sqrMagnitude > .0001f) dir = dv.normalized;
                return Vector2.Lerp(cartPath[i - 1], cartPath[i], k);
            }
        return cartPath[cartPath.Count - 1];
    }
    public Vector2 CartPos { get { Vector2 d; return SamplePath(cartS, out d); } }
    public Vector2 CartAhead() { Vector2 d; return SamplePath(cartS + 25f, out d); }

    void SetupADRound()
    {
        bombCarrier = null; bombPlanted = false; plantProg = defuseProg = 0; fuse = 30f; bombPos = AtkBase; roundEnding = false;
        adT = S.mode == GameMode.PAYLOAD ? 240f : 150f;
        cartS = 0;
        if (S.mode == GameMode.PAYLOAD)
        {
            var pth = Arena.FindPath(AtkBase, SitePos);
            cartPath = new List<Vector2>();
            cartPath.Add(AtkBase);
            if (pth != null) foreach (var pp in pth) cartPath.Add(pp);
            cartPath.Add(SitePos);
            cartCum = new List<float>(); float acc = 0; cartCum.Add(0);
            for (int i = 1; i < cartPath.Count; i++) { acc += (cartPath[i] - cartPath[i - 1]).magnitude; cartCum.Add(acc); }
            cartTotal = Mathf.Max(1f, acc);
        }
        Color ac = Data.TeamCol(atkTeam), dc = Data.TeamCol(1 - atkTeam);
        if (siteDisc != null) { siteDisc.position = new Vector3(SitePos.x, .05f, SitePos.y); siteDisc.GetComponent<Renderer>().sharedMaterial = Mats.Unlit(M.Shade(dc, .7f)); }
        if (baseDisc != null) { baseDisc.position = new Vector3(AtkBase.x, .05f, AtkBase.y); baseDisc.GetComponent<Renderer>().sharedMaterial = Mats.Unlit(M.Shade(ac, .5f)); }
    }

    void EndADRound(int winner, string msg)
    {
        if (roundEnding) return;
        roundEnding = true; roundT = 4f;
        score[winner]++;
        Msg("Раунд " + round + ": " + msg, Data.TeamCol(winner));
        Sfx.Play2D("flag", .9f);
    }

    void NewADRound()
    {
        round++; atkTeam = (round - 1) % 2;
        foreach (var t in tanks) { Spawn(t); t.hp = t.maxhp; }
        SetupADRound();
        Msg("РАУНД " + round + ": " + (atkTeam == 0 ? "синие атакуют" : "красные атакуют"), Color.white);
    }

    void Detonate()
    {
        Vector2 c = SitePos;
        Explosion(c, 14f, new Color(1f, .4f, .1f));
        Fx.I.Ring3(M.V3(c), 16f, 1f, new Color(1f, .6f, .2f));
        Fx.I.Burst(M.V3(c, 2f), 80, new Color(1f, .6f, .2f), 24f, 1f, .8f);
        shake = Mathf.Max(shake, 10f);
        foreach (var o in tanks)
        {
            if (!o.alive) continue;
            float d = (o.pos - c).magnitude - o.R;
            if (d > 16f) continue;
            Hurt(o, 3200f * (1f - Mathf.Clamp01(d / 16f) * .5f), null);
        }
    }

    void UpdAttackDefend(float dt)
    {
        if (roundEnding)
        {
            roundT -= dt;
            if (roundT <= 0) { if (score[0] >= S.limit || score[1] >= S.limit) EndMatch(); else NewADRound(); }
            UpdADVisuals();
            return;
        }
        Vector2 site = SitePos;
        if (S.mode == GameMode.BOMB)
        {
            if (bombPlanted)
            {
                fuse -= dt;
                bool atk = false, def = false;
                foreach (var t in tanks)
                {
                    if (!t.alive || t.team < 0 || (t.pos - site).magnitude > 4.5f + t.R) continue;
                    if (t.team == atkTeam) atk = true; else def = true;
                }
                if (def && !atk) defuseProg += dt / 6f; else if (!def) defuseProg = Mathf.Max(0, defuseProg - dt * .5f);
                if (defuseProg >= 1f) EndADRound(1 - atkTeam, "бомба обезврежена!");
                else if (fuse <= 0) { Detonate(); EndADRound(atkTeam, "БОМБА ВЗОРВАЛАСЬ!"); }
            }
            else
            {
                if (bombCarrier != null && !bombCarrier.alive) { bombCarrier = null; Msg("Бомба потеряна!", Color.white); }
                if (bombCarrier == null)
                {
                    foreach (var t in tanks)
                        if (t.alive && t.team == atkTeam && (t.pos - bombPos).magnitude < t.R + 1.6f)
                        { bombCarrier = t; Msg(t.name + " взял бомбу", Data.TeamCol(t.team)); Sfx.Play("pickup", t.pos, .7f); break; }
                }
                else
                {
                    bombPos = bombCarrier.pos;
                    if ((bombPos - site).magnitude < 4.5f + bombCarrier.R) plantProg += dt / 5f; else plantProg = Mathf.Max(0, plantProg - dt * .7f);
                    if (plantProg >= 1f)
                    {
                        bombPlanted = true; bombPos = site; bombCarrier = null; fuse = 30f; defuseProg = 0;
                        Msg("БОМБА ЗАЛОЖЕНА! Взрыв через 30 с", Data.TeamCol(atkTeam));
                        Sfx.Play2D("flag", .9f);
                    }
                }
                adT -= dt;
                if (adT <= 0) EndADRound(1 - atkTeam, "время вышло, защитники победили");
            }
        }
        else
        {
            Vector2 cp = CartPos;
            int na = 0, nd = 0;
            foreach (var t in tanks)
            {
                if (!t.alive || t.team < 0 || (t.pos - cp).magnitude > 6.5f) continue;
                if (t.team == atkTeam) na++; else nd++;
            }
            if (na > 0 && nd == 0) cartS = Mathf.Min(cartTotal, cartS + (1.6f + .4f * Mathf.Min(3, na)) * dt);
            if (cartS >= cartTotal - .5f) EndADRound(atkTeam, "груз доставлен!");
            adT -= dt;
            if (adT <= 0) EndADRound(1 - atkTeam, "время вышло, защитники победили");
        }
        UpdADVisuals();
    }

    void UpdADVisuals()
    {
        if (bombGo != null)
        {
            Vector3 bp = bombCarrier != null ? M.V3(bombCarrier.pos, 3.4f) : M.V3(bombPos, .6f);
            bombGo.position = bp;
            float pulse = bombPlanted ? 1f + .25f * Mathf.Sin(time * (6f + (30f - fuse) * .4f)) : 1f;
            bombGo.localScale = Vector3.one * .9f * pulse;
        }
        if (cartGo != null)
        {
            Vector2 d; Vector2 cp = SamplePath(cartS, out d);
            cartGo.position = M.V3(cp, 0);
            cartGo.rotation = Quaternion.Euler(0, Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg, 0);
        }
    }

    // ---------- гранаты (клавиши 5-9) ----------
    Vector2 NadeAim(Tank t)
    {
        float yaw = t == player ? camYaw : t.tur;
        float d = t == player ? Mathf.Lerp(75f, 8f, Mathf.Clamp01((camPitch - 6f) / 54f)) : 30f;
        Vector2 p = t.pos + M.Dir(yaw) * d;
        p.x = Mathf.Clamp(p.x, 1.5f, Arena.W - 1.5f); p.y = Mathf.Clamp(p.y, 1.5f, Arena.H - 1.5f);
        Arena.ResolveWalls(ref p, 1.2f);
        return p;
    }

    float NadeRadius(int k) { return k == 0 ? 16f : k == 1 ? 14f : k == 2 ? 15f : k == 3 ? 12f : 18f; }

    public void UseNade(int k)
    {
        var p = player;
        if (p == null || !p.alive || ended || inv[k] <= 0) return;
        if (invCd[k] > 0) { Pop(p.pos, "КД " + Mathf.CeilToInt(invCd[k]) + " с", Gray); return; }
        inv[k]--; invCd[k] = ITEM_CD;
        ThrowNade(p, k - 4, NadeAim(p));
        Sfx.Play2D("use", .7f, 1.4f);
    }

    void ThrowNade(Tank t, int kind, Vector2 target)
    {
        Dbg("nade " + kind);
        target.x = Mathf.Clamp(target.x, 1.5f, Arena.W - 1.5f); target.y = Mathf.Clamp(target.y, 1.5f, Arena.H - 1.5f);
        Arena.ResolveWalls(ref target, 1.2f);
        if (kind == 3)   // мина: ставится позади
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(g.GetComponent<Collider>());
            g.GetComponent<Renderer>().sharedMaterial = Mats.Unlit(Data.NadeCols[3]);
            Vector2 mp = t.pos - M.Dir(t.hull) * (t.R + .8f);
            g.transform.position = M.V3(mp, .12f); g.transform.localScale = new Vector3(1f, .1f, 1f);
            mines.Add(new Mine { pos = mp, arm = 1.2f, life = 45f, owner = t, vis = g.transform });
            Sfx.Play("pump", t.pos, .6f);
            return;
        }
        var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(s.GetComponent<Collider>());
        s.GetComponent<Renderer>().sharedMaterial = Mats.Unlit(Data.NadeCols[kind]);
        s.transform.localScale = Vector3.one * .55f;
        float nd = (target - t.pos).magnitude;
        nades.Add(new Nade { kind = kind, a = t.pos, b = target, dur = Mathf.Clamp(nd / 34f, .6f, 2f), peak = Mathf.Clamp(3f + nd * .12f, 4f, 11f), vis = s.transform, owner = t });
        Sfx.Play("pump", t.pos, .6f);
    }

    void BotNade(Tank t)
    {
        if (!t.alive) return;
        if (t.hp < t.maxhp * .5f && Random.value < .6f) { ThrowNade(t, 0, t.pos); return; }
        Tank best = null; float bd = 34f;
        foreach (var o in tanks)
        {
            if (!o.alive || !Enemy(t, o)) continue;
            float d = (o.pos - t.pos).magnitude;
            if (d < bd && d > 6f && Arena.LOS(t.pos, o.pos)) { bd = d; best = o; }
        }
        if (best == null) return;
        int kind = bd > 14f ? (Random.value < .5f ? 2 : 1) : (Random.value < .5f ? 4 : 3);
        ThrowNade(t, kind, best.pos + best.vel * .6f);
    }

    void LandNade(Nade n)
    {
        var o0 = n.owner; Vector2 b = n.b; Color c = Data.NadeCols[n.kind];
        switch (n.kind)
        {
            case 0:
                foreach (var o in tanks)
                {
                    if (!o.alive || (o != o0 && Enemy(o0, o)) || (o.pos - b).magnitude > 16f) continue;
                    o.hp = Mathf.Min(o.maxhp, o.hp + Heal(o, .5f, 1000f));
                    Fx.I.Burst(M.V3(o.pos, 1.5f), 14, c, 8f, .6f, .35f);
                    if (o == player) Pop(o.pos, "+ЛЕЧЕНИЕ", c, true);
                }
                Fx.I.Ring3(M.V3(b), 16f, 1.1f, c); Fx.I.Ring3(M.V3(b), 9f, .7f, c);
                Fx.I.Burst(M.V3(b, 1f), 40, c, 14f, 1f, .5f);
                Sfx.Play("pickup", b, .8f);
                break;
            case 1:
                Explosion(b, 11f, c); Fx.I.Ring3(M.V3(b), 14f, .7f, c); Fx.I.Burst(M.V3(b, 1.2f), 50, c, 22f, 1f, .6f);
                shake = Mathf.Max(shake, Mathf.Clamp01(1f - (player != null ? (player.pos - b).magnitude : 99f) / 45f) * 9f);
                foreach (var o in tanks)
                {
                    if (!o.alive || !Enemy(o0, o)) continue;
                    Vector2 dv = o.pos - b; float d = dv.magnitude - o.R;
                    if (d > 14f) continue;
                    float k = 1f - Mathf.Clamp01(d / 14f);
                    Hurt(o, 650f * (.45f + .55f * k), o0);
                    o.stun = Mathf.Max(o.stun, .6f * k);
                    if (dv.magnitude > .01f) Shove(o, dv / dv.magnitude * 12f * k);
                }
                break;
            case 2:
                Fx.I.Ring3(M.V3(b), 15f, 1.2f, c);
                for (int i = 0; i < 8; i++)
                {
                    Vector2 sp = b + Random.insideUnitCircle * 15f;
                    Arena.ResolveWalls(ref sp, .5f);
                    strikes.Add(new Strike { pos = sp, t = .6f + i * .4f, dmg = 300f, R = 7.5f, owner = o0 });
                    Fx.I.Ring3(M.V3(sp), 7.5f, .6f + i * .4f, c);
                }
                Sfx.Play("scorpion", b, .7f);
                break;
            case 4:
                foreach (var o in tanks)
                {
                    if (!o.alive || !Enemy(o0, o) || (o.pos - b).magnitude > 18f) continue;
                    o.freeze = 1f; o.fxSlow = 3.5f; if (o.iceCd <= 0) { o.iceT = 1.8f; o.iceCd = 7f; } Hurt(o, 150f, o0);
                    Fx.I.Burst(M.V3(o.pos, 1.5f), 14, c, 8f, .6f, .35f);
                }
                Fx.I.Ring3(M.V3(b), 18f, 1.1f, c); Fx.I.Ring3(M.V3(b), 10f, .7f, c);
                Fx.I.Burst(M.V3(b, 1f), 60, c, 18f, 1.1f, .6f);
                Sfx.Play("use", b, .9f);
                break;
        }
    }

    void UpdNades(float dt)
    {
        for (int i = nades.Count - 1; i >= 0; i--)
        {
            var n = nades[i]; n.t += dt;
            float s = Mathf.Clamp01(n.t / n.dur);
            Vector2 p = Vector2.Lerp(n.a, n.b, s);
            if (n.vis != null) n.vis.position = new Vector3(p.x, 1.5f + n.peak * 4f * s * (1f - s), p.y);
            if (s >= 1f) { LandNade(n); if (n.vis != null) Destroy(n.vis.gameObject); nades.RemoveAt(i); }
        }
        for (int i = strikes.Count - 1; i >= 0; i--)
        {
            var st = strikes[i]; st.t -= dt;
            if (st.t > 0) continue;
            Explosion(st.pos, st.R * 1.1f, Data.NadeCols[2]); shake = Mathf.Max(shake, Mathf.Clamp01(1f - (player != null ? (player.pos - st.pos).magnitude : 99f) / 35f) * 5f);
            foreach (var o in tanks)
            {
                if (!o.alive || !Enemy(st.owner, o)) continue;
                Vector2 dv = o.pos - st.pos; float d = dv.magnitude - o.R;
                if (d > st.R) continue;
                float k = 1f - Mathf.Clamp01(d / st.R);
                Hurt(o, st.dmg * (.4f + .6f * k), st.owner);
                o.stun = Mathf.Max(o.stun, .4f * k);
                if (dv.magnitude > .01f) Shove(o, dv / dv.magnitude * 5f * k);
            }
            strikes.RemoveAt(i);
        }
        for (int i = mines.Count - 1; i >= 0; i--)
        {
            var m = mines[i]; m.arm -= dt; m.life -= dt;
            if (m.vis != null)
            {
                m.vis.localScale = new Vector3(1f, .1f, 1f) * (m.arm > 0 || ((int)(time * 4f) & 1) == 0 ? 1f : .6f);
                bool hid = m.dmg > 0 && player != null && Enemy(m.owner, player) && (player.pos - m.pos).magnitude > 10f;   // мины Минёра видно только вблизи
                if (m.vis.gameObject.activeSelf == hid) m.vis.gameObject.SetActive(!hid);
            }
            bool boom = m.force;
            if (!boom && m.arm <= 0)
                foreach (var o in tanks)
                    if (o.alive && Enemy(m.owner, o) && !o.Hover && !o.NoCollide && (o.pos - m.pos).magnitude < o.R + (m.dmg > 0 ? 3f : 4.5f)) { boom = true; break; }
            if (!boom && m.life > 0) continue;
            if (boom)
            {
                float mR = m.dmg > 0 ? m.R : 12f, mD = m.dmg > 0 ? m.dmg : 900f;
                Color mc = m.dmg > 0 && m.owner != null ? m.owner.w.col : Data.NadeCols[3];
                Explosion(m.pos, mR * .9f, mc); Fx.I.Ring3(M.V3(m.pos), mR, .7f, mc); Fx.I.Burst(M.V3(m.pos, 1.2f), (int)(mR * 4f), mc, mR * 1.8f, 1f, .6f);
                shake = Mathf.Max(shake, Mathf.Clamp01(1f - (player != null ? (player.pos - m.pos).magnitude : 99f) / 45f) * 10f);
                foreach (var o in tanks)
                {
                    if (!o.alive || !Enemy(m.owner, o)) continue;
                    Vector2 dv = o.pos - m.pos; float d = dv.magnitude - o.R;
                    if (d > mR) continue;
                    float k = 1f - Mathf.Clamp01(d / mR);
                    Hurt(o, mD * (.45f + .55f * k), m.owner);
                    o.stun = Mathf.Max(o.stun, .8f * k);
                    if (dv.magnitude > .01f) Shove(o, dv / dv.magnitude * 10f * k);
                }
            }
            if (m.vis != null) Destroy(m.vis.gameObject);
            mines.RemoveAt(i);
        }
    }

    // ---------- Тесла: шаровая молния ----------
    void LaunchOrb(Tank t)
    {
        var w = t.w;
        var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(g.GetComponent<Collider>());
        g.GetComponent<Renderer>().sharedMaterial = Mats.Unlit(Color.Lerp(w.col, Color.white, .4f));
        g.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        g.transform.localScale = Vector3.one * 1.1f;
        Vector2 m = Muzzle(t);
        orbs.Add(new Orb { p = m, v = M.Dir(t.tur) * 12f, life = 7f, owner = t, vis = g.transform });
        Fx.I.Burst(M.V3(m, 1.5f), 14, w.col, 10f, .4f, .35f);
        Fx.I.Flash(M.V3(m, 1.6f), w.col, 4f, 16f, .15f);
        Sfx.Play("gauss", t.pos, .7f);
        t.recoil = 1.8f;
    }

    void UpdOrbs(float dt)
    {
        for (int i = orbs.Count - 1; i >= 0; i--)
        {
            var o = orbs[i]; o.life -= dt; o.age += dt;
            Vector2 np = o.p + o.v * dt;
            bool boom = o.life <= 0 || InWall(np, .5f);
            if (!boom) o.p = np;
            Vector3 pos = M.V3(o.p, 1.6f + Mathf.Sin(o.age * 6f) * .15f);
            if (o.vis != null) { o.vis.position = pos; o.vis.localScale = Vector3.one * (1f + Random.value * .35f); }
            Color col = o.owner != null ? o.owner.w.col : Color.cyan;
            if (Random.value < .8f) Fx.I.Spawn(pos + Random.insideUnitSphere * .5f, Random.onUnitSphere * 5f, col, .25f, .25f);
            if (!boom && o.owner != null)
                foreach (var t in tanks)
                    if (t.alive && Enemy(o.owner, t) && (t.pos - o.p).magnitude < t.R + 1.1f) { boom = true; break; }
            if (!boom) continue;
            Explosion(o.p, 5f, col);
            foreach (var t in tanks)
            {
                if (!t.alive || o.owner == null || !Enemy(o.owner, t)) continue;
                float d = (t.pos - o.p).magnitude - t.R;
                if (d < 5f) Hurt(t, 300f * (1f - Mathf.Clamp01(d / 5f) * .55f), o.owner);
            }
            if (o.vis != null) Destroy(o.vis.gameObject);
            orbs.RemoveAt(i);
        }
    }

    // Хаммер: усиленная пуля
    void ShootSlug(Tank t)
    {
        var w = t.w;
        Vector2 d = M.Dir(t.tur);
        var p = new Proj { p = t.pos + d * ((w.bLen + .5f) * t.h.scale), v = d * 115f, life = .55f, dmg = 170f, r = .3f, owner = t, w = w, col = Color.white };
        p.vis = GetBall(Mats.Unlit(p.col), M.V3(p.p, 1.4f), p.col, p.r);
        projs.Add(p);
        Fx.I.Burst(M.V3(p.p, 1.4f), 12, w.col, 10f, .3f, .3f);
        Fx.I.Flash(M.V3(p.p, 1.6f), Color.white, 3.5f, 14f, .1f);
        t.recoil = 2.4f;
        Sfx.Play(w.id, t.pos, .95f);
    }

    // Тесла (канон): цепная молния. Первое звено — ближайший враг в конусе или своя шаровая молния,
    // дальше цепь идёт через ближайшие танки (враги, союзники как проводники) и шары. Урон делится между врагами в цепи.
    void TeslaTick(Tank t, float dt)
    {
        var w = t.w;
        t.chainN = 0;
        Tank first = null; Orb fo = null; float bs = 1e9f;
        float arc = w.arc * Mathf.Deg2Rad;
        foreach (var o in tanks)
        {
            if (o == t || !o.alive || !Enemy(t, o) || o.NoCollide) continue;
            float d = (o.pos - t.pos).magnitude;
            if (d > w.range + o.R) continue;
            float ang = Mathf.Abs(M.AngDiff(t.tur, M.AngTo(t.pos, o.pos)));
            if (ang > arc + Mathf.Atan2(o.R, d) || !Arena.LOS(t.pos, o.pos)) continue;
            float sc = d + ang * 12f;
            if (sc < bs) { bs = sc; first = o; fo = null; }
        }
        foreach (var ob in orbs)
        {
            if (ob.owner != t) continue;
            float d = (ob.p - t.pos).magnitude;
            if (d > w.range + 1f) continue;
            float ang = Mathf.Abs(M.AngDiff(t.tur, M.AngTo(t.pos, ob.p)));
            if (ang > arc + .1f || !Arena.LOS(t.pos, ob.p)) continue;
            float sc = d + ang * 12f;
            if (sc < bs) { bs = sc; fo = ob; first = null; }
        }
        if (first == null && fo == null) return;
        var hit = new List<Tank>(); var usedT = new HashSet<Tank>(); var usedO = new HashSet<Orb>();
        Vector2 cur;
        if (first != null) { hit.Add(first); usedT.Add(first); cur = first.pos; }
        else { usedO.Add(fo); cur = fo.p; }
        t.chainPts[0] = cur; t.chainN = 1;
        for (int k = 0; k < 6 && t.chainN < 8; k++)
        {
            Tank bt = null; Orb bo = null; float nb = 1e9f;
            foreach (var o in tanks)
            {
                if (o == t || !o.alive || usedT.Contains(o) || o.NoCollide) continue;
                bool foe = Enemy(t, o), ally = t.team >= 0 && o.team == t.team;
                if (!foe && !ally) continue;
                float d = (o.pos - cur).magnitude - o.R * .5f, lim = foe ? 9f : 7f;
                if (d < lim && d < nb && Arena.LOS(cur, o.pos)) { nb = d; bt = o; bo = null; }
            }
            foreach (var ob in orbs)
            {
                if (ob.owner != t || usedO.Contains(ob)) continue;
                float d = (ob.p - cur).magnitude;
                if (d < 10f && d < nb && Arena.LOS(cur, ob.p)) { nb = d; bo = ob; bt = null; }
            }
            if (bt == null && bo == null) break;
            if (bt != null) { usedT.Add(bt); cur = bt.pos; if (Enemy(t, bt)) hit.Add(bt); }
            else { usedO.Add(bo); cur = bo.p; }
            t.chainPts[t.chainN++] = cur;
        }
        int n = hit.Count;
        if (n == 0) return;
        float per = w.dps * dt * (1f + .3f * (n - 1)) / n;
        foreach (var h in hit)
        {
            Hurt(h, per, t, true);
            if (Random.value < .35f) Fx.I.Spawn(M.V3(h.pos, 1.5f) + Random.insideUnitSphere * .8f, Random.onUnitSphere * 6f, w.col, .25f, .3f);
        }
    }

    // Кувалда: удар по дуге
    void Swing(Tank t)
    {
        var w = t.w; bool any = false;
        foreach (var o in tanks)
        {
            if (o == t || !o.alive || !Enemy(t, o) || o.NoCollide) continue;
            Vector2 dv = o.pos - t.pos; float d = dv.magnitude - o.R;
            if (d > w.range) continue;
            if (Mathf.Abs(M.AngDiff(t.tur, M.AngTo(t.pos, o.pos))) > 1.25f) continue;
            Hurt(o, w.dmg, t);
            if (dv.magnitude > .01f) { Shove(o, dv / dv.magnitude * 7f); }
            o.stun = Mathf.Max(o.stun, .5f);
            Fx.I.Burst(M.V3(o.pos, 1.4f), 14, w.col, 11f, .4f, .4f);
            any = true;
        }
        Vector2 fr = t.pos + M.Dir(t.tur) * (t.R + 1.6f);
        for (int k = -4; k <= 4; k++)
        {
            Vector2 sp = t.pos + M.Dir(t.tur + k * .28f) * (t.R + 2.4f);
            Fx.I.Spawn(M.V3(sp, .8f), M.V3(M.Dir(t.tur + k * .28f) * 7f, 2f), w.col, .3f, .4f);
        }
        Fx.I.Ring3(M.V3(fr), 3.2f, .3f, w.col);
        t.recoil = 3f;
        if (t == player || any) shake = Mathf.Max(shake, any ? 4f : 1.2f);
        Sfx.Play("sledge", t.pos, .9f);
        if (any) Sfx.Play("thud", t.pos, .8f);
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
            if (o == t || !o.alive || !Enemy(t, o) || o.NoCollide) continue;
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
                if (!o.alive || o == t || o.NoCollide) continue;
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
    public int[] inv = new int[10];
    public float[] invCd = new float[10];
    const float ITEM_CD = 15f;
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
            else if (p.type == PUT.Repair) { if (t.hp >= t.maxhp) continue; t.hp = Mathf.Min(t.maxhp, t.hp + Heal(t, .25f, 500f)); }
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

    // Джагер: ПКМ — захват всех видимых врагов, потом залп ракет по каждому
    void JuggUlt(Tank t, float dt)
    {
        t.ultCd = Mathf.Max(0, t.ultCd - dt);
        if (!t.inAlt || t.ultCd > 0) { t.ultLock = Mathf.Max(0, t.ultLock - dt * 2f); return; }
        var seen = new List<Tank>();
        foreach (var o in tanks)
            if (o.alive && Enemy(t, o) && (o.pos - t.pos).magnitude < 75f && Arena.LOS(t.pos, o.pos)) seen.Add(o);
        if (seen.Count == 0) { t.ultLock = Mathf.Max(0, t.ultLock - dt * 2f); return; }
        t.ultLock += dt;
        if (t.isPlayer && (int)(t.ultLock * 8f) != (int)((t.ultLock - dt) * 8f)) Sfx.Play2D("lock", .35f);
        if (t.ultLock < 1.5f) return;
        t.ultLock = 0; t.ultCd = t.isPlayer ? 12f : 24f;
        var mw = Data.JuggMissile;
        foreach (var o in seen)
        {
            var p = new Proj
            {
                p = t.pos + M.Dir(t.tur) * 3f + new Vector2(Random.Range(-.8f, .8f), Random.Range(-.8f, .8f)),
                v = M.Dir(t.tur + Random.Range(-.6f, .6f)) * (mw.spd * .6f), life = mw.life, dmg = mw.dmg, r = mw.pr, owner = t, w = mw, col = mw.col, homeT = o, turn = mw.homing
            };
            p.vis = GetBall(Mats.Unlit(p.col), M.V3(p.p, 1.6f), p.col, p.r);
            projs.Add(p);
        }
        Fx.I.Burst(M.V3(t.pos, 2.5f), 24, mw.col, 12f, .6f, .5f);
        Fx.I.Flash(M.V3(t.pos, 3f), mw.col, 5f, 22f, .25f);
        Sfx.Play("scorpion", t.pos, 1f);
        if (t.isPlayer) Pop(t.pos, "ЗАХВАТ ВСЕХ: " + seen.Count, mw.col, true);
        else Msg("ДЖАГЕР ЗАХВАТИЛ " + seen.Count + " ЦЕЛЕЙ!", Data.TeamRed);
    }

    void UpdBombs(float dt)
    {
        for (int i = bombs.Count - 1; i >= 0; i--)
        {
            var bm = bombs[i]; bm.t -= dt;
            if (bm.vis != null) bm.vis.localScale = Vector3.one * (.8f + .3f * Mathf.Abs(Mathf.Sin(bm.t * (12f - bm.t * 2f))));
            if (bm.pull && bm.t > 0 && bm.owner != null)   // воронка: затягивает врагов к бомбе
            {
                foreach (var o in tanks)
                {
                    if (!o.alive || !Enemy(bm.owner, o) || !Movable(o) || o.NoCollide) continue;
                    Vector2 dv = bm.pos - o.pos; float d = dv.magnitude;
                    if (d > 14f || d < 2f) continue;
                    Shove(o, dv / d * 9f * dt);
                }
                if (Mathf.Repeat(bm.t, .3f) < dt) Fx.I.Ring3(M.V3(bm.pos), 14f * Mathf.Repeat(bm.t, 1f), .3f, new Color(1f, .4f, .2f));
                if (Random.value < .8f) { Vector3 off = Random.onUnitSphere * 10f; off.y = Mathf.Abs(off.y) * .2f; Fx.I.Spawn(M.V3(bm.pos, 1f) + off, -off * 1.6f, new Color(1f, .5f, .2f), .45f, .35f); }
            }
            if (bm.t > 0) continue;
            foreach (var o in tanks)
            {
                if (!o.alive || bm.owner == null || !Enemy(bm.owner, o)) continue;
                float d = (o.pos - bm.pos).magnitude - o.R;
                if (d > 16f) continue;
                Hurt(o, (bm.pull ? 1500f : 1300f) * (1f - Mathf.Clamp01(d / 16f) * .6f), bm.owner);
                Vector2 kb = o.pos - bm.pos; float km = kb.magnitude;
                if (km > .01f) { Shove(o, kb / km * 8f * (1f - Mathf.Clamp01(d / 13f))); }
            }
            Explosion(bm.pos, 12f, new Color(1f, .35f, .1f));
            if (bm.vis != null) Destroy(bm.vis.gameObject);
            bombs.RemoveAt(i);
        }
    }

    // использовать расходник (клавиши 1-4)
    // расходник: мгновенно заряжает овердрайв до 100%
    void UseCharge(Tank p)
    {
        if (p == null || !p.alive || ended || inv[9] <= 0) return;
        if (p.supLock > 0) { Pop(p.pos, "ЭМИ! расходники заблокированы", Gray); return; }
        if (invCd[9] > 0) { Pop(p.pos, "КД " + Mathf.CeilToInt(invCd[9]) + " с", Gray); return; }
        if (p.h == Data.JuggHull) { Pop(p.pos, "Джагеру недоступно", Gray); return; }
        if (p.sup >= 1f) { Pop(p.pos, "Овердрайв уже заряжен", Gray); return; }
        p.sup = 1f; inv[9]--; invCd[9] = ITEM_CD;
        Color c = Data.SuperChargeCol;
        Pop(p.pos, "ОВЕРДРАЙВ ЗАРЯЖЕН!", c, true);
        Fx.I.Ring3(M.V3(p.pos), 6f, .5f, c);
        Fx.I.Burst(M.V3(p.pos, 1.5f), 20, c, 12f, .6f, .4f);
        Sfx.Play2D("use", .75f, 1.5f);
    }

    public void UseItem(int k)
    {
        var p = player;
        if (p == null || !p.alive || ended || inv[k] <= 0) return;
        if (p.supLock > 0) { Pop(p.pos, "ЭМИ! расходники заблокированы", Gray); return; }
        if (invCd[k] > 0) { Pop(p.pos, "КД " + Mathf.CeilToInt(invCd[k]) + " с", Gray); return; }
        Color c = Data.PUCol[k];
        if (k == 0)
        {
            if (p.hp >= p.maxhp) { Pop(p.pos, "HP полное", Gray); return; }
            float add = p.h == Data.JuggHull ? Heal(p, .25f, 500f) : p.maxhp - p.hp;   // расходник — полная хилка (джагеру слабо)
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
        inv[k]--; invCd[k] = ITEM_CD;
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
        if (S.mode == GameMode.ELIM && !ended)
        {
            if (!roundEnding)
            {
                int ab = CountAlive(0), ar = CountAlive(1);
                if (ab == 0 || ar == 0)
                {
                    roundEnding = true; roundT = 3.5f;
                    if (ab > 0) { score[0]++; Msg("Раунд " + round + ": победа СИНИХ", Data.TeamBlue); }
                    else if (ar > 0) { score[1]++; Msg("Раунд " + round + ": победа КРАСНЫХ", Data.TeamRed); }
                    else Msg("Раунд " + round + ": ничья", Color.white);
                    Sfx.Play2D("flag", .8f);
                }
            }
            else
            {
                roundT -= dt;
                if (roundT <= 0)
                {
                    if (score[0] >= S.limit || score[1] >= S.limit) EndMatch();
                    else
                    {
                        round++; roundEnding = false;
                        foreach (var t in tanks) { Spawn(t); t.hp = t.maxhp; }
                        Msg("РАУНД " + round + "!", Color.white);
                    }
                }
            }
        }
        else if (S.mode == GameMode.SURV && !ended)
        {
            if (waveT > 0) { waveT -= dt; if (waveT <= 0) SpawnWave(); }
            else if (CountAlive(1) == 0)
            {
                if (wave >= S.limit) { survWin = true; EndMatch(); }
                else
                {
                    waveT = 6f; Msg("Волна " + wave + " отбита! Ремонт команды.", Data.TeamBlue);
                    foreach (var t in tanks) if (t.alive && t.team == 0) t.hp = Mathf.Min(t.maxhp, t.hp + t.maxhp * .4f);
                    for (int k = 0; k < 4; k++) inv[k] = Mathf.Min(99, inv[k] + 5);
                }
            }
        }
        if ((S.mode == GameMode.BOMB || S.mode == GameMode.PAYLOAD) && !ended) UpdAttackDefend(dt);
        if (S.mode == GameMode.FOOTBALL && !ended) UpdFootball(dt);
        if (S.mode == GameMode.KOTH && cps.Count > 0)
        {
            hillT -= dt;
            if (hillT <= 0)
            {
                hillT = 40f; hillIdx = (hillIdx + 1) % Arena.CpPts.Length;
                var h = cps[0]; h.pos = Arena.CpPts[hillIdx]; h.val = 0; h.owner = -1;
                h.disc.transform.position = new Vector3(h.pos.x, .04f, h.pos.y); h.pillar.transform.position = new Vector3(h.pos.x, 3f, h.pos.y);
                Msg("Холм переместился!", Color.white); Sfx.Play2D("flag", .6f);
            }
        }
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
        else if (S.mode == GameMode.CP || S.mode == GameMode.KOTH)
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
                p.disc.sharedMaterial = Mats.Unlit(M.Shade(col, .8f));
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

    // купол Титана гасит вражеские снаряды, прилетевшие снаружи
    bool DomeBlocks(Proj p)
    {
        if (p.owner == null) return false;
        foreach (var dm in tanks)
        {
            if (!dm.alive || dm.domeT <= 0 || !Enemy(dm, p.owner)) continue;
            if ((p.p - dm.pos).magnitude < DOME_R && (p.owner.pos - dm.pos).magnitude > DOME_R) return true;
        }
        return false;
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
            else if (t.firing && t.w.type == WType.Tesla && t.chainN > 0)
            {
                lr.enabled = true;
                var pts = new List<Vector3>();
                Vector2 pv = Muzzle(t);
                pts.Add(M.V3(pv, 1.4f));
                for (int ci = 0; ci < t.chainN; ci++)
                {
                    Vector2 e = t.chainPts[ci], dd = e - pv; float ll = Mathf.Max(.01f, dd.magnitude);
                    Vector2 nn = new Vector2(-dd.y, dd.x) / ll;
                    int sg = 7;
                    for (int j = 1; j <= sg; j++)
                    {
                        float k = j / (float)sg;
                        pts.Add(M.V3(pv + dd * k + nn * (j < sg ? Random.Range(-.7f, .7f) : 0f), 1.4f + Random.Range(-.15f, .15f)));
                    }
                    pv = e;
                }
                lr.positionCount = pts.Count;
                for (int j = 0; j < pts.Count; j++) lr.SetPosition(j, pts[j]);
                lr.startWidth = lr.endWidth = .2f;
                lr.sharedMaterial = Mats.Unlit(Color.Lerp(t.w.col, Color.white, .5f));
            }
            else if (t.laserOn && t.w.type == WType.Laser)
            {
                lr.enabled = true;
                lr.positionCount = 2;
                lr.startWidth = lr.endWidth = .1f + t.charge * .22f + Random.value * .04f;
                lr.sharedMaterial = Mats.Unlit(Color.Lerp(t.w.col, Color.white, t.charge * .55f));
                lr.SetPosition(0, M.V3(Muzzle(t), 1.4f + t.lift)); lr.SetPosition(1, M.V3(t.laserEnd, 1.4f));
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
        if (selfTest) return;
        if (state == GState.Lobby)
        {
            Vector3 hp = hangar.position;
            float cd = preview != null ? 1.2f + .5f * Data.Hull(S.hk).scale : 1.6f;
            cam.transform.position = hp + new Vector3(9.5f, 5f, -12.5f) * cd;
            cam.transform.LookAt(hp + new Vector3(0, 1.1f, 0));
            return;
        }
        if (player == null) return;
        float dt = Time.deltaTime;
        Vector2 fp = player.pos;
        if (!player.alive && player.killer != null && player.killer.alive) fp = player.killer.pos;
        Vector3 tgt = M.V3(fp, 1.4f + (player.alive ? player.lift * .8f : 0f));
        Quaternion rot = Quaternion.Euler(camPitch, camYaw * Mathf.Rad2Deg, 0);
        float sk = (player.alive && player.w.type == WType.Shaft) ? player.charge : 0f;
        Vector3 want = tgt + rot * new Vector3(0, 0, -Mathf.Lerp(camDist, 5.5f, sk));
        float tw = player.alive && player.lift > 3f ? float.PositiveInfinity : Arena.RayWall(fp, new Vector2(want.x, want.z), .8f);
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
