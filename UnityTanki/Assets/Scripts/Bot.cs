using System.Collections.Generic;
using UnityEngine;

// Умный бот: выбирает цель, обходит стены по сетке, стреляет с упреждением,
// уклоняется от снарядов, отвечает обидчику, лечится, играет на цель режима.
public class Bot
{
    public int idx;
    public string role;          // "atk" / "def" (для командных режимов)
    public DiffDef D;

    float t, orbitT, pathT, uT, unstuck, aimErr, goal = .7f, lastF;
    int orbitDir = 1, uStrike, uDir = 1;
    Tank target;
    Pickup pu;
    List<Vector2> path = new List<Vector2>();
    Vector2 pg, uPos, wander;
    bool hasWander, dodgeOk;

    Game G { get { return Game.I; } }

    public void Reset() { target = null; pu = null; path.Clear(); hasWander = false; unstuck = 0; }

    struct Obj { public Vector2 p; public bool hold, urgent; public float hr; }

    public void Think(Tank b, float dt)
    {
        t -= dt; orbitT -= dt; pathT -= dt; uT -= dt;
        b.inF = 0; b.inT = 0; b.inFire = false; b.inAlt = b.h == Data.JuggHull;
        var w = b.w;
        float hpf = b.hp / b.maxhp;
        if (b.sup >= 1f && t <= 0.3f && b.overdriveT <= 0)
        {
            float dn = 1e9f; Tank near = null;
            foreach (var o in G.tanks) if (o.alive && G.Enemy(b, o)) { float dd = (o.pos - b.pos).magnitude; if (dd < dn) { dn = dd; near = o; } }
            bool use = false;
            if (b.h == Data.JuggHull) use = hpf < .5f;
            else switch (b.h.id)
            {
                case "hunter": use = dn < 16f; break;
                case "mammoth": use = dn < 12f || b.fxBurn > 0 || b.freeze > .4f || b.stun > 0; break;
                case "wasp": use = dn < 18f; break;
                case "dictator": use = hpf < .6f || dn < 26f; break;
                case "titan": use = dn < 20f; break;
                case "viking": case "hornet": use = dn < 24f; break;
                case "ares": use = dn < 26f; break;
                case "hopper": use = (dn < 22f && dn > 7f) || hpf < .3f; break;
                case "paladin": use = dn < 30f; break;
                case "crusher": use = near != null && dn < 18f && Mathf.Abs(M.AngDiff(b.hull, M.AngTo(b.pos, near.pos))) < .5f; break;
                case "griffin": use = dn < 30f; break;
            }
            if (use) G.UseSuper(b);
        }
        bool carrying = G.Carrying(b);

        if (t <= 0)
        {
            t = .22f + Random.value * .15f;
            PickTarget(b);
            PickPU(b, carrying);
            aimErr = (Random.value * 2f - 1f) * D.err;
            dodgeOk = Random.value < D.dodge;
        }
        if (orbitT <= 0) { orbitT = 1.5f + Random.value * 2.5f; orbitDir = Random.value < .5f ? 1 : -1; }
        if (pu != null && !G.pus.Contains(pu)) pu = null;

        Tank tg = (target != null && target.alive) ? target : null;
        float d = 0f; bool vis = false;
        if (tg != null) { d = (tg.pos - b.pos).magnitude; vis = b.flyT > 0 || Arena.LOS(b.pos, tg.pos); }

        // застревание
        if (uT <= 0)
        {
            uT = .6f;
            if ((b.pos - uPos).magnitude < .5f && Mathf.Abs(lastF) > .01f) uStrike++; else uStrike = 0;
            uPos = b.pos;
            if (uStrike >= 2) { unstuck = .9f; uDir = Random.value < .5f ? 1 : -1; uStrike = 0; path.Clear(); }
        }

        float mv = 0f; bool hasMv = false; float gas = 1f;
        if (unstuck > 0)
        {
            unstuck -= dt; b.inF = -1; b.inT = uDir;
        }
        else
        {
            // уклонение от летящих снарядов
            if (dodgeOk)
            {
                for (int i = 0; i < G.projs.Count; i++)
                {
                    var p = G.projs[i];
                    if (!G.Enemy(p.owner, b)) continue;
                    Vector2 r = p.p - b.pos;
                    float v2 = p.v.sqrMagnitude;
                    if (v2 < 1f) continue;
                    float tc = -(r.x * p.v.x + r.y * p.v.y) / v2;
                    if (tc > 0 && tc < .5f)
                    {
                        Vector2 c = r + p.v * tc;
                        if (c.magnitude < b.R + 1.2f)
                        {
                            float pa = Mathf.Atan2(p.v.x, p.v.y);
                            float side = (c.y * Mathf.Sin(pa) - c.x * Mathf.Cos(pa)) > 0 ? 1f : -1f;
                            mv = pa + side * M.PI / 2; hasMv = true;
                            if (Arena.IsBlockedPt(b.pos + M.Dir(mv) * 3f)) mv = pa - side * M.PI / 2;
                            break;
                        }
                    }
                }
            }

            Obj obj; bool hasObj = Objective(b, out obj);
            if (!hasMv)
            {
                bool fleeing = hpf < .25f && !(pu != null && pu.type == PUT.Repair) && !carrying;
                if (pu != null && (tg == null || d > 13f || hpf < .5f || !vis))
                {
                    mv = PathAngle(b, pu.pos); hasMv = true;
                }
                else if (tg != null && fleeing)
                {
                    mv = M.AngTo(tg.pos, b.pos) + orbitDir * .6f; hasMv = true;
                    if (Arena.IsBlockedPt(b.pos + M.Dir(mv) * 3.5f))
                        mv = PathAngle(b, new Vector2(Arena.W - tg.pos.x, Arena.H - tg.pos.y));
                }
                else if (hasObj && (obj.urgent || !(tg != null && vis && d < 26f && !carrying)))
                {
                    float od = (obj.p - b.pos).magnitude;
                    if (obj.hold && od < obj.hr) { hasMv = false; }
                    else { mv = PathAngle(b, obj.p); hasMv = true; }
                    if (obj.hold && od < obj.hr) mv = 0f;
                }
                else if (tg != null)
                {
                    float toward = M.AngTo(b.pos, tg.pos), ideal = w.ideal;
                    if (vis)
                    {
                        int radial = 0;
                        if (d > ideal + 3f) radial = 1; else if (d < ideal - 3.5f) radial = -1;
                        mv = Orbit(toward, radial, orbitDir); hasMv = true;
                        if (Arena.IsBlockedPt(b.pos + M.Dir(mv) * 3.5f))
                        {
                            orbitDir = -orbitDir;
                            mv = Orbit(toward, radial, orbitDir);
                            if (Arena.IsBlockedPt(b.pos + M.Dir(mv) * 3.5f)) mv = PathAngle(b, tg.pos);
                        }
                        if (radial == 0) gas = .8f;
                    }
                    else { mv = PathAngle(b, tg.pos); hasMv = true; }
                }
                else
                {
                    if (!hasWander || (wander - b.pos).magnitude < 3f)
                    {
                        for (int k = 0; k < 20; k++)
                        {
                            Vector2 c = new Vector2(Random.Range(5f, Arena.W - 5f), Random.Range(5f, Arena.H - 5f));
                            if (!Arena.IsBlockedPt(c)) { wander = c; hasWander = true; break; }
                        }
                    }
                    if (hasWander) { mv = PathAngle(b, wander); hasMv = true; }
                }
            }
            if (b.ramT > 0 && tg != null) { mv = M.AngTo(b.pos, tg.pos); hasMv = true; gas = 1f; }   // таран — прямо в цель
            if (hasMv) Drive(b, mv, gas);
        }

        // прицел и огонь
        if (tg != null)
        {
            Vector2 aimP = tg.pos;
            if (w.type == WType.Proj || w.type == WType.Vulcan || w.type == WType.Harpoon || w.type == WType.Plasma) aimP += tg.vel * (d / Mathf.Max(1f, w.spd) * D.lead);
            else if (w.type == WType.Rail) aimP += tg.vel * (.4f * D.lead);
            float aimA = M.AngTo(b.pos, aimP) + aimErr;
            b.inAim = aimA;
            float tol = Mathf.Atan2(tg.R * .8f, Mathf.Max(d, 1f)) + .02f;
            float diff = Mathf.Abs(M.AngDiff(b.tur, aimA));
            bool aligned = diff < tol;
            float rng = w.range > 0 ? w.range : w.ideal * 1.4f;
            if (w.type == WType.Cone || w.type == WType.Isida || w.type == WType.Tesla)
                b.inFire = vis && d < w.range * .95f && diff < .25f;
            else if (w.type == WType.Shaft)
            {
                if (vis && d < 80f)
                {
                    if (b.charge >= goal && aligned) { b.inFire = false; goal = Random.Range(.45f, 1f); }
                    else b.inFire = true;
                }
            }
            else if (w.type == WType.Plasma)
            {
                if (vis && d < w.range)
                {
                    if (b.charge >= goal && aligned) { b.inFire = false; goal = Random.Range(.5f, 1f); }
                    else b.inFire = true;
                }
            }
            else if (w.type == WType.Laser) b.inFire = vis && d < w.range && diff < .12f;
            else if (w.type == WType.Saw) b.inFire = vis && d < w.range + tg.R + b.R && diff < .6f;
            else if (w.type == WType.Mines) b.inFire = vis && d < 16f && diff < .4f;
            else if (w.type == WType.Swarm) b.inFire = d < w.range;
            else if (w.type == WType.Mortar) b.inFire = d < w.range && d > 12f && diff < .25f;
            else if (w.id == "scorpion") b.inFire = vis && d < rng && b.locks.Count > 0 && (b.locks.Count >= 2 || b.lockT == null || b.locks.Contains(tg));
            else if (w.type == WType.Missile) b.inFire = vis && d < rng && b.lockT == tg && b.lockTime >= w.lockTime;
            else b.inFire = vis && d < rng && aligned;
            if (w.type == WType.Tesla) b.inAlt = vis && d > 9f && d < 34f;
            if (!vis && b.charge > 0) b.inFire = false;
        }
        else if (hasMv) b.inAim = mv;

        lastF = b.inF;
    }

