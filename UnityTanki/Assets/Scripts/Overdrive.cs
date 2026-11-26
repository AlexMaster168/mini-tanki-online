using System.Collections.Generic;
using UnityEngine;

// Овердрайвы корпусов (клавиша E). Каждый — активное действие с видимым результатом:
// бросок, удар, рывок, щит, полёт. На время действия корпус защищён от контроля (оглушение, заморозка, ЭМИ).
public partial class Game
{
    class AresBall { public Vector2 p, v; public float t, zap; public Tank owner; public Transform vis; }
    class ShieldWall { public Tank owner; public float t, hp, maxHp; public Transform vis; public Vector2 a, b; }
    List<AresBall> aresBalls = new List<AresBall>();
    List<ShieldWall> shields = new List<ShieldWall>();

    const float SHIELD_HALF = 5.5f, DOME_R = 12f;

    public float OdDuration(Tank t)
    {
        if (t.h == Data.JuggHull) return 3f;
        switch (t.h.id)
        {
            case "wasp": return 3.5f;
            case "hornet": return 10f;
            case "hunter": return 5f;
            case "viking": return 12f;
            case "dictator": return 12f;
            case "mammoth": return 10f;
            case "titan": return 14f;
            case "ares": return 6.5f;
            case "hopper": return 1.3f;
            case "paladin": return 12f;
            case "crusher": return 5f;
            case "griffin": return 9f;
        }
        return 10f;
    }

    // можно ли наложить на танк оглушение/заморозку (активный овердрайв, иммунитет, джагер и демон — нельзя)
    bool Controllable(Tank o) { return o.overdriveT <= 0 && o.fxImm <= 0 && o.h != Data.JuggHull && !o.isDemon; }
    bool Movable(Tank o) { return o.h != Data.JuggHull && !o.isDemon && o.ramT <= 0; }

    void UpdateOverdrive(Tank t, float dt)
    {
        t.overdriveT = Mathf.Max(0, t.overdriveT - dt);
        if (t.overdriveT <= 0) { t.flyT = 0; t.ramT = 0; return; }
        t.fxImm = Mathf.Max(t.fxImm, t.overdriveT);
        t.stun = t.iceT = t.freeze = t.fxSlow = t.fxBurn = t.supLock = 0;
        if (t.h == Data.JuggHull) return;
        switch (t.h.id)
        {
            case "mammoth": t.hp = Mathf.Min(t.maxhp, t.hp + t.maxhp * .02f * dt); break;
            case "titan":
                if (dt > 0)
                    foreach (var o in tanks)
                        if (o.alive && !Enemy(t, o) && (o.pos - t.pos).magnitude < DOME_R) o.hp = Mathf.Min(o.maxhp, o.hp + Heal(o, .025f * dt, 1e9f));
                break;
            case "griffin": t.flyT = t.overdriveT; break;
            case "crusher": t.ramT = t.overdriveT; if (dt > 0) RamTick(t); break;
        }
    }

    // точка броска/удара овердрайва: бот — по ближайшему врагу, игрок — по прицелу (до стены)
    Vector2 OdAim(Tank t, float maxD)
    {
        Vector2 dir = M.Dir(t.tur);
        if (t.ai != null)
        {
            Tank best = null; float bd = maxD + 4f;
            foreach (var o in tanks) if (o.alive && Enemy(t, o)) { float d = (o.pos - t.pos).magnitude; if (d < bd) { bd = d; best = o; } }
            if (best != null) dir = (best.pos - t.pos).normalized;
        }
        float tw = Arena.RayWall(t.pos, t.pos + dir * maxD, .6f);
        float dist = float.IsPositiveInfinity(tw) ? maxD : Mathf.Max(2f, tw * maxD - 1f);
        Vector2 p = t.pos + dir * dist;
        p.x = Mathf.Clamp(p.x, 2f, Arena.W - 2f); p.y = Mathf.Clamp(p.y, 2f, Arena.H - 2f);
        Arena.ResolveWalls(ref p, 1f);
        return p;
    }

