using System.Collections.Generic;
using UnityEngine;

// Весь интерфейс на IMGUI (OnGUI): не требует Canvas/TextMeshPro.
public partial class Game
{
    GUIStyle st;
    float us = 1f, vw = 1600f;
    const float VH = 900f;
    static readonly Color Orange = new Color(1f, .6f, .12f);
    static readonly Color Panel = new Color(.06f, .08f, .11f, .82f);
    static readonly Color Gray = new Color(.62f, .68f, .77f);

    void OnGUI()
    {
        if (st == null) { st = new GUIStyle(GUI.skin.label); st.wordWrap = false; st.clipping = TextClipping.Overflow; }
        us = Screen.height / VH;
        vw = Screen.width / us;
        GUI.matrix = Matrix4x4.Scale(new Vector3(us, us, 1f));
        if (state == GState.Lobby) { DrawLobby(); return; }
        if (player == null) return;
        DrawHUD();
        if (state == GState.Paused) DrawPause();
        if (state == GState.Ended) DrawEnd();
    }

    // ---------- примитивы ----------
    void Box(Rect r, Color c)
    {
        var o = GUI.color; GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = o;
    }

    void Txt(float x, float y, float w, float h, string s, int size, Color c, TextAnchor a = TextAnchor.MiddleLeft, bool wrap = false)
    {
        st.fontSize = size; st.alignment = a; st.fontStyle = FontStyle.Bold; st.wordWrap = wrap;
        st.normal.textColor = new Color(0, 0, 0, .8f * c.a);
        GUI.Label(new Rect(x + 1.5f, y + 1.5f, w, h), s, st);
        st.normal.textColor = c;
        GUI.Label(new Rect(x, y, w, h), s, st);
    }

    bool Btn(Rect r, string s, bool sel, int size = 17)
    {
        bool hover = r.Contains(Event.current.mousePosition);
        Box(r, sel ? new Color(.35f, .24f, .06f, .95f) : hover ? new Color(.2f, .26f, .35f, .95f) : new Color(.12f, .16f, .22f, .95f));
        if (sel) { Box(new Rect(r.x, r.y, r.width, 2f), Orange); Box(new Rect(r.x, r.yMax - 2f, r.width, 2f), Orange); }
        Txt(r.x, r.y, r.width, r.height, s, size, sel ? new Color(1f, .85f, .5f) : Color.white, TextAnchor.MiddleCenter);
        return GUI.Button(r, GUIContent.none, GUIStyle.none);
    }

    void Bar(float x, float y, float w, string label, int v)
    {
        Txt(x, y, w, 20, label, 13, Gray);
        Box(new Rect(x, y + 20, w, 7), new Color(0, 0, 0, .6f));
        Box(new Rect(x, y + 20, w * Mathf.Clamp01(v / 5f), 7), Orange);
    }

    bool W2G(Vector3 wp, out Vector2 g)
    {
        Vector3 sp = cam.WorldToScreenPoint(wp);
        g = new Vector2(sp.x / us, (Screen.height - sp.y) / us);
        return sp.z > 0f;
    }

    List<Tank> Sorted()
    {
        var s = new List<Tank>(tanks);
        s.Sort((a, b) => b.kills != a.kills ? b.kills.CompareTo(a.kills) : a.deaths.CompareTo(b.deaths));
        return s;
    }

    // ---------- ангар ----------
    static readonly string[] ModeShort = { "Перестрелка", "Захват флага", "Контроль точек" };
    static readonly string[] ModeDesc =
    {
        "Каждый сам за себя. Первый набравший лимит фрагов побеждает.",
        "Синие против красных. Укради флаг врага и принеси на свою базу — твой флаг при этом должен быть дома.",
        "Синие против красных. Стой на точках, чтобы захватить их: каждая даёт команде очко в секунду."
    };

