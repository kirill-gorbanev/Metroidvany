using UnityEngine;

namespace Fortress.Platformer
{
    /// <summary>ПЛАТФОРМЕР 01 — данные уровня (одни для сборщика, бота и механик). Уровень автора из эпизода 6
    /// («базовая проверка самой платформинг части, насколько удобно и интересно перемещаться по локации»), план — design/platformer_01.md.
    ///
    /// 2026-11-27, автор: «увеличить раза в 4 — и не по прямой делай — пускай пространство больше + сделай развилки и тупики!!»
    /// Было: коридор 3 × 30 м по прямой. Стало: змейка из трёх комнат 8 × 15 м (площадь ×4), стены между ними низкие (0.8) —
    /// соседняя комната видна, но не перелезть. A (зона 1) идёт на север, дверь на восток → B (зона 2) идёт на юг, дверь на восток →
    /// C (зона 3) идёт на север. В каждой комнате развилка (два пути к выходу) и тупик (с монетами).
    /// Размеры героя: ступень до 0.4, склон без зацепов до 32°, хват не выше 0.4, стены 0.8 — не перелезть.</summary>
    public static class Pf01Layout
    {
        public struct Zone
        {
            public string name;
            public Vector3 start;         // точка на опоре под центром тела — отметка возврата зоны
            public float yaw;             // куда лицом на старте (0 — на +Z, 90 — на +X, 180 — на −Z)
            public Vector3[] route;       // основной путь (точки на опоре): по нему бот; монеты на всех путях
            public Vector3[][] alts;      // другие пути: второй рукав развилки, заход в тупик и обратно
            public string[] altNames;
            public Vector3[] side;        // монеты вне путей (тупики, бонусы)
            public Vector3[][] exits;     // пути к выходам из рва / глубокой ямы по дну (последняя точка — наверху); бот: упал — ползи сюда
            public Vector3[] cageOut;     // из клетки стража наружу (бот: поймали и отпустили — ползи так, потом к ближайшей точке пути)
        }

        public const float WallH = 0.8f, WallT = 0.2f, Bottom = -2f;
        // комнаты: A x −4…3.9, B x 4.1…11.9, C x 12.1…20; все z −1…14; стены между ними по x = 4 и x = 12
        public const float XA0 = -4f, XAB = 4f, XBC = 12f, XC1 = 20f, Z0 = -1f, Z1 = 14f;
        public const float DoorAB0 = 11.8f, DoorAB1 = 13.6f, DoorBC0 = -0.5f, DoorBC1 = 1.3f;
        /// <summary>Границы комнат по x (стены между ними); дверь из комнаты i в i+1 — у севера, если i чётное (комната шла на север), иначе у юга.
        /// Последняя граница — внешняя восточная стена.</summary>
        public static readonly float[] RoomX = { XA0, XAB, XBC, XC1, 28f, 36f, 44f, 52f, 60f, 68f, 76f };
        public static bool DoorNorth(int i) => i % 2 == 0;
        public const float DoorN0 = DoorAB0, DoorN1 = DoorAB1, DoorS0 = DoorBC0, DoorS1 = DoorBC1;
        public static float XLast => RoomX[RoomX.Length - 1];

        // A — сложная поверхность (обучение): рельеф с валунами, тупичок справа у старта, развилка у валуна R4,
        // терраса 0.4 (слева ступенька 0.15 + 0.25, справа сразу 0.4), спуск 20°, мелкая яма с пологим въездом
        public const float ReliefX0 = XA0, ReliefX1 = XAB - WallT * 0.5f, ReliefZ0 = 2f, ReliefZ1 = 7f, ReliefMax = 0.06f;
        public const float TerraceZ0 = 8.3f, TerraceZ1 = 9.6f, TerraceTop = 0.4f, StepZ0 = 7.6f, StepTop = 0.15f;
        public static float RampAEnd => TerraceZ1 + TerraceTop / Mathf.Tan(20f * Mathf.Deg2Rad);
        public const float PitAX1 = -0.5f, PitAZ0 = 11.4f, PitAZ1 = 13.2f, PitADepth = 0.3f;
        public static float PitABottom => PitAZ0 + PitADepth / Mathf.Tan(25f * Mathf.Deg2Rad);

        // B — ловушки: стены змейкой (A — проход у востока, C и B — у запада), между C и B — тупиковый коридор на восток с монетами;
        // ямы 0.8: узкая тропа 0.6 у западной стены (коротко) или широкая 1.3 у восточной (дальше ползти); выход из ямы — склон 20°
        public const float WallAz = 10.1f, WallAx1 = 9.8f, WallCz = 8.2f, WallBz = 6.2f, WallCBx0 = 6.2f;
        public const float PitBZ0 = 1.8f, PitBZ1 = 4.6f, PitBDepth = 0.8f, PathWx1 = 4.7f, PathEx0 = 10.6f, ExitBx0 = 7.0f, ExitBx1 = 8.4f;

