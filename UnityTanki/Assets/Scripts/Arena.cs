using System.Collections.Generic;
using UnityEngine;

public class WR
{
    public float x, y, w, h;   // x, z-мин, размеры
    public int kind;           // 0 бетон, 1 контейнер, 2 фонарь
    public float hgt = 3.2f;
    public WR(float x, float y, float w, float h) { this.x = x; this.y = y; this.w = w; this.h = h; }
}

public class MapDef
{
    public string name, desc;
    public float[][] quad, center, contQuad, cont, poles;   // quad/contQuad зеркалятся на 4 четверти; poles = центры фонарей
    public Vector2[] dm, blue, cps;
    public Color left, right, wall, floorTint;
}

// Карты: стены (прямоугольники в плоскости XZ), геометрия, сетка для поиска пути.
public static class Arena
{
    public const float W = 120f, H = 80f, GS = 2f, PathPad = 2.6f;
    public const int GW = 60, GH = 40;

    public static List<WR> walls = new List<WR>();
    public static bool[] blocked = new bool[GW * GH];
    public static GameObject root;
    public static int MapId;
    public static Vector2[] Spawns, TsBlue, TsRed, CpPts;
    static int borderStart, builtMap = -1;
    static MapDef cur;
    static Texture2D ftex, ctex, ptex;

    static float[] R(float x, float y, float w, float h) { return new[] { x, y, w, h }; }
    static Vector2 V(float x, float y) { return new Vector2(x, y); }
    static readonly float[][] NoRects = new float[0][];

