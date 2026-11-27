using System.Collections.Generic;
using System.Threading;
using UnityEngine;

// Процедурная музыка без внешних файлов. Каждый трек — песня со структурой
// (вступление, куплет, припев, брейк с подъёмом, припев), стерео, реверб, дилей, сайдчейн от бочки.
// Мелодия сочиняется по гармонии трека: мотив, ответ, повтор и каденция на тонику.
// Треки синтезируются в фоновом потоке, чтобы не подвешивать игру.
public static class Music
{
    const int SR = 32000;
    public const int BOSS = 100, LOBBY = 101;

    static readonly object lk = new object();
    static readonly Dictionary<int, AudioClip> clips = new Dictionary<int, AudioClip>();
    static readonly Dictionary<int, float[]> ready = new Dictionary<int, float[]>();
    static readonly HashSet<int> busy = new HashSet<int>();
    static readonly List<int> order = new List<int>();

    public static void Init() { Get(LOBBY); }

    // клип трека; null, пока он ещё синтезируется (тогда просто спросить ещё раз позже)
    public static AudioClip Get(int key)
    {
        AudioClip c;
        if (clips.TryGetValue(key, out c) && c != null) return c;
        float[] data = null;
        lock (lk) { if (ready.TryGetValue(key, out data)) ready.Remove(key); }
        if (data != null)
        {
            c = AudioClip.Create("music" + key, data.Length / 2, 2, SR, false);
            c.SetData(data, 0);
            clips[key] = c; order.Remove(key); order.Add(key);
            // в памяти держим ангар и два последних боевых трека
            for (int i = 0; i < order.Count && order.Count > 3; i++)
            {
                int k = order[i];
                if (k == LOBBY || k == key) continue;
                AudioClip old; if (clips.TryGetValue(k, out old) && old != null) Object.Destroy(old);
                clips.Remove(k); order.RemoveAt(i); i--;
            }
            return c;
        }
        lock (lk) { if (busy.Contains(key)) return null; busy.Add(key); }
        var th = new Thread(() =>
        {
            float[] d;
            try { d = Render(key); } catch (System.Exception) { d = new float[SR * 2]; }
            lock (lk) { ready[key] = d; busy.Remove(key); }
        });
        th.IsBackground = true;
        th.Start();
        return null;
    }

    public static int KeyFor(int map, bool boss) { return boss ? BOSS : Mathf.Clamp(map, 0, Themes.Length - 1); }
    public static string ThemeName(int key) { return ThemeOf(key).name; }

    // ================= описание трека =================
    static readonly int[] MINOR = { 0, 2, 3, 5, 7, 8, 10 }, MAJOR = { 0, 2, 4, 5, 7, 9, 11 }, DORIAN = { 0, 2, 3, 5, 7, 9, 10 },
        PHRYG = { 0, 1, 3, 5, 7, 8, 10 }, HARM = { 0, 2, 3, 5, 7, 8, 11 }, PHDOM = { 0, 1, 4, 5, 7, 8, 10 };

    const int KICK = 1, SNARE = 2, HAT = 4, HATL = 8, BASS = 16, ARP = 32, PAD = 64, LEAD = 128, LEADHI = 256, CRASH = 512,
        RISE = 1024, ROLL = 2048, PROGB = 4096, FILT = 8192, LEADSOFT = 16384, PERC = 32768, DRONE = 65536;

    class Theme
    {
        public string name; public int seed;
        public float bpm = 120f, swing = 0f; public int key = 57; public int[] scale = MINOR;
        public int[] progA = { 0, 5, 2, 6 }, progB = { 3, 0, 5, 6 };
        public int kick = M(0, 4, 8, 12), snare = M(4, 12); public bool clap; public float kickAmp = 1f, snareAmp = .55f;
        public int hats = 2, perc = 0;   // hats: 0 нет, 1 восьмые, 2 шестнадцатые, 3 открытые на слабую + закрытые; perc: 1 томы, 2 лязг, 3 шейкер, 4 племенные томы
        public int bassStyle = 1, bassWave = 1; public float bassAmp = .42f, bassLp = .12f, bassLpEnv = .3f;
        public int leadWave = 4; public float leadAmp = .1f, leadVib = .25f, leadDec = 1.2f, dens = .7f;
        public int arpWave = 2, arpRate = 1, arpOct = 12; public int[] arp = { 0, 1, 2, 3, 2, 1 }; public float arpAmp = .05f;
        public int padWave = 4; public float padAmp = .045f;
        public float duck = .45f, room = .6f, rv = .5f, delay = .2f;
        public int[][] form;
    }
    static int M(params int[] s) { int m = 0; foreach (int x in s) m |= 1 << x; return m; }

