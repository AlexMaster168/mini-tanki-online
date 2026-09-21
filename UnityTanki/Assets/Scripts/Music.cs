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

    static AudioClip BuildBattle()
    {
        int step = (int)(SR * 60f / 128f / 4f);
        int steps = 128;
        float stepDur = step / (float)SR;
        var b = new float[step * steps];
        int[] arp = { 0, 1, 2, 3, 2, 1, 2, 3 };
        for (int s = 0; s < steps; s++)
        {
            int bar = s / 16, st = s % 16, at = s * step;
            var cn = Chords[ChordOf[bar]];
            if (st % 4 == 0) Kick(b, at, .9f);
            if (st == 10 && (bar & 1) == 1) Kick(b, at, .6f);
            if (st == 4 || st == 12) { Noise(b, at, .18f, .5f, 22f, .7f); Voice(b, at, .12f, 190f, 0, .35f, 25f, 1f); }
            Hat(b, at, .06f, (st & 1) == 1 ? .16f : .09f, 90f);
            if (st == 14) Hat(b, at, .16f, .12f, 22f);
            if (st == 0 || st == 3 || st == 6 || st == 8 || st == 11 || st == 14)
            {
                int r = Roots[bar] + ((st == 6 || st == 14) ? 12 : 0);
                Voice(b, at, stepDur * 2.5f, Hz(r), 1, .5f, 6f, .22f);
            }
            Voice(b, at, stepDur * 1.6f, Hz(cn[arp[st % 8]]), 2, .06f, 14f, .3f);
            if (st == 0)
                foreach (int nt in cn) Voice(b, at, stepDur * 16f, Hz(nt - 12), 3, .045f, .25f, 1f, .35f);
        }
        // мелодия: со второй пары тактов и до конца
        int[] mel = { 0, 69, 3, 72, 6, 76, 8, 74, 10, 72, 12, 69, 16, 67, 19, 69, 22, 72, 24, 71, 26, 69, 28, 64 };
        for (int blk = 1; blk < 4; blk++)
            for (int k = 0; k < mel.Length; k += 2)
                Voice(b, (blk * 32 + mel[k]) * step, stepDur * 3f, Hz(mel[k + 1]), 2, .07f, 7f, .45f);
        return Finish("battle", b);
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
        Battle = BuildBattle();
        Lobby = BuildLobby();
    }
}