    float Orbit(float toward, int radial, int od)
    {
        if (radial == 0) return toward + od * M.PI / 2;
        if (radial > 0) return toward + od * .45f;
        return toward + M.PI - od * .45f;
    }

    void Drive(Tank b, float ang, float gas)
    {
        float diff = M.AngDiff(b.hull, ang), f = 1f;
        if (Mathf.Abs(diff) > M.PI / 2) { diff = M.AngDiff(b.hull + M.PI, ang); f = -1f; }
        b.inT = Mathf.Clamp(diff * 4f, -1f, 1f);
        b.inF = f * gas * (Mathf.Abs(diff) < 1f ? 1f : .25f);
    }

    float PathAngle(Tank b, Vector2 g)
    {
        if (b.Airborne) return M.AngTo(b.pos, g);   // летит над стенами — напрямую
        if (pathT <= 0 || (g - pg).magnitude > 6f) { path = Arena.FindPath(b.pos, g); pg = g; pathT = .45f; }
        while (path.Count > 1 && (path[0] - b.pos).magnitude < 1.6f) path.RemoveAt(0);
        if (path.Count == 0) return M.AngTo(b.pos, g);
        Vector2 wp = path[0];
        for (int i = Mathf.Min(path.Count - 1, 10); i > 0; i--)
        {
            if (float.IsPositiveInfinity(Arena.RayWall(b.pos, path[i], b.R + .15f))) { wp = path[i]; break; }
        }
        return M.AngTo(b.pos, wp);
    }

