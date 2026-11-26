using System.Collections.Generic;
using UnityEngine;

// Новые режимы: Зараза, Королевская битва, Охота на VIP, Сбор жетонов, Битва с Демоном.
public partial class Game
{
    class Tag { public Vector2 pos; public int team; public float t; public Transform vis; }
    List<Tag> tags = new List<Tag>();
    public Tank demon;
    int demonPhase; float dFireT, dMeteorT, dSlamT;
    Vector2 zoneC, zoneC0, zoneC1; float zoneR, zoneT; Transform[] zonePillars;
    float[] vipPick = new float[2];
    const float ZONE_R0 = 85f, ZONE_R1 = 7f, ZONE_HOLD = 15f;

    public Vector2 ZoneCenter { get { return zoneC; } }
    public float ZoneRadius { get { return zoneR; } }
    public bool InZone(Vector2 p) { return (p - zoneC).magnitude < zoneR; }
    public float ZoneShrinkLeft { get { return Mathf.Max(0f, ZONE_HOLD + S.limit - zoneT); } }

    public Tank Vip(int team) { foreach (var t in tanks) if (t.vip && t.team == team) return t; return null; }
    int CountTeam(int team) { int n = 0; foreach (var t in tanks) if (t.team == team && !t.isDemon) n++; return n; }
    public int AliveCount() { int n = 0; foreach (var t in tanks) if (t.alive) n++; return n; }

    public bool NearestTag(Vector2 from, float maxD, out Vector2 pos)
    {
        pos = from; float bd = maxD; bool ok = false;
        foreach (var tg in tags) { float d = (tg.pos - from).magnitude; if (d < bd) { bd = d; pos = tg.pos; ok = true; } }
        return ok;
    }

    // ---------- старт ----------
    void ModeSetup()
    {
        tags.Clear(); demon = null; demonPhase = 0; dFireT = 3f; dMeteorT = 7f; dSlamT = 3f; zonePillars = null;
        vipPick[0] = vipPick[1] = 0f;
        if (S.mode == GameMode.INFECT)
            foreach (var t in tanks) if (t.team == 1) MakeZombie(t);
        if (S.mode == GameMode.DEMON)
        {
            int hunters = CountTeam(0);
            demon = new Tank("ДЕМОН", Data.DemonFire, Data.DemonHull, false, new Color(.5f, .05f, .03f), 1);
            demon.isDemon = true;
            demon.maxhp = demon.hp = S.limit * hunters;
            demon.ai = new Bot { idx = 98, role = "atk", D = Data.Diffs[S.diff] };
            tanks.Add(demon);
        }
        if (S.mode == GameMode.BR)
        {
            zoneC0 = new Vector2(Arena.W / 2f, Arena.H / 2f); zoneC1 = zoneC0;
            for (int k = 0; k < 40; k++)
            {
                Vector2 c = zoneC0 + Random.insideUnitCircle * 24f;
                if (!Arena.IsBlockedPt(c)) { zoneC1 = c; break; }
            }
            zoneC = zoneC0; zoneR = ZONE_R0; zoneT = 0f;
            zonePillars = new Transform[64];
            Material zm = Mats.Unlit(new Color(1f, .25f, .2f));
            for (int i = 0; i < zonePillars.Length; i++)
                zonePillars[i] = Mats.Prim(PrimitiveType.Cube, modeRoot, Vector3.zero, new Vector3(.35f, 9f, .35f), zm, false);
        }
    }

    // после спавна (позиции уже есть)
    void ModePostSpawn()
    {
        if (S.mode == GameMode.VIP) { AssignVip(0); AssignVip(1); }
        if (demon != null) { demon.pos = BallSpawn(); demon.fxInv = 0f; }
        if (S.mode == GameMode.BR) foreach (var t in tanks) { t.place = 0; t.maxhp = t.hp = t.h.hp * 2.5f; }   // одна жизнь — брони больше, чтобы зона успела сыграть
    }

    void MakeZombie(Tank t)
    {
        t.zombie = true; t.team = 1; t.w = Data.ZombieClaw; t.ammo = 0;
        t.color = Color.Lerp(Data.ZombieCol, t.color, .2f);
        t.maxhp = t.h.hp * 1.5f; t.hp = t.maxhp;
        t.vip = false;
    }

