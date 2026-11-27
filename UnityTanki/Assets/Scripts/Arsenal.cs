using System.Collections.Generic;
using UnityEngine;

// Новые орудия: Гарпун, Плазмаган, Лазер, Дронница; мультизахват Скорпиона и сведение Гаусса.
public partial class Game
{
    class Hook { public Tank owner, tgt; public Vector2 p, v, anchor; public float life, pullT; public int state; public LineRenderer line; public Transform vis; }
    List<Hook> hooks = new List<Hook>();

    // тяжёлых не подтянуть: летит сам стрелок
    bool Heavy(Tank o) { return o.h == Data.JuggHull || o.isDemon || o.ramT > 0 || o.h.hp >= 2400f; }

    Tank NearestEnemy(Tank owner, Vector2 from, float maxD)
    {
        Tank best = null; float bd = maxD;
        foreach (var o in tanks)
        {
            if (!o.alive || !Enemy(owner, o) || o.stealthT > 0) continue;
            float d = (o.pos - from).magnitude;
            if (d < bd) { bd = d; best = o; }
        }
        return best;
    }

    // ---------- Гарпун ----------
    void ShootHook(Tank t)
    {
        foreach (var hk in hooks) if (hk.owner == t) return;
        var w = t.w;
        Vector2 m = Muzzle(t);
        var hook = new Hook { owner = t, p = m, v = M.Dir(t.tur) * w.spd, life = w.life };
        hook.line = NewLine(w.col, M.V3(m, 1.4f), M.V3(m, 1.4f));
        hook.line.startWidth = hook.line.endWidth = .09f;
        hook.vis = Mats.Prim(PrimitiveType.Cube, transform, M.V3(m, 1.4f), new Vector3(.35f, .35f, .8f), Mats.Unlit(w.col), false);
        hooks.Add(hook);
        t.recoil = 1.5f;
        Sfx.Play("harpoon", t.pos, .9f);
    }

    void EndHook(int i)
    {
        var hk = hooks[i];
        if (hk.line != null) Destroy(hk.line.gameObject);
        if (hk.vis != null) Destroy(hk.vis.gameObject);
        hooks.RemoveAt(i);
    }

    void UpdHooks(float dt)
    {
        for (int i = hooks.Count - 1; i >= 0; i--)
        {
            var hk = hooks[i]; var o = hk.owner;
            if (!o.alive || hk.life < -.5f) { EndHook(i); continue; }
            Vector2 end = hk.p;
            if (hk.state == 0)
            {
                hk.life -= dt;
                if (hk.life <= 0) { EndHook(i); continue; }
                int steps = 4; bool done = false;
                for (int s = 0; s < steps && !done; s++)
                {
                    Vector2 old = hk.p;
                    hk.p += hk.v * dt / steps;
                    float tt;
                    if (ShieldHit(old, hk.p, o, out tt) != null) { Fx.I.Burst(M.V3(hk.p, 1.4f), 8, Color.white, 6f, .3f, .3f); hk.life = -1f; done = true; break; }
                    if (o.flyT <= 0 && InWall(hk.p, .1f))
                    {
                        hk.state = 2; hk.anchor = old; hk.pullT = .8f; done = true;
                        Fx.I.Burst(M.V3(old, 1.4f), 10, o.w.col, 8f, .3f, .3f); Sfx.Play("thud", old, .7f);
                        break;
                    }
                    foreach (var e in tanks)
                    {
                        if (!e.alive || !Enemy(o, e) || e.NoCollide) continue;
                        if ((e.pos - hk.p).magnitude > e.R + .45f) continue;
                        Hurt(e, o.w.dmg, o);
                        Fx.I.Burst(M.V3(e.pos, 1.4f), 14, o.w.col, 10f, .35f, .35f); Sfx.Play("thud", e.pos, .9f);
                        if (!e.alive) { hk.life = -1f; }
                        else if (Heavy(e)) { hk.state = 2; hk.tgt = e; hk.pullT = .8f; }
                        else { hk.state = 1; hk.tgt = e; hk.pullT = .55f; if (Controllable(e)) e.stun = Mathf.Max(e.stun, .9f); }
                        done = true; break;
                    }
                }
                end = hk.p;
            }
            else if (hk.state == 1)
            {
                var e = hk.tgt; hk.pullT -= dt;
                if (e == null || !e.alive || hk.pullT <= 0) { EndHook(i); continue; }
                Vector2 dv = o.pos - e.pos; float d = dv.magnitude, stop = o.R + e.R + 1.2f;
                if (d <= stop) { EndHook(i); continue; }
                Shove(e, dv / d * Mathf.Min(40f * dt, d - stop));
                if (Controllable(e)) e.stun = Mathf.Max(e.stun, .2f);
                end = e.pos;
            }
            else
            {
                hk.pullT -= dt;
                Vector2 goal = hk.tgt != null ? hk.tgt.pos : hk.anchor;
                if ((hk.tgt != null && !hk.tgt.alive) || hk.pullT <= 0) { EndHook(i); continue; }
                Vector2 dv = goal - o.pos; float d = dv.magnitude, stop = o.R + (hk.tgt != null ? hk.tgt.R + 1.2f : 1.6f);
                if (d <= stop) { EndHook(i); continue; }
                Shove(o, dv / d * Mathf.Min(42f * dt, d - stop));
                end = goal;
            }
            Vector3 a = M.V3(Muzzle(o), 1.4f + o.lift), b = M.V3(end, 1.4f);
            if (hk.line != null) { hk.line.SetPosition(0, a); hk.line.SetPosition(1, b); }
            if (hk.vis != null) { hk.vis.position = b; if ((b - a).sqrMagnitude > .01f) hk.vis.rotation = Quaternion.LookRotation(b - a); }
        }
    }