        // C — платформы над рвом 0.8. Развилка: запад — челнок A → островок → карусель → островок → челнок B поперёк (быстрее, сложнее);
        // восток — длинный челнок C через весь ров (медленно, надёжно). Тупик — островок у пути длинного челнока: сойти на ходу, монета.
        // Упал в ров — лесенки (3 ступени по 0.27) в южных углах ведут назад, на южный берег. (Склон-плита у островка был неудобен:
        // кисть не бралась у его бокового края — бот застревал.)
        public const float MoatZ0 = 2.8f, MoatZ1 = 10.2f, MoatDepth = 0.8f, PlatT = 0.2f, Gap = 0.05f, ExitCW = 1.0f, StairTread = 0.5f;   // лесенки-выходы шириной 1 м, ступень 0.5 вглубь
        public static float ExitCZ1 => MoatZ0 + MoatDepth / Mathf.Tan(20f * Mathf.Deg2Rad);
        public const float LineW = 14f, LineE = 18f;                              // оси двух путей через ров
        public const float Isle1Z0 = 5.4f, Isle2Z1 = 8.9f, IsleHalf = 0.75f;
        public const float ShuttleA = 1.2f, ShuttleAW = 1.6f, ShuttleASpeed = 0.3f;
        public const float CarouselR = 0.8f, CarouselSpin = 8f, CarouselZ = 7.25f;
        public const float ShuttleBW = 1.6f, ShuttleBSwing = 0.45f, ShuttleBSpeed = 0.3f;
        public const float ShuttleCSpeed = 0.4f;
        public const float DeadIsleX0 = 15.8f, DeadIsleX1 = 17.1f, DeadIsleZ0 = 5.8f, DeadIsleZ1 = 7.0f;

        // D — временные элементы (2026-11-28): яма 0.8 через всю комнату, мосты из ломких досок (PfBreakPlank). Развилка:
        // запад — короткий мост (доски трещат быстро) → островок → два челнока В ТАКТ (встречаются посередине) → островок → короткий мост;
        // восток — длинный мост (доски держат дольше) с островком посередине. Тупик — от среднего островка на запад две доски к островку с монетой.
        // Упал — лесенки в северных углах ямы (назад, к началу зоны: наказание временем).
        public const float XD0 = XC1, XD1 = 28f;
        public const float PitDZ0 = 2.4f, PitDZ1 = 10.4f, PitDDepth = 1.3f, PlankT = 0.06f, PlankW = 1.0f, PlankGap = 0.01f;
        public const float DLineW = 22f, DLineE = 25.5f, DStairMid = 23.85f, DStairMidHalf = 1.1f;   // средняя лесенка — во всю ширину между мостами W1 и E1 (без щелей-карманов у мостов)
        public const float DIsle1Z0 = 8.0f, DIsle1Z1 = 8.9f, DIsle2Z0 = 3.8f, DIsle2Z1 = 4.6f, DIsleHalf = 0.7f;
        public const float DSyncL = 1.2f, DSyncW = 1.6f, DSyncSpeed = 0.3f, DSyncDwell = 8f;
        public static float DSyncTravel => ((DIsle1Z0 - Gap - DSyncL) - (DIsle2Z1 + Gap + DSyncL) - Gap) * 0.5f;   // встречаются посередине с зазором Gap
        public const float DMidZ0 = 6.0f, DMidZ1 = 7.0f, DMidHalf = 0.7f;            // средний островок восточного моста
        public const float DDeadX0 = 27.0f, DDeadX1 = 27.9f;                         // тупиковый островок у восточной стены (z как у среднего)
        public const float CreakFast = 4.5f, CreakSlow = 7f;                          // сколько трещит доска под телом: запад / восток (тупик — быстро)
        public const float DStairX = 1.0f;
        // яма 1.3 (висящая доска уходит на 0.56 вниз — над телом на дне остаётся место для руки; на 0.8 и 1.05 бот под ней застревал):
        // лесенки по 4 ступени 0.325 (подъём героя до 0.4)
        public const int DStairSteps = 4;
        public const float DStairRise = PitDDepth / DStairSteps;

        // E — стрелы (2026-11-28): идёт на север. С запада у стены — мишени, стреляют по полю на восток по такту (пять полос);
        // поле — сложная поверхность (кочки и два горба: горб закрывает от стрелы), к востоку — яма 1.0 во всю длину поля:
        // попало у края — столкнуло в яму, выход — лесенка во всю ширину у южного края ямы (назад, к началу зоны: «долго выбираться»).
        // Развилка: поле (быстро, под стрелами) или траншея 0.3 вдоль западной стены (стрелы летят над ней; надёжно).
        // Тупик — мыс в яму вдоль полосы стрел с монетой на конце: попало там — прямо в яму.
        public const float XE0 = 28f, XE1 = 36f, EZ0 = 2.4f, EZ1 = 11.6f, ETrenchX1 = 29.1f, ETrenchDepth = 0.3f, EFieldX1 = 32.4f, EPitDepth = 1.0f;
        public static readonly float[] ELanes = { 3.6f, 5.4f, 7.0f, 8.8f, 10.6f };
        public static readonly float[] ELanePhase = { 0f, 2.5f, 1.2f, 3.7f, 0.6f };
        public const float EArrowY = 0.15f, EPeriod = 5f;
        public static readonly float[] EHumps = { 4.5f, 9.7f };
        public const float EHumpH = 0.2f, EHumpRun = 0.55f;
        public const float ECapeX1 = 34.2f, ECapeZ0 = 6.6f, ECapeZ1 = 7.4f;
        public const float ELineX = 30.8f;

