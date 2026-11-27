using UnityEngine;

public class ModelParts
{
    public Transform root, hullT, turT, gun;
    public Transform shield, dd, spd, inv;
    public Renderer tip;
    public Transform[] treads;
    public Transform wingL, wingR, blade;
    public float len;
}

public class Tank
{
    public string name;
    public bool isPlayer;
    public int team = -1;
    public Color color;
    public WeaponDef w;
    public HullDef h;

    public Vector2 pos, vel;
    public float hull, tur, spd, trk;
    public float hp, maxhp;
    public bool alive;
    public float respT;
    public int kills, deaths;

    public float cd, charge, rc, spin, recoil, tickT;
    public int alt;
    public int shots, lvl, skin, drone, aug, augCnt;
    public float medChargeReady;
    public float overdriveT;
    public System.Collections.Generic.HashSet<string> prot;
    public Transform droneTr; public float droneT;
    float pSpd, pHull, pitch, roll, spinAng;
    public float ultCd, ultLock, nadeT, altCd; public bool inAlt;
    public Vector2[] chainPts = new Vector2[8]; public int chainN;
    public float sup, over, fxOD, fxRage, stun, fxImm, fxPierce, domeT, supLock;
    public float fxDD, fxArmor, fxSpeed, fxSlow, fxBurn, fxInv;
    public Tank burnOwner, lastAtk, killer, beamT;
    public float lastAtkT = -99f;
    public bool firing;

    public float inF, inT, inAim;
    public bool inFire;
    public Bot ai;

    public float acc, accT = .35f;
    public Vector2 accPos;
    public float hitFlash;
    public Tank lockT;
    public float lockTime;
    public int ammo;
    public float cdMax, freeze, iceT, iceCd;
    public int streak;
    public Vector2 hitFrom;
    public float hitT = -99f;

    // новые корпуса и режимы
    public float lift, jumpT, jumpDur, ramT, ramCd, flyT, stealthT, zapCd, lockGrace, shred, shredT;
    public Vector2 jumpFrom, jumpTo, laserEnd;
    public bool zombie, vip, isDemon, laserOn;
    public int place;
    public System.Collections.Generic.List<Tank> locks = new System.Collections.Generic.List<Tank>();
    public bool Airborne { get { return flyT > 0 || jumpT > 0 || isDemon; } }
    public bool NoCollide { get { return flyT > 0 || jumpT > 0; } }
    public bool Hover { get { return h.id == "griffin"; } }

    public ModelParts m;
    public LineRenderer lr;
    public Transform ring;
    public float R { get { return h.r * Mathf.Lerp(1f, h.scale, .6f); } }

    public Tank(string name, WeaponDef w, HullDef h, bool isPlayer, Color col, int team)
    {
        this.name = name; this.w = w; this.h = h; this.isPlayer = isPlayer; this.color = col; this.team = team;
        hp = maxhp = h.hp;
    }

    public void Build(Transform parent)
    {
        m = h.id == "demon" ? BuildDemon(color, parent) : BuildModel(h, w, color, parent, skin);
        var g = new GameObject("beam");
        g.transform.SetParent(m.root.parent, false);
        lr = g.AddComponent<LineRenderer>();
        lr.positionCount = 2;
        lr.startWidth = lr.endWidth = .15f;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.enabled = false;
        lr.sharedMaterial = Mats.Unlit(w.col);
        ring = Mats.Prim(PrimitiveType.Cylinder, m.root.parent, Vector3.zero, new Vector3(R * 3.1f, .02f, R * 3.1f), Mats.Unlit(Color.white), false);
        ring.gameObject.SetActive(false);
        if (drone > 0)
        {
            var dc = Data.DroneCols[drone];
            droneTr = new GameObject("drone").transform;
            droneTr.SetParent(m.root.parent, false);
            Mats.Prim(PrimitiveType.Sphere, droneTr, Vector3.zero, Vector3.one * .5f, Mats.Unlit(dc), false);
            Mats.Prim(PrimitiveType.Cube, droneTr, new Vector3(-.42f, 0, 0), new Vector3(.5f, .05f, .26f), Mats.Metal(new Color(.15f, .16f, .2f)), false);
            Mats.Prim(PrimitiveType.Cube, droneTr, new Vector3(.42f, 0, 0), new Vector3(.5f, .05f, .26f), Mats.Metal(new Color(.15f, .16f, .2f)), false);
            Mats.Prim(PrimitiveType.Cylinder, droneTr, new Vector3(0, -.3f, 0), new Vector3(.12f, .12f, .12f), Mats.Unlit(dc), false);
        }
    }

    // свой/союзник = зелёный, враг = красный (игрок без кольца)
    public void SetRing(Color c, bool show)
    {
        if (ring == null) return;
        ring.GetComponent<Renderer>().sharedMaterial = Mats.Unlit(c);
        ringOn = show;
    }
    bool ringOn;

    public void Destroy()
    {
        if (m != null && m.root != null) Object.Destroy(m.root.gameObject);
        if (lr != null) Object.Destroy(lr.gameObject);
        if (ring != null) Object.Destroy(ring.gameObject);
        if (droneTr != null) Object.Destroy(droneTr.gameObject);
    }

    static Transform MakeAura(Transform parent, Color c, float radius, float y, int count, float size)
    {
        var root = new GameObject("aura").transform;
        root.SetParent(parent, false);
        Material mat = Mats.Unlit(c);
        for (int i = 0; i < count; i++)
        {
            float a = i * M.TAU / count;
            Mats.Prim(PrimitiveType.Cube, root, new Vector3(Mathf.Sin(a) * radius, y, Mathf.Cos(a) * radius), Vector3.one * size, mat, false);
        }
        root.gameObject.SetActive(false);
        return root;
    }