    public static readonly MapDef[] Maps =
    {
        new MapDef {
            name = "Неон-Арена", desc = "Классика: симметричные блоки, укрытия и центральный бункер.",
            quad = new[] { R(15,12.5f,15,3), R(15,12.5f,3,13), R(35,7.5f,3,11), R(30,28,11,3), R(47.5f,17.5f,3,10), R(50,6,10,3), R(9,31,6,3), R(26,41,3,7) },
            center = new[] { R(55,35,10,10) }, contQuad = new[] { R(0,20,3,8) }, cont = NoRects,
            poles = new[] { new[]{30f,21f}, new[]{90f,21f}, new[]{30f,59f}, new[]{90f,59f}, new[]{60f,14f}, new[]{60f,66f} },
            dm = new[] { V(7.5f,7.5f), V(112.5f,7.5f), V(7.5f,72.5f), V(112.5f,72.5f), V(60,20), V(60,60), V(10,40), V(110,40) },
            blue = new[] { V(7.5f,7.5f), V(7.5f,72.5f), V(21,35), V(21,45) },
            cps = new[] { V(23,40), V(97,40), V(60,28), V(60,52) },
            left = new Color(.1f,.85f,1f), right = new Color(1f,.3f,.5f), wall = new Color(.16f,.18f,.23f), floorTint = Color.white },
        new MapDef {
            name = "Фабрика", desc = "Промзона: длинные заводские стены, контейнеры и печь в центре. Узкие коридоры.",
            quad = new[] { R(10,12,32,2.5f), R(10,28,20,2.5f), R(30,22,2.5f,8.5f) },
            center = new[] { R(52,35,16,10) }, contQuad = new[] { R(50,6,8,3), R(40,33,6,3) }, cont = NoRects,
            poles = new[] { new[]{26f,21f}, new[]{94f,21f}, new[]{26f,59f}, new[]{94f,59f} },
            dm = new[] { V(7.5f,7.5f), V(112.5f,7.5f), V(7.5f,72.5f), V(112.5f,72.5f), V(60,20), V(60,60), V(10,40), V(110,40) },
            blue = new[] { V(7.5f,7.5f), V(7.5f,72.5f), V(16,21), V(16,59) },
            cps = new[] { V(23,40), V(97,40), V(60,24), V(60,56) },
            left = new Color(1f,.6f,.1f), right = new Color(.2f,.95f,.8f), wall = new Color(.2f,.19f,.18f), floorTint = new Color(1f,.92f,.82f) },
        new MapDef {
            name = "Город", desc = "Городские кварталы: сетка улиц, перекрёстки и широкий бульвар в центре.",
            quad = new[] { R(14,8,12,10), R(34,8,12,10), R(14,26,12,10), R(34,26,12,10) },
            center = new[] { R(52,34,16,12) }, contQuad = NoRects, cont = NoRects,
            poles = new[] { new[]{60f,10f}, new[]{60f,70f}, new[]{42f,40f}, new[]{78f,40f} },
            dm = new[] { V(7.5f,7.5f), V(112.5f,7.5f), V(7.5f,72.5f), V(112.5f,72.5f), V(60,20), V(60,60), V(10,40), V(110,40) },
            blue = new[] { V(7.5f,7.5f), V(7.5f,72.5f), V(30,22), V(30,58) },
            cps = new[] { V(30,40), V(90,40), V(60,22), V(60,58) },
            left = new Color(.6f,.4f,1f), right = new Color(1f,.75f,.2f), wall = new Color(.17f,.18f,.26f), floorTint = new Color(.9f,.9f,1.1f) },
        new MapDef {
            name = "Крепость", desc = "Открытое поле с редкими колоннами и крепостью в центре: раздолье для снайперов.",
            quad = new[] { R(20,12,5,5), R(38,18,5,5), R(12,30,5,5), R(30,32,4,4) },
            center = new[] { R(48,28,8,2.5f), R(64,28,8,2.5f), R(48,49.5f,8,2.5f), R(64,49.5f,8,2.5f), R(48,28,2.5f,8), R(48,44,2.5f,8), R(69.5f,28,2.5f,8), R(69.5f,44,2.5f,8) },
            contQuad = new[] { R(24,26,6,3) }, cont = NoRects,
            poles = new[] { new[]{30f,20f}, new[]{90f,20f}, new[]{30f,60f}, new[]{90f,60f} },
            dm = new[] { V(7.5f,7.5f), V(112.5f,7.5f), V(7.5f,72.5f), V(112.5f,72.5f), V(60,20), V(60,60), V(10,40), V(110,40) },
            blue = new[] { V(7.5f,7.5f), V(7.5f,72.5f), V(21,35), V(21,45) },
            cps = new[] { V(23,40), V(97,40), V(60,18), V(60,62) },
            left = new Color(.2f,1f,.7f), right = new Color(1f,.5f,.2f), wall = new Color(.16f,.2f,.2f), floorTint = new Color(.9f,1f,.95f) },
        new MapDef {
            name = "Пустыня", desc = "Дюны и руины: много разбросанных камней и укрытий, открытые места для манёвра.",
            quad = new[] { R(18f,10f,6f,4f), R(30f,20f,4f,6f), R(42f,8f,5f,5f), R(12f,28f,4f,4f), R(28f,34f,6f,3f), R(46f,24f,3f,3f) },
            center = new[] { R(53f,34f,5f,4f), R(62f,42f,5f,4f) }, contQuad = new[] { R(22f,22f,5f,2.5f) }, cont = NoRects,
            poles = new[] { new[]{38f,14f}, new[]{82f,14f}, new[]{38f,66f}, new[]{82f,66f}, new[]{46f,40f}, new[]{74f,40f} },
            dm = new[] { V(7.5f,7.5f), V(112.5f,7.5f), V(7.5f,72.5f), V(112.5f,72.5f), V(60f,20f), V(60f,60f), V(10f,40f), V(110f,40f) },
            blue = new[] { V(7.5f,7.5f), V(7.5f,72.5f), V(20f,36f), V(20f,44f) },
            cps = new[] { V(23f,40f), V(97f,40f), V(60f,26f), V(60f,54f) },
            left = new Color(1f,0.75f,0.25f), right = new Color(0.25f,0.85f,0.8f), wall = new Color(0.3f,0.24f,0.16f), floorTint = new Color(1.05f,0.9f,0.65f) },
        new MapDef {
            name = "Арктика", desc = "Ледяное поле: россыпь ледяных колонн, мало сплошных стен, зато много укрытий.",
            quad = new[] { R(14f,12f,3f,3f), R(26f,8f,3f,3f), R(22f,22f,3f,3f), R(36f,16f,3f,3f), R(34f,30f,3f,3f), R(46f,10f,3f,3f), R(46f,26f,3f,3f), R(14f,29f,3f,3f) },
            center = new[] { R(56f,36f,8f,8f) }, contQuad = NoRects, cont = NoRects,
            poles = new[] { new[]{30f,40f}, new[]{90f,40f}, new[]{60f,14f}, new[]{60f,66f} },
            dm = new[] { V(7.5f,7.5f), V(112.5f,7.5f), V(7.5f,72.5f), V(112.5f,72.5f), V(60f,20f), V(60f,60f), V(10f,40f), V(110f,40f) },
            blue = new[] { V(7.5f,7.5f), V(7.5f,72.5f), V(20f,36f), V(20f,44f) },
            cps = new[] { V(23f,40f), V(97f,40f), V(60f,24f), V(60f,56f) },
            left = new Color(0.5f,0.85f,1f), right = new Color(0.85f,0.6f,1f), wall = new Color(0.28f,0.36f,0.45f), floorTint = new Color(0.8f,0.95f,1.1f) },
        new MapDef {
            name = "Лабиринт", desc = "Тесные коридоры и повороты: бои на короткой дистанции, засады за каждым углом.",
            quad = new[] { R(14f,14f,30f,3f), R(41f,14f,3f,18f), R(14f,28f,18f,3f), R(48f,22f,3f,10f) },
            center = new[] { R(52f,30f,16f,3f), R(52f,47f,16f,3f) }, contQuad = new[] { R(26f,44f,6f,3f) }, cont = NoRects,
            poles = new[] { new[]{30f,22f}, new[]{90f,22f}, new[]{30f,58f}, new[]{90f,58f} },
            dm = new[] { V(7.5f,7.5f), V(112.5f,7.5f), V(7.5f,72.5f), V(112.5f,72.5f), V(60f,20f), V(60f,60f), V(10f,40f), V(110f,40f) },
            blue = new[] { V(7.5f,7.5f), V(7.5f,72.5f), V(20f,38f), V(20f,42f) },
            cps = new[] { V(23f,40f), V(97f,40f), V(60f,22f), V(60f,58f) },
            left = new Color(0.9f,0.3f,0.9f), right = new Color(0.3f,0.9f,0.4f), wall = new Color(0.2f,0.16f,0.25f), floorTint = new Color(0.95f,0.9f,1.05f) },
        new MapDef {
            name = "Каньон", desc = "Три полосы: две длинные стены по краям центра и бункер в середине. Бой идёт по коридорам.",
            quad = new[] { R(20f,10f,3f,10f), R(30f,24f,3f,10f), R(12f,28f,10f,3f) },
            center = new[] { R(40f,16f,40f,3f), R(40f,61f,40f,3f), R(54f,36f,12f,8f) }, contQuad = new[] { R(30f,8f,6f,3f) }, cont = NoRects,
            poles = new[] { new[]{28f,40f}, new[]{92f,40f}, new[]{60f,10f}, new[]{60f,70f} },
            dm = new[] { V(7.5f,7.5f), V(112.5f,7.5f), V(7.5f,72.5f), V(112.5f,72.5f), V(60f,28f), V(60f,52f), V(10f,40f), V(110f,40f) },
            blue = new[] { V(7.5f,7.5f), V(7.5f,72.5f), V(20f,36f), V(20f,44f) },
            cps = new[] { V(23f,40f), V(97f,40f), V(60f,28f), V(60f,52f) },
            left = new Color(1f,0.45f,0.2f), right = new Color(0.3f,0.7f,1f), wall = new Color(0.22f,0.18f,0.15f), floorTint = new Color(1.05f,0.92f,0.85f) },
        new MapDef {
            name = "Равнина", desc = "Огромное открытое поле: редкие колонны, много места для манёвра и дальних дуэлей.",
            quad = new[] { R(22,14,3,3), R(36,26,3,3), R(14,30,3,3), R(46,10,3,3) },
            center = new[] { R(57,37,6,6) }, contQuad = NoRects, cont = NoRects,
            poles = new[] { new[]{30f,22f}, new[]{90f,22f}, new[]{30f,58f}, new[]{90f,58f} },
            dm = new[] { V(7.5f,7.5f), V(112.5f,7.5f), V(7.5f,72.5f), V(112.5f,72.5f), V(60,20), V(60,60), V(10,40), V(110,40) },
            blue = new[] { V(7.5f,7.5f), V(7.5f,72.5f), V(20,36), V(20,44) },
            cps = new[] { V(23,40), V(97,40), V(60,22), V(60,58) },
            left = new Color(.35f,1f,.5f), right = new Color(1f,.6f,.3f), wall = new Color(.2f,.3f,.18f), floorTint = new Color(.9f,1.05f,.85f) },
        new MapDef {
            name = "Оазис", desc = "Песчаная арена с оазисом в центре: широкие проходы вокруг и укрытия по краям.",
            quad = new[] { R(20,12,6,2), R(34,22,2,6), R(14,26,3,3) },
            center = new[] { R(50,32,8,2), R(62,32,8,2), R(50,46,8,2), R(62,46,8,2) }, contQuad = new[] { R(30,8,5,2.5f) }, cont = NoRects,
            poles = new[] { new[]{30f,40f}, new[]{90f,40f}, new[]{60f,12f}, new[]{60f,68f} },
            dm = new[] { V(7.5f,7.5f), V(112.5f,7.5f), V(7.5f,72.5f), V(112.5f,72.5f), V(60,20), V(60,60), V(10,40), V(110,40) },
            blue = new[] { V(7.5f,7.5f), V(7.5f,72.5f), V(20,36), V(20,44) },
            cps = new[] { V(23,40), V(97,40), V(60,24), V(60,56) },
            left = new Color(.3f,.9f,.85f), right = new Color(1f,.75f,.3f), wall = new Color(.32f,.27f,.18f), floorTint = new Color(1.05f,.95f,.75f) },
        new MapDef {
            name = "Кратеры", desc = "Каменные гребни кратеров рассыпаны по огромному полю: бои вокруг воронок и открытые прострелы.",
            quad = new[] { R(18,16,10,2), R(18,16,2,8), R(38,8,6,2), R(40,28,2,8) },
            center = new[] { R(54,30,12,2), R(54,48,12,2) }, contQuad = NoRects, cont = NoRects,
            poles = new[] { new[]{30f,30f}, new[]{90f,30f}, new[]{30f,50f}, new[]{90f,50f} },
            dm = new[] { V(7.5f,7.5f), V(112.5f,7.5f), V(7.5f,72.5f), V(112.5f,72.5f), V(60,20), V(60,60), V(10,40), V(110,40) },
            blue = new[] { V(7.5f,7.5f), V(7.5f,72.5f), V(20,36), V(20,44) },
            cps = new[] { V(23,40), V(97,40), V(60,20), V(60,60) },
            left = new Color(1f,.4f,.3f), right = new Color(.4f,.7f,1f), wall = new Color(.24f,.16f,.14f), floorTint = new Color(1.05f,.88f,.8f) },
        new MapDef {
            name = "Плато", desc = "Высокое плато с редкими блоками и длинными прострелами: простор для снайперов и рывков.",
            quad = new[] { R(28,14,2,10), R(40,30,10,2), R(14,20,4,4) },
            center = new[] { R(56,24,8,2), R(56,54,8,2) }, contQuad = new[] { R(24,28,4,2.5f) }, cont = NoRects,
            poles = new[] { new[]{30f,40f}, new[]{90f,40f}, new[]{60f,14f}, new[]{60f,66f} },
            dm = new[] { V(7.5f,7.5f), V(112.5f,7.5f), V(7.5f,72.5f), V(112.5f,72.5f), V(60,20), V(60,60), V(10,40), V(110,40) },
            blue = new[] { V(7.5f,7.5f), V(7.5f,72.5f), V(20,36), V(20,44) },
            cps = new[] { V(23,40), V(97,40), V(60,30), V(60,50) },
            left = new Color(.6f,.8f,1f), right = new Color(.9f,.5f,1f), wall = new Color(.22f,.24f,.3f), floorTint = new Color(.92f,.97f,1.08f) },
        new MapDef {
            name = "Вулкан", desc = "Кальдера в центре: кольцо скал с четырьмя проходами, вокруг лавовые глыбы. Бой за жерло.",
            quad = new[] { R(20,10,4,8), R(34,20,8,3), R(14,24,6,3), R(44,9,3,6) },
            center = new[] { R(48,30,8,2), R(64,30,8,2), R(48,48,8,2), R(64,48,8,2), R(48,30,2,5), R(48,45,2,5), R(70,30,2,5), R(70,45,2,5) },
            contQuad = NoRects, cont = NoRects,
            poles = new[] { new[]{30f,40f}, new[]{90f,40f}, new[]{60f,14f}, new[]{60f,66f} },
            dm = new[] { V(7.5f,7.5f), V(112.5f,7.5f), V(7.5f,72.5f), V(112.5f,72.5f), V(60,20), V(60,60), V(10,40), V(110,40) },
            blue = new[] { V(7.5f,7.5f), V(7.5f,72.5f), V(20,36), V(20,44) },
            cps = new[] { V(23,40), V(97,40), V(60,22), V(60,58) },
            left = new Color(1f,.45f,.1f), right = new Color(1f,.2f,.35f), wall = new Color(.2f,.12f,.1f), floorTint = new Color(.85f,.7f,.65f) },
        new MapDef {
            name = "Порт", desc = "Грузовой порт: ряды контейнеров, узкие проезды между ними и кран в центре.",
            quad = new[] { R(46,24,8,2) },
            center = new[] { R(56,37,8,6) }, contQuad = new[] { R(16,10,6,2.5f), R(28,10,6,2.5f), R(40,12,6,2.5f), R(22,22,2.5f,6), R(36,22,2.5f,6), R(14,30,6,2.5f) }, cont = NoRects,
            poles = new[] { new[]{30f,40f}, new[]{90f,40f}, new[]{60f,12f}, new[]{60f,68f} },
            dm = new[] { V(7.5f,7.5f), V(112.5f,7.5f), V(7.5f,72.5f), V(112.5f,72.5f), V(60,20), V(60,60), V(10,40), V(110,40) },
            blue = new[] { V(7.5f,7.5f), V(7.5f,72.5f), V(22,36), V(22,44) },
            cps = new[] { V(25,40), V(95,40), V(60,22), V(60,58) },
            left = new Color(.2f,.7f,1f), right = new Color(1f,.8f,.2f), wall = new Color(.18f,.2f,.24f), floorTint = new Color(.85f,.92f,1f) },
        new MapDef {
            name = "Руины", desc = "Развалины города: обломки стен буквой Г, проломы и дворы. Много углов для засад.",
            quad = new[] { R(16,12,8,2), R(16,12,2,5), R(30,22,2,8), R(36,10,6,2), R(44,24,2,6), R(10,30,5,2) },
            center = new[] { R(57,37,6,6) }, contQuad = NoRects, cont = NoRects,
            poles = new[] { new[]{38f,40f}, new[]{82f,40f}, new[]{60f,16f}, new[]{60f,64f} },
            dm = new[] { V(7.5f,7.5f), V(112.5f,7.5f), V(7.5f,72.5f), V(112.5f,72.5f), V(60,22), V(60,58), V(10,40), V(110,40) },
            blue = new[] { V(7.5f,7.5f), V(7.5f,72.5f), V(20,36), V(20,44) },
            cps = new[] { V(23,40), V(97,40), V(60,26), V(60,54) },
            left = new Color(.85f,.75f,.5f), right = new Color(.6f,.9f,.6f), wall = new Color(.26f,.23f,.2f), floorTint = new Color(1f,.95f,.85f) },
        new MapDef {
            name = "Мост", desc = "Карту делит стена-река с тремя мостами. Кто держит переправы — тот держит бой.",
            quad = new[] { R(20,14,6,2), R(36,24,2,6), R(14,28,4,4) },
            center = new[] { R(58,4,4,12), R(58,28,4,6), R(58,46,4,6), R(58,64,4,12) }, contQuad = new[] { R(44,10,5,2.5f) }, cont = NoRects,
            poles = new[] { new[]{30f,40f}, new[]{90f,40f}, new[]{50f,22f}, new[]{70f,58f} },
            dm = new[] { V(7.5f,7.5f), V(112.5f,7.5f), V(7.5f,72.5f), V(112.5f,72.5f), V(50,40), V(70,40), V(10,40), V(110,40) },
            blue = new[] { V(7.5f,7.5f), V(7.5f,72.5f), V(20,36), V(20,44) },
            cps = new[] { V(23,40), V(97,40), V(60,22), V(60,58) },
            left = new Color(.2f,.6f,1f), right = new Color(.2f,1f,.6f), wall = new Color(.15f,.2f,.28f), floorTint = new Color(.85f,.95f,1.05f) },
        new MapDef {
            name = "Космодром", desc = "Стартовые площадки и ракета в центре: открытое поле с бетонными постаментами.",
            quad = new[] { R(24,16,4,4), R(40,8,4,4), R(40,28,4,4), R(12,22,3,3) },
            center = new[] { R(56,36,8,8) }, contQuad = new[] { R(30,30,5,2.5f) }, cont = NoRects,
            poles = new[] { new[]{32f,22f}, new[]{88f,22f}, new[]{32f,58f}, new[]{88f,58f}, new[]{60f,12f}, new[]{60f,68f} },
            dm = new[] { V(7.5f,7.5f), V(112.5f,7.5f), V(7.5f,72.5f), V(112.5f,72.5f), V(60,22), V(60,58), V(10,40), V(110,40) },
            blue = new[] { V(7.5f,7.5f), V(7.5f,72.5f), V(20,36), V(20,44) },
            cps = new[] { V(23,40), V(97,40), V(60,24), V(60,56) },
            left = new Color(.9f,.95f,1f), right = new Color(1f,.4f,.2f), wall = new Color(.22f,.22f,.26f), floorTint = new Color(.95f,.95f,1f) },
        new MapDef {
            name = "Джунгли", desc = "Густые заросли: десятки толстых стволов закрывают обзор. Бой на средней дистанции.",
            quad = new[] { R(14,10,2,2), R(22,16,2,2), R(30,10,2,2), R(38,18,2,2), R(46,12,2,2), R(18,26,2,2), R(28,30,2,2), R(42,30,2,2), R(48,24,2,2), R(34,4,2,2) },
            center = new[] { R(58,38,4,4) }, contQuad = NoRects, cont = NoRects,
            poles = new[] { new[]{30f,40f}, new[]{90f,40f}, new[]{60f,20f}, new[]{60f,60f} },
            dm = new[] { V(7.5f,7.5f), V(112.5f,7.5f), V(7.5f,72.5f), V(112.5f,72.5f), V(60,28), V(60,52), V(10,40), V(110,40) },
            blue = new[] { V(7.5f,7.5f), V(7.5f,72.5f), V(20,36), V(20,44) },
            cps = new[] { V(23,40), V(97,40), V(60,26), V(60,54) },
            left = new Color(.4f,1f,.3f), right = new Color(1f,.9f,.3f), wall = new Color(.14f,.22f,.12f), floorTint = new Color(.8f,1f,.75f) },
    };