    void Infect(Tank t)
    {
        MakeZombie(t);
        SetWeapon(t, Data.ZombieClaw);
        RefreshRings();
        Msg(t.name + (t == player ? " — ТЫ ЗАРАЖЁН! Теперь охоться на выживших" : " заражён!"), Data.ZombieCol);
        if (t == player) { medal = "ТЫ ЗАРАЗА!"; medalT = 3f; }
    }

    void RefreshRings() { foreach (var t in tanks) t.SetRing(Enemy(player, t) ? Enemy_Red : Ally_Green, t != player); }

    void AssignVip(int team)
    {
        var cand = new List<Tank>();
        foreach (var t in tanks) if (t.alive && t.team == team && !t.isPlayer && !t.vip) cand.Add(t);
        if (cand.Count == 0) return;
        var v = cand[Random.Range(0, cand.Count)];
        v.vip = true; v.maxhp = v.h.hp * 2.2f; v.hp = v.maxhp;
        Msg("VIP " + (team == 0 ? "синих" : "красных") + ": " + v.name, Data.TeamCol(team));
    }

    // ---------- смерть ----------
    void ModeKill(Tank t, Tank att, bool by)
    {
        switch (S.mode)
        {
            case GameMode.INFECT:
                if (t.team == 0 && !ended)
                {
                    t.respT = 3f;
                    Infect(t);
                    if (CountTeam(0) == 0) { survWin = false; Msg("ЗАРАЗА ПОГЛОТИЛА ВСЕХ!", Data.ZombieCol); EndMatch(); }
                }
                break;
            case GameMode.BR:
                t.place = AliveCount() + 1;
                if (t == player && !ended) { medal = "ТЫ ВЫБЫЛ: " + t.place + " МЕСТО"; medalT = 4f; }
                if (AliveCount() <= 1 && !ended) EndMatch();
                break;
            case GameMode.VIP:
                if (t.vip)
                {
                    t.vip = false; t.maxhp = t.h.hp;
                    vipPick[t.team] = 2f;
                    if (by && att.team >= 0 && att.team != t.team && !ended)
                    {
                        score[att.team]++;
                        Msg(att.name + " завалил VIP " + (t.team == 0 ? "синих" : "красных") + "! +1", Data.TeamCol(att.team));
                        Sfx.Play2D("flag", .8f);
                        if (score[att.team] >= S.limit) EndMatch();
                    }
                }
                break;
            case GameMode.TAGS:
                if (t.team >= 0) DropTag(t.pos, t.team);
                break;
            case GameMode.DEMON:
                if (t == demon && !ended) { survWin = true; Msg("ДЕМОН ПОВЕРЖЕН!", Data.TeamBlue); EndMatch(); }
                else if (t.team == 0) t.respT = 5f;
                break;
        }
    }

    void DropTag(Vector2 p, int team)
    {
        Arena.ResolveWalls(ref p, 1f);
        var g = new GameObject("Tag").transform; g.SetParent(modeRoot, false);
        Color c = Data.TeamCol(team);
        Mats.Prim(PrimitiveType.Cube, g, Vector3.zero, new Vector3(.9f, .9f, .25f), Mats.Unlit(c), false);
        Mats.Prim(PrimitiveType.Cube, g, Vector3.zero, new Vector3(1.15f, 1.15f, .12f), Mats.Metal(M.Shade(c, .4f)));
        tags.Add(new Tag { pos = p, team = team, t = 25f, vis = g });
    }

    // ---------- каждый кадр ----------
    void UpdModes2(float dt)
    {
        switch (S.mode)
        {
            case GameMode.INFECT:
                score[0] = CountTeam(0); score[1] = CountTeam(1);
                survWin = score[0] > 0;
                foreach (var t in tanks)
                    if (t.alive && t.zombie && Random.value < .25f)
                        Fx.I.Spawn(M.V3(t.pos, 1.2f) + Random.insideUnitSphere, new Vector3(0, 1.5f, 0), Data.ZombieCol, .6f, .5f);
                break;
            case GameMode.BR: UpdZone(dt); break;
            case GameMode.VIP:
                for (int tm = 0; tm < 2; tm++)
                {
                    if (Vip(tm) != null) continue;
                    vipPick[tm] -= dt;
                    if (vipPick[tm] <= 0) { AssignVip(tm); vipPick[tm] = 1f; }
                }
                foreach (var t in tanks)
                    if (t.alive && t.vip && ((int)(time * 2f) != (int)((time - dt) * 2f))) Fx.I.Ring3(M.V3(t.pos), t.R + 2f, .5f, Data.VipCol);
                break;
            case GameMode.TAGS: UpdTags(dt); break;
            case GameMode.DEMON: UpdDemonPhase(); break;
        }
    }