    void DrawLobby()
    {
        Txt(30, 14, 700, 50, "MINI TANKI", 42, Orange);
        Txt(32, 62, 900, 24, "Ангар: выбери орудие, корпус и режим боя", 16, Gray);

        // левая панель
        float lx = 24, ly = 100, lw = 620;
        Box(new Rect(lx, ly, lw, 700), Panel);
        Txt(lx + 14, ly + 8, 300, 24, "ОРУДИЕ", 14, Gray);
        for (int i = 0; i < Data.Weapons.Length; i++)
        {
            var w = Data.Weapons[i];
            var r = new Rect(lx + 14 + (i % 4) * 149, ly + 36 + (i / 4) * 64, 141, 56);
            if (Btn(r, w.name, w.id == S.wk)) { S.wk = w.id; RebuildPreview(); }
        }
        float hy = ly + 36 + 4 * 64 + 20;
        Txt(lx + 14, hy, 300, 24, "КОРПУС", 14, Gray);
        for (int i = 0; i < Data.Hulls.Length; i++)
        {
            var h = Data.Hulls[i];
            var r = new Rect(lx + 14 + i * 149, hy + 28, 141, 64);
            if (Btn(r, h.name + "\n" + h.hp + " HP", h.id == S.hk, 16)) { S.hk = h.id; RebuildPreview(); }
        }

        // режим боя
        float my = hy + 116;
        Txt(lx + 14, my, 300, 24, "РЕЖИМ", 14, Gray);
        for (int i = 0; i < 3; i++)
            if (Btn(new Rect(lx + 14 + i * 199, my + 28, 190, 46), ModeShort[i], (int)S.mode == i))
            { S.mode = (GameMode)i; S.FixLimit(); }
        Txt(lx + 14, my + 80, lw - 28, 56, ModeDesc[(int)S.mode], 14, new Color(.85f, .9f, .97f), TextAnchor.UpperLeft, true);

        // выбор карты
        float my2 = my + 140;
        Txt(lx + 14, my2, 300, 24, "КАРТА", 14, Gray);
        for (int i = 0; i < Arena.Maps.Length; i++)
            if (Btn(new Rect(lx + 14 + i * 149, my2 + 26, 141, 40), Arena.Maps[i].name, S.map == i, 16)) S.map = i;
        Txt(lx + 14, my2 + 70, lw - 28, 40, Arena.Maps[S.map].desc, 13, new Color(.85f, .9f, .97f), TextAnchor.UpperLeft, true);

        // правая панель
        float rw = 500, rx = vw - rw - 24;
        Box(new Rect(rx, 100, rw, 330), Panel);
        var cw = Data.Weapon(S.wk); var ch = Data.Hull(S.hk);
        Txt(rx + 16, 108, rw - 32, 34, cw.name + "  на  " + ch.name, 24, Orange);
        Txt(rx + 16, 144, rw - 32, 44, cw.desc, 14, new Color(.85f, .9f, .97f), TextAnchor.UpperLeft, true);
        float bw = (rw - 48) / 2f;
        Bar(rx + 16, 196, bw, "Урон", cw.stD); Bar(rx + 32 + bw, 196, bw, "Броня (" + ch.hp + " HP)", ch.stA);
        Bar(rx + 16, 246, bw, "Скорострельность", cw.stR); Bar(rx + 32 + bw, 246, bw, "Скорость", ch.stS);
        Bar(rx + 16, 296, bw, "Дальность", cw.stG); Bar(rx + 32 + bw, 296, bw, "Манёвренность", ch.stM);
        Txt(rx + 16, 344, rw - 32, 76, ch.desc + "\nСУПЕР [E]: " + ch.sup + " — " + ch.supDesc, 14, Gray, TextAnchor.UpperLeft, true);

        Box(new Rect(rx, 444, rw, 306), Panel);
        Txt(rx + 16, 452, 300, 24, "НАСТРОЙКИ БОЯ", 14, Gray);
        Txt(rx + 16, 480, 300, 22, "Сложность ботов", 15, Color.white);
        for (int i = 0; i < 3; i++)
            if (Btn(new Rect(rx + 16 + i * 155, 506, 149, 38), Data.Diffs[i].name, S.diff == i, 15)) S.diff = i;
        int total = S.bots; if (S.mode != GameMode.DM && total % 2 == 0) total++;
        Txt(rx + 16, 556, rw - 32, 22, "Ботов: " + total + (S.mode != GameMode.DM ? "  (команды поровну)" : ""), 15, Color.white);
        S.bots = Mathf.RoundToInt(GUI.HorizontalSlider(new Rect(rx + 16, 584, rw - 32, 20), S.bots, 2, 12));
        Txt(rx + 16, 612, rw - 32, 22, Settings.LimitLabel(S.mode), 15, Color.white);
        var lim = Settings.Limits(S.mode);
        for (int i = 0; i < 3; i++)
            if (Btn(new Rect(rx + 16 + i * 155, 640, 149, 38), lim[i].ToString(), S.limit == lim[i], 16)) S.limit = lim[i];

        Txt(rx + 16, 688, rw - 32, 22, "Чувствительность мыши: " + S.sens.ToString("0.0"), 15, Color.white);
        S.sens = GUI.HorizontalSlider(new Rect(rx + 16, 716, rw - 32, 20), S.sens, .8f, 4.5f);
        if (Btn(new Rect(rx, 762, rw, 70), "В БОЙ", false, 30)) StartMatch();

        Txt(24, VH - 62, vw - 48, 50,
            "W/S — ехать вперёд/назад   A/D — поворот корпуса   Мышь — башня и камера   ЛКМ или Пробел — огонь\n1-4 — расходники (ремонт, x2 урон, защита, ускорение)   Tab — таблица   Esc — пауза   M — звук.   Шафт: держи ЛКМ/ПКМ — прицельный режим, при полном заряде отпусти — убивает с одного попадания.",
            14, Gray, TextAnchor.UpperLeft, true);
    }