    void PickTarget(Tank b)
    {
        Tank best = null; float bs = 1e9f;
        for (int i = 0; i < G.tanks.Count; i++)
        {
            var o = G.tanks[i];
            if (!o.alive || !G.Enemy(b, o)) continue;
            float s = (o.pos - b.pos).magnitude;
            if (o.stealthT > 0 && s > 9f) continue;                     // Хорнет в стелсе невидим издалека
            if (o.isDemon) s *= .5f;
            if (o.vip) s *= .4f;
            if (!Arena.LOS(b.pos, o.pos)) s *= 1.6f;
            if (b.lastAtk == o && G.time - b.lastAtkT < 5f) s *= .4f;   // ответка обидчику
            if (o.hp / o.maxhp < .35f) s *= .75f;
            if (o == target) s *= .8f;
            if (o.isPlayer) s *= .72f;
            if (o.fxInv > 0) s *= 3f;
            if (o.h == Data.JuggHull) s *= .55f;                        // джагера валит вся команда
            if (G.Carrying(o)) s *= .35f;                               // бей носителя флага
            if (s < bs) { bs = s; best = o; }
        }
        target = best;
    }

    void PickPU(Tank b, bool carrying)
    {
        pu = null;
        if (carrying) return;
        float hpf = b.hp / b.maxhp, bs = 0f;
        for (int i = 0; i < G.pus.Count; i++)
        {
            var p = G.pus[i];
            if (!p.landed) continue;
            float d = (p.pos - b.pos).magnitude, s = 0f;
            if (p.type == PUT.Repair) { if (hpf < .85f) s = (1f - hpf) * 80f - d * .6f; }
            else
            {
                float cur = p.type == PUT.DD ? b.fxDD : p.type == PUT.Armor ? b.fxArmor : b.fxSpeed;
                if (cur < 3f) s = 32f - d * .5f;
            }
            if (s > bs) { bs = s; pu = p; }
        }
    }