    // индекс музыкальной темы / атмосферы: у новых карт свои настройки поверх восьми базовых тем
    public static int MusicTheme(int map) { return map < 8 ? map : new[] { 3, 4, 7, 5, 7, 1, 4, 2, 0, 6 }[Mathf.Clamp(map - 8, 0, 9)]; }

    static void Mirror4(float[] q, int kind, float hgt)
    {
        float x = q[0], y = q[1], w = q[2], h = q[3];
        walls.Add(new WR(x, y, w, h) { kind = kind, hgt = hgt });
        walls.Add(new WR(W - x - w, y, w, h) { kind = kind, hgt = hgt });
        walls.Add(new WR(x, H - y - h, w, h) { kind = kind, hgt = hgt });
        walls.Add(new WR(W - x - w, H - y - h, w, h) { kind = kind, hgt = hgt });
    }

    public static void SelectMap(int id)
    {
        MapId = Mathf.Clamp(id, 0, Maps.Length - 1);
        cur = Maps[MapId];
        BuildData();
    }

    static void BuildData()
    {
        walls.Clear();
        foreach (var q in cur.quad) Mirror4(q, 0, 3.2f);
        foreach (var c in cur.center) walls.Add(new WR(c[0], c[1], c[2], c[3]));
        foreach (var q in cur.contQuad) Mirror4(q, 1, 2.9f);
        foreach (var c in cur.cont) walls.Add(new WR(c[0], c[1], c[2], c[3]) { kind = 1, hgt = 2.9f });
        foreach (var p in cur.poles) walls.Add(new WR(p[0] - .4f, p[1] - .4f, .8f, .8f) { kind = 2, hgt = 5f });
        borderStart = walls.Count;
        const float B = 6f;
        walls.Add(new WR(-B, -B, W + 2 * B, B));
        walls.Add(new WR(-B, H, W + 2 * B, B));
        walls.Add(new WR(-B, -B, B, H + 2 * B));
        walls.Add(new WR(W, -B, B, H + 2 * B));

        for (int cy = 0; cy < GH; cy++)
            for (int cx = 0; cx < GW; cx++)
            {
                float px = cx * GS + GS / 2, py = cy * GS + GS / 2;
                bool b = false;
                foreach (var w in walls)
                {
                    float qx = Mathf.Clamp(px, w.x, w.x + w.w), qy = Mathf.Clamp(py, w.y, w.y + w.h);
                    if (Mathf.Sqrt((px - qx) * (px - qx) + (py - qy) * (py - qy)) < PathPad) { b = true; break; }
                }
                blocked[cy * GW + cx] = b;
            }

        Spawns = cur.dm;
        TsBlue = cur.blue;
        TsRed = new Vector2[cur.blue.Length];
        for (int i = 0; i < TsRed.Length; i++) TsRed[i] = new Vector2(W - cur.blue[i].x, cur.blue[i].y);
        CpPts = cur.cps;
    }