        /// <summary>Кочки поля комнаты E (до 0.05; у краёв поля — в ноль).</summary>
        public static float ReliefE(float x, float z)
        {
            float u = Mathf.InverseLerp(ETrenchX1, EFieldX1, x), w = Mathf.InverseLerp(EZ0, EZ1, z);
            float edge = Mathf.Clamp01(Mathf.Min(Mathf.Min(u, 1f - u) * 10f, Mathf.Min(w, 1f - w) * 12f));
            float h = 0.5f + 0.3f * Mathf.Sin(x * 4.7f + 1.3f) * Mathf.Cos(z * 3.9f) + 0.2f * Mathf.Sin((x + z) * 7.1f);
            return Mathf.Clamp01(h) * 0.05f * edge;
        }

        // F — лазеры (2026-11-28): идёт на юг. Низкая стенка 0.8 делит комнату на два коридора (развилка):
        // запад — три постоянных луча (закрыть рукой), восток — три мигающих (дождаться, когда погаснет).
        // Тупик — загон в северо-восточном углу с монетой, вход перекрыт двумя лучами.
        public const float XF0 = 36f, XF1 = 44f, FDivX = 40f, FDivZ0 = 3.0f, FDivZ1 = 10.5f, LaserY = 0.04f;
        public static readonly float[] FBeams = { 9.0f, 6.5f, 4.0f };
        public const float FPulseOn = 3f, FPulseOff = 4f;   // погашен 4 с: перейти луч (≈ 0.45 м) успевают и человек, и бот (2 быстрых жеста ≈ 3.2 с)
        public static readonly float[] FPulsePhase = { 0f, 1.8f, 3.6f };
        public const float FPenX0 = 42.4f, FPenZ0 = 11.2f, FPenDoor0 = 12.3f, FPenDoor1 = 13.3f;
        public const float FLineW = 38f, FLineE = 42f, ShutterNear = 0.12f, ShutterFar = 0.5f, ShutterH = 0.08f;   // заслонка — плита 0.08 за лучом от 0.12 до 0.5: выше 0.05 — хват за неё как за ступень, тяга доводит тело дальше (pullMin 0.05), луч позади целиком

        // G — страж (2026-11-28): идёт на север. Страж (человек 1.8) ходит дозором между постами A и B посреди комнаты.
        // Развилка: низкий тоннель (крыша 0.45 — стражу не пролезть, в тоннеле не видно) с двумя открытыми просветами и плитой,
        // которая роняет клетку на пост A (страж стоит в ней 40 с); или обход у восточной стены под навесами, между навесами — бегом.
        // Поймал — несёт в клетку у юго-западного угла (выход снизу, 0.35). Тупик — ниша с монетой у поста A, под носом у стража.
        public const float XG0 = 44f, XG1 = 52f, TunX = 46.2f, TunHalf = 0.6f, TunWall = 0.1f, TunH = 0.9f, TunRoof = 0.06f;   // крыша 0.9 (стражу 1.8 не пролезть): на 0.45 рука при переносе кисти упиралась в край крыши, на 0.65 — локоть в крышу (5 см за жест)
        public static readonly (float z0, float z1)[] TunSegs = { (1.4f, 5.0f), (6.2f, 9.4f), (10.4f, 12.35f) };   // T1, T2, T3 (T3 поворачивает на восток)
        public const float TunEz = 12.7f, TunEx1 = 51.0f;                       // T4 — вдоль севера к двери
        public const float PlateZ0 = 2.6f, PlateZ1 = 3.2f;
        public static readonly Vector3 PostA = new Vector3(47.6f, 0f, 9.5f), PostB = new Vector3(47.8f, 0f, 5.6f);   // B не ближе 5 м ко входу в тоннель: иначе ловил у самого входа
        public const float TrapSize = 1.4f, TrapHang = 2.0f;
        public const float CageX0 = 44.2f, CageX1 = 45.0f, CageZ0 = 2.0f, CageZ1 = 2.9f, CageH = 1.0f, CageGap = 0.35f;
        public const float NavX = 51.15f, NavHalf = 0.75f;                       // навесы обхода у восточной стены
        public static readonly (float z0, float z1)[] NavSegs = { (1.5f, 4.9f), (5.7f, 8.3f), (9.1f, 11.8f) };   // просветы 0.8: перебежать, пока страж на дальнем посту
        public const float NookX0 = 49.3f, NookX1 = 50.0f, NookZ0 = 10.7f, NookZ1 = 11.5f;

