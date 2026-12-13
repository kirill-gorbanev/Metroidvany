# Гора 01 — карта звуков (кусок 1: только список и источники)

Состояние на 12.12.2026. Ничего не скачано, редактор не трогался. Звука в сцене сейчас **нет вообще**: ни `AudioSource`/`AudioClip`/`AudioMixer` в `Scripts`, ни `AudioListener` в `Mountain01.unity`, ни одного аудиофайла в `Assets` (не проверен только префаб героя на `AudioListener` — проверю в куске 2).

## 0. Как звук подключается (контроллер `Arm2` не меняется)

- Звук — отдельный слой снаружи: один `MountainSound` (менеджер: пул источников, лимит голосов, микшер) + маленькие читающие компоненты на тех же объектах. Состояние героя читается из `Arm2State`/публичных свойств; фронт события (`gripped` false→true) ловится сравнением с прошлым кадром, как уже делает `Arm2Arm.cs:547`.
- Ударов и громкости контакта `Arm2` не хранит (`Collision.impulse/relativeVelocity` берутся в `Take()` и выбрасываются). Не правя `Arm2`, ставлю **свой** слушатель `OnCollisionEnter/Stay` на те же коллайдеры (кисть, корпус, части альпиниста) — Unity шлёт событие всем компонентам объекта.
- Материала поверхности в коде нет: ни тегов, ни слоёв, ни PhysicsMaterial под поверхности (есть только «Arm2 тело» и «Arm2 рука»). Решение: маленький `SurfaceTag` (snow / rock / wood / metal / rope / body) на перила, доски, поручни, кабину подъёмника, альпиниста; для террейна — запас по уклону нормали (`SnowFlatSteep 24°` из `MountainBuilder`) или по alphamap в точке контакта. Это правка сцены/билдера, не контроллера.
- Всё без аллокаций за кадр: массивы `AudioSource` создаются при старте, `PlayOneShot` только с заранее загруженными клипами, никаких `new`/LINQ/строк в `Update`. Лимит: ~24 одиночных голоса + ~8 постоянных петель, самый тихий вытесняется.

## а) Микрозвуки: события → откуда читать → от чего зависят громкость/тон

Условные обозначения: V — громкость, P — высота тона. Номера строк — по состоянию кода на 12.12.

### Рука и корпус героя

| Событие | Откуда читать | V / P |
|---|---|---|
| Сервопривод плеча и кисти (петля) | скорость суставов руки: `Arm2Arm` (`st.pullLength`, `Climbing`, `Pushing`, `Unsupported`, `st.liftForce`), скорость кисти `Arm2Grip` (`handSpeed`, приватное — свой расчёт от `HandPos`) | V и P растут со скоростью сустава; при остановке плавный спад (не обрыв). Два источника: плечо (низкий), кисть (высокий) |
| Хват (фронт `st.gripped` false→true) | `Arm2Arm.cs:547`; `st.gripOnHold`, `st.gripWall`, `st.heldItem`; материал — `SurfaceTag` на `st.targetHold` / `gripCollider` | клип по материалу (камень, дерево, металл, снег, тело); V от скорости кисти в момент хвата; P ± случайно 5 % |
| Отпускание (фронт true→false) | `Arm2Grip.Release()` (:424), `ReleaseItem()` (:183) | тише хвата; V от `st.pullVec` |
| Скольжение кисти | `Arm2Grip.Slipping` (:51), `slipSpeed` | петля трения по материалу; V от скорости скольжения |
| Срыв / перетяг | `Arm2Grip.Overstretched` (static, :76), стык: хват false, а не `Release` (обрыв сустава, `breakForce` :56; `OnJointBreak` в `Arm2` нет — ловить по состоянию) | короткий щелчок + скрип нагрузки; V от `over` |
| Повис на руке | `st.hanging`, `st.liftForce` | тихий скрип нагрузки (дерево/металл/ткань), V от `liftForce` |
| Волочение корпуса по поверхности | `Arm2Body.Rb.linearVelocity` (тангенциальная часть), контакт `Arm2BodyContact.bodies[]/normals[]`, `friction`, поверхность — `SurfaceTag`/террейн | петля по материалу (снег / камень / доски); V от скорости × нагрузки (нормальная сила ≈ `impulse/dt`), P от скорости |
| Удар корпуса | свой `OnCollisionEnter`: `relativeVelocity` / `impulse` | V от силы удара (лог. кривая); тембр: металл корпуса + материал поверхности |
| Контакт кисти с поверхностью | `Arm2HandContact.Take` (:26), `other`, `separation`; свой слушатель для `impulse` | тихое касание; V от `relativeVelocity` |
| Снег о корпус | `MountainAtmosphere.Wind` + скорость корпуса | еле слышный шорох, V от относительного ветра |
| Большое падение и поломка | `PfRobotBreak` (:23–30): `Breaks`, `LastImpactSpeed` (порог 5.5), через 1.2 с возврат к сейву | тяжёлый удар + электрический треск + затухание серво; V от `LastImpactSpeed` |