    // ---------- HUD ----------
    void DrawHUD()
    {
        var p = player;
        var sorted = Sorted();
        bool team = S.mode != GameMode.DM;

        // красная вспышка при уроне
        if (p.hitFlash > 0)
        {
            float a = Mathf.Clamp01(p.hitFlash * 1.2f);
            var c = new Color(1f, 0, 0, a * .55f);
            Box(new Rect(0, 0, vw, 60), c); Box(new Rect(0, VH - 60, vw, 60), c);
            Box(new Rect(0, 0, 60, VH), c); Box(new Rect(vw - 60, 0, 60, VH), c);
        }
        // скоуп Шафта
        if (p.alive && p.w.type == WType.Shaft && p.charge > 0)
        {
            var c = new Color(0, 0, 0, p.charge * .7f);
            Box(new Rect(0, 0, vw, 90), c); Box(new Rect(0, VH - 90, vw, 90), c);
            Box(new Rect(0, 0, 160, VH), c); Box(new Rect(vw - 160, 0, 160, VH), c);
            bool ready = p.charge >= .9f;
            Color lc = ready ? new Color(1f, .25f, .25f, .95f) : new Color(1f, 1f, 1f, .6f);
            float cxx = vw / 2, cyy = VH / 2;
            Box(new Rect(cxx - 320, cyy - .5f, 280, 1f), lc); Box(new Rect(cxx + 40, cyy - .5f, 280, 1f), lc);
            Box(new Rect(cxx - .5f, cyy - 260, 1f, 220), lc); Box(new Rect(cxx - .5f, cyy + 40, 1f, 220), lc);
            Txt(cxx - 150, cyy + 60, 300, 24, ready ? "ЗАРЯЖЕН — ОГОНЬ!" : "Прицеливание " + Mathf.RoundToInt(p.charge * 100f) + "%", 16, ready ? new Color(1f, .3f, .3f) : Color.white, TextAnchor.MiddleCenter);
        }

        // метки над танками
        foreach (var t in tanks)
        {
            if (!t.alive || t == p) continue;
            Vector2 g;
            if (!W2G(M.V3(t.pos, 3.6f), out g)) continue;
            Color nc = Enemy(p, t) ? Enemy_Red : Ally_Green;
            float f = Mathf.Clamp01(t.hp / t.maxhp);
            Box(new Rect(g.x - 31, g.y - 1, 62, 8), new Color(0, 0, 0, .7f));
            Box(new Rect(g.x - 30, g.y, 60 * f, 6), nc);
            Txt(g.x - 80, g.y - 24, 160, 22, t.name, 14, nc, TextAnchor.MiddleCenter);
            if (Carrying(t)) Txt(g.x - 60, g.y - 46, 120, 22, "ФЛАГ!", 15, new Color(1f, .9f, .3f), TextAnchor.MiddleCenter);
            if (p.w.type == WType.Missile && p.lockT == t)
            {
                bool lk = p.lockTime >= p.w.lockTime;
                Txt(g.x - 80, g.y + 8, 160, 22, lk ? "ЦЕЛЬ ЗАХВАЧЕНА" : "ЗАХВАТ " + Mathf.RoundToInt(p.lockTime / p.w.lockTime * 100f) + "%", 14, lk ? new Color(1f, .3f, .3f) : Color.white, TextAnchor.MiddleCenter);
            }
        }
        // бонусы
        foreach (var pu in pus)
        {
            Vector2 g;
            if (!W2G(M.V3(pu.pos, pu.y + 1.8f), out g)) continue;
            Txt(g.x - 60, g.y - 14, 120, 28, Data.PUSym[(int)pu.type], 20, Data.PUCol[(int)pu.type], TextAnchor.MiddleCenter);
        }
        // точки
        foreach (var cp in cps)
        {
            Vector2 g;
            if (!W2G(M.V3(cp.pos, 9.5f), out g)) continue;
            Color c = cp.owner >= 0 ? Data.TeamCol(cp.owner) : Gray;
            Txt(g.x - 30, g.y - 20, 60, 36, cp.label, 30, c, TextAnchor.MiddleCenter);
            Box(new Rect(g.x - 41, g.y + 15, 82, 9), new Color(0, 0, 0, .7f));
            Box(new Rect(g.x - 40, g.y + 16, 40, 7), new Color(.29f, .66f, 1f, .3f));
            Box(new Rect(g.x, g.y + 16, 40, 7), new Color(1f, .29f, .29f, .3f));
            float k = cp.val;
            if (k < 0) Box(new Rect(g.x + k * 40, g.y + 16, -k * 40, 7), Data.TeamBlue);
            else Box(new Rect(g.x, g.y + 16, k * 40, 7), Data.TeamRed);
        }
        // флаги
        foreach (var f in flags)
        {
            Vector2 g;
            if (!W2G(M.V3(f.pos, 5.2f), out g)) continue;
            Txt(g.x - 60, g.y - 14, 120, 28, f.carrier != null ? "" : "ФЛАГ", 16, Data.TeamCol(f.team), TextAnchor.MiddleCenter);
        }
        // всплывающий урон
        foreach (var pp in pops)
        {
            Vector2 g;
            if (!W2G(pp.pos, out g)) continue;
            var c = pp.col; c.a = Mathf.Clamp01(pp.life * 2f);
            Txt(g.x - 80, g.y - 14, 160, 28, pp.txt, pp.big ? 24 : 19, c, TextAnchor.MiddleCenter);
        }

        // откуда прилетело
        if (p.alive && time - p.hitT < 1.2f)
        {
            float a = M.AngTo(p.pos, p.hitFrom) - camYaw;
            Vector2 dv = new Vector2(Mathf.Sin(a), -Mathf.Cos(a));
            float k = Mathf.Clamp01(1.2f - (time - p.hitT));
            for (int i = 0; i < 5; i++)
                Box(new Rect(vw / 2 + dv.x * (170 + i * 10) - 6, VH / 2 + dv.y * (170 + i * 10) - 6, 12 - i, 12 - i), new Color(1f, .15f, .1f, k));
        }
        // медаль за серию
        if (medalT > 0 && medal != null)
            Txt(0, 190, vw, 50, medal, 38, new Color(1f, .75f, .2f, Mathf.Clamp01(medalT * 2f)), TextAnchor.MiddleCenter);

        // верхняя панель
        float m = Mathf.Max(0, matchT);
        string ts = ((int)(m / 60f)).ToString() + ":" + ((int)(m % 60f)).ToString("00");
        float px = vw / 2 - 190;
        Box(new Rect(px, 10, 380, 52), new Color(.04f, .06f, .09f, .75f));
        Txt(px, 12, 380, 30, ts, 24, Color.white, TextAnchor.MiddleCenter);
        if (!team)
        {
            Txt(px, 38, 380, 22, "Ты: " + p.kills + "  ·  Лидер: " + sorted[0].kills + "  ·  До " + S.limit, 13, Gray, TextAnchor.MiddleCenter);
        }
        else
        {
            Txt(px + 8, 10, 140, 40, score[0].ToString(), 32, Data.TeamBlue, TextAnchor.MiddleLeft);
            Txt(px + 232, 10, 140, 40, score[1].ToString(), 32, Data.TeamRed, TextAnchor.MiddleRight);
            Txt(px, 38, 380, 22, (S.mode == GameMode.CTF ? "Захватов до " : "Очков до ") + S.limit, 13, Gray, TextAnchor.MiddleCenter);
            if (S.mode == GameMode.CTF && flags.Count == 2)
            {
                string a = flags[0].carrier != null ? "у врага!" : flags[0].atHome ? "дома" : "на земле";
                string b = flags[1].carrier != null ? (flags[1].carrier == p ? "у тебя!" : "у наших") : flags[1].atHome ? "на базе" : "на земле";
                Txt(px - 60, 66, 500, 24, "Наш флаг: " + a + "   ·   Флаг врага: " + b, 15, Color.white, TextAnchor.MiddleCenter);
            }
            else if (S.mode == GameMode.CP)
            {
                for (int i = 0; i < cps.Count; i++)
                {
                    Color c = cps[i].owner >= 0 ? Data.TeamCol(cps[i].owner) : Gray;
                    Box(new Rect(vw / 2 - 70 + i * 36, 68, 30, 26), new Color(0, 0, 0, .7f));
                    Txt(vw / 2 - 70 + i * 36, 68, 30, 26, cps[i].label, 18, c, TextAnchor.MiddleCenter);
                }
            }
        }

        // лента убийств
        for (int i = 0; i < feed.Count; i++)
        {
            var f = feed[i];
            float y = 16 + i * 26;
            float a = Mathf.Clamp01(f.t);
            string s;
            if (f.msg != null) s = f.msg;
            else if (f.a != null) s = f.a + "  [" + f.w + "]  " + f.v;
            else s = f.v + "  (" + f.w + ")";
            float w = 14 + s.Length * 8.2f;
            Box(new Rect(vw - 20 - w, y, w, 24), new Color(.04f, .06f, .09f, .7f * a));
            Color c = f.msg != null ? f.cv : (f.a != null ? f.ca : Color.white); c.a = a;
            Txt(vw - 20 - w, y, w, 24, s, 14, c, TextAnchor.MiddleCenter);
        }

        // низ: HP, оружие, эффекты
        float bw = 400, bx = vw / 2 - bw / 2, by = VH - 60;
        Box(new Rect(bx - 10, by - 34, bw + 20, 90), Panel);
        float hf = Mathf.Clamp01(p.hp / p.maxhp);
        Box(new Rect(bx, by, bw, 20), new Color(0, 0, 0, .7f));
        Box(new Rect(bx, by, bw * hf, 20), hf > .5f ? new Color(.24f, .86f, .42f) : hf > .25f ? new Color(1f, .76f, .23f) : new Color(1f, .29f, .23f));
        Txt(bx, by, bw, 20, Mathf.Max(0, Mathf.CeilToInt(p.hp)) + " / " + Mathf.RoundToInt(p.maxhp), 14, Color.white, TextAnchor.MiddleCenter);
        var w2 = p.w; float rf = 1f;
        if (w2.type == WType.Shaft) rf = p.cd > 0 ? 1f - p.cd / w2.cd : (p.charge > 0 ? p.charge : 1f);
        else if (w2.type == WType.Rail) rf = p.rc > 0 ? p.rc / w2.charge : (p.cd > 0 ? 1f - p.cd / w2.cd : 1f);
        else if (w2.type == WType.Vulcan) rf = p.spin;
        else if (w2.cd > 0) rf = p.cd > 0 ? 1f - p.cd / Mathf.Max(.01f, p.cdMax > 0 ? p.cdMax : w2.cd) : 1f;
        Txt(bx, by - 28, bw, 22, w2.name + "  ·  " + p.h.name + (w2.mag > 0 ? "  ·  патроны " + p.ammo + "/" + w2.mag : ""), 15, Orange);
        Box(new Rect(bx, by + 26, bw, 7), new Color(0, 0, 0, .7f));
        Box(new Rect(bx, by + 26, bw * Mathf.Clamp01(rf), 7), rf >= 1f ? new Color(1f, .84f, .3f) : Orange);
        float ex = bx;
        if (p.fxBurn > 0) Txt(ex, by - 78, 200, 34, "ГОРИШЬ!", 17, new Color(1f, .55f, .15f));
        else if (p.fxSlow > 0) Txt(ex, by - 78, 260, 34, "ЗАМОРОЖЕН! " + Mathf.RoundToInt(p.freeze * 100f) + "%", 17, new Color(.56f, .84f, 1f));

        // расходники: клавиши 1-4
        float sx = bx + bw + 30;
        for (int k = 0; k < 4; k++)
        {
            float x0 = sx + k * 76, y0 = VH - 96;
            Color pc = Data.PUCol[k];
            float act = k == 0 ? 0f : k == 1 ? p.fxDD : k == 2 ? p.fxArmor : p.fxSpeed;
            bool has = inv[k] > 0;
            Color dim = new Color(pc.r, pc.g, pc.b, .3f);
            Box(new Rect(x0, y0, 68, 80), Panel);
            Box(new Rect(x0, y0, 68, 3), has ? pc : dim);
            if (act > 0)
            {
                Box(new Rect(x0 - 2, y0 - 2, 72, 2), pc); Box(new Rect(x0 - 2, y0 + 80, 72, 2), pc);
                Box(new Rect(x0 - 2, y0, 2, 80), pc); Box(new Rect(x0 + 68, y0, 2, 80), pc);
            }
            Txt(x0, y0 + 6, 68, 30, Data.PUSym[k], 22, has ? pc : dim, TextAnchor.MiddleCenter);
            Txt(x0, y0 + 36, 68, 20, "x" + inv[k], 15, has ? Color.white : Gray, TextAnchor.MiddleCenter);
            Txt(x0, y0 + 56, 68, 20, "[" + (k + 1) + "]", 14, Orange, TextAnchor.MiddleCenter);
            if (act > 0) Box(new Rect(x0, y0 + 77, 68f * Mathf.Clamp01(act / Data.PUTime[k]), 3), pc);
        }

        {   // суперспособность корпуса: клавиша E
            float x0 = sx + 4 * 76 + 8, y0 = VH - 96; Color sc = p.h.supCol; bool rdy = p.sup >= 1f;
            Box(new Rect(x0, y0, 120, 80), Panel);
            Box(new Rect(x0, y0, 120, 3), rdy ? sc : new Color(sc.r, sc.g, sc.b, .3f));
            Txt(x0, y0 + 6, 120, 24, p.h.sup, 15, rdy ? sc : Gray, TextAnchor.MiddleCenter);
            Txt(x0, y0 + 32, 120, 22, rdy ? "ГОТОВО" : Mathf.RoundToInt(p.sup * 100f) + "%", 18, rdy ? Color.white : Gray, TextAnchor.MiddleCenter);
            Txt(x0, y0 + 56, 120, 20, "[E]", 14, Orange, TextAnchor.MiddleCenter);
            Box(new Rect(x0, y0 + 77, 120f * p.sup, 3), sc);
        }
        DrawMinimap(p);

        // прицел: кольцо в точке, куда летит выстрел
        if (p.alive)
        {
            Vector2 m2 = Muzzle(p), dir = M.Dir(p.tur);
            float rng = p.w.range > 0 ? p.w.range : 40f;
            float tw = Arena.RayWall(m2, m2 + dir * rng, 0f);
            float dist = float.IsPositiveInfinity(tw) ? rng : tw * rng;
            Vector2 g;
            float sz = p.w.type == WType.Shaft && p.charge > 0 ? 18f + (1f - p.charge) * 40f : 20f;
            if (p.w.type != WType.Mortar && W2G(M.V3(m2 + dir * dist, 1.4f), out g))
            {
                Color c = new Color(1f, 1f, 1f, .95f);
                if (p.w.type == WType.Shaft && p.charge > 0) c = new Color(1f, .3f, .3f, .95f);
                Box(new Rect(g.x - sz, g.y - 1, 2 * sz, 2), new Color(c.r, c.g, c.b, .0f));
                Ring(g, sz, c);
            }
            if (p.w.type == WType.Mortar)
            {
                Vector2 mt = MortarTarget(p);
                Vector2 gm;
                if (W2G(M.V3(mt, .3f), out gm))
                {
                    Ring(gm, 30f, new Color(1f, .62f, 0f, .95f)); Ring(gm, 16f, new Color(1f, .62f, 0f, .7f));
                    Txt(gm.x - 70, gm.y + 34, 140, 22, Mathf.RoundToInt((mt - p.pos).magnitude) + " м", 15, new Color(1f, .75f, .3f), TextAnchor.MiddleCenter);
                }
            }
            Vector2 cen = new Vector2(vw / 2, VH / 2);
            Box(new Rect(cen.x - 1.5f, cen.y - 1.5f, 3, 3), new Color(1f, 1f, 1f, .6f));
        }

        // смерть
        if (!p.alive && !ended)
        {
            Box(new Rect(0, VH / 2 - 70, vw, 130), new Color(0, 0, 0, .45f));
            Txt(0, VH / 2 - 62, vw, 50, p.killer != null && p.killer != p ? "Тебя уничтожил " + p.killer.name : "Ты сгорел", 34, new Color(1f, .54f, .48f), TextAnchor.MiddleCenter);
            Txt(0, VH / 2 - 8, vw, 36, "Возрождение через " + Mathf.Max(1, Mathf.CeilToInt(p.respT)), 22, Color.white, TextAnchor.MiddleCenter);
        }

        if (startHint > 0)
        {
            Color c = new Color(1f, 1f, 1f, Mathf.Clamp01(startHint));
            Txt(0, 110, vw, 30, "W/S — ехать · A/D — поворот корпуса · мышь — башня · ЛКМ — огонь · 1-4 — расходники · Tab — таблица", 18, c, TextAnchor.MiddleCenter);
            if (S.mode == GameMode.CTF) Txt(0, 140, vw, 30, "Ты за СИНИХ: укради красный флаг на востоке и принеси на свою базу", 18, c, TextAnchor.MiddleCenter);
            if (S.mode == GameMode.CP) Txt(0, 140, vw, 30, "Ты за СИНИХ: захватывай точки A-D — стой рядом с ними", 18, c, TextAnchor.MiddleCenter);
        }

        if (Inp.Held(K.Tab)) { Box(new Rect(vw / 2 - 260, 150, 520, 60 + tanks.Count * 28), new Color(.03f, .05f, .08f, .9f)); DrawTable(vw / 2 - 250, 156, 500, sorted); }
    }