        // H — интерактивные (2026-11-28; ветра нет — автор): идёт на юг. Ледяной спуск 7° во всю ширину с камнями (уворачиваться,
        // рукой тормозить и рулить) → чаша внизу (−0.9). Развилка: запад — два батута подряд, уступы по 0.45 (рукой не залезть —
        // только подбросит; промахнулся — падаешь на уступ ниже); восток — склон 45° с камнями (дольше, надёжно).
        // Тупик — третий батут в чаше: бросает на полку у восточной стены с монетой.
        public const float XH0 = 52f, XH1 = 60f, HBasin = -0.9f, HStep = 0.45f;
        public const float HIceZ0 = 5.6f, HIceZ1 = 12.0f;   // верх (z > 12) — без льда: по нему переходят к своей дорожке
        public static float HIceY(float z) => HBasin + (Mathf.Clamp(z, HIceZ0, HIceZ1) - HIceZ0) * (-HBasin / (HIceZ1 - HIceZ0));
        // камни — между двумя дорожками вниз (x 54.3 к батутам, x 57.3 к склону) и по краям: дорожки прямые, по льду наискосок не уйти
        public static readonly Vector2[] HRocks = { new Vector2(53.0f, 11.0f), new Vector2(55.8f, 11.2f), new Vector2(55.8f, 9.0f), new Vector2(53.0f, 8.0f),
                                                   new Vector2(55.8f, 6.8f), new Vector2(58.7f, 9.6f), new Vector2(58.7f, 7.2f) };
        public const float HLaneW = 54.3f, HLaneE = 57.3f;
        public const float HLedgeX0 = XH0 + 0.1f, HLedgeX1 = 55.2f, HL1Z0 = 3.4f, HL1Z1 = 4.6f, HExitZ = 3.4f;   // батут — в 0.5+ от стенки уступа: иначе тело на взлёте било передом в стенку
        public const float HPadX = 53.65f;
        public static readonly float[] HPadZ = { 5.25f, 4.1f };                     // батуты к выходу: в чаше, на уступе
        public static readonly Vector3 HPadSide = new Vector3(56.0f, HBasin, 5.3f);  // батут к полке-тупику (бросает на юг)
        public const float HShelfX0 = 55.6f, HShelfX1 = 56.4f, HShelfZ0 = 4.3f, HShelfZ1 = 4.95f;
        public const float HStoneX0 = 56.4f, HStoneX1 = 58.6f;                      // склон 45° с камнями: от чаши к выходу
        public static float HStoneZ0 => HExitZ - HBasin;                            // 45°: длина по z = подъём

        // I — рычаг и дверь (2026-11-28): идёт на север. Поперёк стенка 0.8 с решёткой посередине. Развилка: рычаг A рядом с решёткой,
        // рычаг B далеко у восточной стены. Любой открывает решётку. Тупик — карман у рычага B с монетой.
        public const float XI0 = 68f - 8f, XI1 = 68f, IWallZ = 8.0f, IGateX0 = 63.4f, IGateX1 = 64.6f;
        public const float IDaisH = 0f;   // помост убран: с него кисть не попадала на ручку
        public static readonly Vector3 ILeverA = new Vector3(61.0f, IDaisH, 7.0f), ILeverB = new Vector3(66.9f, 0f, 3.0f);
        public const float IPocketX0 = 66.2f, IPocketZ0 = 5.2f, IPocketZ1 = 7.0f;
        // J — финиш: плита посреди комнаты
        public static readonly Vector3 JFinish = new Vector3(72f, 0f, 6.0f);

        static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);

        static readonly Vector3[] RouteB0 = { P(7.0f, 0f, 12.6f), P(10.8f, 0f, 11.6f), P(10.8f, 0f, 9.4f), P(5.2f, 0f, 9.4f), P(5.1f, 0f, 7.4f), P(5.1f, 0f, 5.4f) };
        static readonly Vector3[] RouteE0 = { P(30.0f, 0f, 1.4f), P(ELineX, 0f, 2.8f) };
        static readonly Vector3[] RouteD0 = { P(21.6f, 0f, 12.4f), P(DLineW, 0f, 11.2f), P(DLineW, 0f, 10.6f) };
        static Vector3[] Cat(Vector3[] a, int n, params Vector3[] b)
        { var r = new Vector3[n + b.Length]; System.Array.Copy(a, r, n); b.CopyTo(r, n); return r; }

