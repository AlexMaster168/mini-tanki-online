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

    int onGuiCalls, txtCalls;
    void OnGUI()
    {
        onGuiCalls++;
        if (st == null) { st = new GUIStyle(GUI.skin.label); st.wordWrap = false; st.clipping = TextClipping.Overflow; }
        us = uiAudit ? 1f : Screen.height / VH;
        vw = uiAudit ? 1600f : Screen.width / us;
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
        if (uiAudit) { txtCalls++; Audit(w, h, s, wrap); }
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
        if (S.mode == GameMode.ARMS) { s.Sort((a, b) => b.lvl != a.lvl ? b.lvl.CompareTo(a.lvl) : b.kills.CompareTo(a.kills)); return s; }
        if (S.mode == GameMode.BR) { s.Sort((a, b) => a.alive != b.alive ? b.alive.CompareTo(a.alive) : a.place != b.place ? a.place.CompareTo(b.place) : b.kills.CompareTo(a.kills)); return s; }
        s.Sort((a, b) => b.kills != a.kills ? b.kills.CompareTo(a.kills) : a.deaths.CompareTo(b.deaths));
        return s;
    }

    // ---------- ангар ----------
    static readonly string[] ModeShort = { "Перестрелка", "Захват флага", "Точки", "Команды", "Король холма", "Гонка оружий", "Выбывание", "Выживание", "Джаггернаут", "Я — Джагер", "Джагеры: бой", "Кувалда", "Бомба", "Эскорт", "Футбол", "Зараза", "Кор. битва", "Охота VIP", "Жетоны", "Демон" };
    static readonly string[] ModeDesc =
    {
        "Каждый сам за себя. Первый набравший лимит убийств побеждает.",
        "Синие против красных. Укради флаг врага и принеси на свою базу — твой флаг при этом должен быть дома.",
        "Синие против красных. Стой на точках, чтобы захватить их: каждая даёт команде очко в секунду.",
        "Классический командный бой: синие против красных, побеждает команда, первой набравшая лимит убийств. Респавн сразу.",
        "Один холм на карте, он каждые 40 с переезжает. Держи его командой — очки идут, пока холм твой.",
        "Все против всех, оружие у всех одинаковое. Каждое убийство даёт следующее оружие в цепочке — кто первым пройдёт все уровни, тот победил.",
        "Раундами без возрождения. Раунд выигрывает команда, у которой остался хоть один живой танк. Победа — по раундам.",
        "Ты и союзники против волн врагов. Волны всё больше и злее, у команды общий запас жизней. Продержись до последней волны.",
        "Джагер стреляет рельсой (одно попадание = килл любого) и умеет зацепить сразу всех врагов и накрыть ракетами. Заваль его всем миром, пока не вышло время!",
        "Ты — Джаггернаут. ЛКМ: рельса, убивает с одного попадания. ПКМ: наведись на всех врагов разом и накрой ракетами. E: полное лечение. Броня в 2 раза, иммунитет к огню и заморозке.",
        "У каждой команды свой Джаггернаут. Береги своего и вали вражеского: каждое убийство джагера — очко команде. Джагер возрождается через 8 с.",
        "Все против всех, и у всех только кувалды. Подъезжай вплотную и бей: удар отбрасывает и оглушает. Первый до лимита убийств побеждает.",
        "Атака и защита по раундам. Атакующие берут бомбу на своей базе, тащат к базе врага и закладывают (5 с). Защитники обезвреживают за 6 с, иначе взрыв через 30 с. Стороны меняются каждый раунд.",
        "Атакующие толкают груз по карте к базе врага: он едет, пока рядом только атакующие. Защитники его останавливают. Стороны меняются каждый раунд.",
        "Футбол на танках: подбери мяч (просто подъедь), довези до ворот врага или отдай пас союзнику клавишей F. Врага с мячом можно таранить, чтобы отобрать. Мяч отскакивает от стен.",
        "Двое заражённых с когтями охотятся на всех. Убитый выживший сам становится заразой и охотится за бывшими союзниками. Выжившие побеждают, если кто-то продержится до конца таймера.",
        "Все против всех, одна жизнь. Зона сужается, снаружи горит броня. Дропа втрое больше, с каждого убитого падает лут. Последний живой — победитель.",
        "У каждой команды свой VIP с двойной бронёй. Защищай своего, вали чужого: каждый убитый VIP — очко. После смерти VIP назначают нового.",
        "Командный бой с жетонами: с убитого падает жетон. Подобрал вражеский — очко команде. Подобрал свой — отнял очко у врага. Жетон живёт 25 с.",
        "Рейд на босса: все вместе против огромного Демона. Он летает над стенами, плюётся адским пламенем, вызывает метеоры, бьёт по земле и призывает бесов. На трети HP впадает в ярость."
    };

    // ---------- гараж: краски, скины, дроны, устройства, защитные модули ----------
    void DrawGarage()
    {
        Txt(30, 14, 700, 50, "ГАРАЖ", 42, Orange);
        Txt(32, 62, 900, 24, "Краски, скины, дрон, устройство для орудия и защитные модули", 16, Gray);
        if (Btn(new Rect(vw - 24 - 240, 24, 240, 56), "НАЗАД", false, 24)) { garage = false; S.Save(); return; }
        float lx = 24, ly = 100, lw = 800;
        Box(new Rect(lx, ly, lw, 756), Panel);
        float y = ly + 8;
        Txt(lx + 14, y, lw - 28, 22, "КРАСКА  —  " + Data.PaintNames[S.paint], 14, Gray);
        for (int i = 0; i < Data.Paints.Length; i++)
        {
            var r = new Rect(lx + 14 + i * 62, y + 26, 56, 40);
            if (Btn(r, "", S.paint == i)) { S.paint = i; RebuildPreview(); }
            Box(new Rect(r.x + 6, r.y + 6, r.width - 12, r.height - 12), Data.Paints[i]);
        }
        y += 82;
        Txt(lx + 14, y, lw - 28, 22, "СКИН  —  " + Data.SkinDesc[S.skin], 14, Gray);
        for (int i = 0; i < Data.SkinNames.Length; i++)
            if (Btn(new Rect(lx + 14 + i * 152, y + 26, 146, 38), Data.SkinNames[i], S.skin == i, 15)) { S.skin = i; RebuildPreview(); }
        y += 80;
        Txt(lx + 14, y, lw - 28, 22, "ДРОН  —  " + Data.DroneDesc[S.drone], 14, Gray);
        for (int i = 0; i < Data.DroneNames.Length; i++)
            if (Btn(new Rect(lx + 14 + i * 126, y + 26, 120, 38), Data.DroneNames[i], S.drone == i, 14)) S.drone = i;
        y += 80;
        Txt(lx + 14, y, lw - 28, 22, "УСТРОЙСТВО  —  " + Data.AugDesc[S.aug], 14, Gray);
        for (int i = 0; i < Data.AugNames.Length; i++)
            if (Btn(new Rect(lx + 14 + (i % 7) * 108, y + 26 + (i / 7) * 44, 102, 38), Data.AugNames[i], S.aug == i, 12)) S.aug = i;
        y += 26 + Mathf.CeilToInt(Data.AugNames.Length / 7f) * 44 + 10;
        var ps = ParseProt(S.prot);
        Txt(lx + 14, y, lw - 28, 22, "ЗАЩИТНЫЕ МОДУЛИ  —  -30% урона от выбранных орудий (выбрано " + ps.Count + " из 3)", 14, Gray);
        for (int i = 0; i < Data.Weapons.Length; i++)
        {
            var w = Data.Weapons[i];
            var r = new Rect(lx + 14 + (i % 6) * 126, y + 26 + (i / 6) * 44, 120, 38);
            if (Btn(r, w.name, ps.Contains(w.id), 14))
            {
                if (ps.Contains(w.id)) ps.Remove(w.id); else if (ps.Count < 3) ps.Add(w.id);
                S.prot = string.Join(",", ps);
            }
        }
        Txt(lx + 14, ly + 690, lw - 28, 34, "Дрон и устройство действуют в любом режиме. Боты тоже получают случайные дроны, скины, устройства и модули.", 13, Gray, TextAnchor.UpperLeft, true);
    }

    void DrawLobby()
    {
        if (garage) { DrawGarage(); return; }
        Txt(30, 14, 700, 50, "MINI TANKI", 42, Orange);
        Txt(32, 62, 900, 24, "Ангар: выбери орудие, корпус и режим боя", 16, Gray);
        if (Btn(new Rect(vw - 24 - 240, 24, 240, 56), "ГАРАЖ", false, 24)) garage = true;

        // левая панель
        float lx = 24, ly = 100, lw = 620;
        Box(new Rect(lx, ly, lw, 730), Panel);
        Txt(lx + 14, ly + 8, 300, 24, "ОРУДИЕ", 14, Gray);
        if (S.mode == GameMode.ARMS) Txt(lx + 90, ly + 8, 520, 24, "Оружие выдаётся за убийства, выбор ниже не действует", 13, Orange);
        if (S.mode == GameMode.JUGG) Txt(lx + 90, ly + 8, 520, 24, "Ты охотник: бей Джагернаута командой", 13, Orange);
        if (S.mode == GameMode.SLEDGE) Txt(lx + 90, ly + 8, 520, 24, "В этом режиме у всех Кувалды, выбор орудия не действует", 13, Orange);
        if (S.mode == GameMode.JUGP) Txt(lx + 90, ly + 8, 520, 24, "Ты — Джаггернаут: выбор орудия и корпуса не нужен", 13, Orange);
        if (S.mode == GameMode.INFECT) Txt(lx + 90, ly + 8, 520, 24, "Если тебя заразят — орудие сменится на когти", 13, Orange);
        if (S.mode == GameMode.DEMON) Txt(lx + 90, ly + 8, 520, 24, "Рейд: ты и боты против Демона", 13, Orange);
        for (int i = 0; i < Data.Weapons.Length; i++)
        {
            var w = Data.Weapons[i];
            var r = new Rect(lx + 14 + (i % 8) * 74, ly + 34 + (i / 8) * 46, 70, 42);
            if (Btn(r, w.name, w.id == S.wk, 12)) { S.wk = w.id; RebuildPreview(); }
        }
        float hy = ly + 34 + 3 * 46 + 6;
        Txt(lx + 14, hy, 300, 24, "КОРПУС", 14, Gray);
        for (int i = 0; i < Data.Hulls.Length; i++)
        {
            var h = Data.Hulls[i];
            var r = new Rect(lx + 14 + (i % 6) * 99, hy + 26 + (i / 6) * 50, 95, 46);
            if (Btn(r, h.name + "\n" + h.hp + " HP", h.id == S.hk, 12)) { S.hk = h.id; RebuildPreview(); }
        }

        // режим боя
        float my = hy + 26 + 2 * 50 + 6;
        Txt(lx + 14, my, 300, 24, "РЕЖИМ", 14, Gray);
        for (int i = 0; i < ModeShort.Length; i++)
            if (Btn(new Rect(lx + 14 + (i % 7) * 85, my + 26 + (i / 7) * 38, 81, 34), ModeShort[i], (int)S.mode == i, 11))
            { S.mode = (GameMode)i; S.FixLimit(); }
        Txt(lx + 14, my + 26 + 3 * 38 + 2, lw - 28, 58, ModeDesc[(int)S.mode], 13, new Color(.85f, .9f, .97f), TextAnchor.UpperLeft, true);

        // выбор карты
        float my2 = my + 26 + 3 * 38 + 64;
        Txt(lx + 14, my2, 300, 24, "КАРТА", 14, Gray);
        for (int i = 0; i < Arena.Maps.Length; i++)
            if (Btn(new Rect(lx + 14 + (i % 6) * 99, my2 + 26 + (i / 6) * 34, 95, 30), Arena.Maps[i].name, S.map == i, 12)) S.map = i;
        Txt(lx + 14, my2 + 26 + 3 * 34 + 2, lw - 28, 36, Arena.Maps[S.map].desc, 13, new Color(.85f, .9f, .97f), TextAnchor.UpperLeft, true);

        // правая панель
        float rw = 500, rx = vw - rw - 24;
        Box(new Rect(rx, 100, rw, 340), Panel);
        var cw = Data.Weapon(S.wk); var ch = Data.Hull(S.hk);
        Txt(rx + 16, 108, rw - 32, 34, cw.name + "  на  " + ch.name, 24, Orange);
        Txt(rx + 16, 142, rw - 32, 68, cw.desc, 13, new Color(.85f, .9f, .97f), TextAnchor.UpperLeft, true);
        float bw = (rw - 48) / 2f;
        Bar(rx + 16, 214, bw, "Урон", cw.stD); Bar(rx + 32 + bw, 214, bw, "Броня (" + ch.hp + " HP)", ch.stA);
        Bar(rx + 16, 258, bw, "Скорострельность", cw.stR); Bar(rx + 32 + bw, 258, bw, "Скорость", ch.stS);
        Bar(rx + 16, 302, bw, "Дальность", cw.stG); Bar(rx + 32 + bw, 302, bw, "Манёвренность", ch.stM);
        Txt(rx + 16, 346, rw - 32, 92, ch.desc + "\nСУПЕР [E]: " + ch.sup + " — " + ch.supDesc, 14, Gray, TextAnchor.UpperLeft, true);

        Box(new Rect(rx, 448, rw, 302), Panel);
        Txt(rx + 16, 452, 300, 24, "НАСТРОЙКИ БОЯ", 14, Gray);
        Txt(rx + 16, 480, 300, 22, "Сложность ботов", 15, Color.white);
        for (int i = 0; i < 3; i++)
            if (Btn(new Rect(rx + 16 + i * 155, 506, 149, 38), Data.Diffs[i].name, S.diff == i, 15)) S.diff = i;
        int total = S.bots; if (Settings.IsTeam(S.mode) && S.mode != GameMode.INFECT && S.mode != GameMode.DEMON && total % 2 == 0) total++;
        if (S.mode == GameMode.JUGP) Txt(rx + 16, 556, rw - 32, 22, "Врагов-ботов: " + Mathf.Max(4, S.bots) + "  (все против тебя)", 15, Color.white);
        else if (S.mode == GameMode.JUGG) Txt(rx + 16, 556, rw - 32, 22, "Охотников-ботов: " + Mathf.Max(2, S.bots) + "  (все против джагера)", 15, Color.white);
        else if (S.mode == GameMode.SURV) Txt(rx + 16, 556, rw - 32, 22, "Союзников-ботов: " + Mathf.Max(1, S.bots / 2) + "  (враги идут волнами)", 15, Color.white);
        else if (S.mode == GameMode.DEMON) Txt(rx + 16, 556, rw - 32, 22, "Охотников-ботов: " + S.bots + "  (все против демона)", 15, Color.white);
        else if (S.mode == GameMode.INFECT) Txt(rx + 16, 556, rw - 32, 22, "Ботов: " + S.bots + "  (заражённых на старте: " + Mathf.Max(1, (S.bots + 1) / 5) + ")", 15, Color.white);
        else Txt(rx + 16, 556, rw - 32, 22, "Ботов: " + total + (Settings.IsTeam(S.mode) ? "  (команды поровну)" : ""), 15, Color.white);
        S.bots = Mathf.RoundToInt(GUI.HorizontalSlider(new Rect(rx + 16, 584, rw - 32, 20), S.bots, 2, 12));
        Txt(rx + 16, 612, rw - 32, 22, Settings.LimitLabel(S.mode), 15, Color.white);
        var lim = Settings.Limits(S.mode);
        for (int i = 0; i < 3; i++)
            if (Btn(new Rect(rx + 16 + i * 155, 640, 149, 38), lim[i].ToString(), S.limit == lim[i], 16)) S.limit = lim[i];

        Txt(rx + 16, 688, rw - 32, 22, "Чувствительность мыши: " + S.sens.ToString("0.0"), 15, Color.white);
        S.sens = GUI.HorizontalSlider(new Rect(rx + 16, 716, rw - 32, 20), S.sens, .8f, 4.5f);
        if (Btn(new Rect(rx, 762, rw, 70), "В БОЙ", false, 30)) StartMatch();

        Txt(24, VH - 66, vw - 48, 62,
            "W/S — ехать вперёд/назад   A/D — поворот корпуса   Мышь или Z/X — башня, C — башня прямо   ЛКМ или Пробел — огонь\n1-4 — расходники, Q — полный заряд овердрайва, 5-9 — гранаты: держи клавишу — прицел (наклон камеры = дальность), отпусти — бросок   Tab — таблица   Esc — пауза   M — звук.   Шафт: держи ЛКМ/ПКМ — прицельный режим, при полном заряде отпусти — убивает с одного попадания.",
            14, Gray, TextAnchor.UpperLeft, true);
    }

    // ---------- HUD ----------
    void DrawHUD()
    {
        var p = player;
        var sorted = Sorted();
        bool team = Settings.IsTeam(S.mode);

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
            if (p.w.id == "gauss")
            {
                bool sv = GaussLocked(p);
                string gs = sv ? "ЦЕЛЬ СВЕДЕНА — взрыв 6 м" : p.lockT != null ? "СВЕДЕНИЕ " + Mathf.RoundToInt(Mathf.Clamp01(p.lockTime / GAUSS_LOCK) * 100f) + "%" : "держи врага в перекрестии";
                Txt(cxx - 170, cyy + 86, 340, 22, gs, 15, sv ? new Color(.4f, 1f, .7f) : new Color(1f, 1f, 1f, .75f), TextAnchor.MiddleCenter);
                Vector2 lg;
                if (p.lockT != null && p.lockT.alive && W2G(M.V3(p.lockT.pos, 1.4f + p.lockT.lift), out lg))
                    Ring(lg, sv ? 26f : 40f - 14f * Mathf.Clamp01(p.lockTime / GAUSS_LOCK), sv ? new Color(.4f, 1f, .7f) : new Color(1f, 1f, 1f, .8f));
            }
        }

        if (nadeAim >= 0 && p.alive)
        {
            int nk = nadeAim - 4; Vector2 tp = NadeAim(p), g0, g1;
            if (W2G(M.V3(tp, .3f), out g0) && W2G(M.V3(tp + new Vector2(NadeRadius(nk), 0), .3f), out g1))
            {
                Color nc = Data.NadeCols[nk]; float rpx = Mathf.Max(16f, (g1 - g0).magnitude);
                Ring(g0, rpx, new Color(nc.r, nc.g, nc.b, .9f)); Ring(g0, 6f, nc);
                Txt(g0.x - 130, g0.y + rpx + 4, 260, 22, Data.NadeNames[nk] + "  ·  " + Mathf.RoundToInt((tp - p.pos).magnitude) + " м  ·  отпусти клавишу — бросок", 14, nc, TextAnchor.MiddleCenter);
            }
        }
        if (S.mode == GameMode.FOOTBALL)
        {
            Vector2 fg;
            if (W2G(M.V3(GoalPos(1 - p.team), 4.5f), out fg)) Txt(fg.x - 70, fg.y - 14, 140, 26, "ВОРОТА ВРАГА", 16, Enemy_Red, TextAnchor.MiddleCenter);
            if (W2G(M.V3(GoalPos(p.team), 4.5f), out fg)) Txt(fg.x - 70, fg.y - 14, 140, 26, "НАШИ ВОРОТА", 16, Ally_Green, TextAnchor.MiddleCenter);
            if (ballCarrier != p && W2G(M.V3(ballPos, 2.6f), out fg)) Txt(fg.x - 60, fg.y - 14, 120, 26, "МЯЧ", 18, Color.white, TextAnchor.MiddleCenter);
        }
        if (S.mode == GameMode.BOMB || S.mode == GameMode.PAYLOAD)
        {
            Vector2 mg;
            if (S.mode == GameMode.BOMB)
            {
                if (W2G(M.V3(SitePos, 3.5f), out mg)) Txt(mg.x - 60, mg.y - 14, 120, 26, "ТОЧКА", 18, Data.TeamCol(1 - atkTeam), TextAnchor.MiddleCenter);
                if (bombCarrier == null && !bombPlanted && W2G(M.V3(bombPos, 2.6f), out mg)) Txt(mg.x - 60, mg.y - 14, 120, 26, "БОМБА", 18, new Color(1f, .3f, .2f), TextAnchor.MiddleCenter);
            }
            else if (W2G(M.V3(CartPos, 4f), out mg)) Txt(mg.x - 60, mg.y - 14, 120, 26, "ГРУЗ", 18, Data.TeamCol(atkTeam), TextAnchor.MiddleCenter);
        }
        if (S.mode == GameMode.TAGS)
            foreach (var tg in tags)
            {
                Vector2 tgp;
                if (W2G(M.V3(tg.pos, 2.6f), out tgp)) Txt(tgp.x - 60, tgp.y - 14, 120, 24, tg.team == p.team ? "СВОЙ ЖЕТОН" : "ЖЕТОН", 14, Data.TeamCol(tg.team), TextAnchor.MiddleCenter);
            }
        // метки над танками
        foreach (var t in tanks)
        {
            if (!t.alive || t == p) continue;
            if (t.stealthT > 0 && Enemy(p, t) && (t.pos - p.pos).magnitude > 9f) continue;   // стелс Хорнета
            Vector2 g;
            if (!W2G(M.V3(t.pos, 3.6f + t.lift + (t.isDemon ? 2.5f : 0f)), out g)) continue;
            Color nc = Enemy(p, t) ? Enemy_Red : Ally_Green;
            float f = Mathf.Clamp01(t.hp / t.maxhp);
            Box(new Rect(g.x - 31, g.y - 1, 62, 8), new Color(0, 0, 0, .7f));
            Box(new Rect(g.x - 30, g.y, 60 * f, 6), nc);
            Txt(g.x - 80, g.y - 24, 160, 22, t.name, 14, nc, TextAnchor.MiddleCenter);
            if (Enemy(p, t) && reveal[p.team >= 0 ? p.team : 2] > 0)
            {
                Ring(new Vector2(g.x, g.y + 34), 28f, new Color(1f, .2f, .15f, .9f));
                Txt(g.x - 40, g.y + 52, 80, 20, Mathf.RoundToInt((t.pos - p.pos).magnitude) + " м", 13, Enemy_Red, TextAnchor.MiddleCenter);
            }
            if (t.vip) Txt(g.x - 60, g.y - 46, 120, 22, "VIP", 17, Data.VipCol, TextAnchor.MiddleCenter);
            if (p.locks.Contains(t)) Txt(g.x - 80, g.y + 8, 160, 22, "ЦЕЛЬ " + (p.locks.IndexOf(t) + 1) + " ЗАХВАЧЕНА", 14, new Color(1f, .3f, .3f), TextAnchor.MiddleCenter);
            if (Carrying(t)) Txt(g.x - 60, g.y - 46, 120, 22, (bombCarrier == t ? "БОМБА!" : ballCarrier == t ? "С МЯЧОМ" : "ФЛАГ!"), 15, new Color(1f, .9f, .3f), TextAnchor.MiddleCenter);
            if (p.w.type == WType.Missile && p.lockT == t)
            {
                bool lk = p.w.id != "scorpion" && p.lockTime >= p.w.lockTime;
                if (p.w.id == "scorpion") { Txt(g.x - 80, g.y + 28, 160, 22, "ЗАХВАТ " + (p.locks.Count + 1) + "/3  " + Mathf.RoundToInt(Mathf.Clamp01(p.lockTime / (p.w.lockTime * (p.locks.Count == 0 ? 1f : .5f))) * 100f) + "%", 14, Color.white, TextAnchor.MiddleCenter); continue; }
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
            Txt(g.x - 150, g.y - 14, 300, 28, pp.txt, pp.big ? 24 : 19, c, TextAnchor.MiddleCenter);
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
            if (S.mode == GameMode.ARMS) Txt(px, 38, 380, 22, "Уровень " + (p.lvl + 1) + " / " + S.limit + "  ·  Лидер: ур. " + (sorted[0].lvl + 1), 13, Gray, TextAnchor.MiddleCenter);
            else if (S.mode == GameMode.BR)
            {
                float zl = ZoneShrinkLeft;
                Txt(px, 38, 380, 22, "Живых: " + AliveCount() + "  ·  убил " + p.kills + "  ·  " + (zl > 0 ? "зона сужается " + Mathf.CeilToInt(zl) + " с" : "финальная зона"), 13, Gray, TextAnchor.MiddleCenter);
                if (p.alive && !InZone(p.pos)) Txt(0, 150, vw, 36, "ТЫ ВНЕ ЗОНЫ — ВОЗВРАЩАЙСЯ!", 26, new Color(1f, .3f, .2f, .6f + .4f * Mathf.Sin(time * 8f)), TextAnchor.MiddleCenter);
            }
            else Txt(px, 38, 380, 22, "Ты: " + p.kills + "  ·  Лидер: " + sorted[0].kills + "  ·  До " + S.limit, 13, Gray, TextAnchor.MiddleCenter);
        }
        else
        {
            if (S.mode == GameMode.JUGP)
            {
                Txt(px + 8, 10, 140, 40, player.kills.ToString(), 32, Data.TeamBlue, TextAnchor.MiddleLeft);
                Txt(px, 38, 380, 22, "КИЛЛЫ  ·  цель " + S.limit + "  ·  серия " + player.streak, 13, Gray, TextAnchor.MiddleCenter);
                float pf = Mathf.Clamp01(player.hp / player.maxhp);
                Box(new Rect(vw / 2 - 200, 68, 400, 14), new Color(0, 0, 0, .75f));
                Box(new Rect(vw / 2 - 198, 70, 396 * pf, 10), Data.TeamBlue);
            }
            else if (S.mode == GameMode.FOOTBALL)
            {
                Txt(px + 8, 10, 140, 40, score[0].ToString(), 32, Data.TeamBlue, TextAnchor.MiddleLeft);
                Txt(px + 232, 10, 140, 40, score[1].ToString(), 32, Data.TeamRed, TextAnchor.MiddleRight);
                string fb = ballCarrier == p ? "МЯЧ У ТЕБЯ — F пас" : ballCarrier == null ? "мяч свободен" : ballCarrier.team == p.team ? "мяч у наших" : "мяч у врага";
                Txt(px, 38, 380, 22, "Голов до " + S.limit + "  ·  " + fb, 13, Gray, TextAnchor.MiddleCenter);
            }
            else if (S.mode == GameMode.BOMB || S.mode == GameMode.PAYLOAD)
            {
                Txt(px + 8, 10, 140, 40, score[0].ToString(), 32, Data.TeamBlue, TextAnchor.MiddleLeft);
                Txt(px + 232, 10, 140, 40, score[1].ToString(), 32, Data.TeamRed, TextAnchor.MiddleRight);
                string adRole = p.team == atkTeam ? "АТАКА" : "ЗАЩИТА", adSt;
                if (S.mode == GameMode.BOMB)
                    adSt = bombPlanted ? "БОМБА ЗАЛОЖЕНА " + Mathf.CeilToInt(fuse) + " с" : bombCarrier == p ? "БОМБА У ТЕБЯ" : bombCarrier != null ? (bombCarrier.team == p.team ? "бомба у наших" : "бомба у врага") : "бомба на земле";
                else adSt = "ГРУЗ " + Mathf.RoundToInt(cartS / cartTotal * 100f) + "%";
                Txt(px, 38, 380, 22, "Раунд " + round + "  ·  " + adRole + "  ·  " + adSt + (roundEnding || bombPlanted ? "" : "  ·  " + Mathf.CeilToInt(adT) + " с"), 13, Gray, TextAnchor.MiddleCenter);
                if (S.mode == GameMode.BOMB && !roundEnding)
                {
                    float advp = bombPlanted ? defuseProg : plantProg;
                    if (advp > 0)
                    {
                        Box(new Rect(vw / 2 - 150, 68, 300, 16), new Color(0, 0, 0, .75f));
                        Box(new Rect(vw / 2 - 148, 70, 296 * advp, 12), bombPlanted ? Data.TeamCol(1 - atkTeam) : Data.TeamCol(atkTeam));
                        Txt(vw / 2 - 150, 66, 300, 20, bombPlanted ? "ОБЕЗВРЕЖИВАНИЕ" : "ЗАКЛАДКА БОМБЫ", 12, Color.white, TextAnchor.MiddleCenter);
                    }
                }
            }
            else if (S.mode == GameMode.JTEAM)
            {
                Txt(px + 8, 10, 140, 40, score[0].ToString(), 32, Data.TeamBlue, TextAnchor.MiddleLeft);
                Txt(px + 232, 10, 140, 40, score[1].ToString(), 32, Data.TeamRed, TextAnchor.MiddleRight);
                Txt(px, 38, 380, 22, "Вали вражеского джагера  ·  до " + S.limit, 13, Gray, TextAnchor.MiddleCenter);
                float bf = jugg != null && jugg.alive ? Mathf.Clamp01(jugg.hp / jugg.maxhp) : 0f, rjf = jugg2 != null && jugg2.alive ? Mathf.Clamp01(jugg2.hp / jugg2.maxhp) : 0f;
                Box(new Rect(vw / 2 - 262, 68, 256, 16), new Color(0, 0, 0, .75f)); Box(new Rect(vw / 2 - 260, 70, 252 * bf, 12), Data.TeamBlue);
                Box(new Rect(vw / 2 + 6, 68, 256, 16), new Color(0, 0, 0, .75f)); Box(new Rect(vw / 2 + 8, 70, 252 * rjf, 12), Data.TeamRed);
            }
            else if (S.mode == GameMode.JUGG)
            {
                float jf = jugg != null ? Mathf.Clamp01(jugg.hp / jugg.maxhp) : 0f;
                Box(new Rect(vw / 2 - 260, 68, 520, 22), new Color(0, 0, 0, .75f));
                Box(new Rect(vw / 2 - 258, 70, 516 * jf, 18), new Color(.9f, .15f, .1f));
                Txt(vw / 2 - 260, 68, 520, 22, "ДЖАГЕРНАУТ   " + (jugg != null ? Mathf.CeilToInt(jugg.hp) : 0) + " / " + (jugg != null ? Mathf.CeilToInt(jugg.maxhp) : 0), 14, Color.white, TextAnchor.MiddleCenter);
                Txt(px, 38, 380, 22, "Завалите джагера, пока не вышло время", 13, Gray, TextAnchor.MiddleCenter);
            }
            else if (S.mode == GameMode.INFECT)
            {
                Txt(px + 8, 10, 160, 40, "выжили " + score[0], 22, Data.TeamBlue, TextAnchor.MiddleLeft);
                Txt(px + 212, 10, 160, 40, "зараза " + score[1], 22, Data.ZombieCol, TextAnchor.MiddleRight);
                Txt(px, 38, 380, 22, p.zombie ? "ТЫ ЗАРАЗА: догони выживших" : "Продержись до конца таймера", 13, Gray, TextAnchor.MiddleCenter);
            }
            else if (S.mode == GameMode.DEMON)
            {
                float df = demon != null ? Mathf.Clamp01(demon.hp / demon.maxhp) : 0f;
                Box(new Rect(vw / 2 - 260, 68, 520, 22), new Color(0, 0, 0, .75f));
                Box(new Rect(vw / 2 - 258, 70, 516 * df, 18), demonPhase >= 2 ? new Color(1f, .15f, .05f) : new Color(.75f, .2f, .1f));
                for (int k = 1; k <= 2; k++) Box(new Rect(vw / 2 - 258 + 516 * (k / 3f), 70, 2, 18), new Color(1f, 1f, 1f, .5f));
                Txt(vw / 2 - 260, 68, 520, 22, "ДЕМОН   " + (demon != null ? Mathf.CeilToInt(demon.hp) : 0) + " / " + (demon != null ? Mathf.CeilToInt(demon.maxhp) : 0) + (demonPhase >= 2 ? "   ЯРОСТЬ" : ""), 14, Color.white, TextAnchor.MiddleCenter);
                Txt(px, 38, 380, 22, "Фаза " + (demonPhase + 1) + " / 3  ·  уходи из огненных кругов", 13, Gray, TextAnchor.MiddleCenter);
            }
            else if (S.mode == GameMode.VIP || S.mode == GameMode.TAGS)
            {
                Txt(px + 8, 10, 140, 40, score[0].ToString(), 32, Data.TeamBlue, TextAnchor.MiddleLeft);
                Txt(px + 232, 10, 140, 40, score[1].ToString(), 32, Data.TeamRed, TextAnchor.MiddleRight);
                Txt(px, 38, 380, 22, (S.mode == GameMode.VIP ? "Убитых VIP до " : "Жетонов до ") + S.limit, 13, Gray, TextAnchor.MiddleCenter);
            }
            else if (S.mode == GameMode.SURV)
            {
                Txt(px + 8, 10, 140, 40, "жизни " + lives, 24, Data.TeamBlue, TextAnchor.MiddleLeft);
                Txt(px + 232, 10, 140, 40, "врагов " + CountAlive(1), 24, Data.TeamRed, TextAnchor.MiddleRight);
                Txt(px, 38, 380, 22, waveT > 0 ? "Волна " + (wave + 1) + " через " + Mathf.CeilToInt(waveT) : "ВОЛНА " + wave + " / " + S.limit, 13, Gray, TextAnchor.MiddleCenter);
            }
            else
            {
                Txt(px + 8, 10, 140, 40, score[0].ToString(), 32, Data.TeamBlue, TextAnchor.MiddleLeft);
                Txt(px + 232, 10, 140, 40, score[1].ToString(), 32, Data.TeamRed, TextAnchor.MiddleRight);
                string goal = S.mode == GameMode.CTF ? "Захватов до " : S.mode == GameMode.TDM ? "Убийств до " : S.mode == GameMode.ELIM ? "Раунд " + round + "  ·  раундов до " : "Очков до ";
                Txt(px, 38, 380, 22, goal + S.limit, 13, Gray, TextAnchor.MiddleCenter);
            }
            if (S.mode == GameMode.CTF && flags.Count == 2)
            {
                string a = flags[0].carrier != null ? "у врага!" : flags[0].atHome ? "дома" : "на земле";
                string b = flags[1].carrier != null ? (flags[1].carrier == p ? "у тебя!" : "у наших") : flags[1].atHome ? "на базе" : "на земле";
                Txt(px - 60, 66, 500, 24, "Наш флаг: " + a + "   ·   Флаг врага: " + b, 15, Color.white, TextAnchor.MiddleCenter);
            }
            else if (S.mode == GameMode.CP || S.mode == GameMode.KOTH)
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
        else if (w2.type == WType.Laser) rf = p.laserOn ? p.charge : 1f;
        else if (w2.type == WType.Plasma && p.charge > 0) rf = p.charge;
        else if (w2.cd > 0) rf = p.cd > 0 ? 1f - p.cd / Mathf.Max(.01f, p.cdMax > 0 ? p.cdMax : w2.cd) : 1f;
        Txt(bx, by - 28, bw, 22, w2.name + "  ·  " + p.h.name + (w2.mag > 0 ? "  ·  патроны " + p.ammo + "/" + w2.mag : ""), 15, Orange);
        Box(new Rect(bx, by + 26, bw, 7), new Color(0, 0, 0, .7f));
        Box(new Rect(bx, by + 26, bw * Mathf.Clamp01(rf), 7), rf >= 1f ? new Color(1f, .84f, .3f) : Orange);
        float ex = bx;
        if (p.stealthT > 0) Txt(ex + 210, by - 78, 200, 34, "СТЕЛС " + Mathf.CeilToInt(p.stealthT), 17, p.h.supCol);
        if (p.flyT > 0) Txt(ex + 210, by - 78, 200, 34, "ПОЛЁТ " + Mathf.CeilToInt(p.flyT), 17, p.h.supCol);
        if (p.zombie) Txt(ex + 210, by - 78, 200, 34, "ЗАРАЗА", 17, Data.ZombieCol);
        if (p.shredT > 0) Txt(ex, by - 112, 260, 30, "РАСПИЛ: +" + Mathf.RoundToInt(p.shred * 100f) + "% урона по тебе", 15, new Color(.7f, .78f, 1f));
        if (p.fxBurn > 0) Txt(ex, by - 78, 200, 34, "ГОРИШЬ!", 17, new Color(1f, .55f, .15f));
        else if (p.fxSlow > 0) Txt(ex, by - 78, 260, 34, "ЗАМОРОЖЕН! " + Mathf.RoundToInt(Mathf.Clamp01(p.freeze) * 100f) + "%", 17, new Color(.56f, .84f, 1f));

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
            if (invCd[k] > 0)
            {
                Box(new Rect(x0, y0, 68, 80), new Color(0, 0, 0, .62f));
                Txt(x0, y0 + 20, 68, 34, Mathf.CeilToInt(invCd[k]).ToString(), 26, Color.white, TextAnchor.MiddleCenter);
            }
            if (act > 0) Box(new Rect(x0, y0 + 77, 68f * Mathf.Clamp01(act / Data.PUTime[k]), 3), pc);
        }

        for (int k = 0; k < 5; k++)
        {
            float x0 = sx + k * 76, y0 = VH - 96 - 88;
            Color pc = Data.NadeCols[k]; bool has = inv[4 + k] > 0;
            Color dim = new Color(pc.r, pc.g, pc.b, .3f);
            Box(new Rect(x0, y0, 68, 80), Panel);
            Box(new Rect(x0, y0, 68, 3), has ? pc : dim);
            Txt(x0, y0 + 6, 68, 30, Data.NadeSym[k], 17, has ? pc : dim, TextAnchor.MiddleCenter);
            Txt(x0, y0 + 36, 68, 20, "x" + inv[4 + k], 15, has ? Color.white : Gray, TextAnchor.MiddleCenter);
            Txt(x0, y0 + 56, 68, 20, "[" + (k + 5) + "]", 14, Orange, TextAnchor.MiddleCenter);
            if (invCd[4 + k] > 0)
            {
                Box(new Rect(x0, y0, 68, 80), new Color(0, 0, 0, .62f));
                Txt(x0, y0 + 20, 68, 34, Mathf.CeilToInt(invCd[4 + k]).ToString(), 26, Color.white, TextAnchor.MiddleCenter);
            }
        }
        {   // расходник: мгновенный заряд овердрайва, клавиша Q
            float x0 = sx + 5 * 76, y0 = VH - 96 - 88; Color pc = Data.SuperChargeCol; bool has = inv[9] > 0;
            Color dim = new Color(pc.r, pc.g, pc.b, .3f);
            Box(new Rect(x0, y0, 68, 80), Panel);
            Box(new Rect(x0, y0, 68, 3), has ? pc : dim);
            Txt(x0, y0 + 6, 68, 30, "ЗАР", 17, has ? pc : dim, TextAnchor.MiddleCenter);
            Txt(x0, y0 + 36, 68, 20, "x" + inv[9], 15, has ? Color.white : Gray, TextAnchor.MiddleCenter);
            Txt(x0, y0 + 56, 68, 20, "[Q]", 14, Orange, TextAnchor.MiddleCenter);
            if (invCd[9] > 0)
            {
                Box(new Rect(x0, y0, 68, 80), new Color(0, 0, 0, .62f));
                Txt(x0, y0 + 20, 68, 34, Mathf.CeilToInt(invCd[9]).ToString(), 26, Color.white, TextAnchor.MiddleCenter);
            }
        }
        {   // суперспособность корпуса: клавиша E
            float x0 = sx + 4 * 76 + 8, y0 = VH - 96; Color sc = p.h.supCol; bool rdy = p.sup >= 1f;
            Box(new Rect(x0, y0, 120, 80), Panel);
            Box(new Rect(x0, y0, 120, 3), rdy ? sc : new Color(sc.r, sc.g, sc.b, .3f));
            Txt(x0 - 10, y0 + 6, 140, 24, p.h.sup, 15, rdy ? sc : Gray, TextAnchor.MiddleCenter);
            Txt(x0, y0 + 32, 120, 22, p.overdriveT > 0 ? "АКТИВЕН " + Mathf.CeilToInt(p.overdriveT) : rdy ? "ГОТОВО" : Mathf.RoundToInt(p.sup * 100f) + "%", 16, p.overdriveT > 0 ? sc : rdy ? Color.white : Gray, TextAnchor.MiddleCenter);
            Txt(x0, y0 + 56, 120, 20, "[E]", 14, Orange, TextAnchor.MiddleCenter);
            Box(new Rect(x0, y0 + 77, 120f * p.sup, 3), sc);
            if (p.w.type == WType.Tesla)
            {
                float ux = x0 - 100, uy = y0 - 130;
                Box(new Rect(ux, uy, 260, 28), Panel);
                Box(new Rect(ux + 2, uy + 22, 256f * (p.altCd > 0 ? 1f - p.altCd / 6f : 1f), 4), p.w.col);
                Txt(ux, uy, 260, 22, p.altCd > 0 ? "Шаровая молния: " + Mathf.CeilToInt(p.altCd) + " с" : "ПКМ — шаровая молния", 13, p.w.col, TextAnchor.MiddleCenter);
            }
            if (p.w.type == WType.Plasma && p.charge > 0)
            {
                float ux = x0 - 100, uy = y0 - 130;
                Box(new Rect(ux, uy, 260, 28), Panel);
                Box(new Rect(ux + 2, uy + 22, 256f * p.charge, 4), p.w.col);
                Txt(ux, uy, 260, 22, p.charge >= 1f ? "ПОЛНЫЙ ЗАРЯД — отпусти!" : "Заряд " + Mathf.RoundToInt(p.charge * 100f) + "%", 13, p.w.col, TextAnchor.MiddleCenter);
            }
            if (p.w.type == WType.Laser && p.laserOn)
            {
                float ux = x0 - 100, uy = y0 - 130;
                Box(new Rect(ux, uy, 260, 28), Panel);
                Box(new Rect(ux + 2, uy + 22, 256f * p.charge, 4), p.w.col);
                Txt(ux, uy, 260, 22, "Нагрев луча x" + (1f + 2.5f * p.charge).ToString("0.0"), 13, p.w.col, TextAnchor.MiddleCenter);
            }
            if (p.w.type == WType.Mines)
            {
                float ux = x0 - 100, uy = y0 - 130;
                Box(new Rect(ux, uy, 260, 28), Panel);
                Txt(ux, uy, 260, 22, "Мин: " + MineCount(p) + "/" + p.w.missiles + "  ·  ПКМ — подорвать все", 13, p.w.col, TextAnchor.MiddleCenter);
            }
            if (p.w.type == WType.Saw && p.firing)
            {
                float ux = x0 - 100, uy = y0 - 130;
                Box(new Rect(ux, uy, 260, 28), Panel);
                Txt(ux, uy, 260, 22, "Пилишь: цель получает до +40% урона", 13, p.w.col, TextAnchor.MiddleCenter);
            }
            if (p.w.id == "scorpion" && p.locks.Count > 0)
            {
                float ux = x0 - 100, uy = y0 - 130;
                Box(new Rect(ux, uy, 260, 28), Panel);
                Txt(ux, uy, 260, 22, "Захвачено целей: " + p.locks.Count + "/3 — ЛКМ залп", 13, p.w.col, TextAnchor.MiddleCenter);
            }
            if (p.h.id == "ares" && p.overdriveT > 0)
            {
                float ux = x0 - 100, uy = y0 - 162;
                Box(new Rect(ux, uy, 260, 28), Panel);
                Txt(ux, uy, 260, 22, "E — взорвать шар", 13, p.h.supCol, TextAnchor.MiddleCenter);
            }
            if (p.w.id == "hammer")
            {
                float ux = x0 - 100, uy = y0 - 130;
                Box(new Rect(ux, uy, 260, 28), Panel);
                Txt(ux, uy, 260, 22, "ПКМ — усиленная пуля (2 патрона)", 13, p.w.col, TextAnchor.MiddleCenter);
            }
            if (p.h == Data.JuggHull)
            {
                float ux = x0 - 100, uy = y0 - 130;
                float uf = p.ultCd > 0 ? 1f - p.ultCd / 12f : Mathf.Clamp01(p.ultLock / 1.5f);
                Box(new Rect(ux, uy, 260, 28), Panel);
                Box(new Rect(ux + 2, uy + 22, 256f * uf, 4), new Color(1f, .6f, .1f));
                Txt(ux, uy, 260, 22, p.ultCd > 0 ? "Ракеты: " + Mathf.CeilToInt(p.ultCd) + " с" : p.ultLock > 0 ? "ЗАХВАТ " + Mathf.RoundToInt(uf * 100f) + "%" : "ПКМ — захват всех", 13, new Color(1f, .75f, .3f), TextAnchor.MiddleCenter);
            }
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
            Txt(0, VH / 2 - 8, vw, 36, S.mode == GameMode.ELIM ? "Ждём конца раунда..." : S.mode == GameMode.BR ? "Ты выбыл: " + p.place + " место. Смотрим, кто возьмёт топ-1" : (S.mode == GameMode.INFECT && p.zombie ? "Ты заражён! Возрождение заразой через " : "Возрождение через ") + Mathf.Max(1, Mathf.CeilToInt(p.respT)), 22, Color.white, TextAnchor.MiddleCenter);
        }

        if (startHint > 0)
        {
            Color c = new Color(1f, 1f, 1f, Mathf.Clamp01(startHint));
            Txt(0, 110, vw, 30, "W/S — ехать · A/D — поворот корпуса · мышь — башня · ЛКМ — огонь · 1-4 — расходники · Tab — таблица", 18, c, TextAnchor.MiddleCenter);
            if (S.mode == GameMode.CTF) Txt(0, 140, vw, 30, "Ты за СИНИХ: укради красный флаг на востоке и принеси на свою базу", 18, c, TextAnchor.MiddleCenter);
            if (S.mode == GameMode.CP) Txt(0, 140, vw, 30, "Ты за СИНИХ: захватывай точки A-D — стой рядом с ними", 18, c, TextAnchor.MiddleCenter);
            if (S.mode == GameMode.KOTH) Txt(0, 140, vw, 30, "Держи холм «К» командой — он переезжает каждые 40 с", 18, c, TextAnchor.MiddleCenter);
            if (S.mode == GameMode.TDM) Txt(0, 140, vw, 30, "Ты за СИНИХ: набери убийств больше красных", 18, c, TextAnchor.MiddleCenter);
            if (S.mode == GameMode.ARMS) Txt(0, 140, vw, 30, "Каждое убийство — новое оружие. Дойди до последнего уровня первым", 18, c, TextAnchor.MiddleCenter);
            if (S.mode == GameMode.ELIM) Txt(0, 140, vw, 30, "Без возрождения: убей всех красных, пока живы твои", 18, c, TextAnchor.MiddleCenter);
            if (S.mode == GameMode.FOOTBALL) Txt(0, 140, vw, 30, "Футбол: подбери мяч, вези к воротам врага, F — пас союзнику, таранью отбирай мяч у врага", 18, c, TextAnchor.MiddleCenter);
            if (S.mode == GameMode.BOMB) Txt(0, 140, vw, 30, p.team == atkTeam ? "Ты атакуешь: возьми бомбу на своей базе и заложи её на базе врага" : "Ты защищаешься: не дай заложить бомбу, а если заложили, обезвредь", 18, c, TextAnchor.MiddleCenter);
            if (S.mode == GameMode.PAYLOAD) Txt(0, 140, vw, 30, p.team == atkTeam ? "Ты атакуешь: держись рядом с грузом, чтобы он ехал" : "Ты защищаешься: не подпускай врагов к грузу", 18, c, TextAnchor.MiddleCenter);
            if (S.mode == GameMode.SLEDGE) Txt(0, 140, vw, 30, "Кувалда-арена: подъезжай вплотную и бей ЛКМ — удар отбрасывает и оглушает", 18, c, TextAnchor.MiddleCenter);
            if (S.mode == GameMode.JUGP) Txt(0, 140, vw, 30, "Ты — Джаггернаут! ЛКМ — рельса (1 выстрел = килл), ПКМ — захват всех и залп ракет, E — полное лечение", 18, c, TextAnchor.MiddleCenter);
            if (S.mode == GameMode.JTEAM) Txt(0, 140, vw, 30, "Береги синего джагера, вали красного — за каждое убийство очко команде", 18, c, TextAnchor.MiddleCenter);
            if (S.mode == GameMode.JUGG) Txt(0, 140, vw, 30, "Все против красного Джаггернаута: бейте его командой, не давайте себя переехать!", 18, c, TextAnchor.MiddleCenter);
            if (S.mode == GameMode.SURV) Txt(0, 140, vw, 30, "Отбей все волны: у команды общий запас жизней", 18, c, TextAnchor.MiddleCenter);
            if (S.mode == GameMode.INFECT) Txt(0, 140, vw, 30, "Зелёные с когтями — зараза. Не подпускай их вплотную и продержись до конца таймера", 18, c, TextAnchor.MiddleCenter);
            if (S.mode == GameMode.BR) Txt(0, 140, vw, 30, "Одна жизнь, зона сужается. Собирай дроп и останься последним", 18, c, TextAnchor.MiddleCenter);
            if (S.mode == GameMode.VIP) Txt(0, 140, vw, 30, "Прикрывай своего VIP (жёлтая метка) и вали VIP красных", 18, c, TextAnchor.MiddleCenter);
            if (S.mode == GameMode.TAGS) Txt(0, 140, vw, 30, "Убил — подбери жетон врага, иначе очко не засчитано. Свои жетоны тоже подбирай", 18, c, TextAnchor.MiddleCenter);
            if (S.mode == GameMode.DEMON) Txt(0, 140, vw, 30, "Демон летает над стенами. Прячься от пламени за укрытиями и уходи из огненных кругов", 18, c, TextAnchor.MiddleCenter);
        }

        if (Inp.Held(K.Tab)) { Box(new Rect(vw / 2 - 340, 150, 680, 60 + tanks.Count * 28 + TeamExtra()), new Color(.03f, .05f, .08f, .9f)); DrawTable(vw / 2 - 330, 156, 660, sorted); }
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
        if (S.mode == GameMode.BR)
            for (int i = 0; i < 72; i++)
            {
                Vector2 zp = ZoneCenter + M.Dir(i * M.TAU / 72f) * ZoneRadius;
                if (zp.x < 0 || zp.y < 0 || zp.x > Arena.W || zp.y > Arena.H) continue;
                Box(new Rect(mx + zp.x * ms - 1.5f, my + zp.y * ms - 1.5f, 3, 3), new Color(1f, .3f, .2f));
            }
        foreach (var tg in tags) Box(new Rect(mx + tg.pos.x * ms - 3, my + tg.pos.y * ms - 3, 6, 6), Data.TeamCol(tg.team));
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
            bool rv = reveal[p.team >= 0 ? p.team : 2] > 0;
            if (t.stealthT > 0 && Enemy(p, t) && !rv) continue;
            Color c = t == p ? Color.white : t.vip ? Data.VipCol : (Enemy(p, t) ? Enemy_Red : Ally_Green);
            float s = t == p ? 7 : t.isDemon ? 12 : t.vip ? 8 : 5;
            Box(new Rect(mx + t.pos.x * ms - s / 2, my + t.pos.y * ms - s / 2, s, s), c);
        }
    }

    // в командных режимах таблица разбита: сверху синие, снизу красные
    float TeamExtra() { return Settings.IsTeam(S.mode) ? 80f : 0f; }

    void TableRow(float x, float yy, float w, Tank t, int rank)
    {
        Color c = t == player ? new Color(1f, .84f, .3f) : Color.white;
        if (t.team >= 0) Box(new Rect(x + 4, yy + 6, 6, 16), Data.TeamCol(t.team));
        Txt(x + 16, yy, 210, 28, rank + ". " + t.name, 16, c);
        Txt(x + 226, yy, w - 226 - 210, 28, t.w.name, 14, Gray);
        Txt(x + w - 200, yy, 100, 28, t.kills.ToString(), 16, c, TextAnchor.MiddleRight);
        Txt(x + w - 100, yy, 90, 28, t.deaths.ToString(), 16, c, TextAnchor.MiddleRight);
    }

    void DrawTable(float x, float y, float w, List<Tank> sorted)
    {
        Txt(x + 10, y, 300, 26, "ТАНКИСТ", 13, Gray);
        Txt(x + w - 200, y, 100, 26, "УБИЛ", 13, Gray, TextAnchor.MiddleRight);
        Txt(x + w - 100, y, 90, 26, "СМЕРТИ", 13, Gray, TextAnchor.MiddleRight);
        float yy = y + 28;
        if (!Settings.IsTeam(S.mode))
        {
            for (int i = 0; i < sorted.Count; i++) TableRow(x, yy + i * 28, w, sorted[i], i + 1);
            return;
        }
        for (int team = 0; team < 2; team++)
        {
            Color tc = Data.TeamCol(team);
            int k = 0, d = 0, n = 0;
            foreach (var t in sorted) if (t.team == team) { k += t.kills; d += t.deaths; n++; }
            Box(new Rect(x + 2, yy + 2, w - 4, 26), new Color(tc.r, tc.g, tc.b, .25f));
            Txt(x + 12, yy, w - 24, 30, (team == 0 ? "СИНИЕ" : "КРАСНЫЕ") + "  ·  " + n + " танк.", 15, tc);
            Txt(x + w - 200, yy, 100, 30, k.ToString(), 16, tc, TextAnchor.MiddleRight);
            Txt(x + w - 100, yy, 90, 30, d.ToString(), 16, tc, TextAnchor.MiddleRight);
            yy += 32;
            int r = 0;
            foreach (var t in sorted) if (t.team == team) { TableRow(x, yy, w, t, ++r); yy += 28; }
            yy += 8;
        }
    }

    void DrawPause()
    {
        Box(new Rect(0, 0, vw, VH), new Color(0, 0, 0, .6f));
        var sorted = Sorted();
        float bw = 680, bh = 190 + sorted.Count * 28 + TeamExtra(), bx = vw / 2 - bw / 2, by = VH / 2 - bh / 2;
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
        if (S.mode == GameMode.JUGP)
        {
            bool done = player.kills >= S.limit;
            title = done ? "ДЖАГЕРНАУТ ТРИУМФУЕТ!" : "ВРЕМЯ ВЫШЛО";
            sub = "Киллов: " + player.kills + " из " + S.limit + "  ·  смертей: " + player.deaths;
        }
        else if (S.mode == GameMode.JUGG)
        {
            title = survWin ? "ДЖАГЕРНАУТ ПОВЕРЖЕН!" : "ДЖАГЕРНАУТ ВЫСТОЯЛ";
            sub = survWin ? "Команда завалила махину — красавцы" : "Время вышло, махина всех переехала";
        }
        else if (S.mode == GameMode.INFECT)
        {
            title = survWin ? "ВЫЖИВШИЕ ВЫСТОЯЛИ!" : "ЗАРАЗА ПОБЕДИЛА";
            sub = (player.zombie ? "Тебя заразили" : "Ты не дал себя заразить, красава") + "  ·  выжили " + score[0] + " из " + (score[0] + score[1]);
        }
        else if (S.mode == GameMode.BR)
        {
            bool top = player.alive && sorted[0] == player;
            title = top ? "ТОП-1! ПОБЕДА!" : "КОРОЛЕВСКАЯ БИТВА ОКОНЧЕНА";
            sub = top ? "Последний на поле — ты, брат" : "Твоё место: " + (player.alive ? 1 + sorted.IndexOf(player) : player.place) + "  ·  победил " + sorted[0].name;
        }
        else if (S.mode == GameMode.DEMON)
        {
            title = survWin ? "ДЕМОН ПОВЕРЖЕН!" : "ДЕМОН ВЫСТОЯЛ";
            sub = survWin ? "Рейд пройден — команда легенд" : "Время вышло, демон пирует на обломках";
        }
        else if (S.mode == GameMode.SURV)
        {
            title = survWin ? "ВОЛНЫ ОТБИТЫ!" : "КОМАНДА ПАЛА";
            sub = survWin ? "Все " + S.limit + " волн позади — легенда" : "Ты дошёл до волны " + wave + " из " + S.limit;
        }
        else if (!Settings.IsTeam(S.mode))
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
        float bw = 680, bh = 230 + sorted.Count * 28 + TeamExtra(), bx = vw / 2 - bw / 2, by = VH / 2 - bh / 2;
        Box(new Rect(bx, by, bw, bh), new Color(.09f, .12f, .17f, .98f));
        Txt(bx, by + 10, bw, 46, title, 34, Orange, TextAnchor.MiddleCenter);
        Txt(bx, by + 56, bw, 26, sub, 16, Gray, TextAnchor.MiddleCenter);
        DrawTable(bx + 20, by + 96, bw - 40, sorted);
        float yy = by + bh - 76;
        if (Btn(new Rect(bx + 20, yy, 250, 52), "РЕВАНШ", false, 18)) StartMatch();
        if (Btn(new Rect(bx + bw - 270, yy, 250, 52), "В АНГАР", false, 18)) EnterLobby();
    }
}