### Тропа, камни, ветер

| Событие | Откуда | V / P |
|---|---|---|
| Скрип досок и перил | `PfBreakPlank`: состояния Creak (:58) / Drop (:59–66) / Rise (:68); для обычных досок и перил — нагрузка: контакт кисти/корпуса + `st.liftForce` | V от нагрузки; P ниже при большей; Creak ломающейся доски — нарастание за 3 с, потом хруст |
| Осыпь камешков | контакт корпуса/кисти на склоне круче `SnowFlatSteep` + скорость; единичные камни — события падения без отдельного кода (случайные редкие вспышки по ветру) | V от скорости скольжения; редко |
| Ветер (постоянный слой) | `MountainAtmosphere.Wind` (:52, м/с), `Gust` (:54), `wind.Level`; направление `windFrom` (:33) | V от `Wind.magnitude`; P/фильтр от `Gust`; панорама от направления относительно камеры |
| Порыв | рост `Gust` | короткая свистящая вставка; ритм по `Gust` |
| Высота | `hero.position.y` (нижняя/верхняя точка из сцены) | ветер громче и тоньше с высотой; низ — тише, глуше |

### Крюк и альпинист

| Событие | Откуда | V / P |
|---|---|---|
| Выстрел крюка (F) | `PfClimber.Hook()` (:211), `InRange` | щелчок металла + свист троса; без баннера |
| Натяжение | `PfClimber.PullLimit/PullAngle`, `PeakForce` (:73), `ConfigurableJoint.currentForce` (читать в FixedUpdate) | скрип/гул натяжения; V от `PeakForce/breakForce(3500)`, P растёт с нагрузкой |
| Посадка тела | `PfClimber.Seated` (:40, :283) | глухой хлопок ткани и тела |
| Срыв крюка | `JointBroke(force)` (:246): `LastBreakForce`, `Breaks` | резкий щелчок; V от силы |
| Снятие | `Unhook` (:235) | тихо, ткань |
| Ткань и удары частей тела | `PfClimber.Bodies[]` (11 `Rigidbody`) — свой `OnCollisionEnter` на частях; скорость каждой части | шорох ткани от скорости (петля, тихо); удары от силы |
| Дыхание / стон пока жив | `PfClimber.Alive` (:46), `Hooked`, `Seated`, `LastImpactSpeed`; отдельного события «стон» в коде нет → стоны по состоянию: ровное дыхание на спине, чаще при рывках/ударах; на частичный удар (>2 м/с) — стон | V тихо, P ± 4 %; не чаще раза в ~6 с |
| Смерть альпиниста | `Alive` true→false (`WatchImpact` :57–66, порог 5.5) | один долгий выдох/удар; дыхание обрывается; ближний музыкальный слой уходит |

### Механизмы

| Событие | Откуда | V / P |
|---|---|---|
| Рычаг (подъёмника, калитки) | `PfLever.Opened`, `Angle` (:21–22, :39–61), `PfLift.Switch()` (:44, :114) | клик + скрип; V/P от скорости изменения `Angle` |
| Радиосигнал (E/Q) | `PfLift.Radio()` (:77–84) | короткий сквельч + тоны; без текста |
| Подъёмник — ход (петля) | `PfLift.Velocity` (:29), `S`, `Dir` | гул мотора + лёгкий лязг цепи; V/P от `|Velocity|` (до 0.66) |
| Подъёмник — упор | `S` достигло 0/1, `Velocity→0` (:124) | глухой стук + затухание гула |
| Фуникулёр и трос | `PfMover.Velocity/Moving/DwellLeft` (:33–45, :111) | ход: гул + ритмичный стук по тросу (от скорости); отправление: скрип + щелчок; прибытие: стук |
| Движущиеся площадки | `PfMover` (то же), `Rot()` (:102) у поворотной | тихий мотор + стук стыка |
| Калитка | `PfClimberGate.IsOpen/Angle` (:21–22, :47–53) | скрип петель от скорости `Angle`; щелчок щеколды при полном открытии |
| Флажок-сейв | `PfCheckpoint` (:25) → `PfRun.SetCheckpoint` (:57), `Show(isLast)` (:32); ветер для флага: `Wind` | на ветру — петля ткани, V от `Wind`; сохранение — мягкий колокольчик (без геймерского «дзынь») |
| Возврат к сейву | `PfRun.ReturnToCheckpoint()` (:66) | короткий провал звука + возврат ветра (вдох) |
| Медпункт и деньги | `PfBodyShop.Accept` (:49–58, `Money`), `Delivered`, `PfDemoEnd` (:35–43) | тёплый тихий стук/звон монет; V от `price.amount` |
| Финальный экран | `PfDemoEnd.Ended` (:43), `PfFinish.Done` | ветер сходит на нет, остаётся одна нота подложки |
| Пауза | `PfPause` | фильтр низких частот на всё, кроме интерфейса |