    static Transform P(PrimitiveType t, Transform par, Vector3 pos, Vector3 sc, Material mt, Vector3 rot, bool sh = true)
    {
        var tr = Mats.Prim(t, par, pos, sc, mt, sh);
        tr.localRotation = Quaternion.Euler(rot);
        return tr;
    }

    // уникальный силуэт каждого корпуса
    static void HullDetails(HullDef h, Transform hull, Material mc, Material light, Material dk2, Material dark, Material steel)
    {
        float L = h.len, W = h.wid;
        switch (h.id)
        {
            case "hornet":   // острый клин и стабилизаторы
                P(PrimitiveType.Cube, hull, new Vector3(0, .84f, L * .5f), new Vector3(W - .8f, .1f, .95f), light, new Vector3(-20, 0, 0));
                P(PrimitiveType.Cube, hull, new Vector3(-W * .42f, 1.05f, -L * .36f), new Vector3(.07f, .42f, .8f), light, new Vector3(0, 0, -14));
                P(PrimitiveType.Cube, hull, new Vector3(W * .42f, 1.05f, -L * .36f), new Vector3(.07f, .42f, .8f), light, new Vector3(0, 0, 14));
                P(PrimitiveType.Cube, hull, new Vector3(0, 1.2f, -L * .1f), new Vector3(.25f, .1f, L * .5f), dk2, Vector3.zero);
                break;
            case "hunter":   // скошенный лоб и кормовой блок
                P(PrimitiveType.Cube, hull, new Vector3(0, .95f, L * .45f), new Vector3(W - 1f, .3f, .55f), dk2, new Vector3(-32, 0, 0));
                P(PrimitiveType.Cube, hull, new Vector3(0, .98f, -L * .43f), new Vector3(W - 1.3f, .4f, .42f), dk2, Vector3.zero);
                P(PrimitiveType.Cube, hull, new Vector3(-W * .38f, 1.1f, 0), new Vector3(.1f, .16f, L * .4f), steel, Vector3.zero);
                P(PrimitiveType.Cube, hull, new Vector3(W * .38f, 1.1f, 0), new Vector3(.1f, .16f, L * .4f), steel, Vector3.zero);
                break;
            case "viking":   // угловатая броня
                P(PrimitiveType.Cube, hull, new Vector3(-(W / 2 - .02f), .98f, 0), new Vector3(.14f, .55f, L * .62f), light, new Vector3(0, 0, -8));
                P(PrimitiveType.Cube, hull, new Vector3(W / 2 - .02f, .98f, 0), new Vector3(.14f, .55f, L * .62f), light, new Vector3(0, 0, 8));
                P(PrimitiveType.Cube, hull, new Vector3(0, .55f, L * .52f), new Vector3(W - .5f, .36f, .28f), dark, new Vector3(-12, 0, 0));
                P(PrimitiveType.Cube, hull, new Vector3(0, 1.26f, -L * .05f), new Vector3(W - 1.5f, .1f, L * .5f), dk2, Vector3.zero);
                break;
            case "wasp":     // крошечный клин со спойлером
                P(PrimitiveType.Cube, hull, new Vector3(0, .8f, L * .5f), new Vector3(W - .7f, .08f, .9f), light, new Vector3(-24, 0, 0));
                P(PrimitiveType.Cube, hull, new Vector3(0, 1.18f, -L * .44f), new Vector3(W - .6f, .06f, .5f), dk2, Vector3.zero);
                P(PrimitiveType.Cube, hull, new Vector3(-W * .3f, 1.05f, -L * .44f), new Vector3(.06f, .3f, .1f), steel, Vector3.zero);
                P(PrimitiveType.Cube, hull, new Vector3(W * .3f, 1.05f, -L * .44f), new Vector3(.06f, .3f, .1f), steel, Vector3.zero);
                break;
            case "dictator": // длинный командный корпус
                P(PrimitiveType.Cube, hull, new Vector3(0, .96f, L * .46f), new Vector3(W - .8f, .34f, .5f), dk2, new Vector3(-26, 0, 0));
                P(PrimitiveType.Cube, hull, new Vector3(0, 1.28f, -L * .1f), new Vector3(W - 1.4f, .14f, L * .55f), light, Vector3.zero);
                P(PrimitiveType.Cube, hull, new Vector3(-(W / 2 + .03f), .9f, 0), new Vector3(.12f, .4f, L * .7f), dark, Vector3.zero);
                P(PrimitiveType.Cube, hull, new Vector3(W / 2 + .03f, .9f, 0), new Vector3(.12f, .4f, L * .7f), dark, Vector3.zero);
                P(PrimitiveType.Cylinder, hull, new Vector3(0, 1.45f, -L * .32f), new Vector3(.08f, .5f, .08f), steel, Vector3.zero);
                break;
            case "titan":    // бронированная громадина
                P(PrimitiveType.Cube, hull, new Vector3(0, .9f, L * .52f), new Vector3(W - .3f, .8f, .45f), dk2, new Vector3(-14, 0, 0));
                P(PrimitiveType.Cube, hull, new Vector3(-(W / 2 + .1f), .78f, 0), new Vector3(.28f, .82f, L * .95f), dark, Vector3.zero);
                P(PrimitiveType.Cube, hull, new Vector3(W / 2 + .1f, .78f, 0), new Vector3(.28f, .82f, L * .95f), dark, Vector3.zero);
                P(PrimitiveType.Cube, hull, new Vector3(0, 1.3f, -L * .15f), new Vector3(W - .9f, .24f, L * .58f), light, Vector3.zero);
                P(PrimitiveType.Cube, hull, new Vector3(-W * .3f, 1.5f, L * .1f), new Vector3(.4f, .2f, .4f), steel, Vector3.zero);
                P(PrimitiveType.Cube, hull, new Vector3(W * .3f, 1.5f, L * .1f), new Vector3(.4f, .2f, .4f), steel, Vector3.zero);
                break;
            case "hopper":   // пружинные опоры и короткий клин
                P(PrimitiveType.Cube, hull, new Vector3(0, .82f, L * .48f), new Vector3(W - .8f, .08f, .8f), light, new Vector3(-22, 0, 0));
                for (int s = -1; s <= 1; s += 2)
                {
                    P(PrimitiveType.Cylinder, hull, new Vector3(s * W * .36f, 1.1f, -L * .25f), new Vector3(.28f, .3f, .28f), steel, Vector3.zero);
                    P(PrimitiveType.Cylinder, hull, new Vector3(s * W * .36f, 1.32f, -L * .25f), new Vector3(.36f, .04f, .36f), Mats.Unlit(h.supCol), Vector3.zero, false);
                }
                P(PrimitiveType.Cube, hull, new Vector3(0, 1.2f, -L * .44f), new Vector3(W - .5f, .06f, .4f), dk2, new Vector3(10, 0, 0));
                break;
            case "griffin":  // летающий: крылья и сопла
                for (int s = -1; s <= 1; s += 2)
                {
                    P(PrimitiveType.Cube, hull, new Vector3(s * (W * .5f + .5f), .95f, -L * .05f), new Vector3(1.1f, .08f, L * .55f), light, new Vector3(0, 0, s * -8));
                    P(PrimitiveType.Cylinder, hull, new Vector3(s * W * .3f, .9f, -L * .48f), new Vector3(.4f, .3f, .4f), steel, new Vector3(90, 0, 0));
                    P(PrimitiveType.Cylinder, hull, new Vector3(s * W * .3f, .9f, -L * .55f), new Vector3(.3f, .04f, .3f), Mats.Unlit(h.supCol), new Vector3(90, 0, 0), false);
                }
                P(PrimitiveType.Cube, hull, new Vector3(0, .86f, L * .5f), new Vector3(W - .9f, .1f, .9f), light, new Vector3(-18, 0, 0));
                break;
            case "ares":     // энергоядро на корме
                P(PrimitiveType.Cube, hull, new Vector3(0, .95f, L * .46f), new Vector3(W - .9f, .3f, .5f), dk2, new Vector3(-28, 0, 0));
                P(PrimitiveType.Sphere, hull, new Vector3(0, 1.3f, -L * .3f), new Vector3(.8f, .5f, .8f), Mats.Unlit(h.supCol), Vector3.zero, false);
                for (int s = -1; s <= 1; s += 2) P(PrimitiveType.Cube, hull, new Vector3(s * W * .4f, 1.05f, -L * .1f), new Vector3(.12f, .25f, L * .5f), steel, Vector3.zero);
                break;
            case "paladin":  // щитовые плиты по бортам
                for (int s = -1; s <= 1; s += 2)
                {
                    P(PrimitiveType.Cube, hull, new Vector3(s * (W / 2 + .08f), .9f, L * .05f), new Vector3(.16f, .7f, L * .75f), light, new Vector3(0, 0, s * 10));
                    P(PrimitiveType.Cube, hull, new Vector3(s * (W / 2 + .14f), 1.1f, L * .05f), new Vector3(.05f, .08f, L * .6f), Mats.Unlit(h.supCol), Vector3.zero, false);
                }
                P(PrimitiveType.Cube, hull, new Vector3(0, 1.0f, L * .5f), new Vector3(W - .4f, .5f, .3f), dk2, new Vector3(-20, 0, 0));
                break;
            case "crusher":  // таранный отвал спереди
                P(PrimitiveType.Cube, hull, new Vector3(0, .7f, L * .58f), new Vector3(W + .4f, .9f, .4f), steel, new Vector3(-24, 0, 0));
                for (int k = -2; k <= 2; k++) P(PrimitiveType.Cube, hull, new Vector3(k * W * .2f, .72f, L * .66f), new Vector3(.2f, .2f, .5f), Mats.Metal(M.Shade(h.supCol, .8f)), new Vector3(0, 45, 0));
                P(PrimitiveType.Cube, hull, new Vector3(0, 1.3f, -L * .15f), new Vector3(W - 1f, .22f, L * .5f), light, Vector3.zero);
                break;
            default:         // мамонт: тяжёлая крепость
                P(PrimitiveType.Cube, hull, new Vector3(0, .95f, L * .5f), new Vector3(W - .4f, .72f, .38f), dk2, new Vector3(-16, 0, 0));
                P(PrimitiveType.Cube, hull, new Vector3(-(W / 2 + .06f), .72f, 0), new Vector3(.22f, .72f, L * .92f), dark, Vector3.zero);
                P(PrimitiveType.Cube, hull, new Vector3(W / 2 + .06f, .72f, 0), new Vector3(.22f, .72f, L * .92f), dark, Vector3.zero);
                P(PrimitiveType.Cube, hull, new Vector3(0, 1.28f, -L * .16f), new Vector3(W - 1.1f, .2f, L * .5f), light, Vector3.zero);
                P(PrimitiveType.Cylinder, hull, new Vector3(-W * .22f, 1.46f, -L * .22f), new Vector3(.34f, .06f, .34f), steel, Vector3.zero);
                break;
        }
    }