        public static readonly Zone[] Zones =
        {
            new Zone { name = "Старт", start = P(-2f, 0f, 0f), route = new Vector3[0] },
            new Zone { name = "1 Сложная поверхность", start = P(-2f, 0f, 0.6f), yaw = 0f,
                       route = new[] { P(-1.5f, 0f, 1.6f), P(0.3f, 0f, 2.6f), P(0.3f, 0f, 4.3f), P(-3f, 0f, 5.4f), P(-3f, 0f, 7.1f), P(-2.5f, 0.15f, 7.95f),
                                       P(-2.5f, 0.4f, 8.9f), P(-2.5f, 0.2f, 10.15f), P(-2.2f, 0f, 11f), P(-2.2f, -0.3f, 12.6f), P(0.5f, 0f, 12.6f), P(3.4f, 0f, 12.7f) },
                       altNames = new[] { "правый рукав (ступень 0.4)", "тупичок у старта" },
                       alts = new[] {
                           new[] { P(-1.5f, 0f, 1.6f), P(0.3f, 0f, 2.6f), P(0.3f, 0f, 4.3f), P(1.3f, 0f, 5.6f), P(2.5f, 0f, 6.3f), P(2.5f, 0f, 7.8f),
                                   P(2.5f, 0.4f, 8.9f), P(2.5f, 0.2f, 10.15f), P(2.5f, 0f, 11.5f), P(3.4f, 0f, 12.7f) },
                           new[] { P(-1.5f, 0f, 1.6f), P(2.9f, 0f, 1.9f), P(2.9f, 0f, 3.6f), P(2.9f, 0f, 1.9f) } } },   // вход в тупичок — с юга
            new Zone { name = "2 Ловушки", start = P(4.8f, 0f, 12.7f), yaw = 90f,
                       route = Cat(RouteB0, 6, P(4.4f, 0f, 4.9f), P(4.4f, 0f, 3.2f), P(4.4f, 0f, 1.4f), P(7f, 0f, 0.6f), P(10f, 0f, 0.4f), P(11.6f, 0f, 0.4f)),
                       altNames = new[] { "широкая тропа у восточной стены", "тупиковый коридор" },
                       alts = new[] {
                           Cat(RouteB0, 6, P(8f, 0f, 5.4f), P(11.2f, 0f, 5.2f), P(11.2f, 0f, 3.2f), P(11.2f, 0f, 1.2f), P(11.6f, 0f, 0.4f)),
                           Cat(RouteB0, 5, P(11f, 0f, 7.4f), P(5.1f, 0f, 7.4f)) },
                       side = new[] { P(8.5f, 0f, 7.4f) },
                       exits = new[] { new[] { P((ExitBx0 + ExitBx1) * 0.5f, -PitBDepth, 4.25f), P((ExitBx0 + ExitBx1) * 0.5f, 0f, 1.4f) } } },
            new Zone { name = "3 Платформы", start = P(12.6f, 0f, 0.4f), yaw = 90f,
                       route = new[] { P(13.4f, 0f, 1.2f), P(LineW, 0f, 2.5f), P(LineW, 0f, 5.9f), P(LineW, 0f, 8.4f), P(LineW, 0f, 10.7f), P(LineW, 0f, 11.8f),
                                       P(17f, 0f, 12.6f), P(19.6f, 0f, 12.7f) },
                       altNames = new[] { "длинный челнок (восток)" },
                       alts = new[] { new[] { P(13.4f, 0f, 1.2f), P(LineE, 0f, 2.5f), P(LineE, 0f, 10.7f), P(LineE, 0f, 11.8f), P(19.6f, 0f, 12.7f) } },
                       side = new[] { P(LineW, 0f, CarouselZ), P((DeadIsleX0 + DeadIsleX1) * 0.5f, 0f, (DeadIsleZ0 + DeadIsleZ1) * 0.5f) },
                       exits = new[] {   // вдоль стен, мимо опор островков — к лесенкам в южных углах
                           new[] { P(XBC + 0.6f, -MoatDepth, 9.7f), P(XBC + 0.6f, -MoatDepth, 7.2f), P(XBC + 0.6f, -MoatDepth, 4.75f), P(XBC + 0.6f, 0f, 2.3f) },
                           new[] { P(XC1 - 0.5f, -MoatDepth, 9.7f), P(XC1 - 0.5f, -MoatDepth, 7.2f), P(XC1 - 0.5f, -MoatDepth, 4.75f), P(XC1 - 0.5f, 0f, 2.3f) } } },
            new Zone { name = "4 Ломкий мост", start = P(20.8f, 0f, 12.7f), yaw = 90f,
                       route = Cat(RouteD0, 3, P(DLineW, 0f, 8.45f),                             // по мосту — без точек на досках: бот держит линию, а не рулит к центру доски
                                   P(DLineW, 0f, DIsle1Z0 - Gap - DSyncL * 0.5f),                 // челнок 1 у островка
                                   P(DLineW, 0f, DIsle2Z1 + Gap + DSyncL * 0.5f),                 // челнок 2 у островка 2 (перебраться — где встретились)
                                   P(DLineW, 0f, 4.2f), P(DLineW, 0f, 1.8f), P(24.5f, 0f, 0.6f), P(XD1 - 0.4f, 0f, 0.4f)),
                       side = new[] { P(DLineW, 0f, 9.4f), P(DLineW, 0f, 3.35f), P(DLineE, 0f, 8.7f), P(DLineE, 0f, 4.2f) },   // монеты на досках
                       altNames = new[] { "длинный мост (восток)", "тупик у среднего островка" },
                       alts = new[] {
                           new[] { P(21.6f, 0f, 12.4f), P(DLineE, 0f, 11.2f), P(DLineE, 0f, 10.6f), P(DLineE, 0f, 6.5f),
                                   P(DLineE, 0f, 1.8f), P(XD1 - 0.4f, 0f, 0.4f) },
                           new[] { P(21.6f, 0f, 12.4f), P(DLineE, 0f, 11.2f), P(DLineE, 0f, 10.6f), P(DLineE, 0f, 6.5f),
                                   P((DDeadX0 + DDeadX1) * 0.5f, 0f, 6.5f), P(DLineE + 0.2f, 0f, 6.5f) } },
                       exits = new[] {   // по дну к средней лесенке (между мостами, вдали от стен: у стены тело не развернуть); из-под мостов — вбок на неё
                           new[] { P(DStairMid, -PitDDepth, 3.3f), P(DStairMid, -PitDDepth, 6.5f), P(DStairMid, -PitDDepth, 7.9f), P(DStairMid, 0f, 10.8f) },
                           new[] { P(DLineW + 0.4f, -PitDDepth, 8.0f), P(DStairMid, -PitDDepth, 7.9f), P(DStairMid, 0f, 10.8f) },   // из-под W1: на юг под островок 1 (плита на столбе), потом на лесенку в лоб
                           new[] { P(DLineE - 0.4f, -PitDDepth, 8.0f), P(DStairMid, -PitDDepth, 7.9f), P(DStairMid, 0f, 10.8f) } } },
            new Zone { name = "5 Стрелы", start = P(28.8f, 0f, 0.4f), yaw = 90f,
                       route = Cat(RouteE0, 2, P(ELineX, EHumpH, EHumps[0]), P(ELineX, 0f, 7.0f), P(ELineX, EHumpH, EHumps[1]), P(ELineX, 0f, 12.2f), P(XE1 - 0.5f, 0f, 12.7f)),
                       altNames = new[] { "траншея у западной стены", "тупик: мыс над ямой" },
                       alts = new[] {
                           new[] { P(28.6f, 0f, 1.6f), P(28.6f, -ETrenchDepth, 3.0f), P(28.6f, -ETrenchDepth, 7.0f), P(28.6f, -ETrenchDepth, 11.0f), P(28.6f, 0f, 12.2f), P(XE1 - 0.5f, 0f, 12.7f) },
                           Cat(RouteE0, 2, P(ELineX, EHumpH, EHumps[0]), P(31.4f, 0f, 7.0f), P(ECapeX1 - 0.35f, 0f, 7.0f), P(31.6f, 0f, 7.0f)) },
                       exits = new[] {   // по дну ямы на юг — к лесенке во всю ширину
                           new[] { P(34.1f, -EPitDepth, 11.0f), P(34.1f, -EPitDepth, 6.0f), P(34.1f, -EPitDepth, 4.4f), P(34.1f, 0f, 1.8f) } } },
            new Zone { name = "6 Лазеры", start = P(36.8f, 0f, 12.7f), yaw = 90f,
                       route = new[] { P(37.6f, 0f, 12.0f), P(FLineW, 0f, 10.6f), P(FLineW, 0f, 7.7f), P(FLineW, 0f, 5.2f), P(FLineW, 0f, 2.6f), P(FLineW, 0f, 1.6f),
                                       P(41.5f, 0f, 0.6f), P(XF1 - 0.4f, 0f, 0.4f) },
                       altNames = new[] { "мигающие лучи (восток)", "тупик: загон с монетой" },
                       alts = new[] {
                           new[] { P(37.6f, 0f, 12.0f), P(FLineE, 0f, 10.8f), P(FLineE, 0f, 7.7f), P(FLineE, 0f, 5.2f), P(FLineE, 0f, 2.6f), P(FLineE, 0f, 1.4f), P(XF1 - 0.4f, 0f, 0.4f) },
                           new[] { P(37.6f, 0f, 12.0f), P(41.6f, 0f, 12.8f), P(43.65f, 0f, 12.8f), P(41.4f, 0f, 12.8f) } } },
            new Zone { name = "7 Страж", start = P(44.8f, 0f, 0.4f), yaw = 90f,
                       route = new[] { P(TunX, 0f, 0.9f), P(TunX, 0f, 2.2f), P(TunX, 0f, 6.9f), P(TunX, 0f, 10.9f),   // точки — внутри укрытий; у просветов бот ждёт сам
                                       P(TunX, 0f, TunEz), P(49f, 0f, TunEz), P(XG1 - 0.4f, 0f, TunEz) },
                       altNames = new[] { "обход под навесами (восток)", "тупик: ниша у поста" },
                       alts = new[] {
                           new[] { P(47f, 0f, 0.6f), P(NavX, 0f, 1.1f), P(NavX, 0f, 4.6f), P(NavX, 0f, 6.0f), P(NavX, 0f, 8.0f), P(NavX, 0f, 9.4f), P(NavX, 0f, 11.9f), P(XG1 - 0.4f, 0f, TunEz) },
                           new[] { P(TunX, 0f, 0.9f), P(TunX, 0f, 2.2f), P(TunX, 0f, 4.6f), P(TunX, 0f, 6.6f), P(TunX, 0f, 9.0f), P(46.4f, 0f, 10.5f),
                                   P((NookX0 + NookX1) * 0.5f, 0f, 10.45f), P((NookX0 + NookX1) * 0.5f, 0f, 11.1f), P((NookX0 + NookX1) * 0.5f, 0f, 10.4f), P(46.4f, 0f, 10.5f) } },
                       cageOut = new[] { P((CageX0 + CageX1) * 0.5f, 0f, CageZ0 + 0.2f), P((CageX0 + CageX1) * 0.5f, 0f, 1.0f), P((CageX0 + CageX1) * 0.5f, 0f, 0.6f), P(TunX, 0f, 0.6f) } },
            new Zone { name = "8 Лёд и батуты", start = P(52.8f, 0f, 12.7f), yaw = 90f,
                       route = new[] { P(HLaneW, 0f, 12.6f), P(HLaneW, HIceY(6.2f), 6.2f),   // прямо вниз по дорожке между камнями
                                       P(HPadX, HBasin, HPadZ[0]), P(HPadX, HBasin + HStep, HPadZ[1]), P(HPadX, 0f, 2.8f),
                                       P(56f, 0f, 1.0f), P(XH1 - 0.4f, 0f, 0.4f) },
                       altNames = new[] { "склон с камнями (восток)", "тупик: батут к полке" },
                       alts = new[] {
                           new[] { P(HLaneW, 0f, 12.6f), P(HLaneE, 0f, 12.6f), P(HLaneE, HIceY(6.2f), 6.2f), P(HLaneE, HBasin, 4.8f),
                                   P(HLaneE, 0f, 3.0f), P(XH1 - 0.4f, 0f, 0.4f) },
                           new[] { P(HLaneW, 0f, 12.6f), P(HLaneE, 0f, 12.6f), P(HLaneE, HIceY(6.2f), 6.2f), P(HPadSide.x + 0.4f, HBasin, 5.9f), P(HPadSide.x, HBasin, HPadSide.z),
                                   P(HPadSide.x, HBasin + HStep, 4.6f), P(57.0f, HBasin, 4.7f) } } },
            new Zone { name = "9 Рычаг и дверь", start = P(60.8f, 0f, 0.4f), yaw = 90f,
                       route = new[] { P(60.4f, 0f, 4.9f), P(60.45f, 0f, 6.6f), P(61.3f, 0f, 6.1f), P(62.5f, 0f, 6.5f), P(63.2f, 0f, 7.3f), P(64.0f, 0f, 7.5f), P(64.0f, 0f, 9.0f), P(64.0f, 0f, 12.4f), P(XI1 - 0.4f, 0f, 12.7f) },   // после рычага — в обход упавшей рукояти, севернее   // к рычагу A сбоку: потянул — и дальше вперёд, а не задом
                       altNames = new[] { "рычаг B (дальний, на полу)", "тупик: карман у рычага B" },
                       alts = new[] {
                           new[] { P(63.5f, 0f, 2.0f), P(ILeverB.x - 0.55f, 0f, ILeverB.z), P(ILeverB.x - 0.8f, 0f, ILeverB.z + 0.9f), P(64.0f, 0f, 7.5f), P(64.0f, 0f, 9.0f), P(64.0f, 0f, 12.4f), P(XI1 - 0.4f, 0f, 12.7f) },
                           new[] { P(63.5f, 0f, 2.0f), P(65.6f, 0f, 6.1f), P(67.3f, 0f, 6.1f), P(65.6f, 0f, 6.1f) } } },
            new Zone { name = "10 Финиш", start = P(68.8f, 0f, 12.7f), yaw = 90f,
                       route = new[] { P(70.5f, 0f, 10.0f), JFinish } },
        };