    // суперспособность корпуса (клавиша E)
    public void UseSuper(Tank t)
    {
        if (t == null || !t.alive || ended) return;
        if (t.h.id == "ares" && t.h != Data.JuggHull)
            foreach (var ab in aresBalls) if (ab.owner == t) { ab.t = 0f; return; }   // повторное E — взорвать шар
        if (t.sup < 1f || t.overdriveT > 0) return;
        t.sup = 0;
        t.overdriveT = OdDuration(t);
        UpdateOverdrive(t, 0f);
        Color c = t.h.supCol;
        if (t.h == Data.JuggHull) { t.hp = t.maxhp; Fx.I.Ring3(M.V3(t.pos), 10f, .9f, c); }
        else switch (t.h.id)
        {
            case "wasp":
                {
                    Vector2 bp = OdAim(t, 18f);
                    var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    Destroy(g.GetComponent<Collider>());
                    g.GetComponent<Renderer>().sharedMaterial = Mats.Unlit(new Color(1f, .2f, .1f));
                    g.transform.position = M.V3(bp, .7f); g.transform.localScale = Vector3.one * 1.1f;
                    bombs.Add(new Bomb { pos = bp, t = 3f, vis = g.transform, owner = t, pull = true });
                    Fx.I.Ring3(M.V3(bp), 14f, 3f, c);
                    AddBeam(M.V3(t.pos, 1.6f), M.V3(bp, .7f), c, .12f, .25f);
                }
                break;
            case "hornet":
                {
                    int ri = t.team >= 0 ? t.team : (t == player ? 2 : -1); if (ri >= 0) reveal[ri] = 10f;
                    t.stealthT = 10f; t.fxPierce = 10f; t.fxSpeed = Mathf.Max(t.fxSpeed, 10f);
                    if (t == player) Pop(t.pos, "СТЕЛС: первый удар x3", c, true);
                }
                break;
            case "hunter": Emp(t, 24f, c); break;
            case "viking":
                t.fxRage = 12f; t.cd = 0f; if (t.w.mag > 0) t.ammo = t.w.mag;
                break;
            case "dictator":
                {
                    t.hp = Mathf.Min(t.maxhp, t.hp + t.maxhp * .5f);
                    t.fxDD = Data.PUTime[1] * 1.6f; t.fxArmor = Data.PUTime[2] * 1.6f; t.fxSpeed = Data.PUTime[3] * 1.6f;
                    int marked = 0;
                    foreach (var o in tanks)
                    {
                        if (!o.alive || o == t) continue;
                        float d = (o.pos - t.pos).magnitude;
                        if (!Enemy(t, o) && d < 25f)
                        {
                            o.sup = Mathf.Min(1f, o.sup + .65f); o.hp = Mathf.Min(o.maxhp, o.hp + Heal(o, .25f, 400f)); o.fxArmor = Mathf.Max(o.fxArmor, 8f);
                            Fx.I.Burst(M.V3(o.pos, 1.5f), 10, c, 8f, .5f, .3f);
                        }
                        else if (Enemy(t, o) && d < 32f && o.stealthT <= 0)
                        {
                            marked++;
                            for (int k = 0; k < 3; k++)
                            {
                                Vector2 sp = o.pos + o.vel * (1.1f + k * .35f) + Random.insideUnitCircle * 2.5f;
                                Arena.ResolveWalls(ref sp, .5f);
                                float dl = 1f + k * .35f;
                                strikes.Add(new Strike { pos = sp, t = dl, dmg = 260f, R = 5f, owner = t });
                                Fx.I.Ring3(M.V3(sp), 5f, dl, c);
                            }
                        }
                    }
                    Fx.I.Ring3(M.V3(t.pos), 25f, .8f, c);
                    if (t == player) Pop(t.pos, "АРТУДАР: " + marked + " целей", c, true);
                    else if (marked > 0 && player != null && Enemy(t, player)) Msg(t.name + " вызвал артудар!", Data.TeamRed);
                }
                break;
            case "mammoth":
                Shockwave(t, t.pos, 15f, 700f, 16f, 2f, c);
                break;
            case "titan":
                t.domeT = 14f; t.hp = Mathf.Min(t.maxhp, t.hp + Heal(t, .3f, 600f)); Fx.I.Ring3(M.V3(t.pos), DOME_R, .9f, c);
                break;
            case "ares":
                {
                    var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    Destroy(g.GetComponent<Collider>());
                    g.GetComponent<Renderer>().sharedMaterial = Mats.Unlit(Color.Lerp(c, Color.white, .3f));
                    g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    Vector2 mz = Muzzle(t);
                    g.transform.position = M.V3(mz, 2.4f);
                    aresBalls.Add(new AresBall { p = mz, v = M.Dir(t.tur) * 9f, t = 6.5f, owner = t, vis = g.transform });
                    Sfx.Play("plasma", t.pos, 1f);
                }
                break;
            case "hopper":
                {
                    Vector2 dir = M.Dir(t.tur), land = t.pos;
                    for (float d = 26f; d >= 6f; d -= 2.5f)
                    {
                        Vector2 cand = t.pos + dir * d;
                        cand.x = Mathf.Clamp(cand.x, 4f, Arena.W - 4f); cand.y = Mathf.Clamp(cand.y, 4f, Arena.H - 4f);
                        if (!InWall(cand, HullRad(t) + .8f)) { land = cand; break; }
                    }
                    t.jumpFrom = t.pos; t.jumpTo = land; t.jumpDur = 1.1f; t.jumpT = 1.1f;
                    t.fxInv = Mathf.Max(t.fxInv, 1.2f);
                    Sfx.Play("spinup", t.pos, .8f);
                }
                break;
            case "paladin":
                {
                    var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    Destroy(g.GetComponent<Collider>());
                    g.GetComponent<Renderer>().sharedMaterial = Mats.Unlit(c);
                    g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    var sw = new ShieldWall { owner = t, t = 12f, hp = 3500f, maxHp = 3500f, vis = g.transform };
                    shields.Add(sw); PlaceShield(sw);
                }
                break;
            case "crusher":
                t.ramT = t.overdriveT;
                Sfx.Play("spinup", t.pos, 1f);
                break;
            case "griffin":
                t.flyT = t.overdriveT;
                Sfx.Play("spinup", t.pos, .9f);
                break;
        }
        if (t == player) Pop(t.pos, t.h.sup + "!", c, true);
        Fx.I.Ring3(M.V3(t.pos), 6f, .6f, c);
        Fx.I.Burst(M.V3(t.pos, 1.5f), 30, c, 14f, .8f, .5f);
        Fx.I.Flash(M.V3(t.pos, 2f), c, 5f, 22f, .3f);
        Sfx.Play("use", t.pos, .9f);
    }