    void UpdZone(float dt)
    {
        zoneT += dt;
        float k = Mathf.Clamp01((zoneT - ZONE_HOLD) / Mathf.Max(30f, S.limit));
        zoneR = Mathf.Lerp(ZONE_R0, ZONE_R1, k);
        zoneC = Vector2.Lerp(zoneC0, zoneC1, k);
        foreach (var t in tanks)
        {
            if (!t.alive || InZone(t.pos)) continue;
            Hurt(t, (t.maxhp * .04f + 15f) * dt, null, true, true);
            if (Random.value < .3f) Fx.I.Spawn(M.V3(t.pos, 1.5f) + Random.insideUnitSphere, new Vector3(0, 3f, 0), new Color(1f, .3f, .2f), .5f, .4f);
        }
        if (zonePillars != null)
            for (int i = 0; i < zonePillars.Length; i++)
            {
                var z = zonePillars[i];
                Vector2 p = zoneC + M.Dir(i * M.TAU / zonePillars.Length + time * .05f) * zoneR;
                bool vis = p.x > -2f && p.y > -2f && p.x < Arena.W + 2f && p.y < Arena.H + 2f;
                if (z.gameObject.activeSelf != vis) z.gameObject.SetActive(vis);
                if (vis) z.position = new Vector3(p.x, 4.5f, p.y);
            }
        if (!ended && AliveCount() <= 1) EndMatch();
    }

    void UpdTags(float dt)
    {
        for (int i = tags.Count - 1; i >= 0; i--)
        {
            var tg = tags[i]; tg.t -= dt;
            if (tg.vis != null) { tg.vis.position = M.V3(tg.pos, 1.3f + Mathf.Sin(time * 3f + i) * .25f); tg.vis.rotation = Quaternion.Euler(0, time * 140f, 0); }
            bool gone = tg.t <= 0;
            if (!gone)
                foreach (var t in tanks)
                {
                    if (!t.alive || t.team < 0 || (t.pos - tg.pos).magnitude > t.R + 1.5f) continue;
                    if (t.team != tg.team)
                    {
                        score[t.team]++;
                        if (t == player) Pop(t.pos, "+1 ЖЕТОН", Data.TeamCol(t.team), true);
                        if (!ended && score[t.team] >= S.limit) EndMatch();
                    }
                    else if (t == player) Pop(t.pos, "ЖЕТОН СПАСЁН", Ally_Green, true);
                    Fx.I.Burst(M.V3(tg.pos, 1.3f), 14, Data.TeamCol(tg.team), 8f, .4f, .35f);
                    Sfx.Play("pickup", tg.pos, .6f);
                    gone = true; break;
                }
            if (!gone) continue;
            if (tg.vis != null) Destroy(tg.vis.gameObject);
            tags.RemoveAt(i);
        }
    }

    // ---------- Демон ----------
    void UpdDemonPhase()
    {
        if (demon == null || !demon.alive) return;
        float f = demon.hp / demon.maxhp;
        if (demonPhase == 0 && f < .66f) { demonPhase = 1; SummonImps(3); Msg("ДЕМОН ПРИЗВАЛ БЕСОВ!", Data.TeamRed); Sfx.Play2D("flag", .8f, .6f); }
        else if (demonPhase == 1 && f < .33f) { demonPhase = 2; SummonImps(4); Msg("ДЕМОН В ЯРОСТИ! Атаки чаще и злее", Data.TeamRed); Sfx.Play2D("flag", .9f, .5f); shake = Mathf.Max(shake, 6f); }
        if (Random.value < (demonPhase >= 2 ? .9f : .4f))
            Fx.I.Spawn(M.V3(demon.pos, demon.lift + 2f) + Random.insideUnitSphere * 3f, new Vector3(0, 4f, 0), demonPhase >= 2 ? new Color(1f, .2f, .05f) : new Color(1f, .5f, .1f), .6f, .7f);
    }