    // приметы каждого орудия
    static void GunDetails(WeaponDef w, Transform gun, Transform tur, float d, float bw, float bl, Material dark, Material steel)
    {
        float z0 = .3f;
        Material glow = Mats.Unlit(w.col), gm = Mats.Metal(M.Shade(w.col, .55f));
        switch (w.id)
        {
            case "tesla":
                for (int i = 0; i < 3; i++)
                    P(PrimitiveType.Cylinder, gun, new Vector3(0, 0, z0 + bl * (.25f + i * .22f)), new Vector3(bw * (2.6f - i * .4f), .05f, bw * (2.6f - i * .4f)), glow, new Vector3(90, 0, 0), false);
                Mats.Prim(PrimitiveType.Sphere, gun, new Vector3(0, 0, z0 + bl + .1f), Vector3.one * bw * 1.5f, glow, false);
                Mats.Prim(PrimitiveType.Cube, tur, new Vector3(0, d * .36f, -.35f), new Vector3(.6f, .3f, .6f), gm);
                break;
            case "gauss":
                Mats.Prim(PrimitiveType.Cube, gun, new Vector3(0, 0, z0 + bl * .3f), new Vector3(bw * 2f, bw * 2f, bl * .5f), steel);
                for (int i = 0; i < 2; i++)
                    Mats.Prim(PrimitiveType.Cube, gun, new Vector3(0, 0, z0 + bl * (.65f + i * .2f)), new Vector3(bw * 1.7f, bw * 1.7f, .1f), glow, false);
                P(PrimitiveType.Cylinder, gun, new Vector3(0, bw * 1.5f, z0 + bl * .4f), new Vector3(.16f, .4f, .16f), steel, new Vector3(90, 0, 0));
                break;
            case "sledge":
                Mats.Prim(PrimitiveType.Cube, gun, new Vector3(0, 0, z0 + bl), new Vector3(bw * 4.6f, bw * 3.4f, 1f), steel);
                Mats.Prim(PrimitiveType.Cube, gun, new Vector3(-bw * 2.4f, 0, z0 + bl), new Vector3(.18f, bw * 2.4f, .7f), glow, false);
                Mats.Prim(PrimitiveType.Cube, gun, new Vector3(bw * 2.4f, 0, z0 + bl), new Vector3(.18f, bw * 2.4f, .7f), glow, false);
                break;
            case "smoky":
                Mats.Prim(PrimitiveType.Cube, gun, new Vector3(0, 0, z0 + bl), new Vector3(bw * 1.55f, bw * 1.55f, .22f), steel);
                break;
            case "twins":
                Mats.Prim(PrimitiveType.Cube, gun, new Vector3(0, 0, z0 + bl * .2f), new Vector3(bw * 3.6f, bw * .7f, .28f), steel);
                break;
            case "vulcan":
                P(PrimitiveType.Cylinder, gun, new Vector3(0, 0, z0 + .1f), new Vector3(bw * 3.3f, .09f, bw * 3.3f), steel, new Vector3(90, 0, 0));
                P(PrimitiveType.Cylinder, gun, new Vector3(0, 0, z0 + bl * .9f), new Vector3(bw * 3.3f, .06f, bw * 3.3f), steel, new Vector3(90, 0, 0));
                break;
            case "fire":
                P(PrimitiveType.Cylinder, tur, new Vector3(0, d * .34f, -.5f), new Vector3(.5f, .4f, .5f), Mats.Metal(new Color(.55f, .18f, .08f)), new Vector3(90, 0, 0));
                P(PrimitiveType.Cylinder, tur, new Vector3(.45f, d * .3f, -.45f), new Vector3(.32f, .34f, .32f), Mats.Metal(new Color(.55f, .18f, .08f)), new Vector3(90, 0, 0));
                break;
            case "freeze":
                P(PrimitiveType.Cylinder, tur, new Vector3(-.3f, d * .34f, -.5f), new Vector3(.36f, .4f, .36f), Mats.Metal(new Color(.55f, .8f, .95f)), new Vector3(90, 0, 0));
                P(PrimitiveType.Cylinder, tur, new Vector3(.3f, d * .34f, -.5f), new Vector3(.36f, .4f, .36f), Mats.Metal(new Color(.55f, .8f, .95f)), new Vector3(90, 0, 0));
                break;
            case "isida":
                Mats.Prim(PrimitiveType.Sphere, gun, new Vector3(0, 0, z0 + bl * .55f), Vector3.one * bw * 1.7f, glow, false);
                P(PrimitiveType.Cylinder, gun, new Vector3(0, 0, z0 + bl * .2f), new Vector3(bw * 1.6f, .1f, bw * 1.6f), steel, new Vector3(90, 0, 0));
                break;
            case "thunder":
                for (int i = 0; i < 2; i++)
                    P(PrimitiveType.Cylinder, gun, new Vector3(0, 0, z0 + bl * (.75f + i * .2f)), new Vector3(bw * 1.7f, .07f, bw * 1.7f), steel, new Vector3(90, 0, 0));
                Mats.Prim(PrimitiveType.Cube, gun, new Vector3(0, -bw * .9f, z0 + bl * .3f), new Vector3(bw * 1.2f, bw * .8f, bl * .5f), steel);
                break;
            case "ricochet":
                for (int i = 0; i < 3; i++)
                    P(PrimitiveType.Cylinder, gun, new Vector3(0, 0, z0 + bl * (.3f + i * .25f)), new Vector3(bw * 4.4f, .05f, bw * 4.4f), glow, new Vector3(90, 0, 0), false);
                break;
            case "rail":
                for (int i = 0; i < 3; i++)
                    Mats.Prim(PrimitiveType.Cube, gun, new Vector3(0, 0, z0 + bl * (.28f + i * .24f)), new Vector3(bw * 2.3f, bw * 2.3f, .1f), glow, false);
                Mats.Prim(PrimitiveType.Cube, tur, new Vector3(0, d * .38f, .1f), new Vector3(.5f, .22f, .9f), gm);
                break;
            case "shaft":
                P(PrimitiveType.Cylinder, gun, new Vector3(0, bw * 1.1f, z0 + bl * .45f), new Vector3(.17f, .5f, .17f), steel, new Vector3(90, 0, 0));
                Mats.Prim(PrimitiveType.Sphere, gun, new Vector3(0, bw * 1.1f, z0 + bl * .45f + .5f), Vector3.one * .2f, glow, false);
                Mats.Prim(PrimitiveType.Cube, gun, new Vector3(0, -bw * .8f, z0 + bl * .2f), new Vector3(bw * 1.4f, bw * .8f, bl * .35f), steel);
                break;
            case "hammer":
                Mats.Prim(PrimitiveType.Cube, gun, new Vector3(0, 0, z0 + bl * .32f), new Vector3(bw * 1.9f, bw * 1.9f, bl * .5f), steel);
                Mats.Prim(PrimitiveType.Cube, tur, new Vector3(-.5f, d * .28f, -.3f), new Vector3(.34f, .3f, .5f), gm);
                P(PrimitiveType.Cylinder, tur, new Vector3(.45f, d * .3f, -.3f), new Vector3(.5f, .22f, .5f), gm, new Vector3(0, 0, 90));
                break;
            case "tsunami":
                Mats.Prim(PrimitiveType.Cube, gun, new Vector3(-bw * 2.6f, 0, z0 + bl * .5f), new Vector3(.07f, bw * 1.6f, bl * .6f), glow, false);
                Mats.Prim(PrimitiveType.Cube, gun, new Vector3(bw * 2.6f, 0, z0 + bl * .5f), new Vector3(.07f, bw * 1.6f, bl * .6f), glow, false);
                break;
            case "striker":
                for (int s = -1; s <= 1; s += 2)
                {
                    Mats.Prim(PrimitiveType.Cube, tur, new Vector3(s * d * .58f, d * .16f, .2f), new Vector3(.45f, .36f, .95f), gm);
                    for (int k = 0; k < 2; k++) Mats.Prim(PrimitiveType.Cube, tur, new Vector3(s * d * .58f + (k - .5f) * .2f, d * .16f, .7f), new Vector3(.14f, .14f, .06f), glow, false);
                }
                break;
            case "saw":
                {
                    var bl2 = new GameObject("Blade").transform; bl2.SetParent(gun, false); bl2.localPosition = new Vector3(0, 0, z0 + bl + .55f);
                    Mats.Prim(PrimitiveType.Cylinder, bl2, Vector3.zero, new Vector3(1.9f, .04f, 1.9f), steel);
                    Mats.Prim(PrimitiveType.Cylinder, bl2, Vector3.zero, new Vector3(1.5f, .05f, 1.5f), glow, false);
                    for (int k = 0; k < 10; k++)
                    {
                        float a = k * 36f * Mathf.Deg2Rad;
                        P(PrimitiveType.Cube, bl2, new Vector3(Mathf.Sin(a) * .98f, 0, Mathf.Cos(a) * .98f), new Vector3(.18f, .05f, .14f), steel, new Vector3(0, k * 36f + 30f, 0));
                    }
                    Mats.Prim(PrimitiveType.Cube, tur, new Vector3(0, d * .3f, -.4f), new Vector3(.7f, .35f, .6f), gm);
                }
                break;
            case "miner":
                Mats.Prim(PrimitiveType.Cube, tur, new Vector3(0, d * .3f, -.45f), new Vector3(1.1f, .4f, .8f), gm);
                for (int k = 0; k < 3; k++) P(PrimitiveType.Cylinder, tur, new Vector3((k - 1) * .36f, d * .3f + .26f + k * .02f, -.45f), new Vector3(.3f, .05f, .3f), glow, Vector3.zero, false);
                break;
            case "harpoon":
                Mats.Prim(PrimitiveType.Cube, gun, new Vector3(0, 0, z0 + bl + .2f), new Vector3(bw * 2.6f, bw * .5f, .4f), steel);
                P(PrimitiveType.Cylinder, tur, new Vector3(0, d * .3f, -.45f), new Vector3(.55f, .18f, .55f), gm, new Vector3(0, 0, 90));
                break;
            case "plasma":
                for (int i = 0; i < 3; i++)
                    P(PrimitiveType.Cylinder, gun, new Vector3(0, 0, z0 + bl * (.2f + i * .25f)), new Vector3(bw * 1.9f, .06f, bw * 1.9f), glow, new Vector3(90, 0, 0), false);
                Mats.Prim(PrimitiveType.Sphere, tur, new Vector3(0, d * .34f, -.4f), Vector3.one * .55f, glow, false);
                break;
            case "laser":
                Mats.Prim(PrimitiveType.Cube, gun, new Vector3(0, 0, z0 + bl * .35f), new Vector3(bw * 2.6f, bw * 2.6f, bl * .45f), steel);
                Mats.Prim(PrimitiveType.Cube, gun, new Vector3(0, bw * 1.4f, z0 + bl * .35f), new Vector3(bw * .6f, .05f, bl * .4f), glow, false);
                break;
            case "swarm":
                Mats.Prim(PrimitiveType.Cube, tur, new Vector3(0, d * .32f, -.25f), new Vector3(1.1f, .35f, .9f), gm);
                for (int k = 0; k < 3; k++) Mats.Prim(PrimitiveType.Cube, tur, new Vector3((k - 1) * .32f, d * .32f + .2f, -.25f), new Vector3(.22f, .08f, .22f), glow, false);
                break;
            case "scorpion":
                for (int s = -1; s <= 1; s += 2)
                {
                    Mats.Prim(PrimitiveType.Cube, tur, new Vector3(s * d * .6f, d * .22f, .1f), new Vector3(.55f, .5f, 1.15f), gm);
                    for (int k = 0; k < 3; k++) Mats.Prim(PrimitiveType.Cube, tur, new Vector3(s * d * .6f + (k - 1f) * .17f, d * .22f, .7f), new Vector3(.12f, .12f, .06f), glow, false);
                }
                break;
        }
    }