    void Ring(Vector2 c, float r, Color col)
    {
        int n = 28;
        for (int i = 0; i < n; i++)
        {
            float a = i * M.TAU / n;
            Box(new Rect(c.x + Mathf.Cos(a) * r - 1.5f, c.y + Mathf.Sin(a) * r - 1.5f, 3, 3), col);
        }
        Box(new Rect(c.x - 1.5f, c.y - 1.5f, 3, 3), col);
    }

    void DrawMinimap(Tank p)
    {
        float ms = 2f, mw = Arena.W * ms, mh = Arena.H * ms, mx = 16, my = VH - mh - 16;
        Box(new Rect(mx - 4, my - 4, mw + 8, mh + 8), new Color(.03f, .05f, .08f, .8f));
        Box(new Rect(mx, my, mw, mh), new Color(.11f, .14f, .19f));
        for (int i = 0; i < Arena.walls.Count; i++)
        {
            var w = Arena.walls[i];
            if (w.x < 0 || w.y < 0 || w.x >= Arena.W || w.y >= Arena.H) continue;
            Box(new Rect(mx + w.x * ms, my + w.y * ms, w.w * ms, w.h * ms), new Color(.4f, .46f, .55f));
        }
        foreach (var cp in cps) Box(new Rect(mx + cp.pos.x * ms - 5, my + cp.pos.y * ms - 5, 10, 10), cp.owner >= 0 ? Data.TeamCol(cp.owner) : Gray);
        foreach (var f in flags) Box(new Rect(mx + f.pos.x * ms - 4, my + f.pos.y * ms - 4, 8, 8), Data.TeamCol(f.team));
        foreach (var pu in pus)
        {
            float sz = 4f;
            if (!pu.landed) { if (((int)(time * 4f) & 1) == 0) continue; sz = 8f; }
            Box(new Rect(mx + pu.pos.x * ms - sz / 2, my + pu.pos.y * ms - sz / 2, sz, sz), Data.PUCol[(int)pu.type]);
        }
        foreach (var t in tanks)
        {
            if (!t.alive) continue;
            Color c = t == p ? Color.white : (Enemy(p, t) ? Enemy_Red : Ally_Green);
            float s = t == p ? 7 : 5;
            Box(new Rect(mx + t.pos.x * ms - s / 2, my + t.pos.y * ms - s / 2, s, s), c);
        }
    }