    static readonly Color[] ContCols = { new Color(.78f, .34f, .10f), new Color(.10f, .48f, .52f), new Color(.55f, .14f, .12f), new Color(.75f, .62f, .12f) };

    public static void Build()
    {
        if (root != null && builtMap == MapId) return;
        if (root != null) Object.Destroy(root);
        builtMap = MapId;
        if (walls.Count == 0 || cur == null) SelectMap(MapId);
        Color Cyan = cur.left, Pink = cur.right, Violet = Color.Lerp(cur.left, cur.right, .5f);
        root = new GameObject("Arena");
        var tr = root.transform;

        // пол с процедурной текстурой панелей
        if (ftex == null) ftex = Tex.Floor();
        if (ctex == null) ctex = Tex.Concrete();
        if (ptex == null) ptex = Tex.Plate();
        Mats.Prim(PrimitiveType.Cube, tr, new Vector3(W / 2, -.15f, H / 2), new Vector3(W, .3f, H), Mats.LitTex(ftex, new Vector2(W / 8f, H / 8f), .55f, cur.floorTint), false);
        Mats.Prim(PrimitiveType.Cube, tr, new Vector3(W / 2, -.5f, H / 2), new Vector3(500f, .2f, 500f), Mats.Lit(new Color(.05f, .06f, .08f)), false);
        // неоновое кольцо в центре
        Mats.Prim(PrimitiveType.Cylinder, tr, new Vector3(W / 2, .02f, H / 2), new Vector3(28f, .01f, 28f), Mats.Unlit(M.Shade(cur.left, .4f)), false);
        Mats.Prim(PrimitiveType.Cylinder, tr, new Vector3(W / 2, .03f, H / 2), new Vector3(27.2f, .01f, 27.2f), Mats.Unlit(new Color(.075f, .085f, .11f)), false);

        Material concrete = Mats.LitTex(ctex, Vector2.one, .22f, cur.wall * 1.9f), cap = Mats.LitTex(ptex, Vector2.one, .5f, M.Shade(cur.wall, 2.4f));
        Material bm = Mats.LitTex(ptex, Vector2.one, .5f, new Color(.16f, .19f, .25f)), steel = Mats.Metal(new Color(.2f, .22f, .26f));
        int ci = 0;
        for (int i = 0; i < walls.Count; i++)
        {
            var w = walls[i];
            float cx = w.x + w.w / 2, cz = w.y + w.h / 2;
            if (i >= borderStart)
            {
                Mats.Box(tr, new Vector3(cx, 2.5f, cz), new Vector3(w.w, 5f, w.h), bm, 5f);
                continue;
            }
            if (w.kind == 2)
            {
                Mats.Prim(PrimitiveType.Cylinder, tr, new Vector3(cx, 2.6f, cz), new Vector3(.35f, 2.6f, .35f), steel);
                Mats.Prim(PrimitiveType.Cylinder, tr, new Vector3(cx, .15f, cz), new Vector3(1.1f, .15f, 1.1f), steel);
                Mats.Prim(PrimitiveType.Sphere, tr, new Vector3(cx, 5.4f, cz), new Vector3(1.3f, 1.3f, 1.3f), Mats.Unlit(new Color(.85f, .95f, 1f)), false);
                var lg = new GameObject("PoleLight");
                lg.transform.SetParent(tr, false);
                lg.transform.position = new Vector3(cx, 5.6f, cz);
                var l = lg.AddComponent<Light>();
                l.type = LightType.Point; l.range = 26f; l.intensity = 1.6f; l.color = new Color(.75f, .88f, 1f); l.shadows = LightShadows.None;
                continue;
            }
            if (w.kind == 1)
            {
                Color cc = ContCols[ci++ % ContCols.Length];
                Material cm = Mats.LitTex(ptex, Vector2.one, .55f, cc * 1.25f);
                Mats.Box(tr, new Vector3(cx, w.hgt / 2, cz), new Vector3(w.w, w.hgt, w.h), cm, 3f);
                Mats.Prim(PrimitiveType.Cube, tr, new Vector3(cx, w.hgt + .06f, cz), new Vector3(w.w + .1f, .12f, w.h + .1f), Mats.Metal(M.Shade(cc, 1.3f)));
                Material rib = Mats.Metal(M.Shade(cc, .6f));
                bool alongX = w.w >= w.h;
                float len = alongX ? w.w : w.h;
                for (float k = .6f; k < len - .2f; k += .9f)
                {
                    if (alongX) Mats.Prim(PrimitiveType.Cube, tr, new Vector3(w.x + k, w.hgt / 2, cz), new Vector3(.14f, w.hgt - .3f, w.h + .16f), rib, false);
                    else Mats.Prim(PrimitiveType.Cube, tr, new Vector3(cx, w.hgt / 2, w.y + k), new Vector3(w.w + .16f, w.hgt - .3f, .14f), rib, false);
                }
                continue;
            }
            // бетонный блок с неоновой окантовкой (левая половина — цвет 1, правая — цвет 2)
            Color neon = cx < W / 2 - 5f ? Cyan : cx > W / 2 + 5f ? Pink : Violet;
            Material nm = Mats.Unlit(neon);
            Mats.Box(tr, new Vector3(cx, w.hgt / 2, cz), new Vector3(w.w, w.hgt, w.h), concrete, 6f);
            Mats.Box(tr, new Vector3(cx, w.hgt + .12f, cz), new Vector3(w.w + .2f, .25f, w.h + .2f), cap, 3f);
            if (w.w >= w.h)
            {
                Mats.Prim(PrimitiveType.Cube, tr, new Vector3(cx, w.hgt + .3f, w.y + .18f), new Vector3(w.w + .1f, .1f, .14f), nm, false);
                Mats.Prim(PrimitiveType.Cube, tr, new Vector3(cx, w.hgt + .3f, w.y + w.h - .18f), new Vector3(w.w + .1f, .1f, .14f), nm, false);
            }
            else
            {
                Mats.Prim(PrimitiveType.Cube, tr, new Vector3(w.x + .18f, w.hgt + .3f, cz), new Vector3(.14f, .1f, w.h + .1f), nm, false);
                Mats.Prim(PrimitiveType.Cube, tr, new Vector3(w.x + w.w - .18f, w.hgt + .3f, cz), new Vector3(.14f, .1f, w.h + .1f), nm, false);
            }
            Mats.Prim(PrimitiveType.Cube, tr, new Vector3(cx, .07f, cz), new Vector3(w.w + .35f, .14f, w.h + .35f), Mats.Unlit(M.Shade(neon, .55f)), false);
        }
        // неоновая разметка периметра
        Mats.Prim(PrimitiveType.Cube, tr, new Vector3(.1f, .15f, H / 2), new Vector3(.2f, .3f, H), Mats.Unlit(Cyan), false);
        Mats.Prim(PrimitiveType.Cube, tr, new Vector3(W - .1f, .15f, H / 2), new Vector3(.2f, .3f, H), Mats.Unlit(Pink), false);
        Mats.Prim(PrimitiveType.Cube, tr, new Vector3(W / 4, .15f, .1f), new Vector3(W / 2, .3f, .2f), Mats.Unlit(Cyan), false);
        Mats.Prim(PrimitiveType.Cube, tr, new Vector3(W * .75f, .15f, .1f), new Vector3(W / 2, .3f, .2f), Mats.Unlit(Pink), false);
        Mats.Prim(PrimitiveType.Cube, tr, new Vector3(W / 4, .15f, H - .1f), new Vector3(W / 2, .3f, .2f), Mats.Unlit(Cyan), false);
        Mats.Prim(PrimitiveType.Cube, tr, new Vector3(W * .75f, .15f, H - .1f), new Vector3(W / 2, .3f, .2f), Mats.Unlit(Pink), false);
        Mats.Prim(PrimitiveType.Cube, tr, new Vector3(.05f, 2.5f, H / 2), new Vector3(.1f, .14f, H), Mats.Unlit(Cyan), false);
        Mats.Prim(PrimitiveType.Cube, tr, new Vector3(W - .05f, 2.5f, H / 2), new Vector3(.1f, .14f, H), Mats.Unlit(Pink), false);
    }