Звуки лаборатории (`PfLaser`, `PfArrowLauncher`, `PfGuard`, лёд, плиты, батуты) в «Горе 01» не используются — в карту не входят.

## б) Музыка по планам

Четыре вертикальных слоя (стемы одной тональности/темпа — цель: зацикленные 60–150 с, смешиваются громкостью, не переключаются):

| Слой | Роль | Чем управляется | Громкость |
|---|---|---|---|
| Дальний | постоянная подложка высоты и холода (дрон, шум пространства) | высота героя `y` (ниже — тише и темнее, выше — шире) | всегда идёт, 0.35→0.7 по `y` |
| Средний | движение и подъём (редкие тихие ноты, пульс) | сглаженная скорость руки/корпуса + набор высоты за последние ~20 с | 0→0.8; затухает через ~15 с неподвижности |
| Ближний | напряжение (низкие струны/пульс) | «опасность» = сумма: хват слабый/скольжение, висишь над пустотой (нет опоры снизу ≥ 3 м), несёшь тело, натяжение крюка (`PeakForce`), скорость падения | 0→1, быстрый рост (~2 с), медленный спад (~10 с) |
| Тишина | приём, а не слой | по триггерам: сразу после срыва/смерти, после доставки тела, на финале | все слои −24 дБ за ~1.5 с, на 3–6 с остаётся ветер |

Переходы без стыков: только плавные кривые громкости (экспоненциальное сглаживание, отдельные время роста/спада) на `AudioMixer`-группах `Music/Far`, `Music/Mid`, `Music/Near`; все стемы стартуют синхронно на одном `AudioSettings.dspTime` и не останавливаются; жёсткие события (смерть, возврат) — только дакинг группы, а не старт/стоп клипа. Стингер большого падения — в нужный такт, не поверх.

Микшер: `Master` → `Music` (Far/Mid/Near), `Ambience` (ветер, подложка), `SFX` (Hero, Mechanisms, Climber, UI), общий ползунок громкости. Дакинг музыки при крупных SFX — сайдчейн на `SFX`.

## в) Источники

Проверка: страницы OpenGameArt (OGA) открыты во встроенном браузере, лицензия, автор и размер файлов прочитаны с самих страниц; файлы скачиваются без входа (проверено запросом размера файла без логина). Freesound — только после входа, исключён. Wikimedia Commons (Public domain) и Kenney (CC0) — запасные, содержимое не проверено. FMA — вход не подтверждён, исключён. **На слух ничего не проверено** — это решение автора после скачивания. CC BY 3.0/4.0 — в `CREDITS.md` с автором, ссылкой, лицензией.

### Микрозвуки: основной список (30 позиций, ≈ 29 МБ)

