using System.Collections.Generic;
using UnityEngine;

namespace Fortress.Platformer
{
    /// <summary>ЯЗЫК «Горы 01» (автор 16.12: «настройка локализации — текста у нас мизер, языки можно все»).
    /// Ключ — русская строка, как она написана в коде: PfText.T("пауза"). Нет перевода — английский, нет и его — русский.
    /// Подсказки (PfHints.Row / Msg) и шильдики (PfGauges) переводят сами; составные строки («альпинист 13 м») собираются из переведённых частей.
    /// Выбор — PlayerPrefs; по умолчанию язык системы. Шрифт — системный динамический (иероглифы подставляет ОС).
    /// Новая строка: дописать ряд в Table, столбцы ru|en|zh|es|pt|de|fr|ja.</summary>
    public static class PfText
    {
        public static readonly string[] Codes = { "ru", "en", "zh", "es", "pt", "de", "fr", "ja" };
        public static readonly string[] Names = { "Русский", "English", "中文", "Español", "Português", "Deutsch", "Français", "日本語" };
        const string PrefKey = "Mountain01.Lang";
        static int lang = -1; static Dictionary<string, string[]> table;
        /// <summary>Меняется при смене языка: кэши готовых строк сверяются с ним.</summary>
        public static int Version { get; private set; }

        public static int Lang { get { if (lang < 0) Load(); return lang; } }

        static void Load()
        {
            string code = PlayerPrefs.GetString(PrefKey, "");
            if (code == "")
                switch (Application.systemLanguage)
                {
                    case SystemLanguage.Russian: case SystemLanguage.Ukrainian: case SystemLanguage.Belarusian: code = "ru"; break;
                    case SystemLanguage.Chinese: case SystemLanguage.ChineseSimplified: case SystemLanguage.ChineseTraditional: code = "zh"; break;
                    case SystemLanguage.Spanish: code = "es"; break;
                    case SystemLanguage.Portuguese: code = "pt"; break;
                    case SystemLanguage.German: code = "de"; break;
                    case SystemLanguage.French: code = "fr"; break;
                    case SystemLanguage.Japanese: code = "ja"; break;
                    default: code = "en"; break;
                }
            lang = Mathf.Max(0, System.Array.IndexOf(Codes, code));
        }