    // ---------- геометрия ----------
    public static float SegRect(Vector2 a, Vector2 b, WR r, float pad)
    {
        float minx = r.x - pad, maxx = r.x + r.w + pad, miny = r.y - pad, maxy = r.y + r.h + pad;
        float dx = b.x - a.x, dy = b.y - a.y, t0 = 0f, t1 = 1f;
        if (Mathf.Abs(dx) < 1e-9f) { if (a.x < minx || a.x > maxx) return float.PositiveInfinity; }
        else
        {
            float p = (minx - a.x) / dx, q = (maxx - a.x) / dx;
            if (p > q) { float tmp = p; p = q; q = tmp; }
            t0 = Mathf.Max(t0, p); t1 = Mathf.Min(t1, q);
            if (t0 > t1) return float.PositiveInfinity;
        }
        if (Mathf.Abs(dy) < 1e-9f) { if (a.y < miny || a.y > maxy) return float.PositiveInfinity; }
        else
        {
            float p = (miny - a.y) / dy, q = (maxy - a.y) / dy;
            if (p > q) { float tmp = p; p = q; q = tmp; }
            t0 = Mathf.Max(t0, p); t1 = Mathf.Min(t1, q);
            if (t0 > t1) return float.PositiveInfinity;
        }
        return t0;
    }