    static readonly int[][] FormSong =
    {
        new[] { 4, PAD | ARP | HATL | FILT | RISE },
        new[] { 8, KICK | SNARE | HAT | BASS | ARP | PAD | LEAD | PERC | CRASH },
        new[] { 8, KICK | SNARE | HAT | BASS | ARP | PAD | LEADHI | PERC | CRASH | PROGB | ROLL },
        new[] { 4, PAD | ARP | LEADSOFT | FILT | RISE | PROGB },
        new[] { 8, KICK | SNARE | HAT | BASS | ARP | PAD | LEADHI | PERC | CRASH | PROGB },
    };
    static readonly int[][] FormBoss =
    {
        new[] { 4, PAD | DRONE | PERC | RISE },
        new[] { 8, KICK | SNARE | HAT | BASS | ARP | PAD | LEAD | PERC | CRASH | ROLL },
        new[] { 8, KICK | SNARE | HAT | BASS | ARP | PAD | LEADHI | PERC | CRASH | PROGB | ROLL },
        new[] { 4, PAD | DRONE | ARP | LEADSOFT | FILT | RISE },
        new[] { 8, KICK | SNARE | HAT | BASS | ARP | PAD | LEADHI | PERC | CRASH | PROGB },
    };
    static readonly int[][] FormLobby =
    {
        new[] { 4, PAD | ARP | FILT },
        new[] { 8, PAD | ARP | LEAD | BASS | HATL | KICK | PERC },
        new[] { 8, PAD | ARP | LEADHI | BASS | HAT | KICK | SNARE | PERC | PROGB },
        new[] { 4, PAD | LEADSOFT | ARP | PROGB },
    };

