using System.Collections.Generic;
using UnityEngine;

// Режим «Футбол»: мяч возят на танке к воротам врага, мяч можно передавать (F), отбирать тараном.
public partial class Game
{
    public Tank ballCarrier;
    public Vector2 ballPos;
    Vector2 ballVel;
    Tank ballNoPick;
    float ballNoPickT, ballStealCd, carrierPassT;
    Transform ballGo;
    const float GOAL_R = 5f;

    public Vector2 GoalPos(int team) { return new Vector2(team == 0 ? 5.5f : Arena.W - 5.5f, 40f); }
    public Vector2 OwnGoal(int team) { return GoalPos(team); }
    public Vector2 EnemyGoal(int team) { return GoalPos(1 - team); }

    void BuildFootballObjects(Transform mt)
    {
        for (int tm = 0; tm < 2; tm++)
        {
            Vector2 g = GoalPos(tm); Color c = Data.TeamCol(tm);
            Mats.Prim(PrimitiveType.Cylinder, mt, new Vector3(g.x, .05f, g.y), new Vector3(GOAL_R * 2f, .03f, GOAL_R * 2f), Mats.Unlit(M.Shade(c, .5f)), false);
            Mats.Prim(PrimitiveType.Cylinder, mt, new Vector3(g.x, .07f, g.y), new Vector3(GOAL_R * 2f + .6f, .02f, GOAL_R * 2f + .6f), Mats.Unlit(c), false);
            for (int sd = -1; sd <= 1; sd += 2)
                Mats.Prim(PrimitiveType.Cylinder, mt, new Vector3(g.x, 2f, g.y + sd * GOAL_R), new Vector3(.3f, 2f, .3f), Mats.Unlit(c), false);
            Mats.Prim(PrimitiveType.Cube, mt, new Vector3(g.x, 4f, g.y), new Vector3(.2f, .2f, GOAL_R * 2f), Mats.Unlit(c), false);
        }
        var ball = Mats.Prim(PrimitiveType.Sphere, mt, Vector3.zero, Vector3.one * 1.8f, Mats.Lit(new Color(.95f, .95f, .97f)), true);
        Material dk = Mats.Lit(new Color(.08f, .08f, .1f));
        Vector3[] sp = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
        foreach (var d in sp)
        {
            var patch = Mats.Prim(PrimitiveType.Cube, ball, d * .5f, Vector3.one * .38f, dk, false);
            patch.localRotation = Quaternion.LookRotation(d);
        }
        ballGo = ball;
        ResetBall();
    }

    Vector2 BallSpawn()
    {
        Vector2 c = new Vector2(Arena.W / 2f, Arena.H / 2f);
        for (int r = 0; r <= 24; r += 2)
            for (int k = 0; k < 12; k++)
            {
                Vector2 cand = c + M.Dir(k * M.TAU / 12f) * r;
                if (!InWall(cand, 2.2f)) return cand;
            }
        return c;
    }

    void ResetBall()
    {
        ballCarrier = null; ballPos = BallSpawn(); ballVel = Vector2.zero; ballNoPick = null; ballNoPickT = 0; ballStealCd = .5f;
    }

    void Goal(int team)
    {
        score[team]++;
        Msg("ГОЛ! " + (team == 0 ? "Синие" : "Красные") + " забили  " + score[0] + ":" + score[1], Data.TeamCol(team));
        Sfx.Play2D("flag", 1f);
        Vector2 g = GoalPos(1 - team);
        Fx.I.Ring3(M.V3(g), 9f, .8f, Data.TeamCol(team));
        Fx.I.Burst(M.V3(g, 2f), 50, Data.TeamCol(team), 18f, .9f, .6f);
        shake = Mathf.Max(shake, 6f);
        ResetBall();
        if (score[team] >= S.limit && !ended) EndMatch();
    }

    // передача: игрок целится башней (с автоподбором союзника в конусе), бот передаёт конкретному союзнику
    public void PassBall(Tank t, Tank to = null)
    {
        if (ballCarrier != t || !t.alive) return;
        Vector2 dir = M.Dir(t.tur);
        Tank best = to; float ba = .42f;
        if (best == null)
            foreach (var o in tanks)
            {
                if (o == t || !o.alive || o.team != t.team) continue;
                float d = (o.pos - t.pos).magnitude;
                if (d > 55f || d < 4f) continue;
                float a = Mathf.Abs(M.AngDiff(t.tur, M.AngTo(t.pos, o.pos)));
                if (a < ba) { ba = a; best = o; }
            }
        float sp = 32f;
        if (best != null)
        {
            Vector2 tgt = best.pos + best.vel * .5f, dv = tgt - t.pos;
            dir = dv.normalized; sp = Mathf.Clamp(dv.magnitude * 1.4f, 18f, 42f);
        }
        ballCarrier = null;
        ballPos = t.pos + dir * (t.R + 1.5f); ballVel = dir * sp;
        ballNoPick = t; ballNoPickT = .45f;
        Dbg("pass");
        Sfx.Play("ping", t.pos, .6f); Sfx.Play("thud", t.pos, .5f);
        Fx.I.Burst(M.V3(ballPos, 1f), 8, Color.white, 8f, .3f, .3f);
        t.recoil = 1.5f;
    }