        /// <summary>Надписи-подсказки на полу: точка на опоре, куда смотрит читающий (yaw), текст. Пока неподвижные; потом из них же —
        /// всплывающие подсказки механики обучения.</summary>
        public static readonly (Vector3 at, float yaw, string text)[] Hints =
        {
            // A
            (P(-2f, 0f, 1.05f),   0f, "Веди мышь —\nкисть идёт за курсором"),
            (P(-2f, 0f, 1.5f),    0f, "Зажми ЛКМ —\nкисть держится за пол"),
            (P(-2f, 0f, 1.95f),   0f, "ЛКМ + мышь на себя —\nподтянуться к кисти"),
            (P(-2.2f, 0f, 2.55f), 0f, "Камень не перелезть —\nобползи справа:\nмышь вбок, пока тянешь"),
            (P(2.9f, 0f, 2.0f),   0f, "Тупички прячут монеты"),
            (P(-0.5f, 0f, 5.45f), 0f, "Развилка:\nслева ступеньки,\nсправа ступень повыше"),
            (P(-2.5f, 0.4f, 9.2f),0f, "Под горку легко"),
            (P(-2.2f, 0f, 10.85f),0f, "Яма мелкая —\nвылезешь, как на ступень"),
            (P(2.6f, 0f, 12.1f), 90f, "Дальше — в дверь"),
            // B
            (P(6.4f, 0f, 12.1f), 90f, "Стены — обползай змейкой"),
            (P(6.0f, 0f, 9.0f), 270f, "Обходи стену слева"),
            (P(5.2f, 0f, 7.9f), 180f, "Налево — тупик,\nзато с монетами"),
            (P(5.3f, 0f, 5.05f),180f, "Узкая тропа — прямо.\nШирокая — налево, в конце"),
            (P(7.7f, -0.8f, 4.35f),180f, "Выход из ямы — склон"),
            // C
            (P(12.9f, 0f, 1.8f), 90f, "Развилка: слева быстрее,\nсправа надёжнее"),
            (P(LineW, 0f, 2.15f), 0f, "Платформа ждёт у берега —\nзаползай"),
            (P(LineE, 0f, 2.15f), 0f, "Длинная — медленно,\nзато надёжно"),
            (P(LineW, 0f, 6.15f), 0f, "Карусель крутится —\nползи поперёк"),
            (P(LineW, 0f, 8.75f), 0f, "Эта ходит поперёк —\nлови момент"),
            // D
            (P(21.9f, 0f, 11.75f), 180f, "Доски трещат под телом —\nне стой, ползи"),
            (P(24.0f, 0f, 11.2f), 180f, "Развилка: справа — платформы в такт,\nслева — длинный мост, доски крепче"),
            (P(DLineW, 0f, 8.75f), 180f, "Платформы ходят в такт —\nвстречаются посередине"),
            (P(DLineE, 0f, 6.95f), 180f, "Налево — тупик с монетой"),
            (P(DStairMid, -PitDDepth, 8.6f), 0f, "Выход — лесенка"),
            // E
            (P(29.6f, 0f, 1.9f), 0f, "Мишени стреляют по такту —\nзагорелась: сейчас полетит"),
            (P(31.6f, 0f, 2.25f), 0f, "Перебегай полосу\nсразу за стрелой"),
            (P(28.6f, 0f, 2.0f), 0f, "Траншея: стрелы\nлетят поверху"),
            (P(ELineX, 0.06f, 6.3f), 0f, "За горбом стрела не достанет"),
            (P(31.9f, 0.06f, 7.75f), 90f, "Мыс — монета,\nно стрела сбросит"),
            (P(34.1f, -EPitDepth, 4.7f), 180f, "Выход — лесенка"),
            (P(ELineX, 0.06f, 3.15f), 0f, "Держись рукой —\nне собьёт"),
            // F
            (P(38.4f, 0f, 11.4f), 180f, "Луч отбрасывает назад.\nДержись за плиту за лучом —\nон гаснет, пока держишь"),
            (P(39.0f, 0f, 12.2f), 90f, "Развилка: справа лучи всегда,\nслева — мигают"),
            (P(FLineE, 0f, 10.2f), 180f, "Мигнул — сейчас загорится"),
            (P(41.4f, 0f, 13.5f), 90f, "Загон: монета за двумя лучами"),
            // G
            (P(45.2f, 0f, 0.9f), 90f, "Страж большой —\nв низкий тоннель не пролезет"),
            (P(47.4f, 0f, 1.0f), 0f, "Плита в тоннеле роняет клетку\nна дальний пост стража"),
            (P(NavX - 0.2f, 0f, 0.9f), 0f, "Обход: навесы прячут,\nмежду ними — бегом"),
            (P((CageX0 + CageX1) * 0.5f, 0f, 1.6f), 0f, "Поймал — несёт в клетку.\nВыход снизу"),
            (P(47.2f, 0f, 11.0f), 90f, "Монета — у стража под носом"),
            // H
            (P(53.6f, 0f, 13.3f), 180f, "Лёд: тело скользит, рука держит —\nею тормози и рули"),
            (P(55.2f, HBasin, 5.3f), 180f, "Батут: встань и отпусти руку —\nподбросит на уступ"),
            (P(57.4f, HBasin, 5.5f), 180f, "Склон с камнями —\nдольше, но надёжно"),
            (P(HPadSide.x, HBasin, 5.85f), 180f, "Батут к полке с монетой"),
            // I
            (P(61.0f, 0f, 4.4f), 0f, "Рычаг: возьмись за верх\nи тяни на себя"),
            (P(63.6f, 0f, 1.9f), 0f, "Развилка: рычаг рядом\nили дальний у стены"),
            (P(64.0f, 0f, 7.3f), 0f, "Решётку открывает рычаг"),
            (P(65.2f, 0f, 6.1f), 90f, "Карман с монетой"),
            // J
            (P(70.4f, 0f, 11.2f), 180f, "Финиш — на плиту"),
        };

        /// <summary>Высота рельефа комнаты A над полом в точке (x, z): бугры до ReliefMax, к краям поля сходит в ноль.</summary>
        public static float Relief(float x, float z)
        {
            float u = Mathf.InverseLerp(ReliefX0, ReliefX1, x), w = Mathf.InverseLerp(ReliefZ0, ReliefZ1, z);
            float edge = Mathf.Clamp01(Mathf.Min(Mathf.Min(u, 1f - u) * 8f, Mathf.Min(w, 1f - w) * 5f));
            float h = 0.5f + 0.25f * (Mathf.Sin(x * 3.1f + 0.7f) + Mathf.Cos(z * 4.3f)) + 0.15f * Mathf.Sin((x - z) * 6.7f);
            return Mathf.Clamp01(h) * ReliefMax * edge;
        }
    }
}
