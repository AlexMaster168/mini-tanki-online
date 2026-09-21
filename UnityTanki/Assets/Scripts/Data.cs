using UnityEngine;

public enum WType { Proj, Vulcan, Cone, Isida, Rail, Shaft, Wave, Missile, Mortar }
public enum GameMode { DM, CTF, CP }
public enum PUT { Repair, DD, Armor, Speed }

public class WeaponDef
{
    public string id, name, desc;
    public WType type;
    public float dmg, cd, spd, life, pr, spread, crit, splash, dps, range, arc, chargeT, charge, dmgMin, dmgMax, ideal;
    public int pellets = 1, bnc, barrels = 1, mag, shape;   // shape: 0 трассер, 1 шар, 2 длинная струя
    public float reload;
    public bool alt, burn, slow, tip, wild, flyOver;
    public float lockTime = .7f, homing = 3.4f;
    public int missiles = 4;
    public Color col;
    public float bLen, bW;
    public int stD, stR, stG;
}

public class HullDef
{
    public string id, name, desc;
    public float hp, spd, turn, r, len, wid;
    public int stA, stS, stM;
    public string sup, supDesc;
    public Color supCol;
}

public class DiffDef
{
    public string name;
    public float err, dodge, lead, turn, dmg;
}

public static class M
{
    public const float PI = Mathf.PI;
    public const float TAU = Mathf.PI * 2f;

    // угол a: 0 = +Z, растёт по часовой (как yaw в Unity)
    public static Vector2 Dir(float a) { return new Vector2(Mathf.Sin(a), Mathf.Cos(a)); }
    public static float AngTo(Vector2 f, Vector2 t) { return Mathf.Atan2(t.x - f.x, t.y - f.y); }
    public static float AngDiff(float a, float b)
    {
        float d = (b - a) % TAU;
        if (d > PI) d -= TAU;
        if (d < -PI) d += TAU;
        return d;
    }
    public static Vector3 V3(Vector2 p, float y = 0f) { return new Vector3(p.x, y, p.y); }
    public static Color Shade(Color c, float k)
    {
        return new Color(Mathf.Clamp01(c.r * k), Mathf.Clamp01(c.g * k), Mathf.Clamp01(c.b * k), 1f);
    }
    public static Color Hex(string hex)
    {
        Color c;
        if (!ColorUtility.TryParseHtmlString(hex, out c)) c = Color.white;
        return c;
    }
}

public static class Data
{
    public static readonly HullDef[] Hulls = new HullDef[]
    {
        new HullDef{ id="hornet", name="Хорнет", desc="Быстрый и юркий, но хрупкий", hp=1000, spd=13.5f, turn=2.9f, r=1.45f, len=3.0f, wid=2.3f, stA=1, stS=5, stM=5, sup="ОВЕРДРАЙВ", supDesc="7 с: скорость x1.7 и оружие перезаряжается в 2 раза быстрее.", supCol=M.Hex("#ffb020") },
        new HullDef{ id="hunter", name="Хантер", desc="Золотая середина", hp=1300, spd=11.75f, turn=2.5f, r=1.55f, len=3.3f, wid=2.5f, stA=3, stS=3, stM=3, sup="ОВЕРЛАЙФ", supDesc="Лечит до полного и даёт щит +60% HP сверх максимума на 10 с.", supCol=M.Hex("#56ff6a") },
        new HullDef{ id="viking", name="Викинг", desc="Крепкий средняк", hp=1650, spd=10.25f, turn=2.2f, r=1.7f, len=3.6f, wid=2.7f, stA=4, stS=2, stM=3, sup="ЯРОСТЬ", supDesc="8 с: урон x2 и получаемый урон -30%.", supCol=M.Hex("#ff4a3a") },
        new HullDef{ id="mammoth", name="Мамонт", desc="Танк-крепость, но медленный", hp=2200, spd=7.5f, turn=1.7f, r=1.9f, len=4.0f, wid=3.1f, stA=5, stS=1, stM=1, sup="УДАРНАЯ ВОЛНА", supDesc="Взрыв вокруг: до 350 урона врагам в радиусе 14 м и отброс на 10 м.", supCol=M.Hex("#7fd0ff") },
    };