    // своя тема у каждой карты (индекс = номер карты)
    static readonly Theme[] Themes =
    {
        new Theme { name = "Неон-Арена: синтвейв", seed = 11, bpm = 118, key = 57, scale = MINOR, progA = new[] { 0, 5, 2, 6 }, progB = new[] { 3, 0, 5, 6 },
            hats = 2, bassStyle = 1, leadWave = 4, arpWave = 2, padWave = 4, duck = .45f, rv = .55f, delay = .25f },
        new Theme { name = "Фабрика: индастриал", seed = 22, bpm = 112, key = 50, scale = PHRYG, progA = new[] { 0, 0, 5, 6 }, progB = new[] { 3, 4, 0, 6 },
            kick = M(0, 4, 8, 10, 12), clap = true, hats = 1, perc = 2, bassStyle = 3, bassWave = 2, bassLp = .08f, bassLpEnv = .55f,
            leadWave = 2, leadAmp = .08f, dens = .55f, arpWave = 5, arpRate = 2, padWave = 1, padAmp = .035f, duck = .5f, rv = .35f, delay = .15f },
        new Theme { name = "Город: фанк-диско", seed = 33, bpm = 116, key = 52, scale = DORIAN, progA = new[] { 0, 3, 0, 3 }, progB = new[] { 6, 5, 3, 4 }, swing = .12f,
            clap = true, hats = 3, perc = 3, bassStyle = 4, bassWave = 1, bassLp = .2f, leadWave = 5, leadDec = 5f, leadVib = .1f,
            arpWave = 7, arpRate = 2, arp = new[] { 0, 2, 1, 3 }, padWave = 6, padAmp = .03f, duck = .4f, rv = .4f, delay = .2f },
        new Theme { name = "Крепость: эпик", seed = 44, bpm = 92, key = 50, scale = MINOR, progA = new[] { 0, 5, 3, 4 }, progB = new[] { 5, 2, 6, 4 },
            kick = M(0, 7, 8), snare = M(8), hats = 1, perc = 1, bassStyle = 0, leadWave = 4, leadVib = .4f, leadDec = .6f, dens = .55f,
            arpWave = 3, arpRate = 2, padWave = 6, padAmp = .06f, duck = .2f, room = .9f, rv = .8f, delay = .1f },
        new Theme { name = "Пустыня: восточный лад", seed = 55, bpm = 100, key = 52, scale = PHDOM, progA = new[] { 0, 1, 0, 6 }, progB = new[] { 3, 1, 0, 0 },
            kick = M(0, 6, 10), hats = 1, perc = 4, bassStyle = 4, bassWave = 3, leadWave = 3, leadVib = .6f, leadDec = 3f,
            arpWave = 7, arpRate = 2, arp = new[] { 0, 2, 1, 3, 2, 1 }, padWave = 3, padAmp = .04f, duck = .3f, rv = .5f, delay = .3f },
        new Theme { name = "Арктика: холодный эмбиент", seed = 66, bpm = 84, key = 57, scale = MINOR, progA = new[] { 0, 5, 2, 6 }, progB = new[] { 3, 4, 5, 4 },
            kick = M(0, 10), kickAmp = .6f, snare = M(8), snareAmp = .3f, hats = 1, bassStyle = 0, bassWave = 0, leadWave = 7, leadDec = 2f, leadVib = 0f, dens = .45f,
            arpWave = 7, arpRate = 2, arpOct = 24, padWave = 0, padAmp = .07f, duck = .15f, room = 1f, rv = .9f, delay = .4f },
        new Theme { name = "Лабиринт: напряжение", seed = 77, bpm = 136, key = 57, scale = HARM, progA = new[] { 0, 0, 5, 4 }, progB = new[] { 3, 3, 4, 4 },
            kick = M(0, 4, 8, 12, 14), hats = 2, perc = 2, bassStyle = 3, bassWave = 2, bassLp = .1f, bassLpEnv = .45f, leadWave = 2, leadAmp = .08f,
            arpWave = 1, arpRate = 1, arp = new[] { 0, 3, 1, 2 }, padAmp = .03f, duck = .5f, rv = .4f, delay = .2f },
        new Theme { name = "Каньон: вестерн", seed = 88, bpm = 96, key = 57, scale = MINOR, progA = new[] { 0, 6, 5, 4 }, progB = new[] { 3, 0, 4, 0 }, swing = .25f,
            kick = M(0, 8), hats = 1, perc = 3, bassStyle = 1, bassWave = 3, leadWave = 3, leadVib = .5f, leadDec = 2f,
            arpWave = 5, arpRate = 2, padWave = 3, padAmp = .03f, duck = .25f, rv = .5f, delay = .35f },
        new Theme { name = "Равнина: хаус", seed = 99, bpm = 124, key = 60, scale = MAJOR, progA = new[] { 5, 3, 0, 4 }, progB = new[] { 3, 4, 5, 0 },
            clap = true, hats = 3, bassStyle = 2, leadWave = 4, arpWave = 2, arp = new[] { 0, 2, 1, 3 }, padWave = 4, padAmp = .05f, duck = .55f, rv = .5f, delay = .25f },
        new Theme { name = "Оазис: пески и миражи", seed = 111, bpm = 98, key = 52, scale = HARM, progA = new[] { 0, 5, 6, 0 }, progB = new[] { 3, 4, 0, 4 }, swing = .1f,
            kick = M(0, 7, 10), hats = 1, perc = 4, bassStyle = 4, bassWave = 0, leadWave = 3, leadVib = .5f, leadDec = 2.5f,
            arpWave = 3, arpRate = 2, padWave = 6, padAmp = .04f, duck = .3f, rv = .6f, delay = .3f },
        new Theme { name = "Кратеры: тёмное техно", seed = 122, bpm = 130, key = 53, scale = MINOR, progA = new[] { 0, 0, 6, 5 }, progB = new[] { 3, 3, 0, 6 },
            kickAmp = 1.1f, clap = true, hats = 3, perc = 2, bassStyle = 3, bassWave = 1, bassLp = .07f, bassLpEnv = .6f, leadWave = 2, leadAmp = .07f, dens = .35f,
            arpWave = 1, arpRate = 1, padWave = 1, padAmp = .03f, duck = .6f, rv = .45f, delay = .3f },
        new Theme { name = "Плато: прогрессив", seed = 133, bpm = 122, key = 55, scale = MAJOR, progA = new[] { 0, 4, 5, 3 }, progB = new[] { 5, 3, 0, 4 },
            clap = true, hats = 2, bassStyle = 1, leadWave = 4, leadVib = .2f, arpWave = 7, arpRate = 1, arp = new[] { 0, 1, 2, 3, 2, 1, 0, 2 },
            padWave = 4, padAmp = .05f, duck = .5f, rv = .55f, delay = .3f },
        new Theme { name = "Вулкан: лава", seed = 144, bpm = 146, key = 48, scale = HARM, progA = new[] { 0, 5, 3, 4 }, progB = new[] { 5, 3, 4, 4 },
            kick = M(0, 4, 8, 10, 12), kickAmp = 1.15f, hats = 2, perc = 1, bassStyle = 3, bassWave = 2, bassLp = .1f, bassLpEnv = .7f,
            leadWave = 1, leadVib = .2f, arpWave = 1, arpRate = 1, padWave = 1, padAmp = .04f, duck = .55f, rv = .45f, delay = .15f },
        new Theme { name = "Порт: чилл-хаус", seed = 155, bpm = 120, key = 53, scale = MAJOR, progA = new[] { 1, 4, 0, 5 }, progB = new[] { 3, 4, 2, 5 }, swing = .08f,
            kickAmp = .9f, clap = true, snareAmp = .4f, hats = 3, perc = 3, bassStyle = 2, bassWave = 3, leadWave = 7, leadDec = 3f, leadVib = .1f,
            arpWave = 7, arpRate = 2, padWave = 3, padAmp = .05f, duck = .45f, rv = .55f, delay = .3f },
        new Theme { name = "Руины: меланхолия", seed = 166, bpm = 98, key = 50, scale = DORIAN, progA = new[] { 0, 6, 3, 0 }, progB = new[] { 5, 6, 3, 4 },
            kick = M(0, 8, 11), hats = 1, perc = 3, bassStyle = 1, bassWave = 3, leadWave = 3, leadVib = .5f, leadDec = 1.5f,
            arpWave = 0, arpRate = 2, padWave = 0, padAmp = .06f, duck = .25f, room = .85f, rv = .7f, delay = .3f },
        new Theme { name = "Мост: героика", seed = 177, bpm = 126, key = 55, scale = MINOR, progA = new[] { 0, 5, 2, 6 }, progB = new[] { 5, 6, 0, 4 },
            hats = 2, perc = 1, bassStyle = 1, leadWave = 4, leadVib = .3f, arpWave = 2, arpRate = 1, padWave = 4, padAmp = .05f, duck = .45f, rv = .5f, delay = .2f },
        new Theme { name = "Космодром: космос", seed = 188, bpm = 112, key = 59, scale = MINOR, progA = new[] { 0, 5, 3, 6 }, progB = new[] { 5, 3, 0, 4 },
            kickAmp = .9f, hats = 3, bassStyle = 1, bassLp = .1f, bassLpEnv = .5f, leadWave = 4, leadVib = .3f,
            arpWave = 7, arpRate = 1, arp = new[] { 0, 1, 2, 3, 2, 3, 1, 2 }, padWave = 4, padAmp = .06f, duck = .4f, room = .95f, rv = .8f, delay = .45f },
        new Theme { name = "Джунгли: барабаны", seed = 199, bpm = 108, key = 55, scale = DORIAN, progA = new[] { 0, 6, 3, 0 }, progB = new[] { 3, 4, 6, 0 },
            kick = M(0, 6, 10), clap = true, snareAmp = .4f, hats = 1, perc = 4, bassStyle = 4, bassWave = 0, leadWave = 7, leadDec = 6f, leadVib = 0f,
            arpWave = 7, arpRate = 2, padWave = 3, padAmp = .04f, duck = .3f, rv = .5f, delay = .25f },
    };