    // ---------- Плазмаган: заряд растёт, пока держишь ----------
    void PlasmaTick(Tank t, float dt, bool fire)
    {
        var w = t.w;
        if (fire && t.cd <= 0)
        {
            t.charge = Mathf.Min(1f, t.charge + dt / w.chargeT);
            if (t.charge >= 1f) { t.rc += dt; if (t.rc > .9f) { FirePlasma(t); return; } }
            Vector3 mp = M.V3(Muzzle(t), 1.4f + t.lift);
            Fx.I.Spawn(mp, Vector3.zero, w.col, .06f, .4f + t.charge * 1.6f);
            if (Random.value < .5f) { Vector3 off = Random.onUnitSphere * (1.5f + t.charge); Fx.I.Spawn(mp + off, -off * 5f, Color.Lerp(w.col, Color.white, .5f), .2f, .2f); }
        }
        else if (t.charge > 0) FirePlasma(t);
    }

    void FirePlasma(Tank t)
    {
        var w = t.w; float k = t.charge;
        Vector2 d = M.Dir(t.tur);
        var p = new Proj { p = Muzzle(t), v = d * Mathf.Lerp(38f, 24f, k), life = w.life, dmg = Mathf.Lerp(w.dmgMin, w.dmgMax, k), r = Mathf.Lerp(.35f, 1.25f, k), splashR = Mathf.Lerp(2.5f, 7f, k), owner = t, w = w, col = k >= .95f ? Color.Lerp(w.col, Color.white, .45f) : w.col, power = k >= .95f };
        p.vis = GetBall(Mats.Unlit(p.col), M.V3(p.p, 1.4f), p.col, p.r);
        projs.Add(p);
        Fx.I.Burst(M.V3(p.p, 1.4f), 8 + (int)(k * 16), w.col, 8f + k * 8f, .35f, .4f);
        Fx.I.Flash(M.V3(p.p, 1.6f), w.col, 2f + k * 4f, 16f, .12f);
        t.recoil = 1f + k * 1.6f;
        t.charge = 0; t.rc = 0; t.cd = w.cd; t.cdMax = w.cd;
        Sfx.Play("plasma", t.pos, .6f + k * .4f);
    }

    // ---------- Лазер: урон растёт, пока луч на одной цели ----------
    void LaserTick(Tank t, float dt)
    {
        var w = t.w;
        t.laserOn = true; t.firing = true;
        Vector2 m = Muzzle(t), dir = M.Dir(t.tur);
        float wd = w.range;
        if (t.flyT <= 0) { float tw = Arena.RayWall(m, m + dir * w.range, 0f); if (!float.IsPositiveInfinity(tw)) wd = tw * w.range; }
        Tank best = null; float bd = wd;
        foreach (var o in tanks)
        {
            if (!o.alive || !Enemy(t, o)) continue;
            float d = Arena.RayCircle(m, dir, o.pos, o.R);
            if (d >= 0 && d < bd) { bd = d; best = o; }
        }
        float st;
        var sw = ShieldHit(m, m + dir * bd, t, out st);
        if (sw != null) { best = null; bd *= st; sw.hp -= w.dps * 3f * dt; }   // резак прожигает щит втрое быстрее
        if (best != null && best == t.beamT) t.charge = Mathf.Min(1f, t.charge + dt / 2.5f);
        else if (best != null) { t.beamT = best; t.charge = 0f; }
        else t.charge = Mathf.Max(0f, t.charge - dt * 2f);
        if (best != null) Hurt(best, w.dps * (1f + 2.5f * t.charge) * dt, t, true, true);
        t.laserEnd = m + dir * bd;
        if (Random.value < .6f) Fx.I.Spawn(M.V3(t.laserEnd, 1.4f), Random.onUnitSphere * 5f + Vector3.up * 2f, Color.Lerp(w.col, new Color(1f, .9f, .5f), Random.value), .3f, .22f);
    }

