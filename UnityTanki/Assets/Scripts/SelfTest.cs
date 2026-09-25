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

    bool uiAudit;
    List<string> logErrs = new List<string>();
    HashSet<string> auditSeen = new HashSet<string>();
    List<string> auditLog = new List<string>();

    void Start()
    {
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-uiaudit") >= 0) Application.runInBackground = true;
        var args = System.Environment.GetCommandLineArgs();
        bool st1 = System.Array.IndexOf(args, "-selftest") >= 0, st2 = System.Array.IndexOf(args, "-uiaudit") >= 0;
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

    IEnumerator RunSelfTest()
    {
        var sb = new StringBuilder();
        sb.AppendLine("карта | режим | шагов | конец | счёт | ошибка | вне карты | в стене | простой ботов | события");
        var modes = (GameMode[])System.Enum.GetValues(typeof(GameMode));
        int total = 0, bad = 0;
        for (int m = 0; m < Arena.Maps.Length; m++)
        {
            foreach (var mode in modes)
            {
                bool ad = mode == GameMode.BOMB || mode == GameMode.PAYLOAD;
                if (!ad && mode != GameMode.FOOTBALL && m >= 1 && m < 4) continue;   // старые карты: только новые режимы + базовая проверка
                S.map = m; S.mode = mode; S.bots = 9; S.diff = 1; S.wk = Data.Weapons[(total * 5 + m) % Data.Weapons.Length].id; S.hk = Data.Hulls[(total * 3 + m) % Data.Hulls.Length].id;
                S.aug = 7 + (total % 6); S.FixLimit(); S.limit = Settings.Limits(mode)[0];
                float simT = ad ? 420f : mode == GameMode.FOOTBALL ? 240f : 40f;
                dbg.Clear();
                string err = null; int oob = 0, inW = 0, steps = 0, idle = 0;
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
                    foreach (var t in tanks)
                    {
                        if (!t.alive) { last[t] = t.pos; continue; }
                        if (t.pos.x < 0 || t.pos.y < 0 || t.pos.x > Arena.W || t.pos.y > Arena.H) oob++;
                        else if (InWall(t.pos, .1f)) inW++;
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
                ev += " гранат:" + CountDbg("nade") + " убийств:" + KillsSum();
                sb.AppendLine(Arena.Maps[m].name + " | " + mode + " | " + steps + " | " + (ended ? "да" : "нет") + " | " + score[0] + ":" + score[1] + " | " + (err ?? "-") + " | " + oob + " | " + inW + " | " + idle + " | " + ev);
                total++;
                if (err != null || oob > 0 || inW > 0) bad++;
                yield return null;
            }
        }
        sb.AppendLine("ИТОГО прогонов: " + total + ", с проблемами: " + bad);
        sb.AppendLine("ОШИБКИ В ЛОГЕ (" + logErrs.Count + ")");
        foreach (var l in logErrs) sb.AppendLine(l);
        try { System.IO.File.WriteAllText(System.IO.Path.Combine(Application.dataPath, "../selftest.txt"), sb.ToString(), Encoding.UTF8); } catch (System.Exception e) { Debug.Log("selftest write fail " + e); }
        Debug.Log("SELFTEST DONE " + total + " bad=" + bad);
        Application.Quit();
    }

    int KillsSum() { int n = 0; foreach (var t in tanks) n += t.kills; return n; }
    static string FirstLine(string st) { if (string.IsNullOrEmpty(st)) return ""; int i = st.IndexOf('\n'); return i > 0 ? st.Substring(0, i).Trim() : st.Trim(); }
}