    public static readonly WeaponDef[] Weapons = new WeaponDef[]
    {
        new WeaponDef{ id="smoky", name="Смоки", desc="Универсал. 20% шанс критического урона.", type=WType.Proj,
            dmg=42, cd=.34f, spd=66, life=.7f, pr=.3f, col=M.Hex("#ffd21f"), crit=.2f, shape=0, ideal=21, range=40, bLen=2.6f, bW=.38f, stD=3, stR=3, stG=4 },
        new WeaponDef{ id="twins", name="Твинс", desc="Две плазменные пушки. Шквал на средней дистанции.", type=WType.Proj,
            dmg=9, cd=.07f, spd=52, life=.5f, pr=.28f, col=M.Hex("#35e0ff"), alt=true, shape=1, spread=.02f, ideal=14, range=24, bLen=2.3f, bW=.24f, barrels=2, stD=3, stR=5, stG=2 },
        new WeaponDef{ id="vulcan", name="Вулкан", desc="Раскручивается — потом косит всё. Пока стреляешь, танк медленнее.", type=WType.Vulcan,
            dmg=6, cd=.04f, spd=58, life=.56f, pr=.25f, col=M.Hex("#ff4fd8"), spread=.07f, shape=2, ideal=16.5f, range=31, bLen=2.3f, bW=.3f, barrels=3, stD=4, stR=5, stG=3 },
        new WeaponDef{ id="fire", name="Огнемёт", desc="Поджигает цель: горит ещё 4.5 с и сжигает по чуть-чуть, пламя добивает.", type=WType.Cone,
            dps=42, range=9.25f, arc=16f, burn=true, ideal=6, bLen=1.7f, bW=.6f, tip=true, col=M.Hex("#ff6a1a"), stD=4, stR=5, stG=1 },
        new WeaponDef{ id="freeze", name="Фризз", desc="Чем дольше держишь луч, тем сильнее замедление — а на полной заморозке танк приморожен к месту.", type=WType.Cone,
            dps=34, range=10.75f, arc=17f, slow=true, ideal=7.5f, bLen=1.8f, bW=.6f, tip=true, col=M.Hex("#bfefff"), stD=2, stR=5, stG=1 },
        new WeaponDef{ id="isida", name="Изида", desc="Луч-вампир: отсасывает HP врага и лечит тебя (и союзников).", type=WType.Isida,
            dps=60, range=11.5f, ideal=8, bLen=1.6f, bW=.7f, tip=true, col=M.Hex("#56ff6a"), stD=3, stR=5, stG=1 },
        new WeaponDef{ id="thunder", name="Гром", desc="Фугасный снаряд: урон по площади и отбрасывание. Каждый 3-й выстрел — мощный: x2 урона и отброс на несколько метров.", type=WType.Proj,
            dmg=120, cd=.95f, spd=48, life=.85f, pr=.5f, col=M.Hex("#ff2a2a"), splash=5.75f, shape=1, ideal=25, range=42, bLen=2.2f, bW=.8f, tip=true, stD=5, stR=1, stG=4 },
        new WeaponDef{ id="ricochet", name="Рикошет", desc="Плазма отскакивает от стен. Бей из-за угла.", type=WType.Proj,
            dmg=30, cd=.24f, spd=55, life=1.3f, pr=.35f, col=M.Hex("#b06cff"), bnc=4, shape=1, ideal=20, range=35, bLen=2.4f, bW=.5f, tip=true, stD=3, stR=3, stG=5 },
        new WeaponDef{ id="rail", name="Рельса", desc="Заряжается ~1 секунду и пробивает всех на линии. Лёгкие и средние танки падают с одного попадания, тяжёлый Мамонт — с двух.", type=WType.Rail,
            dmg=1750, cd=3.0f, charge=1.1f, col=M.Hex("#3d7bff"), ideal=35, range=75, bLen=3.0f, bW=.3f, tip=true, stD=5, stR=1, stG=5 },
        new WeaponDef{ id="shaft", name="Шафт", desc="Снайпер. Зажми ЛКМ/ПКМ — прицельный режим с зумом. При полном заряде убивает любой танк с одного попадания, но надо точно навестись: быстрый тычок слабый и неточный.", type=WType.Shaft,
            dmgMin=200, dmgMax=2400, cd=.3f, chargeT=1.1f, col=M.Hex("#ffffff"), ideal=40, range=75, bLen=3.6f, bW=.26f, tip=true, stD=5, stR=1, stG=5 },
        new WeaponDef{ id="hammer", name="Хаммер", desc="Дробовик: магазин на 4 патрона, потом перезарядка. Вблизи убивает за секунду.", type=WType.Proj,
            mag=4, reload=2.6f, dmg=19, cd=.5f, spd=74, life=.28f, pr=.22f, col=M.Hex("#d9a25a"), pellets=8, shape=1, spread=.26f, ideal=10, range=20, bLen=1.8f, bW=.9f, tip=true, stD=5, stR=2, stG=1 },
        new WeaponDef{ id="tsunami", name="Цунами", desc="Два ствола за раз: один заряд летит точно в цель, второй — неуправляемый, виляет змейкой и уходит в сторону. Мощный ближний бой.", type=WType.Proj,
            dmg=34, cd=.24f, spd=46, life=.6f, pr=.38f, col=M.Hex("#00e5c3"), shape=1, pellets=2, wild=true, spread=.015f, ideal=15, range=27, bLen=2.2f, bW=.32f, barrels=2, stD=4, stR=4, stG=2 },
        new WeaponDef{ id="striker", name="Страйкер", desc="Наведи прицел на врага и дождись захвата цели — залп из 4 самонаводящихся ракет сам догонит её.", type=WType.Missile,
            lockTime=.6f, homing=3.4f, missiles=4, dmg=65, cd=3.2f, spd=30, life=2.6f, pr=.35f, splash=3.2f, col=M.Hex("#c6ff00"), shape=2, ideal=28, range=55, bLen=1.8f, bW=.5f, barrels=2, stD=4, stR=2, stG=5 },
        new WeaponDef{ id="scorpion", name="Скорпион", desc="Наведись на врага и дождись захвата (~1.2 с): весь залп из 6 ракет летит на цель, перелетает стены и не даёт увернуться.", type=WType.Missile,
            lockTime=1.2f, homing=9f, flyOver=true, missiles=6, dmg=55, cd=4.0f, spd=38, life=6f, pr=.35f, splash=2.8f, col=M.Hex("#ff9d00"), shape=2, ideal=34, range=70, bLen=2.0f, bW=.6f, barrels=2, tip=true, stD=5, stR=1, stG=5 },
    };