    // ---------- Дронница ----------
    void ShootSwarm(Tank t)
    {
        var w = t.w;
        Vector2 m = Muzzle(t);
        for (int i = 0; i < w.missiles; i++)
        {
            float a = t.tur + (i - (w.missiles - 1) / 2f) * .6f;
            var p = new Proj { p = m, v = M.Dir(a) * w.spd * .7f, life = w.life, dmg = w.dmg, r = w.pr, owner = t, w = w, col = w.col, turn = w.homing, hue = i * 2.1f };
            p.vis = GetBall(Mats.Unlit(p.col), M.V3(p.p, 1.8f), p.col, p.r);
            projs.Add(p);
        }
        Fx.I.Burst(M.V3(m, 1.8f), 12, w.col, 8f, .4f, .35f);
        t.recoil = 1f;
        Sfx.Play("swarm", t.pos, .8f);
    }

    void SwarmSteer(Proj p, float dt)
    {
        if (p.homeT == null || !p.homeT.alive || p.homeT.stealthT > 0) p.homeT = NearestEnemy(p.owner, p.p, 45f);
        float cur = Mathf.Atan2(p.v.x, p.v.y);
        Vector2 goal = p.homeT != null ? p.homeT.pos + p.homeT.vel * .25f : p.owner.pos + M.Dir(time * 2f + p.hue) * 6f;
        float da = M.AngDiff(cur, M.AngTo(p.p, goal));
        cur += Mathf.Clamp(da, -p.turn * dt, p.turn * dt);
        p.v = M.Dir(cur) * p.w.spd;
    }

    // ---------- Скорпион: захват до 3 целей ----------
    void UpdMultiLock(Tank t, float dt)
    {
        var w = t.w;
        t.locks.RemoveAll(o => !o.alive || (o.pos - t.pos).magnitude > w.range * 1.25f || o.stealthT > 0);
        Tank best = null; float ba = 1e9f;
        foreach (var o in tanks)
        {
            if (!o.alive || !Enemy(t, o) || t.locks.Contains(o) || o.stealthT > 0) continue;
            float dist = (o.pos - t.pos).magnitude;
            if (dist > w.range || !Arena.LOS(t.pos, o.pos)) continue;
            float a = Mathf.Abs(M.AngDiff(t.tur, M.AngTo(t.pos, o.pos)));
            if (a < .28f + Mathf.Atan2(o.R, dist) && a < ba) { ba = a; best = o; }
        }
        if (best != null && best == t.lockT)
        {
            t.lockGrace = .6f;
            t.lockTime += dt;
            float need = w.lockTime * (t.locks.Count == 0 ? 1f : .5f);
            if (t.lockTime >= need && t.locks.Count < 3)
            {
                t.locks.Add(best); t.lockT = null; t.lockTime = 0f;
                if (t.isPlayer) Sfx.Play2D("lock", .7f, 1f + t.locks.Count * .15f);
            }
        }
        else if (t.lockT != null && t.lockT.alive && t.lockGrace > 0) t.lockGrace -= dt;
        else { t.lockT = best; t.lockTime = 0f; t.lockGrace = .6f; }
    }

    // ---------- Гаусс: сведение цели в прицельном режиме ----------
    const float GAUSS_LOCK = .5f;
    void GaussLock(Tank t, float dt)
    {
        Tank best = null; float ba = 1e9f;
        foreach (var o in tanks)
        {
            if (!o.alive || !Enemy(t, o) || o.stealthT > 0) continue;
            float dist = (o.pos - t.pos).magnitude;
            if (dist > 85f || !Arena.LOS(t.pos, o.pos)) continue;
            float a = Mathf.Abs(M.AngDiff(t.tur, M.AngTo(t.pos, o.pos)));
            if (a < .05f + Mathf.Atan2(o.R * 1.3f, dist) && a < ba) { ba = a; best = o; }
        }
        if (best != null && best == t.lockT)
        {
            float prev = t.lockTime; t.lockTime += dt; t.lockGrace = .35f;
            if (prev < GAUSS_LOCK && t.lockTime >= GAUSS_LOCK && t.isPlayer) Sfx.Play2D("lock", .7f, 1.3f);
        }
        else if (t.lockT != null && t.lockT.alive && t.lockGrace > 0) t.lockGrace -= dt;
        else { t.lockT = best; t.lockTime = 0f; t.lockGrace = .35f; }
    }
    public bool GaussLocked(Tank t) { return t.w.id == "gauss" && t.lockT != null && t.lockT.alive && t.lockTime >= GAUSS_LOCK; }