| № | Для чего | Название (OGA) | Ссылка | Лиц. | Размер |
|---|---|---|---|---|---|
| 1 | ветер, порывы, высота | wind whoosh loop (SketchMan3) | opengameart.org/content/wind-whoosh-loop | CC0 | 0.25 МБ |
| 2 | ветер, фон горы | Ambient Mountain, River, Wind… (Blender Foundation) | opengameart.org/content/ambient-mountain-river-wind-and-forest-and-waterfall | CC BY 3.0 | 3.9 МБ |
| 3 | снег, шорох | Walking on snow sound (IgnasD) | opengameart.org/content/walking-on-snow-sound | CC0 | 0.02 МБ |
| 4 | снег, волочение | 4 dry snow steps (qubodup) | opengameart.org/content/4-dry-snow-steps | CC0 | 0.3 МБ |
| 5 | снег/гравий, волочение | 42 Snow and Gravel Footsteps (Corsica_S) | opengameart.org/content/42-snow-and-gravel-footsteps | CC0 | 3.9 МБ |
| 6 | скольжение кисти и корпуса по камню | Scrapes (AntumDeluge) | opengameart.org/content/scrapes | CC0 | 0.9 МБ |
| 7 | камень/металл скольжение | Rock/Metal Slide (Varkalandar) | opengameart.org/content/rockmetal-slide | CC BY 4.0 (есть и др.) | 0.4 МБ |
| 8 | осыпь | Cave In (StarNinjas) | opengameart.org/content/cave-in | CC0 | 0.03 МБ |
| 9 | скрип дерева, перил | Tree Creaking (AntumDeluge) | opengameart.org/content/tree-creaking | CC0 | 0.3 МБ |
| 10 | дрожь/скрип досок | Wood Wobbling & Rattling (qubodup) | opengameart.org/content/wood-wobbling-rattling | CC0 | 0.14 МБ |
| 11 | хруст/падение доски, хват дерева | 35 wooden cracks/hits/destructions (Independent.nu) | opengameart.org/content/35-wooden-crackshitsdestructions | CC0 | 3.8 МБ |
| 12 | хват, движения, ткань | 12 Player Movement SFX (leohpaz) | opengameart.org/content/12-player-movement-sfx | CC BY 4.0 | 2.0 МБ |
| 13 | взмахи, трос, ткань на ветру (замена) | Swishes Sound Pack (artisticdude) | opengameart.org/content/swishes-sound-pack | CC0 | 0.4 МБ |
| 14 | дыхание альпиниста | Breathing Tired (mikeask) | opengameart.org/content/breathing-tired | CC0 | 0.55 МБ |
| 15 | удар корпуса, тело | Thud Underfoot (spookymodem) | opengameart.org/content/thud-underfoot | CC BY 3.0 | 0.4 МБ |
| 16 | металл: хват, удар, лязг | Metal Impact Sounds (BMacZero) | opengameart.org/content/metal-impact-sounds | CC0 | 0.4 МБ |
| 17 | клацанье, щелчки механизмов | Mechanical Sounds (BMacZero) | opengameart.org/content/mechanical-sounds | CC0 | 0.4 МБ |
| 18 | мотор подъёмника/фуникулёра (петля) | (defect) motor loop (qubodup) | opengameart.org/content/defect-motor-loop | CC0 | 0.5 МБ |
| 19 | гул механизмов (петля) | Generator (loop) (YCbCr) | opengameart.org/content/generator-loop | CC0 | 0.06 МБ |
| 20 | лебёдка, цепь, трос | Chain winch sounds (bart) | opengameart.org/content/chain-winch-sounds | CC0 | 1.4 МБ |
| 21 | рычаг, переключатель | 10 Clicks and Switches (StarNinjas) | opengameart.org/content/10-clicks-and-switches | CC0 | 0.13 МБ |
| 22 | радио, помехи (петля) | Radio Noise 1 (Kresiek The Furry) | opengameart.org/content/radio-noise-1 | CC0 | 1.7 МБ |
| 23 | радио, треск | Static (xhunterko) | opengameart.org/content/static | CC0 | 0.5 МБ |
| 24 | радио, сквельч/отбой | Radio Death Sound (Vinrax) | opengameart.org/content/radio-death-sound | CC0 / CC BY 3.0 | 1.7 МБ |
| 25 | калитка | Iron Door (themightyglider) | opengameart.org/content/iron-door | CC0 | 0.01 МБ |
| 26 | деньги | Gold Coin (Aeva) | opengameart.org/content/gold-coin-6 | CC0 | 0.07 МБ |
| 27 | деньги, прочее | 80 CC0 RPG SFX (rubberduck) | opengameart.org/content/80-cc0-rpg-sfx | CC0 | 1.8 МБ |
| 28 | сейв: колокольчик | Bell dings/chimes (PWL) | opengameart.org/content/bell-dingschimes | CC0 | 1.3 МБ |
| 29 | поломка робота, искры | Electricity Sound Effects (BMacZero) | opengameart.org/content/electricity-sound-effects-0 | CC0 | 0.05 МБ |
| 30 | большое падение, удары | 75 CC0 breaking / falling / hit sfx (rubberduck) | opengameart.org/content/75-cc0-breaking-falling-hit-sfx | CC0 | 1.6 МБ |

Запасные: `wind1` (CC0, Luke.RUSTLTD, 5 длинных WAV, 25.8 МБ — брать 1–2 файла, а не пакет), `41 snow shoe steps` (CC0, 4.3 МБ), `Creaky light wooden door` (CC BY 3.0, 1.2 МБ), `Female Hurt Grunts & Groans` (CC0, только женский голос), `Goblin Breathing` (CC BY 3.0, не человек).

### Музыка: кандидаты (на слух не проверены, по описаниям авторов)

