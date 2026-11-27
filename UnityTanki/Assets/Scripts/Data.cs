using UnityEngine;

public enum WType { Proj, Vulcan, Cone, Isida, Rail, Shaft, Wave, Missile, Mortar, Tesla, Melee, Harpoon, Plasma, Laser, Swarm, Mines, Saw }
public enum GameMode { DM, CTF, CP, TDM, KOTH, ARMS, ELIM, SURV, JUGG, JUGP, JTEAM, SLEDGE, BOMB, PAYLOAD, FOOTBALL, INFECT, BR, VIP, TAGS, DEMON }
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
    public float hp, spd, turn, r, len, wid, scale = 1f;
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
        new HullDef{ id="wasp", scale=.8f, name="Васп", desc="Самый быстрый и самый хрупкий. Бьёт и исчезает", hp=800, spd=15f, turn=3.2f, r=1.3f, len=2.7f, wid=2.1f, stA=1, stS=5, stM=5, sup="ВОРОНКА", supDesc="Кидает бомбу на 18 м: 3 с затягивает врагов, потом взрыв 16 м до 1500 урона.", supCol=M.Hex("#e6f0ff") },
        new HullDef{ id="hopper", scale=.85f, name="Прыгун", desc="Лёгкий и прыгучий: перемахивает через стены", hp=950, spd=14f, turn=3.1f, r=1.35f, len=2.8f, wid=2.2f, stA=1, stS=5, stM=5, sup="ПРЫЖОК", supDesc="Прыжок на 26 м через стены, при посадке удар 11 м: 600 урона и оглушение.", supCol=M.Hex("#7dff5a") },
        new HullDef{ id="hornet", scale=.9f, name="Хорнет", desc="Быстрый и юркий, но хрупкий", hp=1000, spd=13.5f, turn=2.9f, r=1.45f, len=3.0f, wid=2.3f, stA=1, stS=5, stM=5, sup="ДИВЕРСАНТ", supDesc="10 с стелса: боты тебя не видят, команда видит врагов. Первый удар из тени x3.", supCol=M.Hex("#ffb020") },
        new HullDef{ id="griffin", scale=1f, name="Гриф", desc="Летающий танк: парит над землёй, мины его не цепляют", hp=1200, spd=12.5f, turn=2.7f, r=1.55f, len=3.2f, wid=2.5f, stA=2, stS=4, stM=4, sup="ВЗЛЁТ", supDesc="9 с полёта над стенами: стреляешь сверху, огнемёты и кувалды не достают.", supCol=M.Hex("#c0f0ff") },
        new HullDef{ id="hunter", scale=1f, name="Хантер", desc="Золотая середина", hp=1300, spd=11.75f, turn=2.5f, r=1.55f, len=3.3f, wid=2.5f, stA=3, stS=3, stM=3, sup="ЭМИ", supDesc="ЭМИ 24 м: оглушение 4 с, обнуляет заряд ОД врагов, гасит снаряды, мины и щиты.", supCol=M.Hex("#56ff6a") },
        new HullDef{ id="ares", scale=1.1f, name="Арес", desc="Энергетический средняк", hp=1550, spd=10f, turn=2.2f, r=1.7f, len=3.6f, wid=2.7f, stA=4, stS=2, stM=3, sup="ПЛАЗМА-ШАР", supDesc="Шар 6.5 с бьёт током всех рядом и взрывается на 14 м. E ещё раз — взорвать раньше.", supCol=M.Hex("#a070ff") },
        new HullDef{ id="viking", scale=1.08f, name="Викинг", desc="Крепкий средняк", hp=1650, spd=10.25f, turn=2.2f, r=1.7f, len=3.6f, wid=2.7f, stA=4, stS=2, stM=3, sup="ЯРОСТЬ", supDesc="12 с: скорострельность x2.5, лучи x2, каждое попадание взрывается на 4 м.", supCol=M.Hex("#ff4a3a") },
        new HullDef{ id="dictator", scale=1.18f, name="Диктатор", desc="Командир: чинит и защищает своих", hp=1850, spd=9f, turn=2.0f, r=1.8f, len=3.8f, wid=2.9f, stA=4, stS=2, stM=2, sup="КОМАНДИР", supDesc="Артудар по всем врагам в 32 м, ремонт и +65% заряда союзникам, бафы себе.", supCol=M.Hex("#ffd84d") },
        new HullDef{ id="paladin", scale=1.15f, name="Паладин", desc="Щитоносец: прикрывает команду", hp=1900, spd=9.2f, turn=2.0f, r=1.75f, len=3.7f, wid=2.8f, stA=4, stS=2, stM=2, sup="ЩИТ", supDesc="12 с: энергостена 11 м перед башней ловит вражеские снаряды и лучи (3500 HP).", supCol=M.Hex("#5ad0ff") },
        new HullDef{ id="mammoth", scale=1.3f, name="Мамонт", desc="Танк-крепость, но медленный", hp=2200, spd=7.5f, turn=1.7f, r=1.9f, len=4.0f, wid=3.1f, stA=5, stS=1, stM=1, sup="ЗЕМЛЕТРЯС", supDesc="Удар 15 м: 700 урона, отброс, оглушение 2 с. Потом 10 с иммунитета и ремонта.", supCol=M.Hex("#7fd0ff") },
        new HullDef{ id="crusher", scale=1.35f, name="Крушитель", desc="Таран на гусеницах", hp=2400, spd=7.6f, turn=1.7f, r=1.95f, len=4.1f, wid=3.2f, stA=5, stS=1, stM=1, sup="ТАРАН", supDesc="5 с неудержимого разгона: удар 450, отброс и оглушение 2 с, урон по тебе -50%.", supCol=M.Hex("#ff7a2a") },
        new HullDef{ id="titan", scale=1.45f, name="Титан", desc="Ходячая крепость: почти не пробить, зато очень медленный", hp=2600, spd=6.5f, turn=1.5f, r=2.0f, len=4.2f, wid=3.3f, stA=5, stS=1, stM=1, sup="КУПОЛ", supDesc="14 с: купол 12 м, урон своим -60%, гасит вражеские снаряды, лечит своих.", supCol=M.Hex("#b0b8c8") },
    };

    public static readonly string[] NadeNames = { "Медик", "Осколочная", "Мортира", "Мина", "Крио" };
    public static readonly string[] NadeSym = { "МЕД", "БАХ", "АРТ", "МИНА", "ЛЁД" };
    public static readonly Color[] NadeCols = { M.Hex("#56ff6a"), M.Hex("#ff6a1a"), M.Hex("#ffb020"), M.Hex("#ff3a3a"), M.Hex("#7fd8ff") };
    public static readonly string[] NadeDesc = {
        "Медик: облако лечения 16 м, +50% HP тебе и союзникам",
        "Осколочная: взрыв 14 м, до 650 урона, отброс и оглушение",
        "Мортира: артудар, 8 снарядов по 300 урона (радиус 7.5 м) на 15 м",
        "Мина: ставится под себя, взрыв 12 м, до 900 урона и оглушение",
        "Крио: заморозка на 1.8 с и замедление в радиусе 18 м, +150 урона" };
    public static readonly string[] PaintNames = { "Синий", "Красный", "Зелёный", "Жёлтый", "Оранжевый", "Фиолетовый", "Бирюзовый", "Розовый", "Белый", "Чёрный", "Золотой", "Хаки" };
    public static readonly Color[] Paints = { M.Hex("#3aa0ff"), M.Hex("#e33a3a"), M.Hex("#3fcf5a"), M.Hex("#ffd21f"), M.Hex("#ff8a1f"), M.Hex("#a55cff"), M.Hex("#22d8c8"), M.Hex("#ff7ac8"), M.Hex("#ececf2"), M.Hex("#26282e"), M.Hex("#d9b23a"), M.Hex("#7d8a4a") };
    public static readonly string[] SkinNames = { "Заводской", "Камуфляж", "Неон", "Карбон", "Золото" };
    public static readonly string[] SkinDesc = { "Стандартная окраска.", "Пятна камуфляжа поверх краски.", "Светящиеся полосы цвета краски.", "Чёрный карбон с подсветкой.", "Полностью золотой корпус." };
    public static readonly string[] DroneNames = { "Без дрона", "Механик", "Бустер", "Защитник", "Кризис", "Мститель" };
    public static readonly string[] DroneDesc = { "Летающий помощник не выбран.", "Чинит корпус: +1.2% HP в секунду.", "Усиливает твой урон на 15%.", "Снижает получаемый урон на 12%.", "Ускоряет танк на 10%.", "Сам стреляет по ближайшему врагу в радиусе 26 м: 38 урона раз в 1.3 с." };
    public static readonly Color[] DroneCols = { Color.white, M.Hex("#56ff6a"), M.Hex("#ff6a3a"), M.Hex("#4aa8ff"), M.Hex("#ffd21f"), M.Hex("#ff3fd0") };
    public static readonly string[] AugNames = { "Нет", "Оглушение", "Вампиризм", "Тяжёлый заряд", "Скорострел", "Поджог", "Заморозка", "Тройной удар", "Берсерк", "Разрыв брони", "Цепь молний", "Казнь", "Жатва", "Ледозаряд", "Напалм", "Медзаряд" };
    public static readonly string[] AugDesc = { "Орудие без доработок.", "10% шанс оглушить цель на 1 с при попадании (не лучами).", "Лечит тебя на 12% от нанесённого урона.", "Урон +20%, но перезарядка на 15% дольше.", "Перезарядка на 20% быстрее, но урон -10%.", "Попадание поджигает цель на 2.5 с (не лучами).", "Попадание замедляет цель на 1 с (не лучами).",
        "ИМБА: каждое 3-е попадание наносит ТРОЙНОЙ урон (не лучами).",
        "ИМБА: урон +60% и перезарядка на 30% быстрее. Без минусов.",
        "ИМБА: выстрелы игнорируют броню, купол, щиты и защитные модули.",
        "ИМБА: попадание бьёт ещё 2 врагов рядом (14 м) на 50% урона.",
        "ИМБА: цель с HP ниже 25% добивается сразу (кроме Джаггера).",
        "ИМБА: урон +25% и вампиризм 35% от нанесённого урона.",
        "Попадание замораживает на 1.5 с; повторная заморозка через 7 с.",
        "Попадание поджигает на 5 с: 20 урона/с. Работает и на Громе.",
        "Попадание лечит тебя и своих рядом с целью; откат эффекта 2 с." };

    // Джаггернаут: гигантский корпус и тяжёлая взрывная пушка (в списки выбора не входит)
    public static readonly HullDef JuggHull = new HullDef{ id="titan", scale=1.6f, name="Джаггернаут", desc="", hp=20000, spd=8.5f, turn=1.8f, r=2.1f, len=4.6f, wid=3.6f, stA=5, stS=1, stM=1, sup="ПОЛНАЯ ХИЛКА", supDesc="Мгновенно лечит джагера до полного HP.", supCol=M.Hex("#ff3030") };
    public static readonly WeaponDef JuggWeapon = new WeaponDef{ id="rail", name="Рельсотрон джагера", desc="", type=WType.Rail, dmg=2800, cd=.7f, charge=.22f, col=M.Hex("#ff3b30"), ideal=30, range=80, bLen=3.2f, bW=.6f, barrels=1 };
    public static readonly WeaponDef JuggMissile = new WeaponDef{ id="scorpion", name="Ракета джагера", desc="", type=WType.Missile, homing=9f, flyOver=true, dmg=2800, spd=40, life=6f, pr=.5f, splash=3.2f, col=M.Hex("#ff9d00"), shape=2 };

    // Демон (босс) и зараза — в списки выбора не входят
    public static readonly HullDef DemonHull = new HullDef{ id="demon", scale=2.1f, name="Демон", desc="", hp=30000, spd=6.5f, turn=1.6f, r=2.4f, len=5.2f, wid=4.4f, stA=5, stS=1, stM=1, sup="", supDesc="", supCol=M.Hex("#ff2a00") };
    public static readonly WeaponDef DemonFire = new WeaponDef{ id="demonfire", name="Адское пламя", desc="", type=WType.Proj, dmg=130, cd=99f, spd=30, life=1.8f, pr=.7f, splash=4.5f, col=M.Hex("#ff5a10"), shape=1, ideal=16, range=50, bLen=3f, bW=.8f };
    public static readonly WeaponDef ZombieClaw = new WeaponDef{ id="claw", name="Когти заразы", desc="", type=WType.Melee, dmg=380, cd=.7f, range=5.5f, ideal=3.2f, bLen=2.0f, bW=.35f, col=M.Hex("#7dff3a"), stD=5, stR=3, stG=1 };
    public static readonly Color ZombieCol = M.Hex("#4f8f2a");
    public static readonly Color VipCol = M.Hex("#ffd21f");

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
        new WeaponDef{ id="thunder", name="Гром", desc="Фугасный снаряд: урон по площади и отбрасывание. Каждый 3-й выстрел — мощный: x2.2 урона и отброс на 13 м.", type=WType.Proj,
            dmg=190, cd=.95f, spd=48, life=.85f, pr=.5f, col=M.Hex("#ff2a2a"), splash=6.5f, shape=1, ideal=25, range=42, bLen=2.2f, bW=.8f, tip=true, stD=5, stR=1, stG=4 },
        new WeaponDef{ id="ricochet", name="Рикошет", desc="Две плазменные пушки стреляют по очереди, и каждый заряд отскакивает от стен. Бей из-за угла.", type=WType.Proj,
            dmg=17, cd=.12f, spd=55, life=1.3f, pr=.3f, col=M.Hex("#b06cff"), bnc=4, alt=true, barrels=2, spread=.02f, shape=1, ideal=18, range=35, bLen=2.4f, bW=.3f, stD=3, stR=3, stG=5 },
        new WeaponDef{ id="rail", name="Рельса", desc="Заряжается ~1 секунду и пробивает всех на линии. Лёгкие и средние танки падают с одного попадания, тяжёлый Мамонт — с двух.", type=WType.Rail,
            dmg=1750, cd=3.0f, charge=1.1f, col=M.Hex("#3d7bff"), ideal=35, range=75, bLen=3.0f, bW=.3f, tip=true, stD=5, stR=1, stG=5 },
        new WeaponDef{ id="shaft", name="Шафт", desc="Снайпер. Зажми ЛКМ/ПКМ — прицельный режим с зумом. При полном заряде убивает любой танк с одного попадания, но надо точно навестись: быстрый тычок слабый и неточный.", type=WType.Shaft,
            dmgMin=200, dmgMax=2400, cd=.3f, chargeT=1.1f, col=M.Hex("#ffffff"), ideal=40, range=75, bLen=3.6f, bW=.26f, tip=true, stD=5, stR=1, stG=5 },
        new WeaponDef{ id="hammer", name="Молот", desc="Дробовик: магазин на 6 выстрелов, затем перезарядка. ПКМ — усиленная пуля за 2 патрона. На близкой дистанции попадает вся дробь.", type=WType.Proj,
            mag=6, reload=2.2f, dmg=19, cd=.42f, spd=74, life=.3f, pr=.22f, col=M.Hex("#d9a25a"), pellets=8, shape=1, spread=.26f, ideal=10, range=20, bLen=1.8f, bW=.9f, tip=true, stD=5, stR=2, stG=1 },
        new WeaponDef{ id="tsunami", name="Цунами", desc="Два ствола за раз: один заряд летит точно в цель, второй — неуправляемый, виляет змейкой и уходит в сторону. Мощный ближний бой.", type=WType.Proj,
            dmg=34, cd=.24f, spd=46, life=.6f, pr=.38f, col=M.Hex("#00e5c3"), shape=1, pellets=2, wild=true, spread=.015f, ideal=15, range=27, bLen=2.2f, bW=.32f, barrels=2, stD=4, stR=4, stG=2 },
        new WeaponDef{ id="striker", name="Страйкер", desc="Наведи прицел на врага и дождись захвата — залп из 4 ракет сведётся на цель с упреждением. Захват не слетает, если цель на миг ушла из прицела.", type=WType.Missile,
            lockTime=.6f, homing=5f, missiles=4, dmg=65, cd=3.2f, spd=30, life=2.6f, pr=.35f, splash=3.2f, col=M.Hex("#c6ff00"), shape=2, ideal=28, range=55, bLen=1.8f, bW=.5f, barrels=2, stD=4, stR=2, stG=5 },
        new WeaponDef{ id="scorpion", name="Скорпион", desc="Наводись — захват до 3 целей подряд (первая ~1.2 с, следующие быстрее). Залп из 6 ракет делится между целями, перелетает стены и сводится с упреждением.", type=WType.Missile,
            lockTime=1.2f, homing=9f, flyOver=true, missiles=6, dmg=55, cd=4.0f, spd=38, life=6f, pr=.35f, splash=2.8f, col=M.Hex("#ff9d00"), shape=2, ideal=34, range=70, bLen=2.0f, bW=.6f, barrels=2, tip=true, stD=5, stR=1, stG=5 },
        new WeaponDef{ id="tesla", name="Тесла", desc="Цепная молния: держи ЛКМ — бьёт ближайшего врага и тянется по цепи через соседние танки (союзники проводят разряд), урон делится между врагами. ПКМ — шаровая молния (6 с): звено цепи, взрывается при касании.", type=WType.Tesla,
            dps=52, range=15f, arc=24f, ideal=10, bLen=1.9f, bW=.5f, tip=true, col=M.Hex("#2fb6ff"), stD=3, stR=5, stG=2 },
        new WeaponDef{ id="gauss", name="Гаусс", desc="Тап — быстрый мощный выстрел. Зажми ЛКМ/ПКМ — прицел: держи врага в перекрестии, и цель СВЕДЕНА. Сведённый выстрел (до 900) бьёт точно в цель и взрывается на 6 м.", type=WType.Shaft,
            dmgMin=260, dmgMax=900, cd=1.1f, chargeT=.9f, col=M.Hex("#5dffb0"), ideal=38, range=85, bLen=3.2f, bW=.4f, tip=true, stD=5, stR=2, stG=5 },
        new WeaponDef{ id="sledge", name="Кувалда", desc="Ближний бой: удар по дуге перед танком, 420 урона, отбрасывает и оглушает. Для неё есть отдельный режим — Кувалда-арена.", type=WType.Melee,
            dmg=420, cd=.85f, range=5f, ideal=3.5f, bLen=2.3f, bW=.3f, col=M.Hex("#ff4d6d"), stD=5, stR=3, stG=1 },
        new WeaponDef{ id="magnum", name="Магнум", desc="Артиллерия: снаряд летит по дуге поверх стен, взрывается на 7.5 м и рассыпается кассетными бомбами вокруг. Круг на земле показывает, куда упадёт. Видимость цели не нужна.", type=WType.Mortar,
            dmg=280, cd=2.4f, spd=32, life=99f, pr=.6f, splash=7.5f, col=M.Hex("#ff8fa3"), shape=1, ideal=38, range=65, bLen=2.0f, bW=.9f, barrels=1, tip=true, stD=5, stR=1, stG=5 },
        new WeaponDef{ id="harpoon", name="Гарпун", desc="Гарпун на тросе: попал во врага — 160 урона, подтягиваешь его к себе и оглушаешь. Попал в стену — сам летишь к ней. Тяжёлых не сдвинуть: летишь к ним ты.", type=WType.Harpoon,
            dmg=160, cd=2.0f, spd=75, life=.6f, pr=.4f, col=M.Hex("#ffa64d"), ideal=16, range=42, bLen=2.4f, bW=.32f, tip=true, stD=3, stR=2, stG=4 },
        new WeaponDef{ id="plasma", name="Плазмаган", desc="Держи ЛКМ — плазменный шар растёт: от 90 до 560 урона, радиус взрыва до 7 м. Отпусти — выстрел. Полный заряд долго не удержать.", type=WType.Plasma,
            dmgMin=90, dmgMax=560, chargeT=1.5f, cd=.45f, spd=30, life=2.4f, pr=.45f, splash=4f, col=M.Hex("#8a5cff"), shape=1, ideal=24, range=55, bLen=2.3f, bW=.55f, tip=true, stD=5, stR=2, stG=4 },
        new WeaponDef{ id="laser", name="Лазер", desc="Лазер-резак: луч до 48 м. Чем дольше держишь на одной цели, тем сильнее жжёт (до x3.5). Прожигает броню, купол и щиты Паладина.", type=WType.Laser,
            dps=46, range=48, ideal=22, col=M.Hex("#ff2a55"), bLen=2.8f, bW=.22f, tip=true, stD=4, stR=5, stG=4 },
        new WeaponDef{ id="swarm", name="Дронница", desc="Выпускает 3 дрона-камикадзе: они перелетают стены, сами находят ближайшего врага и взрываются (по 110 урона). Без цели кружат рядом.", type=WType.Swarm,
            dmg=110, cd=3.6f, spd=21, life=8f, pr=.4f, splash=3.5f, missiles=3, homing=4.5f, flyOver=true, col=M.Hex("#f0a0ff"), shape=2, ideal=26, range=45, bLen=1.8f, bW=.5f, barrels=2, tip=true, stD=4, stR=2, stG=5 },
        new WeaponDef{ id="saw", name="Пила", desc="Ближний бой: дисковая пила режет всё в 5.5 м перед танком, 150 урона/с. Распил: пока пилишь, цель получает до +40% урона от всех источников и ещё 3 с после.", type=WType.Saw,
            dps=150, range=5.5f, arc=55f, ideal=3f, bLen=1.5f, bW=.32f, col=M.Hex("#b0c4ff"), stD=5, stR=5, stG=1 },
        new WeaponDef{ id="miner", name="Минёр", desc="Ставит мины в точку прицела до 12 м (до 6 штук). Мина взводится за 0.8 с и рвёт врага под собой: 320 урона на 5.5 м и оглушение. Враги видят мины только вблизи. ПКМ — подорвать все свои мины.", type=WType.Mines,
            dmg=320, cd=.8f, splash=5.5f, missiles=6, range=14f, ideal=14f, col=M.Hex("#ffcc33"), bLen=1.6f, bW=.6f, tip=true, stD=4, stR=2, stG=2 },
    };

    public static readonly DiffDef[] Diffs = new DiffDef[]
    {
        new DiffDef{ name="Новичок", err=.30f, dodge=0f, lead=.2f, turn=2.0f, dmg=.45f },
        new DiffDef{ name="Боец", err=.16f, dodge=.25f, lead=.55f, turn=3.0f, dmg=.7f },
        new DiffDef{ name="Киберспортсмен", err=.07f, dodge=.6f, lead=.9f, turn=4.2f, dmg=1f },
    };

    public static readonly Color SuperChargeCol = M.Hex("#c07bff");
    public static readonly string[] PUName = { "Ремонт", "Двойной урон", "Защита", "Ускорение" };
    public static readonly string[] PUSym = { "+", "x2", "DEF", ">>" };
    public static readonly float[] PUTime = { 0, 20, 20, 15 };
    public static readonly Color[] PUCol =
    {
        new Color(.24f,.86f,.42f), new Color(1f,.42f,.16f), new Color(.29f,.66f,1f), new Color(1f,.82f,.23f)
    };

    public static readonly string[] BotNames =
    {
        "Ржавый","Шмель","Кувалда","Сапёр","Бомбардир","Тень","Терминатор","Ниндзя","Граф","Батя","Мангуст","Циклоп","Ёж","Барон","Шторм","Карась"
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
        return Hulls[2];
    }
}