    // электромагнитный взрыв сведённого выстрела Гаусса
    void GaussBurst(Tank t, Tank hit, float dmg)
    {
        Vector2 c = hit.pos;
        Explosion(c, 5f, t.w.col);
        Fx.I.Ring3(M.V3(c), 6f, .5f, t.w.col);
        foreach (var o in tanks)
        {
            if (o == hit || !o.alive || !Enemy(t, o)) continue;
            float d = (o.pos - c).magnitude - o.R;
            if (d < 6f) Hurt(o, dmg * .5f * (1f - Mathf.Clamp01(d / 6f) * .5f), t, true);
        }
    }

    // Ярость Викинга: каждое попадание взрывается
    void RageBlast(Vector2 pt, float dmg, Tank att, Tank skip)
    {
        Fx.I.Burst(M.V3(pt, 1.4f), 10, new Color(1f, .35f, .2f), 9f, .3f, .35f);
        Fx.I.Ring3(M.V3(pt), 4f, .25f, new Color(1f, .3f, .2f));
        foreach (var o in tanks)
        {
            if (o == skip || !o.alive || !Enemy(att, o)) continue;
            float d = (o.pos - pt).magnitude - o.R;
            if (d < 4f) Hurt(o, dmg * (1f - Mathf.Clamp01(d / 4f) * .5f), att, true);
        }
    }

    // ---------- Минёр ----------
    int MineCount(Tank t) { int n = 0; foreach (var m in mines) if (m.owner == t && m.dmg > 0) n++; return n; }

    void LayMine(Tank t)
    {
        var w = t.w;
        Vector2 dir = M.Dir(t.tur);
        float tw = Arena.RayWall(t.pos, t.pos + dir * 12f, .6f);
        float dist = float.IsPositiveInfinity(tw) ? 12f : Mathf.Max(2.5f, tw * 12f - 1.5f);
        Vector2 p = t.pos + dir * dist;
        p.x = Mathf.Clamp(p.x, 1.5f, Arena.W - 1.5f); p.y = Mathf.Clamp(p.y, 1.5f, Arena.H - 1.5f);
        Arena.ResolveWalls(ref p, .8f);
        if (MineCount(t) >= w.missiles)   // старая мина уходит
            for (int i = 0; i < mines.Count; i++)
                if (mines[i].owner == t && mines[i].dmg > 0) { if (mines[i].vis != null) Destroy(mines[i].vis.gameObject); mines.RemoveAt(i); break; }
        var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Destroy(g.GetComponent<Collider>());
        g.GetComponent<Renderer>().sharedMaterial = Mats.Unlit(w.col);
        g.transform.position = M.V3(p, .12f); g.transform.localScale = new Vector3(1f, .1f, 1f);
        mines.Add(new Mine { pos = p, arm = .8f, life = 60f, owner = t, vis = g.transform, dmg = w.dmg, R = w.splash });
        AddBeam(M.V3(Muzzle(t), 1.4f + t.lift), M.V3(p, .2f), w.col, .08f, .2f);
        Fx.I.Burst(M.V3(p, .3f), 8, w.col, 5f, .3f, .3f);
        t.recoil = 1.2f;
        Sfx.Play("pump", t.pos, .6f);
    }

    void DetonateMines(Tank t)
    {
        int n = 0;
        foreach (var m in mines) if (m.owner == t && m.dmg > 0) { m.force = true; n++; }
        if (t == player && n > 0) Pop(t.pos, "ПОДРЫВ: " + n, t.w.col, true);
    }

    // ---------- Пила: непрерывный распил в упор ----------
    void SawTick(Tank t, float dt)
    {
        var w = t.w;
        float arc = w.arc * Mathf.Deg2Rad;
        Vector2 m = Muzzle(t);
        if (Random.value < .5f) Fx.I.Spawn(M.V3(m, 1.3f + t.lift), Random.onUnitSphere * 4f, new Color(.9f, .92f, 1f), .15f, .12f);
        foreach (var o in tanks)
        {
            if (o == t || !o.alive || !Enemy(t, o) || o.NoCollide) continue;
            Vector2 dv = o.pos - t.pos; float d = dv.magnitude;
            if (d > w.range + o.R + t.R * .5f) continue;
            if (Mathf.Abs(M.AngDiff(t.tur, M.AngTo(t.pos, o.pos))) > arc + Mathf.Atan2(o.R, Mathf.Max(d, .1f))) continue;
            if (!Arena.LOS(t.pos, o.pos)) continue;
            Hurt(o, w.dps * dt, t, true);
            o.shredT = 3f; o.shred = Mathf.Min(.4f, o.shred + dt * .15f);
            Vector2 cp = o.pos - dv.normalized * o.R;
            for (int k = 0; k < 2; k++)
                Fx.I.Spawn(M.V3(cp, 1.2f), new Vector3(Random.Range(-7f, 7f), Random.Range(2f, 7f), Random.Range(-7f, 7f)), Random.value < .5f ? new Color(1f, .85f, .3f) : w.col, .25f, .14f);
        }
    }
}