| Слой | Название | Ссылка | Лиц. | Размер | Заметка |
|---|---|---|---|---|---|
| Дальний | Cold Silence (Eponasoft) | opengameart.org/content/cold-silence | CC0 | 4.9 МБ | название и описание под «холод/пустоту» |
| Дальний | Sirens in Darkness (cynicmusic) | opengameart.org/content/sirens-in-darkness | CC0 | 6.7 МБ | «воздушный, таинственный, задумчивый» |
| Дальний | Horror Atmosphere (SubspaceAudio) | opengameart.org/content/horror-atmosphere | CC0 | 13.6 МБ | разреженный, 5:23, бесшовная петля |
| Дальний (запас) | Dark Ambient Drone (Tsorthan Grove) | opengameart.org/content/dark-ambient-drone | CC0 | 66 МБ | очень большой |
| Средний | Overlook Montage (Grapestar) | opengameart.org/content/overlook-montage | CC0 | 3.7 МБ | мелодичный; под «поход вверх» |
| Средний | Lonely Night (Centurion_of_war) | opengameart.org/content/lonely-night | CC0 | 3.5 МБ | «лёгкий, спокойный» |
| Ближний | Perpetual Tension (Zander Noriega) | opengameart.org/content/perpetual-tension | CC BY 3.0 | 31 МБ | «статичное тёмное напряжение» |
| Запас | Soundscape - Find Nothing (Ellary) | opengameart.org/content/soundscape-find-nothing | CC BY 4.0 | 3.4 МБ | эмбиент |

Итого рекомендованный музыкальный набор: 6 треков, ≈ 64 МБ. Общий размер загрузки: 36 позиций, ≈ 93 МБ (SFX 29 + музыка 64).

**Варианты настроения для выбора автора:** А — «пустота и холод»: Cold Silence + Horror Atmosphere (дальний) · Lonely Night (средний) · Perpetual Tension (ближний); Б — «эмбиент с мелодией»: Sirens in Darkness · Overlook Montage · Perpetual Tension; В — «самое тяжёлое»: Dark Ambient Drone (66 МБ) · Lonely Night · Perpetual Tension.

### Что бесплатного годного не нашлось

- Чистый серво (гул/вой привода руки, петля с сдвигом по высоте): нет. Ближайшее: `defect motor loop` (18) — сдвигом тона и фильтром; собственную синтезацию не делаю без слова автора.
- Мужской стон/кряхтение и реплики боли: нет (в CC0/CC BY найдены только женский и монстры).
- Выстрел крюка: нет; сборка из `Swishes` (13) + щелчок металла (16).
- Натяжение троса, гул натянутого стального каната, шкив: нет; замена — `Tree Creaking` (9) и `Chain winch` (20).
- Лязг фуникулёра по стыкам рельс: нет; замена — `Mechanical Sounds` (17).
- Флаг/ткань на ветру: нет; замена — `Swishes` (13), `12 Player Movement SFX` (12).
- Щеколда калитки: нет отдельной; замена — `10 Clicks` (21).
- Скрип именно досок тропы: частично (9, 10, 11).
- Снег о корпус, мягкий удар мешка с телом: частично (15).

Wikimedia Commons (Public domain, автор stephan и др.) можно привлечь для серво/лифта (`Little robot buzzing`, `Hydraulic lift pushing up`) — не включено, ждёт решения автора.

## Что нужно от автора

1. «Да» на скачивание списка из 30 SFX + набора музыки (или какой-то части).
2. Какой вариант настроения музыки ближе: А, Б или В.
3. Что делать с «не найдено»: брать замены (как в таблице), добавить Commons, или искать вручную (в моём списке 4–5 позиций останутся слабыми).

## Следующие куски (после ответа)

2) ветер и подложка от высоты → 3) рука и корпус → 4) механизмы и альпинист → 5) слои музыки и микшер. После каждого — остановка на прослушивание, коммит, `CREDITS.md`.

## Статус (13.12.2026)

Принято автором. Реализовано и прослушано: ветер и подложка от высоты, серво (короткие вставки Robotic Transformations), хват, удары и волочение корпуса, механизмы (подъёмник, радио, площадки, калитка, рычаг), альпинист и забег (крюк, дыхание, смерть, сейв, поломка, медпункт), музыка по планам (вариант А) и ползунки групп. Код: `Assets/Scripts/Sound`, клипы: `Assets/Resources/MountainSound`, исходники: `assets_ext/MountainSound` (вне git), указания авторов: `CREDITS.md`.
Не нашлось и заменено: настоящее серво (теперь Robotic Transformations), мужской стон, выстрел крюка (свист + клик), натяжение троса (скрип дерева), флаг на ветру.