    void BotPass(Tank c)
    {
        bool threat = false;
        foreach (var o in tanks) if (o.alive && Enemy(c, o) && (o.pos - c.pos).magnitude < 10f) { threat = true; break; }
        if (!threat) return;
        Vector2 eg = EnemyGoal(c.team);
        float myD = (c.pos - eg).magnitude;
        Tank best = null; float bd = 1e9f;
        foreach (var o in tanks)
        {
            if (o == c || !o.alive || o.team != c.team) continue;
            float d = (o.pos - c.pos).magnitude;
            if (d < 8f || d > 38f || !Arena.LOS(c.pos, o.pos)) continue;
            float gd = (o.pos - eg).magnitude;
            if (gd < myD - 4f && gd < bd) { bd = gd; best = o; }
        }
        if (best != null) PassBall(c, best);
    }

    void UpdFootball(float dt)
    {
        ballNoPickT -= dt; ballStealCd -= dt; carrierPassT -= dt;
        if (ballCarrier != null && !ballCarrier.alive)
        {
            ballVel = Random.insideUnitCircle * 6f; ballCarrier = null; ballNoPick = null;
            Msg("Мяч потерян!", Color.white);
        }
        if (ballCarrier != null)
        {
            var c = ballCarrier;
            ballPos = c.pos + M.Dir(c.hull) * (c.R + 1.3f); ballVel = c.vel;
            if (ballStealCd <= 0)
                foreach (var o in tanks)
                {
                    if (!o.alive || o.team == c.team || o.team < 0) continue;
                    if ((o.pos - c.pos).magnitude < o.R + c.R + .5f && Mathf.Abs(o.spd) > 3f)
                    {
                        ballCarrier = o; ballStealCd = .9f;
                        Msg(o.name + " отобрал мяч!", Data.TeamCol(o.team));
                        Sfx.Play("thud", o.pos, .8f);
                        break;
                    }
                }
            c = ballCarrier;
            if (c.ai != null && carrierPassT <= 0) { carrierPassT = 1.4f; if (Random.value < .55f) BotPass(c); }
            if (ballCarrier != null && (ballCarrier.pos - EnemyGoal(ballCarrier.team)).magnitude < GOAL_R) Goal(ballCarrier.team);
        }
        else
        {
            Vector2 np = ballPos + ballVel * dt;
            float r = .9f;
            for (int i = 0; i < Arena.walls.Count; i++)
            {
                var w = Arena.walls[i];
                if (np.x > w.x - r && np.x < w.x + w.w + r && np.y > w.y - r && np.y < w.y + w.h + r)
                {
                    float l = np.x - (w.x - r), rr = (w.x + w.w + r) - np.x, u = np.y - (w.y - r), d = (w.y + w.h + r) - np.y;
                    float m = Mathf.Min(Mathf.Min(l, rr), Mathf.Min(u, d));
                    if (m == l) { np.x = w.x - r; ballVel.x = -Mathf.Abs(ballVel.x) * .7f; }
                    else if (m == rr) { np.x = w.x + w.w + r; ballVel.x = Mathf.Abs(ballVel.x) * .7f; }
                    else if (m == u) { np.y = w.y - r; ballVel.y = -Mathf.Abs(ballVel.y) * .7f; }
                    else { np.y = w.y + w.h + r; ballVel.y = Mathf.Abs(ballVel.y) * .7f; }
                }
            }
            np.x = Mathf.Clamp(np.x, r, Arena.W - r); np.y = Mathf.Clamp(np.y, r, Arena.H - r);
            ballPos = np; ballVel *= Mathf.Max(0f, 1f - dt * .55f);
            foreach (var t in tanks)
            {
                if (!t.alive || (t == ballNoPick && ballNoPickT > 0)) continue;
                if ((t.pos - ballPos).magnitude > t.R + 1.4f) continue;
                ballCarrier = t; ballVel = Vector2.zero; carrierPassT = 1f;
                Dbg("взял мяч");
                if (t == player) Msg("Ты взял мяч! F — передача", Data.TeamCol(t.team));
                break;
            }
            for (int g = 0; g < 2 && ballCarrier == null; g++)
                if ((ballPos - GoalPos(g)).magnitude < GOAL_R) { Goal(1 - g); break; }
        }
        if (ballGo != null)
        {
            ballGo.position = M.V3(ballPos, ballCarrier != null ? 1.5f : .95f);
            Vector3 dv = new Vector3(ballVel.x, 0, ballVel.y); float sp = dv.magnitude;
            if (sp > .1f) ballGo.Rotate(Vector3.Cross(Vector3.up, dv / sp), sp * dt / .9f * Mathf.Rad2Deg, Space.World);
        }
    }
}