    void DrawTable(float x, float y, float w, List<Tank> sorted)
    {
        Txt(x + 10, y, 300, 26, "ТАНКИСТ", 13, Gray);
        Txt(x + w - 200, y, 100, 26, "ФРАГИ", 13, Gray, TextAnchor.MiddleRight);
        Txt(x + w - 100, y, 90, 26, "СМЕРТИ", 13, Gray, TextAnchor.MiddleRight);
        for (int i = 0; i < sorted.Count; i++)
        {
            var t = sorted[i];
            float yy = y + 28 + i * 28;
            Color c = t == player ? new Color(1f, .84f, .3f) : Color.white;
            if (t.team >= 0) Box(new Rect(x + 4, yy + 6, 6, 16), Data.TeamCol(t.team));
            Txt(x + 16, yy, 320, 28, (i + 1) + ". " + t.name + "  ·  " + t.w.name, 16, c);
            Txt(x + w - 200, yy, 100, 28, t.kills.ToString(), 16, c, TextAnchor.MiddleRight);
            Txt(x + w - 100, yy, 90, 28, t.deaths.ToString(), 16, c, TextAnchor.MiddleRight);
        }
    }

    void DrawPause()
    {
        Box(new Rect(0, 0, vw, VH), new Color(0, 0, 0, .6f));
        var sorted = Sorted();
        float bw = 540, bh = 190 + sorted.Count * 28, bx = vw / 2 - bw / 2, by = VH / 2 - bh / 2;
        Box(new Rect(bx, by, bw, bh), new Color(.09f, .12f, .17f, .98f));
        Txt(bx, by + 10, bw, 44, "ПАУЗА", 32, Orange, TextAnchor.MiddleCenter);
        DrawTable(bx + 20, by + 62, bw - 40, sorted);
        float yy = by + bh - 76;
        if (Btn(new Rect(bx + 20, yy, 240, 52), "ПРОДОЛЖИТЬ", false, 18)) Resume();
        if (Btn(new Rect(bx + bw - 260, yy, 240, 52), "В АНГАР", false, 18)) EnterLobby();
    }