    // ЭМИ Хантера: оглушение, обнуление заряда, гасит всё вражеское железо в радиусе
    void Emp(Tank t, float R, Color c)
    {
        foreach (var o in tanks)
        {
            if (!o.alive || !Enemy(t, o) || (o.pos - t.pos).magnitude > R || o.h == Data.JuggHull || o.isDemon) continue;
            o.sup = 0f;
            if (Controllable(o)) { o.stun = 4f; o.supLock = 8f; o.fxDD = o.fxArmor = o.fxSpeed = 0; o.stealthT = 0; DropFlags(o); }
            Fx.I.Burst(M.V3(o.pos, 1.5f), 12, c, 9f, .5f, .35f);
        }
        int killed = 0;
        for (int i = projs.Count - 1; i >= 0; i--)
        {
            var p = projs[i];
            if (p.owner == null || !Enemy(t, p.owner) || (p.p - t.pos).magnitude > R) continue;
            Fx.I.Burst(M.V3(p.p, 1.4f), 5, c, 5f, .25f, .25f);
            FreeBall(p.vis); projs.RemoveAt(i); killed++;
        }
        for (int i = mines.Count - 1; i >= 0; i--)
            if (Enemy(t, mines[i].owner) && (mines[i].pos - t.pos).magnitude < R) { if (mines[i].vis != null) Destroy(mines[i].vis.gameObject); mines.RemoveAt(i); killed++; }
        for (int i = orbs.Count - 1; i >= 0; i--)
            if (orbs[i].owner != null && Enemy(t, orbs[i].owner) && (orbs[i].p - t.pos).magnitude < R) { if (orbs[i].vis != null) Destroy(orbs[i].vis.gameObject); orbs.RemoveAt(i); killed++; }
        for (int i = aresBalls.Count - 1; i >= 0; i--)
            if (Enemy(t, aresBalls[i].owner) && (aresBalls[i].p - t.pos).magnitude < R) { if (aresBalls[i].vis != null) Destroy(aresBalls[i].vis.gameObject); aresBalls.RemoveAt(i); killed++; }
        foreach (var sw in shields) if (Enemy(t, sw.owner) && (sw.owner.pos - t.pos).magnitude < R + SHIELD_HALF) { sw.hp = 0; killed++; }
        foreach (var hk in hooks) if (Enemy(t, hk.owner) && (hk.owner.pos - t.pos).magnitude < R) hk.life = -1f;
        Fx.I.Ring3(M.V3(t.pos), R, .7f, c); Fx.I.Ring3(M.V3(t.pos), R * .6f, .5f, c); shake = Mathf.Max(shake, 4f);
        if (t == player && killed > 0) Pop(t.pos + Vector2.up * 2f, "ЭМИ погасил: " + killed, c);
    }