    static readonly Theme BossTheme = new Theme { name = "Демон: битва с боссом", seed = 666, bpm = 148, key = 48, scale = HARM, progA = new[] { 0, 5, 3, 4 }, progB = new[] { 0, 3, 5, 4 },
        kick = M(0, 4, 8, 11, 12, 14), kickAmp = 1.2f, hats = 2, perc = 1, bassStyle = 3, bassWave = 1, bassLp = .1f, bassLpEnv = .7f,
        leadWave = 4, leadAmp = .13f, leadVib = .3f, arpWave = 1, arpRate = 1, padWave = 6, padAmp = .07f, duck = .55f, room = .8f, rv = .6f, delay = .15f, form = FormBoss };

    static readonly Theme LobbyTheme = new Theme { name = "Ангар", seed = 7, bpm = 84, key = 53, scale = MAJOR, progA = new[] { 3, 4, 0, 5 }, progB = new[] { 1, 4, 0, 0 }, swing = .15f,
        kick = M(0, 10), kickAmp = .55f, snare = M(8), clap = true, snareAmp = .25f, hats = 1, perc = 3, bassStyle = 0, bassWave = 0, bassAmp = .35f,
        leadWave = 7, leadAmp = .08f, leadDec = 2.5f, leadVib = 0f, dens = .4f, arpWave = 3, arpRate = 2, arpAmp = .04f, padWave = 3, padAmp = .05f,
        duck = .2f, room = .9f, rv = .8f, delay = .35f, form = FormLobby };

    static Theme ThemeOf(int key) { return key == LOBBY ? LobbyTheme : key == BOSS ? BossTheme : Themes[Mathf.Clamp(key, 0, Themes.Length - 1)]; }

    // ================= синтез =================
    class Synth
    {
        public int n; public float[] L, R, rv, dl, duck;
        uint s = 2463534242u;
        public Synth(int n, uint seed) { this.n = n; L = new float[n]; R = new float[n]; rv = new float[n]; dl = new float[n]; duck = new float[n]; for (int i = 0; i < n; i++) duck[i] = 1f; s ^= seed * 2654435761u; if (s == 0) s = 1; }
        public float Rnd() { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return (s & 0xFFFFFF) / 8388608f - 1f; }
    }

    static float Hz(float midi) { return 440f * Mathf.Pow(2f, (midi - 69f) / 12f); }
    static float Frac(float x) { return x - Mathf.Floor(x); }

    struct V
    {
        public float dur, midi, amp, att, dec, lp, lpEnv, pan, send, dsend, vib;
        public int wave; public bool ducked;
    }