    public static readonly DiffDef[] Diffs = new DiffDef[]
    {
        new DiffDef{ name="Новичок", err=.30f, dodge=0f, lead=.2f, turn=2.0f, dmg=.45f },
        new DiffDef{ name="Боец", err=.16f, dodge=.25f, lead=.55f, turn=3.0f, dmg=.7f },
        new DiffDef{ name="Киберспортсмен", err=.07f, dodge=.6f, lead=.9f, turn=4.2f, dmg=1f },
    };

    public static readonly string[] PUName = { "Ремонт", "Двойной урон", "Защита", "Ускорение" };
    public static readonly string[] PUSym = { "+", "x2", "DEF", ">>" };
    public static readonly float[] PUTime = { 0, 20, 20, 15 };
    public static readonly Color[] PUCol =
    {
        new Color(.24f,.86f,.42f), new Color(1f,.42f,.16f), new Color(.29f,.66f,1f), new Color(1f,.82f,.23f)
    };

    public static readonly string[] BotNames =
    {
        "Ржавый","Шмель","Кувалда","Сапёр","Бомбардир","Тень","Терминатор","Ниндзя","Граф","Батя","Мангуст","Циклоп"
    };

    public static readonly Color TeamBlue = new Color(.29f, .66f, 1f);
    public static readonly Color TeamRed = new Color(1f, .29f, .29f);
    public static Color TeamCol(int t) { return t == 0 ? TeamBlue : TeamRed; }

    public static WeaponDef Weapon(string id)
    {
        foreach (var w in Weapons) if (w.id == id) return w;
        return Weapons[0];
    }
    public static HullDef Hull(string id)
    {
        foreach (var h in Hulls) if (h.id == id) return h;
        return Hulls[1];
    }
}