    // t в [0..1] до ближайшей стены или +inf
    public static float RayWall(Vector2 a, Vector2 b, float pad)
    {
        float best = float.PositiveInfinity;
        for (int i = 0; i < walls.Count; i++)
        {
            float t = SegRect(a, b, walls[i], pad);
            if (t < best) best = t;
        }
        return best;
    }

    public static bool LOS(Vector2 a, Vector2 b) { return float.IsPositiveInfinity(RayWall(a, b, 0f)); }

    // dir нормализован; возвращает расстояние или -1
    public static float RayCircle(Vector2 o, Vector2 d, Vector2 c, float r)
    {
        Vector2 f = c - o;
        float tc = f.x * d.x + f.y * d.y;
        if (tc < 0) return -1f;
        float d2 = f.sqrMagnitude - tc * tc;
        if (d2 > r * r) return -1f;
        return Mathf.Max(0f, tc - Mathf.Sqrt(r * r - d2));
    }

    public static void ResolveWalls(ref Vector2 p, float rad)
    {
        for (int it = 0; it < 2; it++)
            for (int i = 0; i < walls.Count; i++)
            {
                var w = walls[i];
                float cx = Mathf.Clamp(p.x, w.x, w.x + w.w), cy = Mathf.Clamp(p.y, w.y, w.y + w.h);
                float dx = p.x - cx, dy = p.y - cy, d2 = dx * dx + dy * dy;
                if (d2 < rad * rad)
                {
                    if (d2 > 1e-6f)
                    {
                        float d = Mathf.Sqrt(d2);
                        p.x += dx / d * (rad - d);
                        p.y += dy / d * (rad - d);
                    }
                    else
                    {
                        float l = p.x - w.x, r = w.x + w.w - p.x, u = p.y - w.y, b = w.y + w.h - p.y;
                        float m = Mathf.Min(Mathf.Min(l, r), Mathf.Min(u, b));
                        if (m == l) p.x = w.x - rad;
                        else if (m == r) p.x = w.x + w.w + rad;
                        else if (m == u) p.y = w.y - rad;
                        else p.y = w.y + w.h + rad;
                    }
                }
            }
    }

