using UnityEngine;

// Процедурная музыка без внешних файлов: драйвовый синтвейв для боя и спокойная тема для ангара.
public static class Music
{
    const int SR = 44100;
    public static AudioClip Battle, Lobby;
    static bool init;

    static float Hz(int midi) { return 440f * Mathf.Pow(2f, (midi - 69) / 12f); }

    static float Osc(int wave, float ph)
    {
        switch (wave)
        {
            case 1: return Mathf.Repeat(ph, 1f) * 2f - 1f;
            case 2: return Mathf.Sin(ph * 6.2832f) >= 0 ? 1f : -1f;
            case 3: return Mathf.Abs(Mathf.Repeat(ph, 1f) - .5f) * 4f - 1f;
            default: return Mathf.Sin(ph * 6.2832f);
        }
    }

    static void Voice(float[] b, int start, float dur, float f, int wave, float amp, float decay, float lp, float attack = .004f)
    {
        int n = (int)(dur * SR);
        float ph = 0f, y = 0f;
        for (int i = 0; i < n; i++)
        {
            int idx = start + i;
            if (idx >= b.Length) break;
            float t = i / (float)SR;
            ph += f / SR;
            y += (Osc(wave, ph) - y) * lp;
            b[idx] += y * Mathf.Exp(-decay * t) * Mathf.Min(1f, t / attack) * amp;
        }
    }

    static void Kick(float[] b, int start, float amp)
    {
        int n = (int)(.3f * SR);
        float ph = 0f;
        for (int i = 0; i < n; i++)
        {
            int idx = start + i;
            if (idx >= b.Length) break;
            float t = i / (float)SR;
            ph += (45f + 110f * Mathf.Exp(-t * 28f)) / SR;
            b[idx] += Mathf.Sin(ph * 6.2832f) * Mathf.Exp(-t * 11f) * amp;
        }
    }

    static void Noise(float[] b, int start, float dur, float amp, float decay, float lp)
    {
        int n = (int)(dur * SR);
        float y = 0f;
        for (int i = 0; i < n; i++)
        {
            int idx = start + i;
            if (idx >= b.Length) break;
            float t = i / (float)SR;
            y += ((Random.value * 2f - 1f) - y) * lp;
            b[idx] += y * Mathf.Exp(-decay * t) * amp;
        }
    }