    void DrawEnd()
    {
        Box(new Rect(0, 0, vw, VH), new Color(0, 0, 0, .6f));
        var sorted = Sorted();
        string title, sub;
        if (S.mode == GameMode.DM)
        {
            bool win = sorted[0] == player;
            title = win ? "ПОБЕДА!" : "МАТЧ ОКОНЧЕН";
            sub = win ? "Ты порвал этих ботов, брат" : "Победитель: " + sorted[0].name;
        }
        else
        {
            if (score[0] > score[1]) { title = "ПОБЕДА СИНИХ!"; sub = "Счёт " + score[0] + " : " + score[1] + " — ты за синих, красавчик"; }
            else if (score[1] > score[0]) { title = "ПОБЕДА КРАСНЫХ"; sub = "Счёт " + score[0] + " : " + score[1] + " — в следующий раз возьмём своё"; }
            else { title = "НИЧЬЯ"; sub = "Счёт " + score[0] + " : " + score[1]; }
        }
        float bw = 560, bh = 230 + sorted.Count * 28, bx = vw / 2 - bw / 2, by = VH / 2 - bh / 2;
        Box(new Rect(bx, by, bw, bh), new Color(.09f, .12f, .17f, .98f));
        Txt(bx, by + 10, bw, 46, title, 34, Orange, TextAnchor.MiddleCenter);
        Txt(bx, by + 56, bw, 26, sub, 16, Gray, TextAnchor.MiddleCenter);
        DrawTable(bx + 20, by + 96, bw - 40, sorted);
        float yy = by + bh - 76;
        if (Btn(new Rect(bx + 20, yy, 250, 52), "РЕВАНШ", false, 18)) StartMatch();
        if (Btn(new Rect(bx + bw - 270, yy, 250, 52), "В АНГАР", false, 18)) EnterLobby();
    }
}