    public static bool IsBlockedPt(Vector2 p)
    {
        int cx = (int)(p.x / GS), cy = (int)(p.y / GS);
        return p.x < 0 || p.y < 0 || cx >= GW || cy >= GH || blocked[cy * GW + cx];
    }

    // ---------- поиск пути (BFS по сетке) ----------
    static int[] Qu = new int[GW * GH], Prev = new int[GW * GH], Seen = new int[GW * GH];
    static int seenId;
    static readonly int[] DX = { 1, -1, 0, 0, 1, 1, -1, -1 };
    static readonly int[] DY = { 0, 0, 1, -1, 1, -1, 1, -1 };

    static int NearestFree(Vector2 p)
    {
        int cx = Mathf.Clamp((int)(p.x / GS), 0, GW - 1), cy = Mathf.Clamp((int)(p.y / GS), 0, GH - 1);
        if (!blocked[cy * GW + cx]) return cy * GW + cx;
        for (int r = 1; r <= 6; r++)
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                {
                    if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) != r) continue;
                    int nx = cx + dx, ny = cy + dy;
                    if (nx < 0 || ny < 0 || nx >= GW || ny >= GH) continue;
                    if (!blocked[ny * GW + nx]) return ny * GW + nx;
                }
        return -1;
    }

    public static List<Vector2> FindPath(Vector2 from, Vector2 to)
    {
        var res = new List<Vector2>();
        int s = NearestFree(from), g = NearestFree(to);
        if (s < 0 || g < 0) return res;
        seenId++;
        int qh = 0, qt = 0;
        Qu[qt++] = s; Seen[s] = seenId; Prev[s] = -1;
        while (qh < qt)
        {
            int c = Qu[qh++];
            if (c == g) break;
            int cx = c % GW, cy = c / GW;
            for (int k = 0; k < 8; k++)
            {
                int nx = cx + DX[k], ny = cy + DY[k];
                if (nx < 0 || ny < 0 || nx >= GW || ny >= GH) continue;
                int n = ny * GW + nx;
                if (blocked[n] || Seen[n] == seenId) continue;
                if (k >= 4 && (blocked[cy * GW + nx] || blocked[ny * GW + cx])) continue;
                Seen[n] = seenId; Prev[n] = c; Qu[qt++] = n;
            }
        }
        if (Seen[g] != seenId) return res;
        for (int c = g; c != -1; c = Prev[c]) res.Add(new Vector2((c % GW) * GS + GS / 2, (c / GW) * GS + GS / 2));
        res.Reverse();
        return res;
    }
}