    static void Tone(Synth x, int start, V v)
    {
        int len = (int)(v.dur * SR), rel = Mathf.Max(1, Mathf.Min(len / 4, (int)(.04f * SR)));
        float f = Hz(v.midi), p1 = 0f, p2 = .33f, p3 = .67f, y = 0f, y2 = 0f;
        float gl = Mathf.Cos((v.pan + 1f) * .25f * Mathf.PI), gr = Mathf.Sin((v.pan + 1f) * .25f * Mathf.PI);
        float att = Mathf.Max(.002f, v.att);
        for (int i = 0; i < len; i++)
        {
            int idx = start + i;
            if (idx >= x.n) break;
            if (idx < 0) continue;
            float t = i / (float)SR;
            float ff = f;
            if (v.vib > 0) ff *= 1f + v.vib * .006f * Mathf.Sin(t * 34.5f) * Mathf.Min(1f, t * 2.5f);
            float inc = ff / SR;
            p1 = Frac(p1 + inc);
            float o;
            switch (v.wave)
            {
                case 1: o = p1 * 2f - 1f; break;
                case 2: o = p1 < .5f ? 1f : -1f; break;
                case 3: o = Mathf.Abs(p1 - .5f) * 4f - 1f; break;
                case 4: p2 = Frac(p2 + inc * 1.0071f); p3 = Frac(p3 + inc * .9933f); o = (p1 + p2 + p3 - 1.5f) * .9f; break;   // супер-пила
                case 5: o = p1 < .25f ? 1f : -1f; break;
                case 6: o = (Mathf.Sin(p1 * 6.2832f) + .5f * Mathf.Sin(p1 * 12.566f) + .25f * Mathf.Sin(p1 * 18.85f)) * .6f; break;   // орган/хор
                case 7: o = Mathf.Sin(p1 * 6.2832f + 1.6f * Mathf.Sin(p1 * 6.2832f * 3.5f) * Mathf.Exp(-t * 7f)); break;          // колокол/марimba (FM)
                default: o = Mathf.Sin(p1 * 6.2832f); break;
            }
            float c = Mathf.Min(1f, v.lp + v.lpEnv * Mathf.Exp(-t * 14f));
            y += (o - y) * c; y2 += (y - y2) * c;
            float env = t < att ? t / att : Mathf.Exp(-v.dec * (t - att));
            if (i > len - rel) env *= (len - i) / (float)rel;
            float s = y2 * env * v.amp;
            if (v.ducked) s *= x.duck[idx];
            x.L[idx] += s * gl; x.R[idx] += s * gr;
            if (v.send > 0) x.rv[idx] += s * v.send;
            if (v.dsend > 0) x.dl[idx] += s * v.dsend;
        }
    }

    static void Add(Synth x, int idx, float s, float pan, float send)
    {
        if (idx < 0 || idx >= x.n) return;
        float gl = Mathf.Cos((pan + 1f) * .25f * Mathf.PI), gr = Mathf.Sin((pan + 1f) * .25f * Mathf.PI);
        x.L[idx] += s * gl; x.R[idx] += s * gr; x.rv[idx] += s * send;
    }