        public static void Select(int i)
        {
            lang = Mathf.Clamp(i, 0, Codes.Length - 1); Version++;
            PlayerPrefs.SetString(PrefKey, Codes[lang]); PlayerPrefs.Save();
            Debug.Log("[Настройки] язык: " + Codes[lang]);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { lang = -1; }

        /// <summary>Перевод строки на выбранный язык.</summary>
        public static string T(string ru)
        {
            int l = Lang; if (l == 0 || string.IsNullOrEmpty(ru)) return ru;
            if (table == null) Build();
            if (!table.TryGetValue(ru, out var row)) return ru;
            if (l < row.Length && row[l].Length > 0) return row[l];
            return row.Length > 1 && row[1].Length > 0 ? row[1] : ru;
        }

        /// <summary>Сколько рядов в таблице и сколько из них переведено на язык i (для проверок).</summary>
        public static string Coverage()
        {
            if (table == null) Build(); var sb = new System.Text.StringBuilder("строк " + table.Count + ":");
            for (int i = 1; i < Codes.Length; i++) { int n = 0; foreach (var r in table.Values) if (i < r.Length && r[i].Length > 0) n++; sb.Append(" " + Codes[i] + " " + n); }
            return sb.ToString();
        }

        static void Build()
        {
            table = new Dictionary<string, string[]>();
            foreach (var line in Table.Split('\n'))
            {
                string s = line.TrimEnd('\r'); if (s.Length == 0) continue;
                var row = s.Split('|'); table[row[0]] = row;
            }
        }

        // ru|en|zh|es|pt|de|fr|ja — пробелы на краях значимы (части составных строк)
        const string Table =
@"ДЕНЬГИ|MONEY|金钱|DINERO|DINHEIRO|GELD|ARGENT|お金
ВРЕМЯ|TIME|时间|TIEMPO|TEMPO|ZEIT|TEMPS|タイム
ВЫСОТА|HEIGHT|高度|ALTURA|ALTURA|HÖHE|ALTITUDE|高さ
ПОЛОМКИ|BREAKS|损坏|AVERÍAS|AVARIAS|SCHÄDEN|PANNES|故障
ГРУЗ|CARGO|货物|CARGA|CARGA|LAST|CHARGE|荷物
погиб|dead|已死亡|muerto|morto|tot|mort|死亡
на спине|on back|在背上|a la espalda|nas costas|auf dem Rücken|sur le dos|背中に
 м| m| 米| m| m| m| m| m
м/с|m/s|米/秒|m/s|m/s|m/s|m/s|m/s
пауза|pause|暂停|pausa|pausa|Pause|pause|ポーズ
к отметке|to checkpoint|回到标记|al punto|ao ponto|zum Punkt|au repère|チェックポイントへ
подъёмник|lift|升降机|elevador|elevador|Aufzug|ascenseur|リフト
Esc: пропустить|Esc: skip|Esc：跳过|Esc: saltar|Esc: pular|Esc: überspringen|Échap : passer|Esc：スキップ
приёмная откроется, когда принесёшь альпиниста|the clinic opens when you bring the climber|把登山者带来后诊所才会开门|la clínica se abre cuando traigas al escalador|a clínica abre quando você trouxer o alpinista|die Station öffnet, wenn du den Bergsteiger bringst|le poste ouvre quand tu ramènes l'alpiniste|登山者を連れてくると診療所が開く
альпинист |climber |登山者 |escalador |alpinista |Bergsteiger |alpiniste |登山者
приёмная |clinic |诊所 |clínica |clínica |Station |poste |診療所
на стол — лечение, к витрине — труп|table: treatment, window: body|放到桌上：治疗；放到窗口：遗体|mesa: tratamiento, ventanilla: cuerpo|mesa: tratamento, vitrine: corpo|Tisch: Behandlung, Fenster: Leiche|table : soins, vitrine : corps|台：治療、窓口：遺体
R: вернуться к отметке|R: back to checkpoint|R：回到标记|R: volver al punto|R: voltar ao ponto|R: zurück zum Punkt|R : retour au repère|R：チェックポイントに戻る
R: вернуться к старту|R: back to start|R：回到起点|R: volver al inicio|R: voltar ao início|R: zurück zum Start|R : retour au départ|R：スタートに戻る
код забега |run code |本局代码 |código de la partida |código da partida |Lauf-Code |code de la partie |ランコード
  напиши его в комментарии|  post it in the comments|  请写在评论里|  escríbelo en los comentarios|  escreva nos comentários|  schreib ihn in die Kommentare|  écris-le en commentaire|  コメントに書いてね
Альпинист погиб|The climber died|登山者死了|El escalador ha muerto|O alpinista morreu|Der Bergsteiger ist tot|L'alpiniste est mort|登山者が死亡した
Робот сломан|Robot broken|机器人损坏了|Robot averiado|Robô quebrado|Roboter defekt|Robot en panne|ロボット故障
Сдано +|Delivered +|已交付 +|Entregado +|Entregue +|Abgegeben +|Livré +|納品 +
Альпинист сорвался|The climber fell off|登山者掉下去了|El escalador se ha soltado|O alpinista caiu|Der Bergsteiger ist abgerutscht|L'alpiniste a lâché|登山者が落ちた
Крюк не взял|The hook did not catch|钩子没钩住|El gancho no agarró|O gancho não prendeu|Der Haken hat nicht gegriffen|Le crochet n'a pas pris|フックが掛からなかった
отцепить|unhook|松开|soltar|soltar|abhaken|décrocher|外す
крюк тянет…|hook is pulling…|钩子正在拉…|el gancho tira…|o gancho puxa…|Haken zieht…|le crochet tire…|フックが引いている…
на спину|onto back|背起来|a la espalda|nas costas|auf den Rücken|sur le dos|背負う
На уступе живой человек|There is a living man on the ledge|岩台上有个活人|Hay un hombre vivo en la cornisa|Há um homem vivo na saliência|Auf dem Vorsprung liegt ein lebender Mensch|Un homme vivant est sur la corniche|岩棚に生きた人がいる
Спусти его вниз. Платят только за живого|Bring him down. They only pay for the living|把他带下来。只有活人才有报酬|Bájalo. Solo pagan por los vivos|Traga-o para baixo. Só pagam pelos vivos|Bring ihn runter. Bezahlt wird nur für Lebende|Descends-le. On ne paie que pour les vivants|彼を下ろせ。報酬は生きている者だけ
За погибшего не платят — альпинист вернулся на уступ|No pay for the dead: the climber is back on the ledge|死者没有报酬：登山者回到了岩台|Por los muertos no pagan: el escalador ha vuelto a la cornisa|Não pagam pelos mortos: o alpinista voltou à saliência|Für Tote wird nicht bezahlt: der Bergsteiger liegt wieder auf dem Vorsprung|Pas de paie pour les morts : l'alpiniste est revenu sur la corniche|死者に報酬はない：登山者は岩棚に戻った
Демка закончилась.|The demo is over.|试玩版结束了。|La demo ha terminado.|A demo acabou.|Die Demo ist zu Ende.|La démo est terminée.|体験版はここまで。
Вторая часть — через месяц|Part two comes in a month|第二部分一个月后推出|La segunda parte llega en un mes|A segunda parte sai em um mês|Teil zwei kommt in einem Monat|La deuxième partie arrive dans un mois|第2部は1か月後
Сыграть ещё раз|Play again|再玩一次|Jugar otra vez|Jogar de novo|Noch einmal spielen|Rejouer|もう一度遊ぶ
Пауза|Pause|暂停|Pausa|Pausa|Pause|Pause|ポーズ
Время |Time |时间 |Tiempo |Tempo |Zeit |Temps |タイム
Продолжить|Continue|继续|Continuar|Continuar|Weiter|Continuer|続ける
Вернуться на отметку: |Back to checkpoint: |回到标记：|Volver al punto: |Voltar ao ponto: |Zurück zum Punkt: |Retour au repère : |チェックポイントに戻る：
Вернуться на старт|Back to start|回到起点|Volver al inicio|Voltar ao início|Zurück zum Start|Retour au départ|スタートに戻る
Начать заново|Restart|重新开始|Reiniciar|Recomeçar|Neu starten|Recommencer|最初から
Выход|Quit|退出|Salir|Sair|Beenden|Quitter|終了
Управление|Controls|操作|Controles|Controles|Steuerung|Commandes|操作
Графика|Graphics|画面|Gráficos|Gráficos|Grafik|Graphismes|グラフィック
Звук|Sound|声音|Sonido|Som|Ton|Son|サウンド
Язык|Language|语言|Idioma|Idioma|Sprache|Langue|言語
Схема|Scheme|方案|Esquema|Esquema|Schema|Schéma|方式
Ощущение|Feel|手感|Sensación|Sensação|Gefühl|Sensation|手ごたえ
Качество|Quality|画质|Calidad|Qualidade|Qualität|Qualité|画質
Низкое|Low|低|Baja|Baixa|Niedrig|Basse|低
Обычное|Normal|普通|Normal|Normal|Normal|Normale|標準
Ограничение кадров|Frame limit|帧数上限|Límite de FPS|Limite de FPS|Bildratenlimit|Limite d'images|フレーム上限
Без ограничения|Unlimited|不限|Sin límite|Sem limite|Unbegrenzt|Illimité|無制限
Нет|None|不限|No|Não|Kein|Aucune|なし
Облака и мгла|Clouds and mist|云和雾|Nubes y niebla|Nuvens e névoa|Wolken und Dunst|Nuages et brume|雲と霞
Снег и позёмка|Snow and drift|雪和风吹雪|Nieve y ventisca|Neve e vento|Schnee und Treibschnee|Neige et poudrerie|雪と地吹雪
Вкл|On|开|Sí|Lig.|An|Oui|オン
Выкл|Off|关|No|Desl.|Aus|Non|オフ
Подобрать автоматически|Choose automatically|自动选择|Elegir automáticamente|Escolher automaticamente|Automatisch wählen|Choisir automatiquement|自動で選ぶ
Идёт замер…|Measuring…|正在测试…|Midiendo…|Medindo…|Messung läuft…|Mesure en cours…|計測中…
Подобрано: |Chosen: |已选择：|Elegido: |Escolhido: |Gewählt: |Choisi : |選択：
качество |quality |画质 |calidad |qualidade |Qualität |qualité |画質
 к/с| fps| 帧/秒| fps| fps| fps| ips| fps
низкое|low|低|baja|baixa|niedrig|basse|低
обычное|normal|普通|normal|normal|normal|normale|標準
Музыка|Music|音乐|Música|Música|Musik|Musique|音楽
Окружение|Ambience|环境|Ambiente|Ambiente|Umgebung|Ambiance|環境音
Эффекты|Effects|音效|Efectos|Efeitos|Effekte|Effets|効果音
Старт|Start|起点|Inicio|Início|Start|Départ|スタート
Начало тропы|Trail head|小路起点|Inicio del sendero|Início da trilha|Anfang des Pfads|Début du sentier|道の入口
Перед зоной динамики|Before the machines|机关区前|Antes de las máquinas|Antes das máquinas|Vor den Maschinen|Avant les machines|機械地帯の手前
Уступ альпиниста|Climber's ledge|登山者的岩台|Cornisa del escalador|Saliência do alpinista|Vorsprung des Bergsteigers|Corniche de l'alpiniste|登山者の岩棚
Жест|Gesture|手势|Gesto|Gesto|Geste|Geste|ジェスチャー
Держу — тянет|Hold to pull|按住即拉|Mantener para tirar|Segurar para puxar|Halten zieht|Maintenir pour tirer|押している間引く
Клик — подтяг|Click to pull up|点击拉近|Clic para acercarse|Clique para puxar|Klick zieht heran|Clic pour se hisser|クリックで引き寄せ
Клавиши W A D|Keys W A D|按键 W A D|Teclas W A D|Teclas W A D|Tasten W A D|Touches W A D|W A D キー
Джойстик мышью|Mouse as stick|鼠标当摇杆|Ratón como joystick|Mouse como joystick|Maus als Stick|Souris en joystick|マウスをスティックに
Как сейчас|As it is|当前|Como está|Como está|Wie jetzt|Tel quel|現在のまま
Сильный|Strong|强|Fuerte|Forte|Stark|Fort|強い
Слабый, точный|Weak, precise|弱而精确|Suave, preciso|Fraco, preciso|Schwach, genau|Faible, précis|弱く正確
Тяжёлый, плавный|Heavy, smooth|沉重而平滑|Pesado, suave|Pesado, suave|Schwer, weich|Lourd, fluide|重く滑らか
Резкий|Sharp|灵敏|Brusco|Rápido|Direkt|Vif|鋭い
Как было. ЛКМ зажата — кисть держит. Мышь вниз — тело к кисти, вверх — от кисти, вбок — поворот.|Classic. Hold LMB: the hand grips. Mouse down: body moves to the hand, up: away from it, sideways: turn.|经典。按住左键：手抓住。鼠标向下：身体靠近手，向上：远离，左右：转向。|||||
ЛКМ зажата — кисть держит, и рука сама тянет тело к кисти, пока держишь. Водить мышью вниз не надо. Вбок — поворот. Отпустил — отпустил.|Hold LMB: the hand grips and the arm pulls the body to it while you hold. No need to drag the mouse down. Sideways: turn. Release to let go.|按住左键：手抓住，手臂会一直把身体拉向手。不用向下拖鼠标。左右：转向。松开即放手。|||||
Клик в точку: кисть берётся там, подтягивает тело до упора и сама отпускает. Один клик — один подтяг. Клик во время подтяга — бросить.|Click a spot: the hand grips there, pulls the body all the way and lets go by itself. One click, one pull. Click during a pull to drop.|点击一个位置：手抓住那里，把身体拉到底后自动松开。点一次拉一次。拉的时候再点：放弃。|||||
W — ползёт вперёд сам: берётся, тянет, перехватывается. A и D — поворот на ходу. Мышь только для камеры и предметов.|W: crawls forward by itself: grips, pulls, regrips. A and D: turn on the move. The mouse is only for the camera and items.|W：自动向前爬：抓、拉、换手。A 和 D：边爬边转向。鼠标只用于镜头和物品。|||||
Нажал ЛКМ далеко впереди — ползёт вперёд, пока держишь; мышь вбок от места нажатия — поворот. Нажал рядом — обычный жест.|Press LMB far ahead: crawls forward while you hold; move the mouse sideways from the press point to turn. Press nearby for the usual gesture.|在前方远处按下左键：按住时向前爬；鼠标从按下点左右移动：转向。在近处按下：普通手势。|||||
";
    }
}