    // ударная волна (Мамонт, приземление Прыгуна, Демон)
    void Shockwave(Tank t, Vector2 c0, float R, float dmg, float push, float stun, Color c)
    {
        Explosion(c0, R * .7f, c);
        Fx.I.Ring3(M.V3(c0), R, .6f, c); Fx.I.Ring3(M.V3(c0), R * .6f, .45f, Color.white);
        Fx.I.Burst(M.V3(c0, .6f), 50, new Color(.6f, .55f, .45f), R * 1.6f, .9f, .6f);
        if (player != null) shake = Mathf.Max(shake, Mathf.Clamp01(1f - (player.pos - c0).magnitude / 40f) * 9f);
        Sfx.Play("thud", c0, 1f);
        foreach (var o in tanks)
        {
            if (!o.alive || !Enemy(t, o) || o.NoCollide) continue;
            Vector2 dv = o.pos - c0; float d = dv.magnitude - o.R;
            if (d > R) continue;
            float k = 1f - Mathf.Clamp01(d / R);
            Hurt(o, dmg * (.5f + .5f * k), t);
            if (!o.alive) continue;
            if (Controllable(o)) o.stun = Mathf.Max(o.stun, stun);
            if (Movable(o) && dv.magnitude > .01f) Shove(o, dv / dv.magnitude * push * k);
        }
    }