    // цель командного режима
    bool Objective(Tank b, out Obj o)
    {
        o = new Obj();
        var mode = G.S.mode;
        if (mode == GameMode.DM || mode == GameMode.TDM || mode == GameMode.ARMS || mode == GameMode.ELIM || mode == GameMode.SURV || mode == GameMode.JUGG || mode == GameMode.JUGP || mode == GameMode.JTEAM || mode == GameMode.SLEDGE || mode == GameMode.INFECT || mode == GameMode.DEMON) return false;
        int my = b.team;
        if (mode == GameMode.BR)
        {
            float zd = (b.pos - G.ZoneCenter).magnitude;
            if (zd < G.ZoneRadius * .7f) return false;
            o.p = G.ZoneCenter; o.urgent = zd > G.ZoneRadius - 3f; return true;
        }
        if (mode == GameMode.TAGS)
        {
            Vector2 tp;
            if (!G.NearestTag(b.pos, 32f, out tp)) return false;
            o.p = tp; o.urgent = (tp - b.pos).magnitude < 16f; return true;
        }
        if (mode == GameMode.VIP)
        {
            var own = G.Vip(my); var en = G.Vip(1 - my);
            if (b.vip) { o.p = my == 0 ? Arena.TsBlue[2] : Arena.TsRed[2]; o.hold = true; o.hr = 10f; return true; }
            if (role == "def" && own != null) { o.p = own.pos; o.hold = true; o.hr = 7f; return true; }
            if (en != null) { o.p = en.pos; return true; }
            return false;
        }
        if (mode == GameMode.CTF)
        {
            if (G.flags.Count < 2) return false;
            var own = G.flags[my]; var en = G.flags[1 - my];
            if (en.carrier == b) { o.p = own.home; return true; }                    // несу флаг — домой
            if (own.carrier != null) { o.p = own.carrier.pos; return true; }         // наш флаг украли — гоним вора
            if (!own.atHome) { o.p = own.pos; return true; }                          // наш флаг лежит — возвращаем
            if (role == "atk")
            {
                if (en.carrier != null && en.carrier.team == my) { o.p = en.carrier.pos; o.hold = true; o.hr = 7f; return true; }  // эскорт
                o.p = en.pos; return true;
            }
            o.p = own.home; o.hold = true; o.hr = 8.5f; return true;                  // защитник
        }
        if (mode == GameMode.FOOTBALL)
        {
            Vector2 eg = G.EnemyGoal(my), og = G.OwnGoal(my);
            if (G.ballCarrier == b) { o.p = eg; return true; }
            if (G.ballCarrier != null && G.ballCarrier.team == my) { o.p = G.ballCarrier.pos + (eg - G.ballCarrier.pos).normalized * 14f; o.hold = true; o.hr = 6f; return true; }
            if (G.ballCarrier != null) { o.p = G.ballCarrier.pos; return true; }
            if (role == "def" && (G.ballPos - og).magnitude > 45f) { o.p = og + new Vector2(my == 0 ? 12f : -12f, 0); o.hold = true; o.hr = 8f; return true; }
            o.p = G.ballPos; return true;
        }
        if (mode == GameMode.BOMB)
        {
            Vector2 site = G.SitePos;
            if (my == G.atkTeam)
            {
                if (G.bombPlanted) { o.p = site; o.hold = true; o.hr = 6f; return true; }
                if (G.bombCarrier == b) { o.p = site; o.hold = true; o.hr = 2.5f; return true; }
                if (G.bombCarrier != null) { o.p = G.bombCarrier.pos; o.hold = true; o.hr = 6f; return true; }
                o.p = G.bombPos; return true;
            }
            if (G.bombPlanted) { o.p = site; o.hold = true; o.hr = 2.5f; return true; }
            o.p = site; o.hold = true; o.hr = role == "atk" ? 14f : 7f; return true;
        }
        if (mode == GameMode.PAYLOAD)
        {
            if (my == G.atkTeam) { o.p = G.CartPos; o.hold = true; o.hr = 3.5f; return true; }
            o.p = G.CartAhead(); o.hold = true; o.hr = 7f; return true;
        }
        // контроль точек
        var free = new List<CPoint>();
        for (int i = 0; i < G.cps.Count; i++) if (G.cps[i].owner != my) free.Add(G.cps[i]);
        CPoint pick;
        if (free.Count > 0)
        {
            free.Sort((a, c) => (a.pos - b.pos).magnitude.CompareTo((c.pos - b.pos).magnitude));
            pick = free[Mathf.Min(free.Count - 1, idx & 1)];
        }
        else pick = G.cps[idx % G.cps.Count];
        o.p = pick.pos; o.hold = true; o.hr = 3f;
        return true;
    }
}