    static void Kick(Synth x, int at, float amp)
    {
        int n = (int)(.38f * SR); float ph = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            ph = Frac(ph + (46f + 125f * Mathf.Exp(-t * 30f)) / SR);
            float s = Mathf.Sin(ph * 6.2832f) * Mathf.Exp(-t * 8f) * amp;
            if (t < .004f) s += x.Rnd() * .35f * amp * (1f - t / .004f);
            Add(x, at + i, (float)System.Math.Tanh(s * 1.4f), 0f, 0f);
        }
    }

    static void Snare(Synth x, int at, float amp, bool clap)
    {
        int n = (int)(.28f * SR); float prev = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR, nz = x.Rnd(), hp = nz - prev * .7f; prev = nz;
            float env;
            if (clap) env = (t < .03f ? Mathf.Exp(-(t % .01f) * 260f) : Mathf.Exp(-(t - .03f) * 16f)) * .9f;
            else env = Mathf.Exp(-t * 19f);
            float s = hp * env * amp * .7f;
            if (!clap) s += Mathf.Sin(t * 185f * 6.2832f) * Mathf.Exp(-t * 30f) * amp * .55f;
            Add(x, at + i, s, 0f, .28f);
        }
    }

    static void Hat(Synth x, int at, float amp, bool open, float pan)
    {
        int n = (int)((open ? .32f : .06f) * SR); float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR, nz = x.Rnd();
            lp += (nz - lp) * .25f;
            Add(x, at + i, (nz - lp) * Mathf.Exp(-t * (open ? 9f : 75f)) * amp, pan, .05f);
        }
    }

    static void Tom(Synth x, int at, float midi, float amp, float pan)
    {
        int n = (int)(.45f * SR); float ph = 0f, f = Hz(midi);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            ph = Frac(ph + f * (1f + .6f * Mathf.Exp(-t * 18f)) / SR);
            Add(x, at + i, Mathf.Sin(ph * 6.2832f) * Mathf.Exp(-t * 8f) * amp, pan, .2f);
        }
    }

    static void Clank(Synth x, int at, float amp, float pan)
    {
        int n = (int)(.12f * SR); float p1 = 0f, p2 = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            p1 = Frac(p1 + 1730f / SR); p2 = Frac(p2 + 2470f / SR);
            float s = ((p1 < .5f ? 1f : -1f) * (p2 < .5f ? 1f : -1f) * .5f + x.Rnd() * .4f) * Mathf.Exp(-t * 32f) * amp;
            Add(x, at + i, s, pan, .25f);
        }
    }

    static void Crash(Synth x, int at, float amp)
    {
        int n = (int)(1.8f * SR); float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR, nz = x.Rnd();
            lp += (nz - lp) * .35f;
            float s = (nz - lp) * Mathf.Exp(-t * 2.2f) * amp;
            int idx = at + i; if (idx >= x.n) break;
            x.L[idx] += s * (.8f + .2f * x.Rnd()); x.R[idx] += s * (.8f + .2f * x.Rnd()); x.rv[idx] += s * .3f;
        }
    }

    static void Riser(Synth x, int at, int len, float amp)
    {
        float y = 0f;
        for (int i = 0; i < len; i++)
        {
            float k = i / (float)len;
            y += (x.Rnd() - y) * (.02f + .6f * k * k);
            Add(x, at + i, y * k * k * amp, Mathf.Sin(k * 20f) * .5f, .4f);
        }
    }

    // ================= сочинение =================
    static int Deg(Theme th, int d, int oct)
    {
        int o = d >= 0 ? d / 7 : (d - 6) / 7;
        int m = d - o * 7;
        return th.key + th.scale[m] + 12 * (o + oct);
    }

    struct Note { public int step, len, midi; }

    static readonly int[][] Rhythms =
    {
        new[] { 0, 3, 6, 8, 11, 14 }, new[] { 0, 4, 6, 8, 12 }, new[] { 0, 2, 4, 7, 10, 12, 14 }, new[] { 0, 6, 8, 10, 12 },
        new[] { 2, 4, 6, 10, 14 }, new[] { 0, 3, 8, 11 }, new[] { 0, 4, 8, 10, 12, 14 }, new[] { 0, 6, 12 },
    };

    // фраза на 4 такта: мотив, ответ, повтор мотива, каденция на тонику аккорда
    static List<Note> Phrase(System.Random r, Theme th, int[] prog, int lo, float dens)
    {
        var res = new List<Note>();
        int a = r.Next(Rhythms.Length), b = r.Next(Rhythms.Length);
        var motif = new List<int>();
        int deg = lo + 4;
        for (int bar = 0; bar < 4; bar++)
        {
            int[] rh = (bar == 1 || bar == 3) ? Rhythms[b] : Rhythms[a];
            int cd = prog[bar % prog.Length];
            var steps = new List<int>();
            for (int k = 0; k < rh.Length; k++) if (k == 0 || r.NextDouble() < dens + .2f) steps.Add(rh[k]);
            for (int k = 0; k < steps.Count; k++)
            {
                int st = steps[k];
                bool last = bar == 3 && k == steps.Count - 1;
                if (bar == 2 && k < motif.Count) deg = motif[k];
                else if (last) deg = Nearest(deg, cd, 0);
                else if (st % 4 == 0) deg = Nearest(deg + r.Next(-2, 3), cd, r.Next(3) * 2);
                else deg += new[] { -1, 1, -2, 2, 1, -1, 0 }[r.Next(7)];
                deg = Mathf.Clamp(deg, lo, lo + 10);
                if (bar == 0) motif.Add(deg);
                int next = k + 1 < steps.Count ? steps[k + 1] : 16;
                int len = last ? 16 - st : Mathf.Clamp(next - st, 1, 6);
                res.Add(new Note { step = bar * 16 + st, len = len, midi = Deg(th, deg, 1) });
            }
        }
        return res;
    }

    // ближайшая к d ступень аккорда (тоника/терция/квинта)
    static int Nearest(int d, int chordDeg, int pref)
    {
        int best = d, bd = 99;
        for (int o = -2; o <= 3; o++)
            for (int k = 0; k <= 4; k += 2)
            {
                int c = chordDeg + k + 7 * o;
                int dd = Mathf.Abs(c - d) + (k == pref ? 0 : 1);
                if (dd < bd) { bd = dd; best = c; }
            }
        return best;
    }

    static float[] Render(int key)
    {
        var th = ThemeOf(key);
        var form = th.form ?? FormSong;
        var rng = new System.Random(th.seed);
        float stepSec = 60f / th.bpm / 4f;
        int bars = 0; foreach (var s in form) bars += s[0];
        int loopN = (int)(bars * 16 * stepSec * SR), tail = (int)(2 * 16 * stepSec * SR);
        var x = new Synth(loopN + tail, (uint)th.seed);
        System.Func<int, int> At = s => (int)((s + ((s & 1) == 1 ? th.swing : 0f)) * stepSec * SR);

        // мелодии: куплетная и припевная фразы, у второго припева — своя
        var melA = Phrase(rng, th, th.progA, 0, th.dens);
        var melA2 = Phrase(rng, th, th.progA, 0, th.dens);
        var melB = Phrase(rng, th, th.progB, 2, Mathf.Min(1f, th.dens + .1f));
        var melB2 = Phrase(rng, th, th.progB, 3, Mathf.Min(1f, th.dens + .15f));

        // проход 1: бочки → огибающая сайдчейна
        int bar0 = 0;
        foreach (var sec in form)
        {
            for (int b = 0; b < sec[0]; b++)
                if ((sec[1] & KICK) != 0)
                    for (int st = 0; st < 16; st++)
                        if ((th.kick >> st & 1) == 1)
                        {
                            int at = At((bar0 + b) * 16 + st), dn = (int)(.3f * SR);
                            for (int i = 0; i < dn && at + i < x.n; i++)
                            {
                                float dv = 1f - th.duck * Mathf.Exp(-(i / (float)SR) * 11f);
                                if (dv < x.duck[at + i]) x.duck[at + i] = dv;
                            }
                        }
            bar0 += sec[0];
        }

        // проход 2: всё остальное
        bar0 = 0; int secIdx = 0;
        foreach (var sec in form)
        {
            int f = sec[1], nb = sec[0];
            bool hi = (f & LEADHI) != 0;
            List<Note> mel = (f & (LEAD | LEADHI | LEADSOFT)) == 0 ? null : hi ? (secIdx >= 4 ? melB2 : melB) : melA;
            for (int b = 0; b < nb; b++)
            {
                int gb = bar0 + b;
                int[] prog = (f & PROGB) != 0 ? th.progB : th.progA;
                int cd = prog[b % 4];
                float filt = (f & FILT) != 0 ? Mathf.Lerp(.15f, 1f, (b + 1f) / nb) : 1f;
                bool lastBar = b == nb - 1;
                int barAt = At(gb * 16);
                if (b == 0 && (f & CRASH) != 0) Crash(x, barAt, .22f);
                if (lastBar && (f & RISE) != 0) Riser(x, barAt, At((gb + 1) * 16) - barAt, .25f);
                // пэд
                if ((f & PAD) != 0)
                    for (int k = 0; k < 4; k++)
                        Tone(x, barAt, new V { dur = 16 * stepSec + .25f, midi = Deg(th, cd + k * 2, -1) + (k == 3 ? 0 : 0), wave = th.padWave, amp = th.padAmp, att = .35f, dec = .15f, lp = .2f * filt + .05f, pan = -.5f + k * .33f, send = .55f, ducked = true });
                if ((f & DRONE) != 0)
                    Tone(x, barAt, new V { dur = 16 * stepSec + .2f, midi = th.key - 24, wave = 1, amp = .14f, att = .5f, dec = .05f, lp = .03f, lpEnv = .02f, send = .3f, ducked = true });
                for (int st = 0; st < 16; st++)
                {
                    int s = gb * 16 + st, at = At(s);
                    bool fill = lastBar && (f & ROLL) != 0 && st >= 12;
                    // ударные
                    if ((f & KICK) != 0 && (th.kick >> st & 1) == 1) Kick(x, at, th.kickAmp);
                    if ((f & SNARE) != 0 && ((th.snare >> st & 1) == 1 || fill)) Snare(x, at, th.snareAmp * (fill ? .45f + (st - 12) * .15f : 1f), th.clap && !fill);
                    if ((f & (HAT | HATL)) != 0)
                    {
                        float ha = (f & HATL) != 0 ? .07f : .13f;
                        if (th.hats == 2) Hat(x, at, (st & 1) == 1 ? ha * 1.2f : ha * .7f, false, .2f);
                        else if (th.hats == 1 && st % 2 == 0) Hat(x, at, ha, false, .2f);
                        else if (th.hats == 3) { if (st % 4 == 2) Hat(x, at, ha * 1.1f, true, -.15f); else if (st % 2 == 1) Hat(x, at, ha * .6f, false, .25f); }
                    }
                    if ((f & PERC) != 0)
                    {
                        if (th.perc == 1 && (fill || (st == 14 && b % 2 == 1))) Tom(x, at, th.key - 12 - (st - 12) * 2, .35f, -.3f + (st % 4) * .2f);
                        else if (th.perc == 2 && st % 4 == 2) Clank(x, at, .14f, st % 8 == 2 ? -.4f : .4f);
                        else if (th.perc == 3 && st % 2 == 1) Hat(x, at, .06f, false, -.35f);
                        else if (th.perc == 4 && (st == 3 || st == 7 || st == 10 || st == 13 || st == 15)) Tom(x, at, th.key - 12 + (st > 9 ? 5 : 0), .3f, st > 9 ? .35f : -.35f);
                    }
                    // бас
                    if ((f & BASS) != 0)
                    {
                        bool on; float bl; int oct = 0;
                        switch (th.bassStyle)
                        {
                            case 0: on = st == 0; bl = 16f; break;
                            case 2: on = st % 4 == 2; bl = 1.6f; break;
                            case 3: on = true; bl = .9f; oct = st % 8 == 6 ? 12 : 0; break;
                            case 4: on = st == 0 || st == 3 || st == 6 || st == 10 || st == 12 || st == 14; bl = 1.8f; oct = st == 6 || st == 14 ? 12 : 0; break;
                            default: on = st % 2 == 0; bl = 1.7f; oct = st % 8 == 6 ? 12 : 0; break;
                        }
                        if (on) Tone(x, at, new V { dur = bl * stepSec, midi = Deg(th, cd, -2) + oct, wave = th.bassWave, amp = th.bassAmp * (st % 4 == 0 ? 1f : .8f), att = .004f, dec = th.bassStyle == 0 ? .4f : 3f, lp = th.bassLp, lpEnv = th.bassLpEnv, ducked = true });
                    }
                    // арпеджио
                    if ((f & ARP) != 0 && th.arpRate > 0 && st % th.arpRate == 0)
                    {
                        int ai = th.arp[(s / th.arpRate) % th.arp.Length];
                        Tone(x, at, new V { dur = stepSec * th.arpRate * 1.5f, midi = Deg(th, cd + ai * 2, 0) + th.arpOct - 12, wave = th.arpWave, amp = th.arpAmp * ((f & LEADSOFT) != 0 ? .8f : 1f), att = .003f, dec = 9f, lp = .12f * filt + .04f, lpEnv = .35f * filt, pan = (s & 1) == 0 ? -.4f : .4f, send = .2f, dsend = th.delay, ducked = true });
                    }
                }
                // мелодия: 4-тактовая фраза повторяется по разделу
                if (mel != null)
                {
                    int ph = b % 4;
                    var list = (b >= 4 && !hi) ? melA2 : mel;
                    bool soft = (f & LEADSOFT) != 0;
                    foreach (var nt in list)
                    {
                        if (nt.step / 16 != ph) continue;
                        int s = gb * 16 + nt.step % 16;
                        Tone(x, At(s), new V { dur = nt.len * stepSec * .95f, midi = nt.midi + (hi && secIdx >= 4 && th.leadWave != 7 ? 0 : 0) - (soft ? 12 : 0), wave = th.leadWave, amp = th.leadAmp * (soft ? .6f : hi ? 1.1f : 1f), att = .012f, dec = th.leadDec, lp = .35f, lpEnv = .3f, vib = th.leadVib, send = .35f, dsend = th.delay * .7f, ducked = true });
                    }
                }
            }
            bar0 += nb; secIdx++;
        }
        return Finish(x, th, loopN);
    }

    // дилей, реверб, сатурация, нормализация; хвост заворачивается в начало — петля без шва
    static float[] Finish(Synth x, Theme th, int loopN)
    {
        int n = x.n;
        // пинг-понг дилей на пунктирную восьмую
        int D = Mathf.Max(1, (int)(3f * 60f / th.bpm / 4f * SR));
        var bl = new float[D]; var br = new float[D]; int bi = 0;
        for (int i = 0; i < n; i++)
        {
            float ol = bl[bi], orr = br[bi];
            bl[bi] = x.dl[i] + orr * .42f;
            br[bi] = ol * .42f;
            x.L[i] += ol * .6f; x.R[i] += orr * .6f; x.rv[i] += (ol + orr) * .15f;
            if (++bi >= D) bi = 0;
        }
        // реверб (Шрёдер): 4 гребёнки + 2 фазовращателя на канал
        float fb = .74f + .2f * th.room, damp = .3f;
        int[] cl = { 1116, 1188, 1277, 1356 }, ap = { 556, 441 };
        for (int ch = 0; ch < 2; ch++)
        {
            float[] outp = ch == 0 ? x.L : x.R;
            int sp = ch == 0 ? 0 : 23;
            var cb = new float[4][]; var ci = new int[4]; var cf = new float[4];
            for (int k = 0; k < 4; k++) cb[k] = new float[(int)((cl[k] + sp) * SR / 44100f)];
            var ab = new float[2][]; var ai = new int[2];
            for (int k = 0; k < 2; k++) ab[k] = new float[(int)((ap[k] + sp) * SR / 44100f)];
            for (int i = 0; i < n; i++)
            {
                float inp = x.rv[i] * .25f, acc = 0f;
                for (int k = 0; k < 4; k++)
                {
                    float o = cb[k][ci[k]];
                    cf[k] = o * (1f - damp) + cf[k] * damp;
                    cb[k][ci[k]] = inp + cf[k] * fb;
                    if (++ci[k] >= cb[k].Length) ci[k] = 0;
                    acc += o;
                }
                for (int k = 0; k < 2; k++)
                {
                    float o = ab[k][ai[k]];
                    ab[k][ai[k]] = acc + o * .5f;
                    acc = o - acc * .5f;
                    if (++ai[k] >= ab[k].Length) ai[k] = 0;
                }
                outp[i] += acc * th.rv;
            }
        }
        // хвост → в начало
        for (int i = loopN; i < n; i++) { x.L[i - loopN] += x.L[i]; x.R[i - loopN] += x.R[i]; }
        float peak = .001f;
        for (int i = 0; i < loopN; i++) peak = Mathf.Max(peak, Mathf.Max(Mathf.Abs(x.L[i]), Mathf.Abs(x.R[i])));
        float g = 1.25f / peak, norm = .92f / (float)System.Math.Tanh(1.25f);
        var res = new float[loopN * 2];
        for (int i = 0; i < loopN; i++)
        {
            res[i * 2] = (float)System.Math.Tanh(x.L[i] * g) * norm;
            res[i * 2 + 1] = (float)System.Math.Tanh(x.R[i] * g) * norm;
        }
        return res;
    }

    // для проверки: синтез без Unity-клипа (WAV + статистика)
    public static float[] RenderRaw(int key) { return Render(key); }
    public static int SampleRate { get { return SR; } }
    public static int ThemeCount { get { return Themes.Length; } }
}