    static void Hat(float[] b, int start, float dur, float amp, float decay)
    {
        int n = (int)(dur * SR);
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            int idx = start + i;
            if (idx >= b.Length) break;
            float t = i / (float)SR;
            float x = Random.value * 2f - 1f;
            lp += (x - lp) * .15f;
            b[idx] += (x - lp) * Mathf.Exp(-decay * t) * amp;
        }
    }

    static AudioClip Finish(string name, float[] b)
    {
        float peak = .001f;
        for (int i = 0; i < b.Length; i++) peak = Mathf.Max(peak, Mathf.Abs(b[i]));
        float norm = .85f / peak;
        int fade = (int)(SR * .01f);
        for (int i = 0; i < b.Length; i++)
        {
            float g = norm;
            if (i < fade) g *= i / (float)fade;
            if (b.Length - i < fade) g *= (b.Length - i) / (float)fade;
            b[i] *= g;
        }
        var c = AudioClip.Create(name, b.Length, 1, SR, false);
        c.SetData(b, 0);
        return c;
    }

    static readonly int[][] Chords =
    {
        new[]{57,60,64,69}, new[]{53,57,60,65}, new[]{60,64,67,72}, new[]{55,59,62,67}
    };
    static readonly int[] ChordOf = { 0, 0, 1, 1, 2, 2, 3, 3 };
    static readonly int[] Roots = { 33, 33, 29, 29, 36, 36, 31, 31 };

    // ---------- разная музыка для каждой карты ----------
    class Theme
    {
        public float bpm = 128f;
        public int[][] chords; public int[] roots;
        public int kickMask, snareMask, bassMask, bassOctMask, clankMask;
        public float kickAmp = .9f, bassAmp = .5f, arpAmp = .06f, arpDecay = 14f, arpLp = .3f, padAmp = .045f, melAmp = .07f, melLen = 3f, bassLen = 2.5f;
        public int hat = 2, bassWave = 1, arpEvery = 1, arpWave = 2, arpOct = 0, padWave = 3, melWave = 2;
        public int[] arp = { 0, 1, 2, 3 }, mel = new int[0];
    }

    static int Mask(params int[] steps) { int m = 0; foreach (int s in steps) m |= 1 << s; return m; }

    static Theme ThemeFor(int map)
    {
        switch (map % 8)
        {
            case 1: // Фабрика: тяжёлый индастриал
                return new Theme { bpm = 110f, chords = new[] { new[] { 50, 53, 57, 62 }, new[] { 46, 50, 53, 58 }, new[] { 53, 57, 60, 65 }, new[] { 48, 52, 55, 60 } }, roots = new[] { 38, 34, 41, 36 },
                    kickMask = Mask(0, 4, 8, 10, 12), snareMask = Mask(4, 12), bassMask = Mask(0, 2, 4, 6, 8, 10, 12, 14), bassOctMask = Mask(6, 14), clankMask = Mask(2, 6, 10, 14), hat = 1, bassWave = 1, bassLen = 1.2f,
                    arp = new[] { 0, 2, 1, 3 }, arpEvery = 4, arpWave = 1, arpOct = 12, arpAmp = .05f, arpDecay = 8f, padWave = 1, padAmp = .04f,
                    mel = new[] { 0, 62, 4, 65, 8, 69, 16, 67, 20, 65, 24, 62, 28, 60 }, melWave = 1, melAmp = .06f, melLen = 4f };
            case 2: // Город: фанк-диско
                return new Theme { bpm = 120f, chords = new[] { new[] { 52, 55, 59, 62 }, new[] { 57, 61, 64, 67 }, new[] { 50, 54, 57, 61 }, new[] { 59, 63, 66, 69 } }, roots = new[] { 40, 45, 38, 47 },
                    kickMask = Mask(0, 6, 10), snareMask = Mask(4, 12), bassMask = Mask(0, 3, 6, 10, 12, 15), bassOctMask = Mask(6, 15), hat = 2, bassWave = 1, bassLen = 1.6f,
                    arp = new[] { 3, 2, 1, 2 }, arpEvery = 2, arpWave = 2, arpAmp = .05f, padWave = 3,
                    mel = new[] { 0, 76, 3, 79, 6, 83, 10, 79, 12, 76, 16, 74, 19, 76, 22, 79, 26, 76, 28, 74 }, melWave = 0, melAmp = .09f, melLen = 2f };
            case 3: // Крепость: эпик
                return new Theme { bpm = 100f, chords = new[] { new[] { 62, 65, 69, 74 }, new[] { 58, 62, 65, 70 }, new[] { 55, 58, 62, 67 }, new[] { 57, 61, 64, 69 } }, roots = new[] { 38, 34, 31, 33 },
                    kickMask = Mask(0, 3, 8), snareMask = Mask(8), bassMask = Mask(0, 8), bassLen = 7f, bassAmp = .55f, hat = 0, bassWave = 1,
                    arpEvery = 0, padWave = 1, padAmp = .07f,
                    mel = new[] { 0, 74, 4, 77, 8, 81, 12, 79, 16, 77, 20, 74, 24, 72, 28, 74 }, melWave = 3, melAmp = .1f, melLen = 6f };
            case 4: // Пустыня: восточный фригийский лад
                return new Theme { bpm = 105f, chords = new[] { new[] { 52, 55, 59, 64 }, new[] { 53, 57, 60, 65 }, new[] { 52, 55, 59, 64 }, new[] { 50, 53, 57, 62 } }, roots = new[] { 40, 41, 40, 38 },
                    kickMask = Mask(0, 6, 10), snareMask = Mask(4, 12), bassMask = Mask(0, 3, 6, 8, 11, 14), bassOctMask = Mask(6, 14), hat = 1, bassWave = 3, bassLen = 2f,
                    arp = new[] { 0, 2, 1, 3, 2, 1 }, arpEvery = 2, arpWave = 3, arpAmp = .07f, padWave = 3,
                    mel = new[] { 0, 76, 2, 77, 4, 80, 6, 81, 8, 80, 10, 77, 12, 76, 14, 75, 16, 76, 20, 80, 24, 81, 28, 80 }, melWave = 2, melAmp = .07f, melLen = 2.5f };
            case 5: // Арктика: холодный эмбиент
                return new Theme { bpm = 90f, chords = new[] { new[] { 57, 60, 64, 69 }, new[] { 53, 57, 60, 65 }, new[] { 60, 64, 67, 72 }, new[] { 55, 59, 62, 67 } }, roots = new[] { 45, 41, 48, 43 },
                    kickMask = Mask(0, 8), kickAmp = .45f, snareMask = 0, bassMask = Mask(0), bassLen = 14f, bassWave = 0, bassAmp = .4f, hat = 0,
                    arp = new[] { 2, 3, 1, 2, 3, 2, 1, 3 }, arpEvery = 2, arpWave = 0, arpOct = 12, arpAmp = .08f, arpDecay = 5f, arpLp = 1f, padWave = 0, padAmp = .07f,
                    mel = new[] { 0, 88, 6, 84, 12, 86, 16, 81, 22, 84, 28, 79 }, melWave = 0, melAmp = .06f, melLen = 6f };
            case 6: // Лабиринт: напряжённый хроматизм
                return new Theme { bpm = 138f, chords = new[] { new[] { 57, 60, 64, 69 }, new[] { 58, 62, 65, 70 }, new[] { 57, 60, 64, 69 }, new[] { 56, 60, 63, 68 } }, roots = new[] { 33, 34, 33, 32 },
                    kickMask = Mask(0, 4, 8, 12, 15), snareMask = Mask(12), bassMask = Mask(0, 2, 4, 6, 8, 10, 12, 14), bassWave = 2, bassLen = .9f, bassAmp = .4f, hat = 2,
                    arp = new[] { 0, 3, 1, 2, 3, 1, 2, 0 }, arpEvery = 1, arpWave = 2, arpAmp = .05f, arpDecay = 20f, padAmp = .03f,
                    mel = new[] { 0, 69, 3, 70, 6, 69, 8, 68, 16, 69, 19, 70, 22, 72, 24, 70 }, melWave = 2, melAmp = .07f, melLen = 2f };
            case 7: // Каньон: вестерн
                return new Theme { bpm = 95f, chords = new[] { new[] { 57, 60, 64, 69 }, new[] { 55, 59, 62, 67 }, new[] { 53, 57, 60, 65 }, new[] { 52, 56, 59, 64 } }, roots = new[] { 45, 43, 41, 40 },
                    kickMask = Mask(0, 8), snareMask = Mask(4, 12), bassMask = Mask(0, 4, 8, 12), bassWave = 3, bassLen = 3f, hat = 1,
                    arp = new[] { 0, 1, 2, 1 }, arpEvery = 2, arpWave = 1, arpAmp = .06f, arpDecay = 9f, arpLp = .2f, padWave = 3, padAmp = .04f,
                    mel = new[] { 0, 76, 4, 72, 6, 69, 8, 72, 12, 76, 16, 79, 20, 76, 24, 72, 28, 69 }, melWave = 1, melAmp = .06f, melLen = 3.5f };
            default: // Неон-Арена: драйвовый синтвейв
                return new Theme { bpm = 128f, chords = new[] { new[] { 57, 60, 64, 69 }, new[] { 53, 57, 60, 65 }, new[] { 60, 64, 67, 72 }, new[] { 55, 59, 62, 67 } }, roots = new[] { 33, 29, 36, 31 },
                    kickMask = Mask(0, 4, 8, 12), snareMask = Mask(4, 12), bassMask = Mask(0, 3, 6, 8, 11, 14), bassOctMask = Mask(6, 14), hat = 2, bassWave = 1,
                    arp = new[] { 0, 1, 2, 3, 2, 1, 2, 3 }, arpEvery = 1, arpWave = 2,
                    mel = new[] { 0, 69, 3, 72, 6, 76, 8, 74, 10, 72, 12, 69, 16, 67, 19, 69, 22, 72, 24, 71, 26, 69, 28, 64 }, melWave = 2 };
        }
    }

    static AudioClip[] battleCache = new AudioClip[8];
    public static AudioClip GetBattle(int map)
    {
        int k = Arena.MusicTheme(Mathf.Max(0, map));
        if (battleCache[k] == null) battleCache[k] = BuildBattle(ThemeFor(k), "battle" + k);
        return battleCache[k];
    }

    static AudioClip BuildBattle(Theme t, string name)
    {
        int step = (int)(SR * 60f / t.bpm / 4f);
        int steps = 128;
        float stepDur = step / (float)SR;
        var b = new float[step * steps];
        for (int s = 0; s < steps; s++)
        {
            int bar = s / 16, st = s % 16, at = s * step;
            int ci = ChordOf[bar];
            var cn = t.chords[ci];
            if ((t.kickMask >> st & 1) == 1) Kick(b, at, t.kickAmp);
            if ((t.snareMask >> st & 1) == 1) { Noise(b, at, .18f, .5f, 22f, .7f); Voice(b, at, .12f, 190f, 0, .35f, 25f, 1f); }
            if ((t.clankMask >> st & 1) == 1) { Noise(b, at, .09f, .3f, 40f, .9f); Voice(b, at, .08f, 1800f, 2, .05f, 40f, .6f); }
            if (t.hat == 2) Hat(b, at, .06f, (st & 1) == 1 ? .16f : .09f, 90f);
            else if (t.hat == 1 && st % 2 == 0) Hat(b, at, .06f, .12f, 90f);
            if ((t.bassMask >> st & 1) == 1)
            {
                int r = t.roots[ci] + ((t.bassOctMask >> st & 1) == 1 ? 12 : 0);
                Voice(b, at, stepDur * t.bassLen, Hz(r), t.bassWave, t.bassAmp, t.bassLen > 6f ? .5f : 6f, .22f, t.bassLen > 6f ? .08f : .004f);
            }
            if (t.arpEvery > 0 && st % t.arpEvery == 0)
                Voice(b, at, stepDur * 1.6f, Hz(cn[t.arp[(st / t.arpEvery) % t.arp.Length] % 4] + t.arpOct), t.arpWave, t.arpAmp, t.arpDecay, t.arpLp);
            if (st == 0)
                foreach (int nt in cn) Voice(b, at, stepDur * 16f, Hz(nt - 12), t.padWave, t.padAmp, .25f, 1f, .35f);
        }
        for (int blk = 1; blk < 4; blk++)
            for (int k = 0; k + 1 < t.mel.Length; k += 2)
                Voice(b, (blk * 32 + t.mel[k]) * step, stepDur * t.melLen, Hz(t.mel[k + 1]), t.melWave, t.melAmp, 7f, .45f);
        return Finish(name, b);
    }

    static AudioClip BuildLobby()
    {
        int step = (int)(SR * 60f / 88f / 4f);
        int steps = 128;
        float stepDur = step / (float)SR;
        var b = new float[step * steps];
        int[] arp = { 0, 2, 1, 3, 2, 1, 3, 2 };
        for (int s = 0; s < steps; s++)
        {
            int bar = s / 16, st = s % 16, at = s * step;
            var cn = Chords[ChordOf[bar]];
            if (st == 0 || st == 8) Kick(b, at, .45f);
            if (st % 4 == 2) Hat(b, at, .05f, .06f, 100f);
            if (st == 0) Voice(b, at, stepDur * 14f, Hz(Roots[bar] + 12), 0, .4f, 1.6f, 1f, .05f);
            if (st % 2 == 0) Voice(b, at, stepDur * 3f, Hz(cn[arp[(st / 2) % 8]] + 12), 0, .09f, 5f, 1f);
            if (st == 0) foreach (int nt in cn) Voice(b, at, stepDur * 16f, Hz(nt - 12), 3, .07f, .3f, 1f, .6f);
        }
        return Finish("lobby", b);
    }

    public static void Init()
    {
        if (init) return;
        init = true;
        Battle = GetBattle(0);
        Lobby = BuildLobby();
    }
}