    public static ModelParts BuildModel(HullDef h, WeaponDef w, Color col, Transform parent, int skin = 0)
    {
        var m = new ModelParts();
        m.len = h.len;
        m.root = new GameObject("Tank").transform;
        m.root.SetParent(parent, false);
        m.hullT = new GameObject("Hull").transform;
        m.hullT.SetParent(m.root, false);

        Material mc = Mats.Metal(col), dark = Mats.Lit(new Color(.13f, .14f, .17f));
        Material light = Mats.Metal(M.Shade(col, 1.3f)), dk2 = Mats.Metal(M.Shade(col, .7f));
        Material tread = Mats.Lit(new Color(.32f, .34f, .38f));
        float L = h.len, W = h.wid;
        if (skin == 3) { mc = Mats.Metal(new Color(.11f, .12f, .14f)); light = Mats.Metal(new Color(.2f, .21f, .24f)); dk2 = Mats.Metal(new Color(.07f, .07f, .09f)); }
        else if (skin == 4) { var gc = new Color(1f, .78f, .22f); mc = Mats.Metal(gc); light = Mats.Metal(M.Shade(gc, 1.15f)); dk2 = Mats.Metal(M.Shade(gc, .7f)); }

        Mats.Prim(PrimitiveType.Cube, m.hullT, new Vector3(-(W / 2 - .3f), .38f, 0), new Vector3(.62f, .76f, L), dark);
        Mats.Prim(PrimitiveType.Cube, m.hullT, new Vector3(W / 2 - .3f, .38f, 0), new Vector3(.62f, .76f, L), dark);
        Mats.Prim(PrimitiveType.Cube, m.hullT, new Vector3(0, .85f, 0), new Vector3(W - .9f, .55f, L * .92f), mc);
        Mats.Prim(PrimitiveType.Cube, m.hullT, new Vector3(0, 1.08f, L * .3f), new Vector3(W - 1.2f, .25f, L * .32f), light);
        Mats.Prim(PrimitiveType.Cube, m.hullT, new Vector3(0, 1.08f, -L * .3f), new Vector3(W - 1.5f, .25f, L * .26f), dk2);

        int nt = h.id == "griffin" ? 0 : 7;
        m.treads = new Transform[nt * 2];
        if (h.id == "griffin")
            for (int s = -1; s <= 1; s += 2)
                for (int k = -1; k <= 1; k += 2)
                    Mats.Prim(PrimitiveType.Cylinder, m.hullT, new Vector3(s * (W / 2 - .3f), .02f, k * L * .3f), new Vector3(.8f, .03f, .8f), Mats.Unlit(new Color(.6f, .95f, 1f)), false);
        for (int s = 0; s < 2; s++)
            for (int i = 0; i < nt; i++)
                m.treads[s * nt + i] = Mats.Prim(PrimitiveType.Cube, m.hullT,
                    new Vector3((s == 0 ? -1 : 1) * (W / 2 - .3f), .78f, 0), new Vector3(.68f, .07f, .22f), tread, false);

        // фары, стопы, выхлоп, антенна, боковые экраны
        Material lamp = Mats.Unlit(new Color(1f, .95f, .7f)), tail = Mats.Unlit(new Color(1f, .15f, .1f)), steel = Mats.Metal(new Color(.2f, .22f, .26f));
        Mats.Prim(PrimitiveType.Cube, m.hullT, new Vector3(-W * .26f, .98f, L * .47f), new Vector3(.3f, .16f, .1f), lamp, false);
        Mats.Prim(PrimitiveType.Cube, m.hullT, new Vector3(W * .26f, .98f, L * .47f), new Vector3(.3f, .16f, .1f), lamp, false);
        Mats.Prim(PrimitiveType.Cube, m.hullT, new Vector3(-W * .26f, .98f, -L * .47f), new Vector3(.26f, .14f, .1f), tail, false);
        Mats.Prim(PrimitiveType.Cube, m.hullT, new Vector3(W * .26f, .98f, -L * .47f), new Vector3(.26f, .14f, .1f), tail, false);
        Mats.Prim(PrimitiveType.Cylinder, m.hullT, new Vector3(-W * .2f, 1.12f, -L * .42f), new Vector3(.17f, .16f, .17f), steel);
        Mats.Prim(PrimitiveType.Cylinder, m.hullT, new Vector3(W * .2f, 1.12f, -L * .42f), new Vector3(.17f, .16f, .17f), steel);
        Mats.Prim(PrimitiveType.Cylinder, m.hullT, new Vector3(W * .3f, 1.75f, -L * .3f), new Vector3(.04f, .7f, .04f), steel, false);
        Mats.Prim(PrimitiveType.Cube, m.hullT, new Vector3(-(W / 2 - .05f), .62f, 0), new Vector3(.07f, .42f, L * .8f), steel);
        Mats.Prim(PrimitiveType.Cube, m.hullT, new Vector3(W / 2 - .05f, .62f, 0), new Vector3(.07f, .42f, L * .8f), steel);

        HullDetails(h, m.hullT, mc, light, dk2, dark, steel);
        if (skin == 1)
        {
            var rng = new System.Random(h.id.Length * 31 + 7);
            Material c1 = Mats.Lit(M.Shade(col, .55f)), c2 = Mats.Lit(new Color(.22f, .27f, .13f));
            for (int i = 0; i < 9; i++)
                Mats.Prim(PrimitiveType.Cube, m.hullT, new Vector3((float)(rng.NextDouble() - .5) * (W - 1.4f), 1.135f, (float)(rng.NextDouble() - .5) * L * .8f),
                    new Vector3(.35f + (float)rng.NextDouble() * .5f, .03f, .3f + (float)rng.NextDouble() * .5f), i % 2 == 0 ? c1 : c2, false);
        }
        else if (skin == 2 || skin == 3)
        {
            Material gl = Mats.Unlit(skin == 3 ? Color.Lerp(col, Color.white, .25f) : col);
            Mats.Prim(PrimitiveType.Cube, m.hullT, new Vector3(-(W / 2 - .55f), 1.14f, 0), new Vector3(.07f, .04f, L * .85f), gl, false);
            Mats.Prim(PrimitiveType.Cube, m.hullT, new Vector3(W / 2 - .55f, 1.14f, 0), new Vector3(.07f, .04f, L * .85f), gl, false);
        }

        m.turT = new GameObject("Turret").transform;
        m.turT.SetParent(m.root, false);
        m.turT.localPosition = new Vector3(0, 1.4f, 0);
        float d = W * .62f;
        Mats.Prim(PrimitiveType.Sphere, m.turT, Vector3.zero, new Vector3(d, d * .62f, d), light);
        Mats.Prim(PrimitiveType.Cylinder, m.turT, new Vector3(0, d * .3f, -.35f), new Vector3(.5f, .07f, .5f), steel);
        m.gun = new GameObject("Gun").transform;
        m.gun.SetParent(m.turT, false);
        if (skin == 2 || skin == 3)
            Mats.Prim(PrimitiveType.Cylinder, m.turT, new Vector3(0, d * .07f, 0), new Vector3(d * 1.02f, .03f, d * 1.02f), Mats.Unlit(skin == 3 ? Color.Lerp(col, Color.white, .25f) : col), false);

        float bw = w.bW, bl = w.bLen;
        if (w.barrels == 2)
        {
            Mats.Prim(PrimitiveType.Cube, m.gun, new Vector3(-bw * 1.5f, 0, .3f + bl / 2), new Vector3(bw, bw, bl), dark);
            Mats.Prim(PrimitiveType.Cube, m.gun, new Vector3(bw * 1.5f, 0, .3f + bl / 2), new Vector3(bw, bw, bl), dark);
        }
        else if (w.barrels == 3)
        {
            Mats.Prim(PrimitiveType.Cube, m.gun, new Vector3(-bw * 1.2f, -bw * .5f, .3f + bl / 2), new Vector3(bw, bw, bl), dark);
            Mats.Prim(PrimitiveType.Cube, m.gun, new Vector3(bw * 1.2f, -bw * .5f, .3f + bl / 2), new Vector3(bw, bw, bl), dark);
            Mats.Prim(PrimitiveType.Cube, m.gun, new Vector3(0, bw * .8f, .3f + bl / 2), new Vector3(bw, bw, bl), dark);
        }
        else
        {
            Mats.Prim(PrimitiveType.Cube, m.gun, new Vector3(0, 0, .3f + bl / 2), new Vector3(bw, bw, bl), dark);
        }
        if (w.tip)
        {
            var tp = Mats.Prim(PrimitiveType.Cube, m.gun, new Vector3(0, 0, .3f + bl), new Vector3(bw * 1.4f, bw * 1.4f, .3f), Mats.Unlit(w.col), false);
            m.tip = tp.GetComponent<Renderer>();
        }

        GunDetails(w, m.gun, m.turT, d, bw, bl, dark, steel);
        m.blade = m.gun.Find("Blade");

        m.shield = MakeAura(m.root, new Color(.29f, .66f, 1f), h.r + .5f, 1.0f, 8, .32f);
        m.dd = MakeAura(m.root, new Color(1f, .42f, .16f), h.r + .9f, .6f, 6, .4f);
        m.spd = MakeAura(m.root, new Color(1f, .82f, .23f), h.r + .3f, 2.4f, 4, .3f);
        m.inv = MakeAura(m.root, new Color(.5f, .95f, 1f), h.r + 1.3f, 1.6f, 10, .28f);
        m.root.localScale = Vector3.one * h.scale;
        return m;
    }