    void SummonImps(int n)
    {
        for (int i = 0; i < n; i++)
        {
            var b = new Tank("Бес", Data.Weapon(i % 2 == 0 ? "fire" : "twins"), Data.Hull("wasp"), false, new Color(.45f, .05f, .05f), 1);
            b.ai = new Bot { idx = 70 + i, role = "atk", D = Data.Diffs[S.diff] };
            tanks.Add(b);
            b.Build(tanksRoot);
            b.SetRing(Enemy(player, b) ? Enemy_Red : Ally_Green, true);
            Spawn(b);
            Vector2 p = demon.pos + M.Dir(i * M.TAU / n) * 7f;
            p.x = Mathf.Clamp(p.x, 5f, Arena.W - 5f); p.y = Mathf.Clamp(p.y, 5f, Arena.H - 5f);
            if (!InWall(p, 2.5f)) b.pos = p;
            Fx.I.Burst(M.V3(b.pos, 1f), 24, new Color(1f, .3f, .05f), 10f, .6f, .5f);
        }
    }

    void DemonThink(Tank d, float dt)
    {
        d.inF = 0; d.inT = 0; d.inFire = false; d.inAlt = false;
        Tank tg = null; float bs = 1e9f;
        foreach (var o in tanks)
        {
            if (!o.alive || !Enemy(d, o) || o.stealthT > 0) continue;
            float s = (o.pos - d.pos).magnitude * (o.isPlayer ? .85f : 1f);
            if (s < bs) { bs = s; tg = o; }
        }
        if (tg == null) return;
        float dist = (tg.pos - d.pos).magnitude;
        float want = M.AngTo(d.pos, tg.pos);
        d.inAim = want;
        d.inT = Mathf.Clamp(M.AngDiff(d.hull, want) * 3f, -1f, 1f);
        d.inF = dist > 16f ? 1f : dist < 9f ? -.6f : .25f;
        float cdk = demonPhase >= 2 ? .6f : 1f;
        dFireT -= dt; dMeteorT -= dt; dSlamT -= dt;
        if (dFireT <= 0 && dist < 55f) { dFireT = 2.3f * cdk; DemonVolley(d, tg, demonPhase >= 2 ? 9 : 7); }
        if (dMeteorT <= 0) { dMeteorT = 9f * cdk; DemonMeteors(d); }
        if (dSlamT <= 0)
        {
            bool near = false;
            foreach (var o in tanks) if (o.alive && Enemy(d, o) && !o.NoCollide && (o.pos - d.pos).magnitude < 11f) { near = true; break; }
            if (near) { dSlamT = 5.5f * cdk; Shockwave(d, d.pos, 13f, 450f, 14f, 1.2f, new Color(1f, .35f, .1f)); }
        }
    }

    void DemonVolley(Tank d, Tank tg, int n)
    {
        var w = Data.DemonFire;
        Vector2 aim = tg.pos + tg.vel * Mathf.Clamp((tg.pos - d.pos).magnitude / w.spd, 0f, 1.2f);
        float a0 = M.AngTo(d.pos, aim);
        Vector2 m = d.pos + M.Dir(a0) * 4.5f;
        for (int i = 0; i < n; i++)
        {
            float a = a0 + (i - (n - 1) / 2f) * .13f;
            var p = new Proj { p = m, v = M.Dir(a) * w.spd, life = w.life, dmg = w.dmg, r = w.pr, owner = d, w = w, col = w.col };
            p.vis = GetBall(Mats.Unlit(p.col), M.V3(p.p, 4f), p.col, p.r);
            projs.Add(p);
        }
        d.recoil = 2f;
        Fx.I.Flash(M.V3(m, 4f), w.col, 6f, 22f, .2f);
        Sfx.Play("thunder", d.pos, 1f);
    }

    void DemonMeteors(Tank d)
    {
        int n = 0;
        foreach (var o in tanks)
        {
            if (!o.alive || !Enemy(d, o) || (o.pos - d.pos).magnitude > 70f) continue;
            for (int k = 0; k < 2; k++)
            {
                Vector2 sp = o.pos + o.vel * (1.3f + k * .3f) + Random.insideUnitCircle * 3f;
                Arena.ResolveWalls(ref sp, .5f);
                float dl = 1.4f + k * .3f;
                strikes.Add(new Strike { pos = sp, t = dl, dmg = 380f, R = 6f, owner = d });
                Fx.I.Ring3(M.V3(sp), 6f, dl, new Color(1f, .3f, .05f));
            }
            n++;
        }
        if (n > 0 && player != null && player.alive && player.team == 0) Pop(player.pos, "МЕТЕОРЫ! УХОДИ ИЗ КРУГА", new Color(1f, .45f, .1f), true);
    }
}