    // Крушитель: всё на пути сносит, оглушает и отбрасывает
    void RamTick(Tank t)
    {
        foreach (var o in tanks)
        {
            if (!o.alive || !Enemy(t, o) || o.NoCollide || o.ramCd > time) continue;
            Vector2 dv = o.pos - t.pos;
            if (dv.magnitude - t.R - o.R > 1.2f) continue;
            o.ramCd = time + .8f;
            Hurt(o, 450f, t);
            if (o.alive)
            {
                Vector2 pd = (dv.normalized + M.Dir(t.hull) * .7f).normalized;
                if (Movable(o)) Shove(o, pd * 14f);
                if (Controllable(o)) o.stun = Mathf.Max(o.stun, 2f);
            }
            Fx.I.Burst(M.V3(o.pos, 1.4f), 24, t.h.supCol, 14f, .5f, .45f);
            Fx.I.Flash(M.V3(o.pos, 1.6f), t.h.supCol, 4f, 16f, .15f);
            Sfx.Play("thud", o.pos, 1f); Sfx.Play("sledge", o.pos, .8f);
            if (t == player || o == player) shake = Mathf.Max(shake, 6f);
        }
        if (Random.value < .6f)
        {
            Vector2 back = t.pos - M.Dir(t.hull) * (t.h.len * t.h.scale * .5f);
            Fx.I.Spawn(M.V3(back, .6f) + Random.insideUnitSphere * .5f, new Vector3(0, 2f, 0), t.h.supCol, .35f, .6f);
        }
    }

    // Прыгун: полёт по дуге, посадка с ударом
    void JumpStep(Tank t, float dt)
    {
        t.jumpT -= dt;
        float s = Mathf.Clamp01(1f - t.jumpT / t.jumpDur);
        t.pos = Vector2.Lerp(t.jumpFrom, t.jumpTo, s);
        t.lift = 8f * 4f * s * (1f - s);
        t.spd = 0f; t.vel = (t.jumpTo - t.jumpFrom) / t.jumpDur;
        if (Random.value < .7f) Fx.I.Spawn(M.V3(t.pos, t.lift + .3f), new Vector3(0, -3f, 0), t.h.supCol, .3f, .4f);
        if (t.jumpT <= 0f)
        {
            t.jumpT = 0f; t.lift = 0f; t.vel = Vector2.zero;
            Shockwave(t, t.pos, 11f, 600f, 10f, 1.5f, t.h.supCol);
        }
    }

    // плавная высота: Гриф парит, в полёте поднимается над стенами; Демон висит над землёй
    void UpdLift(Tank t, float dt)
    {
        if (t.jumpT > 0) return;
        float target = 0f;
        if (t.Hover) target = t.flyT > 0 ? 6.5f : .9f + Mathf.Sin(time * 2.2f + t.hull) * .15f;
        if (t.isDemon) target = 2f + Mathf.Sin(time * 1.6f) * .35f;
        t.lift = Mathf.MoveTowards(t.lift, target, dt * (t.flyT > 0 || t.lift > target ? 6f : 3f));
        if (t.flyT > 0 && Random.value < .5f)
            for (int s = -1; s <= 1; s += 2)
            {
                Vector2 jp = t.pos + new Vector2(M.Dir(t.hull).y, -M.Dir(t.hull).x) * s * t.h.wid * .35f;
                Fx.I.Spawn(M.V3(jp, t.lift + .2f), new Vector3(0, -6f, 0), t.h.supCol, .25f, .45f);
            }
    }

    void PlaceShield(ShieldWall sw)
    {
        var o = sw.owner;
        Vector2 d = M.Dir(o.tur), rt = new Vector2(d.y, -d.x);
        Vector2 c = o.pos + d * (o.R + 2.6f);
        sw.a = c - rt * SHIELD_HALF; sw.b = c + rt * SHIELD_HALF;
        if (sw.vis != null)
        {
            sw.vis.position = M.V3(c, 1.7f + o.lift);
            sw.vis.rotation = Quaternion.Euler(0, o.tur * Mathf.Rad2Deg, 0);
            float k = Mathf.Clamp01(sw.hp / sw.maxHp);
            sw.vis.localScale = new Vector3(SHIELD_HALF * 2f, 3.2f * (.6f + .4f * k) + Mathf.Sin(time * 20f) * .05f, .18f);
        }
    }

