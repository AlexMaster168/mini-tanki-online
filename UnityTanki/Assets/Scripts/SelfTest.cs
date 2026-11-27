using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

// Автотест: MiniTanki.exe -batchmode -nographics -selftest
// Игра без окна прогоняет режимы на картах (игрок управляется ботом) и пишет отчёт в selftest.txt рядом с exe.
public partial class Game
{
    bool selfTest;
    List<string> dbg = new List<string>();
    void Dbg(string s) { if (selfTest) dbg.Add(((int)time) + "с " + s); }

    bool uiAudit, shotMode;
    List<string> logErrs = new List<string>();
    HashSet<string> auditSeen = new HashSet<string>();
    List<string> auditLog = new List<string>();

    void Start()
    {
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-uiaudit") >= 0 || System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-shots") >= 0) Application.runInBackground = true;
        var args = System.Environment.GetCommandLineArgs();
        if (System.Array.IndexOf(args, "-musiccheck") >= 0)
        {
            selfTest = true;
            MusicCheck();
            return;
        }
        if (System.Array.IndexOf(args, "-weaponcheck") >= 0)
        {
            selfTest = true;
            StartCoroutine(CheckWeaponDevices());
            return;
        }
        bool st1 = System.Array.IndexOf(args, "-selftest") >= 0, st2 = System.Array.IndexOf(args, "-uiaudit") >= 0;
        if (System.Array.IndexOf(args, "-shots") >= 0)
        {
            shotMode = true;
            int di = System.Array.IndexOf(args, "-shotdir");
            StartCoroutine(RunShots(di >= 0 && di + 1 < args.Length ? args[di + 1] : "shots"));
            return;
        }
        if (!st1 && !st2) return;
        Application.logMessageReceived += (msg, stack, type) =>
        {
            if (type == LogType.Exception || type == LogType.Error) logErrs.Add(type + ": " + msg + " @ " + FirstLine(stack));
        };
        if (st1) { selfTest = true; StartCoroutine(RunSelfTest()); }
        else { uiAudit = true; StartCoroutine(RunUiAudit()); }
    }

    // проверка: помещается ли текст в свою рамку (переполнение = наложение на соседей)
    void Audit(float w, float h, string s, bool wrap)
    {
        if (string.IsNullOrEmpty(s)) return;
        var gc = new GUIContent(s);
        string why = null;
        if (wrap) { float hh = st.CalcHeight(gc, w); if (hh > h + 3f) why = "высота " + Mathf.RoundToInt(hh) + " > " + Mathf.RoundToInt(h) + " (ширина " + Mathf.RoundToInt(w) + ", кегль " + st.fontSize + ")"; }
        else { float ww = st.CalcSize(gc).x; if (ww > w + 3f) why = "ширина " + Mathf.RoundToInt(ww) + " > " + Mathf.RoundToInt(w) + " (кегль " + st.fontSize + ")"; }
        if (why == null) return;
        string key = s + why;
        if (auditSeen.Add(key)) auditLog.Add("[" + state + "] \"" + (s.Length > 70 ? s.Substring(0, 70) + "…" : s.Replace("\n", " / ")) + "\" — " + why);
    }

    // скриншоты для README: сохраняется только кадр самой игры (без рабочего стола)
    IEnumerator Snap(string dir, string name)
    {
        yield return new WaitForEndOfFrame();
        var tex = ScreenCapture.CaptureScreenshotAsTexture();
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, name + ".jpg"), tex.EncodeToJPG(90));
        Destroy(tex);
    }

    IEnumerator RunShots(string dir)
    {
        System.IO.Directory.CreateDirectory(dir);
        yield return Frames(5);
        S.wk = "hammer"; S.hk = "titan"; S.mode = GameMode.TDM; S.map = 0; S.paint = 0; S.skin = 0; S.drone = 0; S.aug = 0;
        EnterLobby();
        yield return new WaitForSecondsRealtime(2.5f);
        yield return Snap(dir, "lobby");
        S.paint = 10; S.skin = 2; S.drone = 2; S.aug = 15; S.hk = "viking"; RebuildPreview(); garage = true;
        yield return new WaitForSecondsRealtime(1.5f);
        yield return Snap(dir, "garage");
        garage = false; S.paint = 0; S.skin = 0; S.drone = 0; S.aug = 0;
        // map, mode, weapon, hull, name, wait
        var cfg = new object[][]
        {
            new object[] { 0, GameMode.TDM, "twins", "hunter", "battle-neon", 14f },
            new object[] { 4, GameMode.DM, "thunder", "viking", "battle-desert", 12f },
            new object[] { 5, GameMode.KOTH, "tsunami", "mammoth", "battle-arctic", 14f },
            new object[] { 7, GameMode.PAYLOAD, "magnum", "dictator", "battle-canyon", 16f },
            new object[] { 2, GameMode.FOOTBALL, "vulcan", "hornet", "battle-football", 14f },
            new object[] { 6, GameMode.JUGG, "tesla", "wasp", "battle-jugg", 14f },
            new object[] { 1, GameMode.BOMB, "isida", "titan", "battle-factory", 16f },
            new object[] { 3, GameMode.JTEAM, "fire", "viking", "battle-fortress", 14f },
            new object[] { 8, GameMode.CTF, "gauss", "hunter", "battle-plains", 14f },
            new object[] { 10, GameMode.CP, "striker", "mammoth", "battle-craters", 14f },
            new object[] { 11, GameMode.ELIM, "freeze", "dictator", "battle-plateau", 14f },
            new object[] { 9, GameMode.SLEDGE, "sledge", "wasp", "battle-oasis", 12f },
            new object[] { 0, GameMode.TDM, "hammer", "hunter", "battle-molot", 14f },
            new object[] { 12, GameMode.DEMON, "plasma", "paladin", "battle-demon", 14f },
            new object[] { 15, GameMode.BR, "laser", "griffin", "battle-br", 20f },
            new object[] { 17, GameMode.INFECT, "harpoon", "crusher", "battle-infect", 14f },
            new object[] { 13, GameMode.TAGS, "swarm", "ares", "battle-port", 14f },
            new object[] { 16, GameMode.VIP, "scorpion", "hopper", "battle-space", 14f },
            new object[] { 14, GameMode.CTF, "gauss", "griffin", "battle-ruins", 14f },
        };
        foreach (var c in cfg)
        {
            S.map = (int)c[0]; S.mode = (GameMode)c[1]; S.wk = (string)c[2]; S.hk = (string)c[3]; S.bots = 9; S.diff = 1;
            S.FixLimit(); S.limit = Settings.Limits(S.mode)[0];
            StartMatch();
            player.ai = new Bot { idx = 50, role = "atk", D = Data.Diffs[1] };
            float t0 = Time.realtimeSinceStartup, wait = Mathf.Min(8f, (float)c[5]);
            while ((Time.realtimeSinceStartup - t0 < wait || !player.alive) && Time.realtimeSinceStartup - t0 < wait + 25f)
            {
                camYaw = Mathf.LerpAngle(camYaw * Mathf.Rad2Deg, player.tur * Mathf.Rad2Deg, .08f) * Mathf.Deg2Rad;
                camPitch = 30f;
                yield return null;
            }
            yield return Snap(dir, (string)c[4]);
        }
        Application.Quit();
    }

    // рендер всех треков в WAV + статистика: длина, пик, громкость (RMS), разница каналов, время синтеза
    void MusicCheck()
    {
        string dir = System.IO.Path.Combine(Application.dataPath, "../music");
        System.IO.Directory.CreateDirectory(dir);
        var sb = new StringBuilder();
        sb.AppendLine("трек | длина, с | пик | RMS, дБ | стерео | синтез, мс");
        var keys = new List<int>();
        for (int i = 0; i < Music.ThemeCount; i++) keys.Add(i);
        keys.Add(Music.BOSS); keys.Add(Music.LOBBY);
        int bad = 0;
        foreach (int k in keys)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            float[] d = Music.RenderRaw(k);
            long ms = sw.ElapsedMilliseconds;
            float peak = 0f; double sq = 0, diff = 0; int nan = 0;
            for (int i = 0; i < d.Length; i++) { float v = d[i]; if (float.IsNaN(v) || float.IsInfinity(v)) { nan++; continue; } peak = Mathf.Max(peak, Mathf.Abs(v)); sq += v * v; }
            for (int i = 0; i + 1 < d.Length; i += 2) diff += Mathf.Abs(d[i] - d[i + 1]);
            float rms = Mathf.Sqrt((float)(sq / Mathf.Max(1, d.Length)));
            float db = 20f * Mathf.Log10(Mathf.Max(1e-6f, rms));
            float st = (float)(diff / Mathf.Max(1, d.Length / 2)) / Mathf.Max(1e-6f, rms);
            float sec = d.Length / 2f / Music.SampleRate;
            bool ok = nan == 0 && peak <= 1f && peak > .5f && db > -24f && db < -6f && sec > 40f;
            if (!ok) bad++;
            sb.AppendLine((ok ? "OK   " : "FAIL ") + Music.ThemeName(k) + " | " + sec.ToString("0.0") + " | " + peak.ToString("0.00") + " | " + db.ToString("0.0") + " | " + st.ToString("0.00") + " | " + ms + (nan > 0 ? " | NaN:" + nan : ""));
            WriteWav(System.IO.Path.Combine(dir, (k == Music.BOSS ? "boss" : k == Music.LOBBY ? "lobby" : "map" + k.ToString("00")) + ".wav"), d, Music.SampleRate);
        }
        sb.AppendLine("Failures: " + bad);
        System.IO.File.WriteAllText(System.IO.Path.Combine(Application.dataPath, "../musiccheck.txt"), sb.ToString(), Encoding.UTF8);
        Application.Quit(bad == 0 ? 0 : 1);
    }

    static void WriteWav(string path, float[] d, int sr)
    {
        using (var w = new System.IO.BinaryWriter(System.IO.File.Create(path)))
        {
            int bytes = d.Length * 2;
            w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + bytes); w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            w.Write(16); w.Write((short)1); w.Write((short)2); w.Write(sr); w.Write(sr * 4); w.Write((short)4); w.Write((short)16);
            w.Write(Encoding.ASCII.GetBytes("data")); w.Write(bytes);
            foreach (float v in d) w.Write((short)Mathf.Clamp(Mathf.RoundToInt(v * 32767f), -32768, 32767));
        }
    }

    IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }

    IEnumerator RunUiAudit()
    {
        yield return Frames(3);
        EnterLobby();
        foreach (var w in Data.Weapons)
            foreach (var h in Data.Hulls) { S.wk = w.id; S.hk = h.id; yield return Frames(2); }
        S.wk = "smoky"; S.hk = "hunter";
        foreach (GameMode m in System.Enum.GetValues(typeof(GameMode))) { S.mode = m; S.FixLimit(); yield return Frames(2); }
        for (int m = 0; m < Arena.Maps.Length; m++) { S.map = m; yield return Frames(2); }
        garage = true;
        for (int i = 0; i < Data.AugNames.Length; i++) { S.aug = i; yield return Frames(2); }
        for (int i = 0; i < Data.SkinNames.Length; i++) { S.skin = i; yield return Frames(2); }
        for (int i = 0; i < Data.DroneNames.Length; i++) { S.drone = i; yield return Frames(2); }
        garage = false; S.aug = 0; S.skin = 0; S.drone = 0;
        var modes = (GameMode[])System.Enum.GetValues(typeof(GameMode));
        for (int k = 0; k < modes.Length; k++)
        {
            S.mode = modes[k]; S.map = k % 8; S.wk = Data.Weapons[(k * 3) % Data.Weapons.Length].id; S.bots = 9; S.diff = 1;
            S.FixLimit(); S.limit = Settings.Limits(S.mode)[0];
            StartMatch();
            float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 2.5f) yield return null;
            state = GState.Paused; yield return Frames(3);
            state = GState.Play;
            EndMatch(); yield return Frames(3);
        }
        var sb = new StringBuilder();
        sb.AppendLine("OnGUI вызовов: " + onGuiCalls + ", текстов проверено: " + txtCalls);
        sb.AppendLine("АУДИТ ИНТЕРФЕЙСА: текст не помещается в рамку (" + auditLog.Count + ")");
        foreach (var l in auditLog) sb.AppendLine(l);
        sb.AppendLine("\nОШИБКИ В ЛОГЕ (" + logErrs.Count + ")");
        foreach (var l in logErrs) sb.AppendLine(l);
        try { System.IO.File.WriteAllText(System.IO.Path.Combine(Application.dataPath, "../uiaudit.txt"), sb.ToString(), Encoding.UTF8); } catch { }
        Application.Quit();
    }

    int CountDbg(string key) { int n = 0; foreach (var d in dbg) if (d.Contains(key)) n++; return n; }

    IEnumerator CheckWeaponDevices()
    {
        yield return null;
        var report = new StringBuilder();
        int failures = 0;
        System.Action<bool, string> check = (ok, name) => { report.AppendLine((ok ? "PASS " : "FAIL ") + name); if (!ok) failures++; };
        S.mode = GameMode.TDM; S.map = 8; S.wk = "thunder"; S.hk = "hunter"; S.bots = 9; S.FixLimit();
        StartMatch();
        var source = player;
        var target = tanks.Find(t => Enemy(source, t));
        source.fxInv = target.fxInv = 0; source.ai = null; source.drone = target.drone = 0;
        source.fxDD = 0; target.fxArmor = 0; target.over = 0; target.prot = null;
        source.aug = 13; target.iceCd = 0;
        Hurt(target, 10f, source);
        check(target.iceT == 1.5f && target.iceCd == 7f && target.freeze <= 1f, "Thunder freezes temporarily");
        target.iceT = .4f; Hurt(target, 10f, source);
        check(target.iceT == .4f, "Repeated hits do not extend freeze during immunity");
        source.aug = 14; Hurt(target, 10f, source);
        check(target.fxBurn == 5f && target.burnOwner == source, "Thunder applies napalm");
        target.fxImm = 1f; target.fxBurn = 0; Hurt(target, 10f, source);
        check(target.fxBurn == 0, "Napalm respects status immunity");
        target.fxImm = 0; source.aug = 15; source.hp = 100f; source.medChargeReady = 0;
        var ally = tanks.Find(t => t != source && !Enemy(source, t));
        ally.pos = target.pos; ally.hp = 100f;
        Hurt(target, 10f, source);
        check(source.hp > 100f && ally.hp > 100f, "Medical charge heals shooter and nearby ally");
        float healed = source.hp; Hurt(target, 10f, source);
        check(source.hp == healed, "Medical charge cooldown blocks multi-pellet healing");
        source.aug = 0; SetWeapon(source, Data.Weapon("hammer")); source.inAlt = false; source.inFire = true;
        for (int i = 0; i < 6; i++) { source.cd = 0; UpdWeapon(source, .01f); if (i < 5) check(source.ammo == 5 - i, "Molot magazine shot " + (i + 1)); }
        check(source.w.mag == 6 && source.cd == source.w.reload, "Molot reloads after six shots");
        source.aug = 0; source.h = Data.Hull("viking"); source.sup = 1f;
        source.stun = 2f; source.freeze = 1f; source.iceT = 2f;
        UseSuper(source);
        check(source.overdriveT == 12f && source.fxRage == 12f && source.stun == 0 && source.iceT == 0, "Overdrive activates and clears control effects");
        target.h = Data.Hull("hunter"); target.sup = 1f; target.pos = source.pos;
        UseSuper(target);
        check(source.fxRage == 12f && source.stun == 0 && source.supLock == 0, "EMP cannot cancel active overdrive");
        source.sup = 1f; UseSuper(source);
        check(source.sup == 1f, "Active overdrive cannot consume another charge");
        source.hp = source.maxhp; float beforeHit = source.hp; source.fxInv = 0;
        target.aug = 0; Hurt(source, 10f, target);
        check(source.hp < beforeHit, "Uninterruptible overdrive still takes damage");
        UpdateOverdrive(source, 17f);
        check(source.overdriveT == 0, "Uninterruptible period expires");

        // ---- новые механики ----
        foreach (var t in tanks) if (t != source && t != target) { t.alive = false; t.respT = 999f; }
        target.alive = true; target.h = Data.Hull("hunter"); target.maxhp = target.hp = 5000f; target.fxInv = 0; target.overdriveT = 0; target.fxImm = 0; target.prot = null; target.drone = 0; target.aug = 0; target.ai = null;
        source.fxRage = 0; source.fxPierce = 0; source.stealthT = 0; source.aug = 0; source.drone = 0;
        Vector2 c0 = new Vector2(Arena.W / 2f, Arena.H / 2f);
        source.pos = new Vector2(30f, 40f); source.hull = source.tur = 0f;
        target.pos = source.pos + new Vector2(0, 14f); target.vel = Vector2.zero;
        // Паладин: щит ловит снаряд
        source.h = Data.Hull("paladin"); source.sup = 1f; source.overdriveT = 0; target.tur = M.AngTo(target.pos, source.pos);
        source.tur = M.AngTo(source.pos, target.pos);
        UseSuper(source);
        check(shields.Count == 1, "Paladin shield spawns");
        SetWeapon(target, Data.Weapon("smoky")); target.tur = M.AngTo(target.pos, source.pos); target.cd = 0;
        float shp = shields.Count > 0 ? shields[0].hp : 0f, srcHp = source.hp; source.fxInv = 0;
        Shoot(target);
        for (int i = 0; i < 30; i++) UpdProjs(.02f);
        check(shields.Count > 0 && shields[0].hp < shp && source.hp == srcHp, "Paladin shield absorbs projectile");
        for (int i = shields.Count - 1; i >= 0; i--) { if (shields[i].vis != null) Destroy(shields[i].vis.gameObject); shields.RemoveAt(i); }
        source.overdriveT = 0;
        // Плазмаган: полный заряд сильнее
        SetWeapon(source, Data.Weapon("plasma")); source.cd = 0; source.charge = 0; source.tur = M.AngTo(source.pos, target.pos);
        for (int i = 0; i < 80; i++) PlasmaTick(source, .02f, true);
        PlasmaTick(source, .02f, false);
        check(projs.Count > 0 && projs[projs.Count - 1].dmg >= 500f && projs[projs.Count - 1].splashR > 6f, "Plasma full charge: big damage and radius");
        foreach (var pp in projs) FreeBall(pp.vis); projs.Clear();
        // Лазер: урон растёт на одной цели
        SetWeapon(source, Data.Weapon("laser")); source.tur = M.AngTo(source.pos, target.pos);
        target.hp = target.maxhp = 5000f; float h0 = target.hp;
        LaserTick(source, .1f); float d1 = h0 - target.hp;
        for (int i = 0; i < 25; i++) LaserTick(source, .1f);
        float h1 = target.hp; LaserTick(source, .1f); float d2 = h1 - target.hp;
        check(d1 > 0 && d2 > d1 * 2.5f, "Laser heats up on same target (" + d1.ToString("0.0") + " -> " + d2.ToString("0.0") + ")");
        // Гарпун: подтягивает цель
        SetWeapon(source, Data.Weapon("harpoon")); source.tur = M.AngTo(source.pos, target.pos); target.hp = 5000f; target.stun = 0;
        float dist0 = (target.pos - source.pos).magnitude;
        ShootHook(source);
        for (int i = 0; i < 60; i++) UpdHooks(.02f);
        check((target.pos - source.pos).magnitude < dist0 - 4f, "Harpoon pulls target closer");
        for (int i = hooks.Count - 1; i >= 0; i--) EndHook(i);
        // Прыгун: прыжок и удар по приземлению
        target.pos = source.pos + new Vector2(0, 22f);
        source.h = Data.Hull("hopper"); source.sup = 1f; source.overdriveT = 0; source.tur = M.AngTo(source.pos, target.pos); target.hp = 5000f;
        Vector2 sp0 = source.pos;
        UseSuper(source);
        check(source.jumpT > 0, "Hopper jump starts");
        for (int i = 0; i < 80; i++) MoveTank(source, .02f);
        check(source.jumpT == 0 && (source.pos - sp0).magnitude > 5f && target.hp < 5000f, "Hopper lands with shockwave");
        source.overdriveT = 0;
        // Скорпион: захват нескольких целей
        SetWeapon(source, Data.Weapon("scorpion")); source.tur = M.AngTo(source.pos, target.pos); source.lockT = null;
        for (int i = 0; i < 100; i++) UpdLock(source, .02f);
        check(source.locks.Contains(target), "Scorpion multi-lock captures target");
        // Хорнет: стелс и удар из тени
        source.h = Data.Hull("hornet"); source.sup = 1f; source.overdriveT = 0; source.fxPierce = 0;
        UseSuper(source);
        check(source.stealthT > 0, "Hornet stealth on");
        target.hp = 5000f; Hurt(target, 100f, source);
        check(Mathf.Abs(5000f - target.hp - 300f) < 1f && source.stealthT == 0, "Shadow strike x3 and breaks stealth");
        // Пила: распил усиливает урон
        source.overdriveT = 0; source.fxPierce = 0; source.fxImm = 0;
        SetWeapon(source, Data.Weapon("saw")); target.pos = source.pos + new Vector2(0, 5f); source.tur = M.AngTo(source.pos, target.pos);
        target.hp = 5000f; target.shred = target.shredT = 0;
        SawTick(source, .1f); float sw1 = 5000f - target.hp;
        for (int i = 0; i < 30; i++) SawTick(source, .1f);
        float sh = target.hp; SawTick(source, .1f); float sw2 = sh - target.hp;
        check(sw1 > 0 && target.shred > .35f && sw2 > sw1 * 1.3f, "Saw shred raises damage (" + sw1.ToString("0.0") + " -> " + sw2.ToString("0.0") + ")");
        // Минёр: мина ставится и подрывается по ПКМ
        SetWeapon(source, Data.Weapon("miner")); target.pos = source.pos + new Vector2(0, 9f); source.tur = M.AngTo(source.pos, target.pos);
        target.hp = 5000f; target.shred = target.shredT = 0; target.stun = 0;
        LayMine(source);
        check(MineCount(source) == 1, "Miner lays a mine");
        target.pos = source.pos + new Vector2(0, 20f);   // уехал из-под мины
        UpdNades(1f);
        check(MineCount(source) == 1 && target.hp == 5000f, "Mine waits while nobody is near");
        target.pos = mines[mines.Count - 1].pos + new Vector2(2f, 0f);
        DetonateMines(source); UpdNades(.02f);
        check(MineCount(source) == 0 && target.hp < 5000f, "Remote detonation damages target");
        report.AppendLine("Failures: " + failures);
        System.IO.File.WriteAllText(System.IO.Path.Combine(Application.dataPath, "../weaponcheck.txt"), report.ToString());
        Application.Quit(failures == 0 ? 0 : 1);
    }

    IEnumerator RunSelfTest()
    {
        var sb = new StringBuilder();
        sb.AppendLine("карта | режим | шагов | конец | счёт | ошибка | вне карты | в стене | простой ботов | внутри танков | корпус в стене | события");
        var modes = (GameMode[])System.Enum.GetValues(typeof(GameMode));
        int total = 0, bad = 0;
        for (int m = 0; m < Arena.Maps.Length; m++)
        {
            foreach (var mode in modes)
            {
                bool ad = mode == GameMode.BOMB || mode == GameMode.PAYLOAD;
                bool newMode = mode >= GameMode.INFECT;
                if (!ad && mode != GameMode.FOOTBALL && !newMode && m >= 1 && m < 4) continue;   // старые карты: только новые режимы + базовая проверка
                S.map = m; S.mode = mode; S.bots = 9; S.diff = 1; S.wk = Data.Weapons[(total * 5 + m) % Data.Weapons.Length].id; S.hk = Data.Hulls[(total * 3 + m) % Data.Hulls.Length].id;
                S.aug = 7 + (total % 6); S.FixLimit(); S.limit = Settings.Limits(mode)[0];
                float simT = ad ? 420f : mode == GameMode.FOOTBALL ? 240f : 40f;
                dbg.Clear();
                string err = null; int oob = 0, inW = 0, steps = 0, idle = 0, inT = 0, hullW = 0;
                var trav = new Dictionary<Tank, float>(); var last = new Dictionary<Tank, Vector2>();
                try
                {
                    StartMatch();
                    player.ai = new Bot { idx = 50, role = "atk", D = Data.Diffs[1] };
                    foreach (var t in tanks) last[t] = t.pos;
                }
                catch (System.Exception e) { err = "START: " + e.GetType().Name + " " + e.Message + " @ " + FirstLine(e.StackTrace); }
                while (err == null && time < simT && !ended)
                {
                    try { Step(.05f); }
                    catch (System.Exception e) { err = e.GetType().Name + " " + e.Message + " @ " + FirstLine(e.StackTrace); break; }
                    steps++;
                    HullChecks(ref inT, ref hullW);
                    foreach (var t in tanks)
                    {
                        if (!t.alive) { last[t] = t.pos; continue; }
                        if (t.pos.x < 0 || t.pos.y < 0 || t.pos.x > Arena.W || t.pos.y > Arena.H) oob++;
                        else if (!t.Airborne && t.lift < .5f && InWall(t.pos, .1f)) inW++;
                        Vector2 lp; if (!last.TryGetValue(t, out lp)) lp = t.pos;
                        float dd = (t.pos - lp).magnitude;
                        if (dd < 8f) { float tv; trav.TryGetValue(t, out tv); trav[t] = tv + dd; }
                        last[t] = t.pos;
                    }
                }
                if (err == null && time >= 30f) foreach (var t in tanks) { float tv; if (t.ai != null && trav.TryGetValue(t, out tv) && tv < 6f && !t.isPlayer) idle++; }
                string ev = "";
                if (mode == GameMode.BOMB)
                    ev = "взяли бомбу:" + CountDbg("взял бомбу") + " заложена:" + CountDbg("ЗАЛОЖЕНА") + " обезврежена:" + CountDbg("обезврежена") + " взрыв:" + CountDbg("ВЗОРВАЛАСЬ") + " время вышло:" + CountDbg("время вышло") + " раундов:" + round;
                else if (mode == GameMode.PAYLOAD)
                {
                    int pathBad = 0; float pl = cartTotal;
                    for (float sp = 0; sp <= cartTotal; sp += 2f) { Vector2 dr; Vector2 q = SamplePath(sp, out dr); if (InWall(q, .2f)) pathBad++; }
                    ev = "путь " + Mathf.RoundToInt(pl) + " м, точек в стене:" + pathBad + " груз доставлен:" + CountDbg("груз доставлен") + " время вышло:" + CountDbg("время вышло") + " раундов:" + round + " прогресс:" + Mathf.RoundToInt(cartS / Mathf.Max(1f, cartTotal) * 100f) + "%";
                }
                else if (mode == GameMode.FOOTBALL) ev = "голов:" + CountDbg("ГОЛ") + " подборов:" + CountDbg("взял мяч") + " передач:" + CountDbg("pass") + " отобрали:" + CountDbg("отобрал");
                else if (mode == GameMode.SURV) ev = "волн:" + wave;
                else if (mode == GameMode.ELIM) ev = "раундов:" + round;
                else if (mode == GameMode.INFECT) ev = "выживших:" + score[0] + " заразы:" + score[1];
                else if (mode == GameMode.BR) ev = "живых:" + AliveCount() + " зона:" + Mathf.RoundToInt(zoneR);
                else if (mode == GameMode.VIP) ev = "VIP убито " + score[0] + ":" + score[1];
                else if (mode == GameMode.TAGS) ev = "жетонов " + score[0] + ":" + score[1] + " лежит:" + tags.Count;
                else if (mode == GameMode.DEMON) ev = "демон HP:" + (demon != null ? Mathf.RoundToInt(demon.hp / demon.maxhp * 100f) : -1) + "% фаза:" + (demonPhase + 1);
                ev += " гранат:" + CountDbg("nade") + " убийств:" + KillsSum();
                sb.AppendLine(Arena.Maps[m].name + " | " + mode + " | " + steps + " | " + (ended ? "да" : "нет") + " | " + score[0] + ":" + score[1] + " | " + (err ?? "-") + " | " + oob + " | " + inW + " | " + idle + " | " + inT + " | " + hullW + " | " + ev);
                total++;
                if (err != null || oob > 0 || inW > 0 || inT > 0 || hullW > 0) bad++;
                yield return null;
            }
        }
        sb.AppendLine("внутри танков: у стены " + ovWall + ", на открытом " + ovOpen + ", из них с новичком (спавн) " + ovSpawn + ", оба стоят " + ovStill);
        sb.AppendLine("ИТОГО прогонов: " + total + ", с проблемами: " + bad);
        sb.AppendLine("ОШИБКИ В ЛОГЕ (" + logErrs.Count + ")");
        foreach (var l in logErrs) sb.AppendLine(l);
        try { System.IO.File.WriteAllText(System.IO.Path.Combine(Application.dataPath, "../selftest.txt"), sb.ToString(), Encoding.UTF8); } catch (System.Exception e) { Debug.Log("selftest write fail " + e); }
        Debug.Log("SELFTEST DONE " + total + " bad=" + bad);
        Application.Quit();
    }

    int ovWall, ovOpen, ovSpawn, ovStill;
    // корпус глубоко в стене или в другом танке
    void HullChecks(ref int inT, ref int hullW)
    {
        for (int i = 0; i < tanks.Count; i++)
        {
            var a = tanks[i]; if (!a.alive) continue;
            bool air = a.Airborne || a.lift > .5f;
            float ra = HullRad(a), oa = HullOff(a); Vector2 da = M.Dir(a.hull);
            for (int k = -1; k <= 1 && !air; k++)
                if (InWall(a.pos + da * (oa * k), ra * .7f)) { hullW++; break; }
            for (int j = i + 1; j < tanks.Count; j++)
            {
                var b = tanks[j]; if (!b.alive || a.NoCollide || b.NoCollide) continue;
                if ((b.pos - a.pos).sqrMagnitude > 64f) continue;
                float rb = HullRad(b), ob = HullOff(b); Vector2 db = M.Dir(b.hull);
                bool deep = false;
                for (int ka = -1; ka <= 1 && !deep; ka++)
                    for (int kb = -1; kb <= 1; kb++)
                        if (((a.pos + da * (oa * ka)) - (b.pos + db * (ob * kb))).magnitude < (ra + rb) * .7f) { deep = true; break; }
                if (deep) { inT++; if (InWall(a.pos, ra + 1.5f) || InWall(b.pos, rb + 1.5f)) ovWall++; else ovOpen++; if (a.fxInv > 0 || b.fxInv > 0) ovSpawn++; if (a.spd == 0 && b.spd == 0) ovStill++; }
            }
        }
    }

    int KillsSum() { int n = 0; foreach (var t in tanks) n += t.kills; return n; }
    static string FirstLine(string st) { if (string.IsNullOrEmpty(st)) return ""; int i = st.IndexOf('\n'); return i > 0 ? st.Substring(0, i).Trim() : st.Trim(); }
}
