using UnityEngine;

public class ModelParts
{
    public Transform root, hullT, turT, gun;
    public Transform shield, dd, spd, inv;
    public Renderer tip;
    public Transform[] treads;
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
    public int shots;
    public float sup, over, fxOD, fxRage;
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
    public float cdMax, freeze;
    public int streak;
    public Vector2 hitFrom;
    public float hitT = -99f;

    public ModelParts m;
    public LineRenderer lr;
    public Transform ring;
    public float R { get { return h.r; } }

    public Tank(string name, WeaponDef w, HullDef h, bool isPlayer, Color col, int team)
    {
        this.name = name; this.w = w; this.h = h; this.isPlayer = isPlayer; this.color = col; this.team = team;
        hp = maxhp = h.hp;
    }

    public void Build(Transform parent)
    {
        m = BuildModel(h, w, color, parent);
        var g = new GameObject("beam");
        g.transform.SetParent(m.root.parent, false);
        lr = g.AddComponent<LineRenderer>();
        lr.positionCount = 2;
        lr.startWidth = lr.endWidth = .15f;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.enabled = false;
        lr.sharedMaterial = Mats.Unlit(w.col);
        ring = Mats.Prim(PrimitiveType.Cylinder, m.root.parent, Vector3.zero, new Vector3(h.r * 3.1f, .02f, h.r * 3.1f), Mats.Unlit(Color.white), false);
        ring.gameObject.SetActive(false);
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

    public static ModelParts BuildModel(HullDef h, WeaponDef w, Color col, Transform parent)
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

        Mats.Prim(PrimitiveType.Cube, m.hullT, new Vector3(-(W / 2 - .3f), .38f, 0), new Vector3(.62f, .76f, L), dark);
        Mats.Prim(PrimitiveType.Cube, m.hullT, new Vector3(W / 2 - .3f, .38f, 0), new Vector3(.62f, .76f, L), dark);
        Mats.Prim(PrimitiveType.Cube, m.hullT, new Vector3(0, .85f, 0), new Vector3(W - .9f, .55f, L * .92f), mc);
        Mats.Prim(PrimitiveType.Cube, m.hullT, new Vector3(0, 1.08f, L * .3f), new Vector3(W - 1.2f, .25f, L * .32f), light);
        Mats.Prim(PrimitiveType.Cube, m.hullT, new Vector3(0, 1.08f, -L * .3f), new Vector3(W - 1.5f, .25f, L * .26f), dk2);

        int nt = 7;
        m.treads = new Transform[nt * 2];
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

        m.turT = new GameObject("Turret").transform;
        m.turT.SetParent(m.root, false);
        m.turT.localPosition = new Vector3(0, 1.4f, 0);
        float d = W * .62f;
        Mats.Prim(PrimitiveType.Sphere, m.turT, Vector3.zero, new Vector3(d, d * .62f, d), light);
        Mats.Prim(PrimitiveType.Cylinder, m.turT, new Vector3(0, d * .3f, -.35f), new Vector3(.5f, .07f, .5f), steel);
        m.gun = new GameObject("Gun").transform;
        m.gun.SetParent(m.turT, false);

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

        m.shield = MakeAura(m.root, new Color(.29f, .66f, 1f), h.r + .5f, 1.0f, 8, .32f);
        m.dd = MakeAura(m.root, new Color(1f, .42f, .16f), h.r + .9f, .6f, 6, .4f);
        m.spd = MakeAura(m.root, new Color(1f, .82f, .23f), h.r + .3f, 2.4f, 4, .3f);
        m.inv = MakeAura(m.root, new Color(.5f, .95f, 1f), h.r + 1.3f, 1.6f, 10, .28f);
        return m;
    }

    public void Visual(float dt, float time)
    {
        if (m == null) return;
        m.root.gameObject.SetActive(alive);
        if (ring != null) { ring.gameObject.SetActive(alive && ringOn); ring.position = new Vector3(pos.x, .07f, pos.y); }
        if (!alive) { if (lr != null) lr.enabled = false; return; }
        m.root.position = new Vector3(pos.x, 0, pos.y);
        m.hullT.rotation = Quaternion.Euler(0, hull * Mathf.Rad2Deg, 0);
        m.turT.rotation = Quaternion.Euler(0, tur * Mathf.Rad2Deg, 0);
        m.gun.localPosition = new Vector3(0, 0, -recoil * .45f);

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