    // Демон: туша, рога, горящие глаза и крылья (вместо гусениц)
    public static ModelParts BuildDemon(Color col, Transform parent)
    {
        var m = new ModelParts();
        m.len = 0f; m.treads = new Transform[0];
        m.root = new GameObject("Demon").transform; m.root.SetParent(parent, false);
        m.hullT = new GameObject("Body").transform; m.hullT.SetParent(m.root, false);
        Material skin = Mats.Metal(new Color(.35f, .05f, .04f)), dark = Mats.Lit(new Color(.08f, .03f, .03f)), horn = Mats.Metal(new Color(.85f, .8f, .7f));
        Material glow = Mats.Unlit(new Color(1f, .45f, .05f)), eye = Mats.Unlit(new Color(1f, .95f, .3f));
        Mats.Prim(PrimitiveType.Sphere, m.hullT, new Vector3(0, 1.4f, 0), new Vector3(3.6f, 2.4f, 4.2f), skin);
        Mats.Prim(PrimitiveType.Sphere, m.hullT, new Vector3(0, 1.0f, .4f), new Vector3(2.6f, 1.6f, 3f), dark);
        for (int i = 0; i < 4; i++)
            Mats.Prim(PrimitiveType.Cube, m.hullT, new Vector3(0, 2.4f + i * .1f, 1.2f - i * .9f), new Vector3(.3f, .7f, .3f), horn, false).localRotation = Quaternion.Euler(-30, 0, 0);
        Mats.Prim(PrimitiveType.Sphere, m.hullT, new Vector3(0, 1.1f, 1.4f), new Vector3(1.4f, .8f, .9f), glow, false);
        for (int s = -1; s <= 1; s += 2)
        {
            var wg = new GameObject("Wing").transform; wg.SetParent(m.hullT, false); wg.localPosition = new Vector3(s * 1.5f, 2.2f, -.4f);
            Mats.Prim(PrimitiveType.Cube, wg, new Vector3(s * 2.2f, 0, 0), new Vector3(4.4f, .08f, 2.6f), dark);
            Mats.Prim(PrimitiveType.Cube, wg, new Vector3(s * 4.2f, 0, -.6f), new Vector3(.2f, .12f, 3f), skin);
            if (s < 0) m.wingL = wg; else m.wingR = wg;
        }
        m.turT = new GameObject("Head").transform; m.turT.SetParent(m.root, false); m.turT.localPosition = new Vector3(0, 1.4f, 0);
        Mats.Prim(PrimitiveType.Sphere, m.turT, new Vector3(0, 1.3f, 1.2f), new Vector3(1.6f, 1.4f, 1.6f), skin);
        for (int s = -1; s <= 1; s += 2)
        {
            Mats.Prim(PrimitiveType.Cube, m.turT, new Vector3(s * .7f, 2.2f, 1.1f), new Vector3(.25f, 1.3f, .25f), horn).localRotation = Quaternion.Euler(-25, 0, s * -35);
            Mats.Prim(PrimitiveType.Sphere, m.turT, new Vector3(s * .35f, 1.45f, 1.9f), Vector3.one * .3f, eye, false);
        }
        m.gun = new GameObject("Maw").transform; m.gun.SetParent(m.turT, false); m.gun.localPosition = new Vector3(0, 1f, 1.5f);
        var tp = Mats.Prim(PrimitiveType.Cube, m.gun, new Vector3(0, 0, .3f), new Vector3(.7f, .25f, .3f), glow, false);
        m.tip = tp.GetComponent<Renderer>();
        m.shield = MakeAura(m.root, new Color(.29f, .66f, 1f), 3f, 1.0f, 8, .32f);
        m.dd = MakeAura(m.root, new Color(1f, .42f, .16f), 3.4f, .6f, 6, .4f);
        m.spd = MakeAura(m.root, new Color(1f, .82f, .23f), 2.8f, 2.4f, 4, .3f);
        m.inv = MakeAura(m.root, new Color(.5f, .95f, 1f), 3.8f, 1.6f, 10, .28f);
        m.root.localScale = Vector3.one * 2.1f;
        return m;
    }