    // пересечение отрезков ab и cd; tt — доля пути по ab
    static bool SegSeg(Vector2 a, Vector2 b, Vector2 c, Vector2 d, out float tt)
    {
        tt = 0f;
        Vector2 r = b - a, s = d - c;
        float den = r.x * s.y - r.y * s.x;
        if (Mathf.Abs(den) < 1e-6f) return false;
        Vector2 ca = c - a;
        float t = (ca.x * s.y - ca.y * s.x) / den, u = (ca.x * r.y - ca.y * r.x) / den;
        if (t < 0f || t > 1f || u < 0f || u > 1f) return false;
        tt = t; return true;
    }

    // ловит ли вражеский щит Паладина путь a→b стрелка shooter
    ShieldWall ShieldHit(Vector2 a, Vector2 b, Tank shooter, out float tt)
    {
        tt = 1f; ShieldWall best = null;
        if (shooter == null) return null;
        foreach (var sw in shields)
        {
            if (sw.hp <= 0 || !Enemy(shooter, sw.owner)) continue;
            float k;
            if (SegSeg(a, b, sw.a, sw.b, out k) && k < tt) { tt = k; best = sw; }
        }
        return best;
    }

    void UpdOdObjects(float dt)
    {
        for (int i = aresBalls.Count - 1; i >= 0; i--)
        {
            var b = aresBalls[i];
            b.t -= dt; b.zap -= dt;
            Vector2 np = b.p + b.v * dt;
            if (np.x > 2f && np.y > 2f && np.x < Arena.W - 2f && np.y < Arena.H - 2f) b.p = np; else b.v = Vector2.zero;
            Color col = b.owner.h.supCol;
            Vector3 vp = M.V3(b.p, 2.4f + Mathf.Sin(time * 5f) * .2f);
            if (b.vis != null) { b.vis.position = vp; b.vis.localScale = Vector3.one * (2.2f + Random.value * .5f); }
            if (Random.value < .9f) Fx.I.Spawn(vp + Random.insideUnitSphere * 1.2f, Random.onUnitSphere * 6f, col, .25f, .35f);
            if (b.zap <= 0f && b.t > 0f)
            {
                b.zap = .25f;
                foreach (var o in tanks)
                {
                    if (!o.alive || !Enemy(b.owner, o) || (o.pos - b.p).magnitude > 13f) continue;
                    Hurt(o, 42f, b.owner, true);
                    AddBeam(vp, M.V3(o.pos, 1.4f + o.lift), Color.Lerp(col, Color.white, .4f), .14f, .14f);
                }
                Sfx.Play("tesla", b.p, .5f);
            }
            if (b.t > 0f) continue;
            Explosion(b.p, 12f, col);
            Fx.I.Ring3(M.V3(b.p), 14f, .8f, col); Fx.I.Burst(M.V3(b.p, 2f), 60, col, 22f, .9f, .6f);
            foreach (var o in tanks)
            {
                if (!o.alive || !Enemy(b.owner, o)) continue;
                Vector2 dv = o.pos - b.p; float d = dv.magnitude - o.R;
                if (d > 14f) continue;
                float k = 1f - Mathf.Clamp01(d / 14f);
                Hurt(o, 1400f * (.5f + .5f * k), b.owner);
                if (o.alive && Movable(o) && dv.magnitude > .01f) Shove(o, dv / dv.magnitude * 10f * k);
            }
            if (b.vis != null) Destroy(b.vis.gameObject);
            aresBalls.RemoveAt(i);
        }
        for (int i = shields.Count - 1; i >= 0; i--)
        {
            var sw = shields[i]; sw.t -= dt;
            if (sw.t <= 0 || sw.hp <= 0 || !sw.owner.alive)
            {
                if (sw.vis != null)
                {
                    Fx.I.Burst(sw.vis.position, 30, sw.owner.h.supCol, 10f, .5f, .4f);
                    Destroy(sw.vis.gameObject);
                }
                if (sw.hp <= 0 && sw.owner == player) Pop(player.pos, "ЩИТ РАЗБИТ", Gray, true);
                shields.RemoveAt(i); continue;
            }
            PlaceShield(sw);
        }
    }
}