    public void Visual(float dt, float time)
    {
        if (m == null) return;
        bool ghost = stealthT > 0 && !isPlayer && ((int)(time * 9f) % 6) != 0;
        m.root.gameObject.SetActive(alive && !ghost);
        if (droneTr != null) droneTr.gameObject.SetActive(alive);
        if (ring != null) { ring.gameObject.SetActive(alive && ringOn && stealthT <= 0); ring.position = new Vector3(pos.x, .07f, pos.y); }
        if (!alive) { if (lr != null) lr.enabled = false; return; }
        m.root.position = new Vector3(pos.x, lift, pos.y);
        if (m.wingL != null)
        {
            float fl = Mathf.Sin(time * 5f) * 22f;
            m.wingL.localRotation = Quaternion.Euler(0, 0, 18 + fl); m.wingR.localRotation = Quaternion.Euler(0, 0, -18 - fl);
        }
        if (droneTr != null)
        {
            float oa = time * 1.5f + h.len;
            droneTr.position = new Vector3(pos.x + Mathf.Sin(oa) * (R + 1.2f), 3.4f + lift + Mathf.Sin(time * 3f) * .25f, pos.y + Mathf.Cos(oa) * (R + 1.2f));
            droneTr.rotation = Quaternion.Euler(0, time * 180f, 0);
        }
        float idt = Mathf.Max(dt, .0001f);
        float acc = Mathf.Clamp((spd - pSpd) / idt, -40f, 40f); pSpd = spd;
        float trn = M.AngDiff(pHull, hull) / idt; pHull = hull;
        float pT = Mathf.Clamp(-acc * .16f, -3.5f, 3.5f), rT = Mathf.Clamp(trn * Mathf.Abs(spd) * .045f, -4.5f, 4.5f);
        pitch = Mathf.Lerp(pitch, pT, Mathf.Min(1f, dt * 8f)); roll = Mathf.Lerp(roll, rT, Mathf.Min(1f, dt * 8f));
        float bob = Mathf.Sin(trk * 2.4f) * .035f * Mathf.Min(1f, Mathf.Abs(spd) / 6f);
        Quaternion yawH = Quaternion.Euler(0, hull * Mathf.Rad2Deg, 0), tilt = Quaternion.Euler(pitch, 0, roll);
        m.hullT.localPosition = new Vector3(0, bob, 0);
        m.hullT.rotation = yawH * tilt;
        m.turT.rotation = yawH * tilt * Quaternion.Euler(0, M.AngDiff(hull, tur) * Mathf.Rad2Deg, 0) * Quaternion.Euler(-recoil * 1.4f, 0, 0);
        m.turT.position = m.root.position + yawH * tilt * new Vector3(0, 1.4f * h.scale, 0) + new Vector3(0, bob, 0);
        m.gun.localPosition = new Vector3(0, 0, -recoil * .45f);
        if (w.type == WType.Vulcan) { spinAng += spin * dt * 900f; m.gun.localRotation = Quaternion.Euler(0, 0, spinAng); }
        if (m.blade != null) { spinAng += (firing ? 1600f : 120f) * dt; m.blade.localRotation = Quaternion.Euler(0, spinAng, 0); }

        int nt = m.treads.Length / 2;
        float L = m.len;
        for (int i = 0; i < m.treads.Length; i++)
        {
            int k = i % nt;
            float z = Mathf.Repeat(k * (L / nt) + trk, L) - L / 2f;
            var p = m.treads[i].localPosition;
            p.z = z;
            m.treads[i].localPosition = p;
        }

        bool hot = (w.type == WType.Rail && rc > 0) || (w.type == WType.Shaft && charge > .05f);
        if (m.tip != null) m.tip.sharedMaterial = Mats.Unlit(hot ? Color.white : w.col);

        float sp = time * 120f;
        m.shield.gameObject.SetActive(fxArmor > 0);
        m.shield.localRotation = Quaternion.Euler(0, sp, 0);
        m.dd.gameObject.SetActive(fxDD > 0);
        m.dd.localRotation = Quaternion.Euler(0, -sp * 1.4f, 0);
        m.spd.gameObject.SetActive(fxSpeed > 0);
        m.spd.localRotation = Quaternion.Euler(0, sp * 2f, 0);
        m.inv.gameObject.SetActive(fxInv > 0 && ((int)(time * 10f) & 1) == 0);
        m.inv.localRotation = Quaternion.Euler(0, sp * .7f, 0);
    }
}
