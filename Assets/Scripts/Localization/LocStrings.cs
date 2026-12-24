using System.Collections.Generic;

namespace CosmicRumble.Localization
{
    /// <summary>
    /// Çeviri tablosu. Anahtar = İngilizce kaynak metin (aynı zamanda İngilizce'nin kendisi).
    /// Dizi sırası SABİT ve <see cref="Language"/> enum sırasıyla eşleşir (English hariç):
    /// [0]=Turkish, [1]=ChineseSimplified, [2]=Spanish, [3]=Japanese, [4]=Korean, [5]=German.
    /// Bir dilde çeviri yoksa "" bırak — Loc.T otomatik İngilizce'ye düşer.
    /// Yeni bir UI stringi eklerken: kod tarafında Loc.T("English text") çağır, buraya bir satır ekle.
    /// </summary>
    public static class LocStrings
    {
        public static readonly Dictionary<string, string[]> Table = new Dictionary<string, string[]>
        {
            // ── Boot / Loading ──────────────────────────────────────────────
            ["Connecting..."]         = new[] { "Bağlanılıyor...", "连接中...", "Conectando...", "接続中...", "연결 중...", "Verbindung wird hergestellt..." },
            ["Fetching cloud save..."] = new[] { "Bulut kaydı alınıyor...", "正在获取云存档...", "Obteniendo guardado en la nube...", "クラウドセーブを取得中...", "클라우드 저장 데이터 가져오는 중...", "Cloud-Speicherstand wird abgerufen..." },
            ["Loading profile..."]    = new[] { "Profil yükleniyor...", "正在加载个人资料...", "Cargando perfil...", "プロフィールを読み込み中...", "프로필 로딩 중...", "Profil wird geladen..." },
            ["Playing offline"]       = new[] { "Çevrimdışı oynanıyor", "离线游戏中", "Jugando sin conexión", "オフラインでプレイ中", "오프라인으로 플레이 중", "Offline spielen" },

            // ── Tutorial / onboarding ───────────────────────────────────────
            ["Move with A/D"] = new[] { "A/D ile hareket et", "使用A/D移动", "Muévete con A/D", "A/Dで移動", "A/D로 이동", "Bewege dich mit A/D" },
            ["Jump with SPACE"] = new[] { "SPACE ile zıpla", "按空格键跳跃", "Salta con ESPACIO", "SPACEでジャンプ", "SPACE로 점프", "Springe mit LEERTASTE" },
            ["Move with the arrows"] = new[] { "Oklarla hareket et", "使用方向键移动", "Muévete con las flechas", "矢印で移動", "화살표로 이동", "Bewege dich mit den Pfeilen" },
            ["Tap the jump button"] = new[] { "Zıplama butonuna dokun", "点击跳跃按钮", "Toca el botón de salto", "ジャンプボタンをタップ", "점프 버튼을 누르세요", "Tippe auf die Sprungtaste" },
            ["Pick a weapon, drag to aim, release to fire"] = new[] { "Bir silah seç, sürükleyerek nişan al, bırak ve ateşle", "选择武器，拖动瞄准，松开开火", "Elige un arma, arrastra para apuntar y suelta para disparar", "武器を選び、ドラッグで狙い、離して発射", "무기를 선택하고 드래그해 조준한 뒤 놓아 발사", "Wähle eine Waffe, ziehe zum Zielen und lass zum Feuern los" },
            ["Pick a weapon, aim with the mouse, then fire"] = new[] { "Bir silah seç, fareyle nişan al, ateş et", "选择武器，用鼠标瞄准后开火", "Elige un arma, apunta con el ratón y dispara", "武器を選び、マウスで狙って撃つ", "무기를 선택하고 마우스로 조준한 뒤 발사", "Wähle eine Waffe, ziele mit der Maus und feuere" },
            ["The planet pulls your shot: the dots show the curve"] = new[] { "Gezegen atışını çeker: noktalar kavisi gösterir", "行星会牵引你的射击：圆点显示弹道曲线", "El planeta atrae tu disparo: los puntos muestran la curva", "惑星が弾を引き寄せる：点が曲がり方を示す", "행성이 탄을 끌어당겨요: 점이 휘는 궤적을 보여줘요", "Der Planet zieht deinen Schuss an: Die Punkte zeigen die Kurve" },

            // ── Local notifications ─────────────────────────────────────────
            ["Don't lose your streak!"] = new[] { "Serini kaybetme!", "不要失去连胜！", "¡No pierdas tu racha!", "連勝を失わないで！", "연승 기록을 잃지 마세요!", "Verliere deine Serie nicht!" },
            ["Play a match today to keep your login streak alive."] = new[] { "Serini korumak için bugün bir maç oyna.", "今天玩一局比赛以保持连胜记录。", "Juega una partida hoy para mantener tu racha.", "連勝を維持するために今日試合をプレイしよう。", "연승 기록을 유지하려면 오늘 경기를 플레이하세요.", "Spiele heute ein Match, um deine Serie zu erhalten." },
            ["Chests are waiting!"] = new[] { "Sandıklar seni bekliyor!", "宝箱在等着你！", "¡Los cofres te esperan!", "宝箱が待っています！", "상자가 기다리고 있어요!", "Truhen warten auf dich!" },
            ["You still have chests to earn today — jump into a match."] = new[] { "Bugün kazanabileceğin sandıklar var — hemen bir maça katıl.", "你今天还有宝箱可以赢取——快去参加一场比赛吧。", "Todavía puedes ganar cofres hoy — únete a una partida.", "今日獲得できる宝箱がまだあります — 試合に参加しよう。", "오늘 획득할 수 있는 상자가 남아 있어요 — 지금 경기에 참여하세요.", "Du kannst heute noch Truhen verdienen — nimm an einem Match teil." },

            // ── Main menu ────────────────────────────────────────────────────
            ["Turn-based planetary warfare"] = new[] { "Sıra tabanlı gezegenler arası savaş", "回合制星球战争", "Guerra planetaria por turnos", "ターン制惑星戦争", "턴제 행성 전쟁", "Rundenbasierter Planetenkrieg" },
            ["T"] = new[] { "K", "杯", "T", "T", "T", "T" }, // kupa rozeti tek harf
            ["WARDROBE"]        = new[] { "GARDIROP", "衣橱", "ARMARIO", "ワードローブ", "옷장", "GARDEROBE" },
            ["SHOP"]             = new[] { "MARKET", "商店", "TIENDA", "ショップ", "상점", "SHOP" },
            ["SOCIAL"]           = new[] { "SOSYAL", "社交", "SOCIAL", "ソーシャル", "소셜", "SOZIAL" },
            ["QUESTS"]           = new[] { "GÖREVLER", "任务", "MISIONES", "クエスト", "퀘스트", "QUESTS" },
            ["MENU"]             = new[] { "MENÜ", "菜单", "MENÚ", "メニュー", "메뉴", "MENÜ" },
            ["SETTINGS"]         = new[] { "AYARLAR", "设置", "AJUSTES", "設定", "설정", "EINSTELLUNGEN" },
            ["LEADERBOARD"]      = new[] { "SIRALAMA", "排行榜", "CLASIFICACIÓN", "ランキング", "리더보드", "RANGLISTE" },
            ["ACHIEVEMENTS"]     = new[] { "BAŞARIMLAR", "成就", "LOGROS", "実績", "업적", "ERFOLGE" },
            ["ACCOUNT"]          = new[] { "HESAP", "账户", "CUENTA", "アカウント", "계정", "KONTO" },
            ["BOT MATCH"]        = new[] { "BOT MAÇI", "机器人对战", "PARTIDA BOT", "BOT対戦", "봇 대전", "BOT-MATCH" },
            ["QUICK MATCH"]      = new[] { "HIZLI EŞLEŞME", "快速匹配", "PARTIDA RÁPIDA", "クイックマッチ", "빠른 대전", "SCHNELLES SPIEL" },
            ["Ranked  •  Win +30 Trophies"] = new[] { "Dereceli  •  Galibiyet +30 kupa", "排位  •  胜利 +30 奖杯", "Clasificatoria  •  Victoria +30 trofeos", "ランク戦  •  勝利で+30トロフィー", "랭크전  •  승리 시 +30 트로피", "Gewertet  •  Sieg +30 Pokale" },
            ["PLAY"]             = new[] { "OYNA", "开始", "JUGAR", "プレイ", "플레이", "SPIELEN" },
            ["Quick Match  •  Ranked"] = new[] { "Hızlı Eşleşme  •  Dereceli", "快速匹配  •  排位", "Partida rápida  •  Clasificatoria", "クイックマッチ  •  ランク戦", "빠른 대전  •  랭크전", "Schnelles Spiel  •  Gewertet" },
            ["AUDIO"]            = new[] { "SES", "音频", "AUDIO", "サウンド", "오디오", "AUDIO" },
            ["GRAPHICS"]         = new[] { "GRAFİK", "画面", "GRÁFICOS", "グラフィック", "그래픽", "GRAFIK" },
            ["CONTROLS"]         = new[] { "KONTROLLER", "操作", "CONTROLES", "操作設定", "조작", "STEUERUNG" },
            ["BACK"]             = new[] { "GERİ", "返回", "ATRÁS", "戻る", "뒤로", "ZURÜCK" },
            ["SKIP"]             = new[] { "PAS", "跳过", "SALTAR", "スキップ", "건너뛰기", "PASSEN" },

            // ── Party lobby ─────────────────────────────────────────────────
            ["Wait for your turn"] = new[] { "Sıranı bekle", "请等待你的回合", "Espera tu turno", "自分の番を待とう", "차례를 기다리세요", "Warte, bis du dran bist" },
            ["Sign-in timed out, try again."] = new[] { "Giriş zaman aşımına uğradı, tekrar dene.", "登录超时，请重试。", "Se agotó el tiempo de inicio de sesión. Inténtalo de nuevo.", "サインインがタイムアウトしました。もう一度お試しください。", "로그인 시간이 초과되었습니다. 다시 시도하세요.", "Zeitüberschreitung bei der Anmeldung. Versuche es erneut." },
            ["Back"] = new[] { "Geri", "返回", "Atrás", "戻る", "뒤로", "Zurück" },
            ["PARTY"] = new[] { "GRUP", "组队", "GRUPO", "パーティー", "파티", "GRUPPE" },
            ["POWER {0}%  ·  {1}°"] = new[] { "GÜÇ %{0}  ·  {1}°", "力度 {0}%  ·  {1}°", "POTENCIA {0}%  ·  {1}°", "パワー {0}%  ·  {1}°", "파워 {0}%  ·  {1}°", "KRAFT {0}%  ·  {1}°" },
            ["Waiting for {0} to start..."] = new[] { "{0} başlatsın diye bekleniyor...", "等待 {0} 开始...", "Esperando a que {0} empiece...", "{0}の開始を待っています...", "{0}님이 시작하기를 기다리는 중...", "Warten, bis {0} startet..." },
            ["{0} teams x {1} — {2} players total"] = new[] { "{0} takım x {1} — toplam {2} oyuncu", "{0} 队 x {1} 人 — 共 {2} 名玩家", "{0} equipos x {1} — {2} jugadores en total", "{0}チーム x {1}人 — 合計{2}人", "{0}팀 x {1}명 — 총 {2}명", "{0} Teams x {1} — {2} Spieler insgesamt" },
            ["{0} players — free for all"] = new[] { "{0} oyuncu — herkes tek", "{0} 名玩家 — 自由混战", "{0} jugadores — todos contra todos", "{0}人 — 全員が敵", "{0}명 — 개인전", "{0} Spieler — jeder gegen jeden" },
            ["Setting up party..."] = new[] { "Grup kuruluyor...", "正在创建队伍...", "Creando el grupo...", "パーティーを準備中...", "파티를 만드는 중...", "Gruppe wird erstellt..." },
            ["Invite friends, then start once everyone's in."] = new[] { "Arkadaşlarını davet et, herkes gelince başlat.", "邀请好友，全员到齐后开始。", "Invita a tus amigos y empieza cuando estén todos.", "フレンドを招待し、全員そろったら開始しよう。", "친구를 초대하고 모두 모이면 시작하세요.", "Lade Freunde ein und starte, sobald alle da sind." },
            ["Empty"] = new[] { "Boş", "空位", "Vacío", "空き", "비어 있음", "Leer" },
            ["Everyone's in — you can start!"] = new[] { "Herkes geldi, başlatabilirsin!", "全员到齐，可以开始了！", "Ya están todos: ¡puedes empezar!", "全員そろいました。開始できます！", "모두 모였어요. 시작할 수 있어요!", "Alle sind da – du kannst starten!" },
            ["{0}/{1} joined"] = new[] { "{0}/{1} katıldı", "{0}/{1} 已加入", "{0}/{1} dentro", "{0}/{1}人が参加", "{0}/{1}명 참가", "{0}/{1} beigetreten" },
            ["{0} players in the lobby..."] = new[] { "Lobide {0} oyuncu var...", "大厅中有 {0} 名玩家...", "{0} jugadores en la sala...", "ロビーに{0}人...", "로비에 {0}명...", "{0} Spieler in der Lobby..." },
            ["No online friends right now."] = new[] { "Şu an çevrimiçi arkadaşın yok.", "当前没有在线好友。", "No hay amigos conectados ahora.", "オンラインのフレンドはいません。", "지금 접속 중인 친구가 없습니다.", "Gerade sind keine Freunde online." },
            ["INVITE"] = new[] { "DAVET ET", "邀请", "INVITAR", "招待", "초대", "EINLADEN" },
            ["SENT"] = new[] { "GİTTİ", "已发送", "ENVIADA", "送信済み", "전송됨", "GESENDET" },
            ["FAILED"] = new[] { "OLMADI", "失败", "ERROR", "失敗", "실패", "FEHLER" },
            ["CHOOSE MODE"] = new[] { "MOD SEÇ", "选择模式", "ELIGE MODO", "モード選択", "모드 선택", "MODUS WÄHLEN" },
            ["CREATE PARTY"] = new[] { "GRUP KUR", "创建队伍", "CREAR GRUPO", "パーティー作成", "파티 만들기", "GRUPPE ERSTELLEN" },
            ["PARTY LOBBY"] = new[] { "GRUP LOBİSİ", "组队大厅", "SALA DE GRUPO", "パーティーロビー", "파티 로비", "GRUPPENLOBBY" },
            ["INVITE FRIENDS"] = new[] { "ARKADAŞ DAVET ET", "邀请好友", "INVITAR AMIGOS", "フレンドを招待", "친구 초대", "FREUNDE EINLADEN" },
            ["LEAVE"] = new[] { "AYRIL", "离开", "SALIR", "退出", "나가기", "VERLASSEN" },

            // ── Maç HUD (tur bandı) ─────────────────────────────────────────
            ["YOUR TURN"] = new[] { "SIRA SENDE", "轮到你了", "TU TURNO", "あなたのターン", "당신의 차례", "DU BIST DRAN" },
            ["TURN"]      = new[] { "SIRA", "回合", "TURNO", "ターン", "차례", "ZUG" },
            ["WAITING"]   = new[] { "BEKLENİYOR", "等待中", "ESPERANDO", "待機中", "대기 중", "WARTEN" },

            // ── Maç sonu ─────────────────────────────────────────────────────
            ["{0} Wins!"] = new[] { "{0} Kazandı!", "{0} 获胜！", "¡{0} gana!", "{0}の勝利！", "{0} 승리!", "{0} gewinnt!" },
            ["Draw!"]     = new[] { "Berabere!", "平局！", "¡Empate!", "引き分け！", "무승부!", "Unentschieden!" },
            ["+{0} Gold"] = new[] { "+{0} Altın", "+{0} 金币", "+{0} de oro", "+{0}ゴールド", "+{0} 골드", "+{0} Gold" },
            ["Mute switch and system volume still take priority."] = new[] { "Sessiz anahtari ve sistem sesi yine de oncelikli.", "静音开关和系统音量仍然优先。", "El interruptor de silencio y el volumen del sistema tienen prioridad.", "マナースイッチと本体の音量が優先されます。", "무음 스위치와 시스템 음량이 우선합니다.", "Stummschalter und Systemlautstärke haben weiterhin Vorrang." },
            ["Master Volume"]    = new[] { "Ana Ses", "总音量", "Volumen General", "マスター音量", "전체 음량", "Gesamtlautstärke" },
            ["Music"]            = new[] { "Müzik", "音乐", "Música", "音楽", "음악", "Musik" },
            ["Effects"]          = new[] { "Efektler", "音效", "Efectos", "効果音", "효과음", "Effekte" },
            ["Fullscreen"]       = new[] { "Tam Ekran", "全屏", "Pantalla Completa", "フルスクリーン", "전체 화면", "Vollbild" },
            ["Resolution"]       = new[] { "Çözünürlük", "分辨率", "Resolución", "解像度", "해상도", "Auflösung" },
            ["Quality"]          = new[] { "Kalite", "画质", "Calidad", "画質", "품질", "Qualität" },
            ["APPLY"]            = new[] { "UYGULA", "应用", "APLICAR", "適用", "적용", "ÜBERNEHMEN" },
            ["Move Left"]        = new[] { "Sola Git", "向左移动", "Mover Izquierda", "左移動", "왼쪽 이동", "Nach Links" },
            ["Move Right"]       = new[] { "Sağa Git", "向右移动", "Mover Derecha", "右移動", "오른쪽 이동", "Nach Rechts" },
            ["Jump"]             = new[] { "Zıpla", "跳跃", "Saltar", "ジャンプ", "점프", "Springen" },
            ["Tap a button, then press a new key (Esc to cancel)"] = new[] { "Bir butona dokun, sonra yeni tuşa bas (iptal için Esc)", "点击一个按钮，然后按下新按键（按Esc取消）", "Toca un botón y luego pulsa una nueva tecla (Esc para cancelar)", "ボタンをタップしてから新しいキーを押してください（Escでキャンセル）", "버튼을 누른 후 새 키를 입력하세요 (취소하려면 Esc)", "Tippe auf eine Schaltfläche und drücke dann eine neue Taste (Esc zum Abbrechen)" },
            ["LOG OUT"]          = new[] { "ÇIKIŞ YAP", "退出登录", "CERRAR SESIÓN", "ログアウト", "로그아웃", "ABMELDEN" },
            ["Press back again to exit"] = new[] { "Çıkmak için tekrar bas", "再按一次退出", "Pulsa atrás de nuevo para salir", "もう一度押すと終了します", "종료하려면 다시 누르세요", "Zum Beenden erneut drücken" },
            ["Press a key…"]     = new[] { "Bir tuşa bas…", "请按键…", "Pulsa una tecla…", "キーを押してください…", "키를 누르세요…", "Taste drücken…" },
            ["Account: {0}"]     = new[] { "Hesap: {0}", "账户：{0}", "Cuenta: {0}", "アカウント: {0}", "계정: {0}", "Konto: {0}" },
            ["{0} — no account linked.\nLink an account to protect your progress."] = new[] {
                "{0} — hesap bağlı değil.\nİlerlemeni korumak için hesabını bağla.",
                "{0} — 未绑定账户。\n绑定账户以保护你的游戏进度。",
                "{0} — sin cuenta vinculada.\nVincula una cuenta para proteger tu progreso.",
                "{0} — アカウント未連携。\n進行状況を保護するにはアカウントを連携してください。",
                "{0} — 연결된 계정 없음.\n진행 상황을 보호하려면 계정을 연결하세요.",
                "{0} — kein Konto verknüpft.\nVerknüpfe ein Konto, um deinen Fortschritt zu schützen." },
            ["Linked ({0})"]     = new[] { "Bağlı ({0})", "已绑定（{0}）", "Vinculado ({0})", "連携済み（{0}）", "연결됨 ({0})", "Verknüpft ({0})" },
            ["Not linked"]       = new[] { "Bağlı değil", "未绑定", "No vinculado", "未連携", "연결 안 됨", "Nicht verknüpft" },
            ["Connection failed."] = new[] { "Bağlanamadı.", "连接失败。", "Conexión fallida.", "接続に失敗しました。", "연결 실패.", "Verbindung fehlgeschlagen." },
            ["LINK"]             = new[] { "BAĞLA", "绑定", "VINCULAR", "連携", "연결", "VERKNÜPFEN" },

            // ── Wardrobe ─────────────────────────────────────────────────────
            ["Equipped: {0}"] = new[] { "Kuşanılı: {0}", "已装备：{0}", "Equipado: {0}", "装備中: {0}", "장착됨: {0}", "Ausgerüstet: {0}" },
            ["CHARACTER"]        = new[] { "KARAKTER", "角色", "PERSONAJE", "キャラクター", "캐릭터", "CHARAKTER" },
            ["WEAPON"]           = new[] { "SİLAH", "武器", "ARMA", "武器", "무기", "WAFFE" },
            ["Wardrobe is currently unavailable."] = new[] { "Gardırop şu anda kullanılamıyor.", "衣橱当前不可用。", "El armario no está disponible en este momento.", "現在ワードローブは利用できません。", "현재 옷장을 사용할 수 없습니다.", "Die Garderobe ist derzeit nicht verfügbar." },
            ["Owned: {0} / {1}"] = new[] { "Sahip olunan: {0} / {1}", "已拥有：{0} / {1}", "En posesión: {0} / {1}", "所持数: {0} / {1}", "보유: {0} / {1}", "Im Besitz: {0} / {1}" },
            ["You don't have any costumes in this category yet.\nEarn costumes from chests, achievements, and leveling up."] = new[] {
                "Bu kategoride henüz kostümün yok.\nSandıklardan, başarımlardan ve seviye atlayarak kostüm kazanabilirsin.",
                "你在此分类中还没有任何装扮。\n可通过宝箱、成就和升级获得装扮。",
                "Aún no tienes disfraces en esta categoría.\nConsigue disfraces con cofres, logros y subiendo de nivel.",
                "このカテゴリのコスチュームはまだありません。\nチェスト、実績、レベルアップでコスチュームを獲得できます。",
                "이 카테고리에는 아직 코스튬이 없습니다.\n상자, 업적, 레벨업으로 코스튬을 획득하세요.",
                "Du hast in dieser Kategorie noch keine Kostüme.\nErhalte Kostüme durch Truhen, Erfolge und Level-Aufstiege." },
            ["EQUIPPED"]         = new[] { "KUŞANILDI", "已装备", "EQUIPADO", "装備中", "장착됨", "AUSGERÜSTET" },
            ["EQUIP"]            = new[] { "KUŞAN", "装备", "EQUIPAR", "装備する", "장착", "AUSRÜSTEN" },
            ["CHARACTER {0}"]    = new[] { "KARAKTER {0}", "角色 {0}", "PERSONAJE {0}", "キャラクター{0}", "캐릭터 {0}", "CHARAKTER {0}" },
            ["Lv {0}"]           = new[] { "Sv {0}", "等级 {0}", "Nv. {0}", "Lv{0}", "레벨 {0}", "Lv. {0}" },
            ["Chest drop"]       = new[] { "Sandık ödülü", "宝箱掉落", "Botín de cofre", "チェスト報酬", "상자 보상", "Truhen-Belohnung" },
            ["Achievement reward"] = new[] { "Başarım ödülü", "成就奖励", "Recompensa de logro", "実績報酬", "업적 보상", "Erfolgs-Belohnung" },
            ["UNCOMMON"]         = new[] { "SIRA DIŞI", "罕见", "POCO COMÚN", "アンコモン", "언커먼", "UNGEWÖHNLICH" },
            ["RARE"]             = new[] { "NADİR", "稀有", "RARO", "レア", "레어", "SELTEN" },
            ["EPIC"]             = new[] { "DESTANSI", "史诗", "ÉPICO", "エピック", "에픽", "EPISCH" },
            ["LEGENDARY"]        = new[] { "EFSANEVİ", "传说", "LEGENDARIO", "レジェンダリー", "레전더리", "LEGENDÄR" },
            ["COMMON"]           = new[] { "SIRADAN", "普通", "COMÚN", "コモン", "커먼", "GEWÖHNLICH" },

            // ── Quests ───────────────────────────────────────────────────────
            ["DAILY"]            = new[] { "GÜNLÜK", "每日", "DIARIO", "デイリー", "일일", "TÄGLICH" },
            ["WEEKLY"]           = new[] { "HAFTALIK", "每周", "SEMANAL", "ウィークリー", "주간", "WÖCHENTLICH" },
            ["MONTHLY"]          = new[] { "AYLIK", "每月", "MENSUAL", "マンスリー", "월간", "MONATLICH" },
            ["The quest system is currently unavailable."] = new[] { "Görev sistemi şu anda kullanılamıyor.", "任务系统当前不可用。", "El sistema de misiones no está disponible en este momento.", "現在クエストシステムは利用できません。", "현재 퀘스트 시스템을 사용할 수 없습니다.", "Das Questsystem ist derzeit nicht verfügbar." },
            ["Resets in {0}"]    = new[] { "Sıfırlanmasına {0} kaldı", "{0}后重置", "Se reinicia en {0}", "{0}後にリセット", "{0} 후 초기화", "Zurücksetzung in {0}" },
            ["No active quests right now."] = new[] { "Şu anda aktif görev yok.", "当前没有进行中的任务。", "No hay misiones activas en este momento.", "現在アクティブなクエストはありません。", "현재 진행 중인 퀘스트가 없습니다.", "Momentan keine aktiven Quests." },
            ["DONE"]             = new[] { "TAMAM", "已完成", "HECHO", "完了", "완료", "FERTIG" },
            ["{0}d {1}h"]        = new[] { "{0}g {1}s", "{0}天{1}小时", "{0}d {1}h", "{0}日{1}時間", "{0}일 {1}시간", "{0}T {1}Std" },
            ["{0}h {1}m"]        = new[] { "{0}s {1}dk", "{0}小时{1}分钟", "{0}h {1}m", "{0}時間{1}分", "{0}시간 {1}분", "{0}Std {1}Min" },

            // ── Achievements ─────────────────────────────────────────────────
            ["No achievements defined yet."] = new[] { "Henüz başarım tanımlanmadı.", "尚未定义任何成就。", "Aún no hay logros definidos.", "実績はまだ定義されていません。", "아직 정의된 업적이 없습니다.", "Noch keine Erfolge definiert." },
            ["{0} / {1} completed"] = new[] { "{0} / {1} tamamlandı", "{0} / {1} 已完成", "{0} / {1} completados", "{0} / {1} 達成済み", "{0} / {1} 완료", "{0} / {1} abgeschlossen" },
            ["Secret achievement"] = new[] { "Gizli başarım", "隐藏成就", "Logro secreto", "シークレット実績", "비밀 업적", "Geheimer Erfolg" },
            ["UNLOCKED"]         = new[] { "AÇILDI", "已解锁", "DESBLOQUEADO", "解除済み", "달성함", "FREIGESCHALTET" },
            ["Locked"]           = new[] { "Kilitli", "未解锁", "Bloqueado", "未解除", "잠김", "Gesperrt" },

            // ── Shop ─────────────────────────────────────────────────────────
            ["Unavailable"] = new[] { "Kullanılamıyor", "暂不可用", "No disponible", "利用できません", "사용할 수 없음", "Nicht verfügbar" },
            ["Purchases are charged through Google Play / App Store."] = new[] { "Satın almalar Google Play / App Store üzerinden tahsil edilir.", "购买通过 Google Play / App Store 结算。", "Las compras se cobran a través de Google Play / App Store.", "購入は Google Play / App Store で決済されます。", "구매는 Google Play / App Store를 통해 청구됩니다.", "Käufe werden über Google Play / App Store abgerechnet." },
            ["Gem packs — for costumes and chests"] = new[] { "Gem paketleri — kostüm ve sandıklar için", "宝石礼包 — 用于装扮和宝箱", "Paquetes de gemas — para disfraces y cofres", "ジェムパック — コスチュームやチェストに", "젬 패키지 — 코스튬과 상자를 위해", "Edelstein-Pakete — für Kostüme und Truhen" },
            ["POPULAR"]          = new[] { "POPÜLER", "热门", "POPULAR", "人気", "인기", "BELIEBT" },
            ["BEST VALUE"]       = new[] { "EN İYİ DEĞER", "超值", "MEJOR VALOR", "お得", "최고 가치", "BESTER WERT" },
            ["BUY"]              = new[] { "SATIN AL", "购买", "COMPRAR", "購入", "구매", "KAUFEN" },
            ["{0} Gold needed"] = new[] { "{0} altın gerekli", "需要 {0} 金币", "Se necesitan {0} de oro", "{0} ゴールドが必要", "{0} 골드 필요", "{0} Gold benötigt" },
            ["{0} Gem needed"] = new[] { "{0} gem gerekli", "需要 {0} 宝石", "Se necesitan {0} gemas", "{0} ジェムが必要", "{0} 젬 필요", "{0} Edelsteine benötigt" },
            ["Unlocks at Lv{0}"] = new[] { "Lv{0}'da açılır", "Lv{0} 解锁", "Se desbloquea en Nv{0}", "Lv{0}で解放", "Lv{0}에 해금", "Ab Lv{0} verfügbar" },
            ["CHESTS"]           = new[] { "SANDIKLAR", "宝箱", "COFRES", "チェスト", "상자", "TRUHEN" },
            ["RARE CHEST"]       = new[] { "NADİR SANDIK", "稀有宝箱", "COFRE RARO", "レアチェスト", "레어 상자", "SELTENE TRUHE" },
            ["EPIC CHEST"]       = new[] { "EPİK SANDIK", "史诗宝箱", "COFRE ÉPICO", "エピックチェスト", "에픽 상자", "EPISCHE TRUHE" },
            ["{0} Gold"]         = new[] { "{0} Altın", "{0} 金币", "{0} de oro", "{0}ゴールド", "{0} 골드", "{0} Gold" },
            ["{0} Gem"]          = new[] { "{0} Gem", "{0} 宝石", "{0} gemas", "{0}ジェム", "{0} 젬", "{0} Edelsteine" },

            // ── Chest odds (ChestOddsPanelUI): templates only, the numbers come from ChestConfig
            ["ODDS"] = new[] { "ORANLAR", "概率", "PROBABILIDADES", "確率", "확률", "CHANCEN" },
            ["CHEST ODDS"] = new[] { "SANDIK ORANLARI", "宝箱概率", "PROBABILIDADES DE LOS COFRES", "チェストの確率", "상자 확률", "TRUHEN-CHANCEN" },
            ["VICTORY CHEST"] = new[] { "ZAFER SANDIĞI", "胜利宝箱", "COFRE DE VICTORIA", "勝利チェスト", "승리 상자", "SIEGTRUHE" },
            ["Win a match to earn a chest, up to {0} a day. Its type is random:"] = new[] { "Maç kazanınca sandık alırsın, günde en fazla {0}. Türü rastgele belirlenir:", "赢得一场比赛即可获得一个宝箱，每天最多 {0} 个。宝箱类型随机：", "Gana una partida para conseguir un cofre, hasta {0} al día. Su tipo es aleatorio:", "試合に勝つとチェストを獲得できます（1日最大{0}個）。種類はランダムです：", "경기에서 이기면 상자를 얻습니다(하루 최대 {0}개). 상자 종류는 무작위입니다:", "Gewinne ein Match für eine Truhe, bis zu {0} pro Tag. Ihr Typ ist zufällig:" },
            ["WHAT A CHEST CONTAINS"] = new[] { "SANDIKTAN NE ÇIKAR", "宝箱内容", "CONTENIDO DE LOS COFRES", "チェストの中身", "상자 구성품", "TRUHENINHALT" },
            ["COMMON CHEST"] = new[] { "SIRADAN SANDIK", "普通宝箱", "COFRE COMÚN", "コモンチェスト", "커먼 상자", "GEWÖHNLICHE TRUHE" },
            ["GOLD"] = new[] { "ALTIN", "金币", "ORO", "ゴールド", "골드", "GOLD" },
            ["GEM"] = new[] { "GEM", "宝石", "GEMAS", "ジェム", "젬", "EDELSTEINE" },
            ["COSTUME"] = new[] { "KOSTÜM", "装扮", "DISFRAZ", "コスチューム", "코스튬", "KOSTÜM" },
            ["{0}%"] = new[] { "%{0}", "{0}%", "{0} %", "{0}%", "{0}%", "{0} %" },
            ["Chests bought in the shop are always the type you pay for; only their contents are random."] = new[] { "Mağazadan alınan sandık her zaman ödediğin türdedir; yalnızca içeriği rastgeledir.", "在商店购买的宝箱类型始终与你支付的一致，只有内容是随机的。", "Los cofres comprados en la tienda son siempre del tipo que pagas; solo su contenido es aleatorio.", "ショップで購入したチェストは常に支払った種類です。中身だけがランダムです。", "상점에서 구매한 상자는 항상 결제한 종류이며, 내용물만 무작위입니다.", "Im Shop gekaufte Truhen haben immer den bezahlten Typ; nur ihr Inhalt ist zufällig." },
            ["A costume drop gives one of the {0} chest costumes you don't own yet."] = new[] { "Kostüm çıkarsa, henüz sahip olmadığın {0} sandık kostümünden biri gelir.", "掉落装扮时，会从你尚未拥有的 {0} 件宝箱装扮中给出一件。", "Si sale un disfraz, será uno de los {0} disfraces de cofre que aún no tienes.", "コスチュームが出た場合、まだ持っていない{0}個のチェストコスチュームから1つが出ます。", "코스튬이 나오면 아직 보유하지 않은 상자 코스튬 {0}개 중 하나가 지급됩니다.", "Ein Kostüm-Drop ist eines der {0} Truhen-Kostüme, die du noch nicht hast." },
            ["You own all {0} chest costumes, so chests drop no more costumes."] = new[] { "{0} sandık kostümünün hepsine sahipsin; sandıklardan artık kostüm çıkmaz.", "你已拥有全部 {0} 件宝箱装扮，宝箱不会再掉落装扮。", "Ya tienes los {0} disfraces de cofre, así que los cofres ya no dan disfraces.", "チェストコスチューム{0}個をすべて所持しているため、チェストからコスチュームは出ません。", "상자 코스튬 {0}개를 모두 보유하고 있어 더 이상 상자에서 코스튬이 나오지 않습니다.", "Du besitzt alle {0} Truhen-Kostüme, daher geben Truhen keine Kostüme mehr." },
            ["The odds can't be shown right now."] = new[] { "Oranlar şu anda gösterilemiyor.", "暂时无法显示概率。", "Las probabilidades no se pueden mostrar ahora.", "現在、確率を表示できません。", "지금은 확률을 표시할 수 없습니다.", "Die Chancen können gerade nicht angezeigt werden." },

            // ── Account deletion (AccountDeletionUI) ────────────────────────
            ["DELETE ACCOUNT"] = new[] { "HESABI SİL", "删除账户", "ELIMINAR CUENTA", "アカウントを削除", "계정 삭제", "KONTO LÖSCHEN" },
            ["This permanently deletes your account, progress, gold, gems, costumes and friends list, on this device and on our servers. Purchases are not refunded. This cannot be undone."] = new[] {
                "Hesabın, ilerlemen, altının, gemlerin, kostümlerin ve arkadaş listen bu cihazdan ve sunucularımızdan kalıcı olarak silinir. Satın almalar iade edilmez. Bu işlem geri alınamaz.",
                "此操作将从本设备和我们的服务器上永久删除您的账户、进度、金币、宝石、装扮和好友列表。购买内容不予退款。此操作无法撤销。",
                "Esto elimina para siempre tu cuenta, progreso, oro, gemas, disfraces y lista de amigos, en este dispositivo y en nuestros servidores. Las compras no se reembolsan. No se puede deshacer.",
                "アカウント、進行状況、ゴールド、ジェム、コスチューム、フレンドリストを、この端末とサーバーから完全に削除します。購入の返金はありません。この操作は取り消せません。",
                "계정, 진행 상황, 골드, 젬, 코스튬, 친구 목록이 이 기기와 서버에서 영구적으로 삭제됩니다. 구매는 환불되지 않습니다. 되돌릴 수 없습니다.",
                "Dein Konto, Fortschritt, Gold, Edelsteine, Kostüme und deine Freundesliste werden auf diesem Gerät und unseren Servern endgültig gelöscht. Käufe werden nicht erstattet. Das lässt sich nicht rückgängig machen." },
            ["DELETE"] = new[] { "SİL", "删除", "ELIMINAR", "削除", "삭제", "LÖSCHEN" },
            ["TAP AGAIN TO DELETE"] = new[] { "SİLMEK İÇİN TEKRAR DOKUN", "再次点按以删除", "TOCA OTRA VEZ PARA ELIMINAR", "もう一度タップして削除", "다시 탭하면 삭제", "ZUM LÖSCHEN ERNEUT TIPPEN" },
            ["Deleting..."] = new[] { "Siliniyor...", "正在删除...", "Eliminando...", "削除しています...", "삭제 중...", "Wird gelöscht..." },
            ["The deletion could not be finished. Your progress on this device was kept. Check your connection and try again, or use yilkgames.com/account-deletion."] = new[] {
                "Silme tamamlanamadı. Bu cihazdaki ilerlemen duruyor. Bağlantını kontrol edip tekrar dene ya da yilkgames.com/account-deletion adresini kullan.",
                "删除未能完成。本设备上的进度已保留。请检查网络后重试，或访问 yilkgames.com/account-deletion。",
                "No se pudo completar la eliminación. Tu progreso en este dispositivo se conserva. Revisa tu conexión e inténtalo de nuevo, o usa yilkgames.com/account-deletion.",
                "削除を完了できませんでした。この端末の進行状況は残っています。接続を確認してもう一度試すか、yilkgames.com/account-deletion をご利用ください。",
                "삭제를 완료하지 못했습니다. 이 기기의 진행 상황은 유지됩니다. 연결을 확인하고 다시 시도하거나 yilkgames.com/account-deletion을 이용하세요.",
                "Das Löschen konnte nicht abgeschlossen werden. Dein Fortschritt auf diesem Gerät ist noch da. Prüfe die Verbindung und versuche es erneut, oder nutze yilkgames.com/account-deletion." },
            ["Your account and its data were deleted."] = new[] { "Hesabın ve verileri silindi.", "您的账户及其数据已删除。", "Tu cuenta y sus datos se han eliminado.", "アカウントとデータを削除しました。", "계정과 데이터가 삭제되었습니다.", "Dein Konto und seine Daten wurden gelöscht." },

            // ── Purchase notice (PurchaseNoticeUI): a store order whose receipt did not validate
            ["PURCHASE NOT VERIFIED"] = new[] { "SATIN ALMA DOĞRULANAMADI", "购买未能验证", "COMPRA NO VERIFICADA", "購入を確認できませんでした", "구매를 확인할 수 없음", "KAUF NICHT BESTÄTIGT" },
            ["We couldn't verify this purchase, so no gems were added. If you were charged, contact us through the game's Google Play page."] = new[] { "Bu satın alma doğrulanamadı, bu yüzden gem eklenmedi. Ücret alındıysa oyunun Google Play sayfasından bize ulaşın.", "无法验证此次购买，因此未添加宝石。如果您已被扣款，请通过游戏的 Google Play 页面联系我们。", "No pudimos verificar esta compra, así que no se añadieron gemas. Si se te cobró, contáctanos desde la página del juego en Google Play.", "この購入を確認できなかったため、ジェムは追加されていません。請求された場合は、ゲームのGoogle Playページからお問い合わせください。", "이 구매를 확인할 수 없어 젬이 추가되지 않았습니다. 요금이 청구되었다면 게임의 Google Play 페이지를 통해 문의해 주세요.", "Wir konnten diesen Kauf nicht bestätigen, daher wurden keine Edelsteine gutgeschrieben. Falls dir etwas berechnet wurde, kontaktiere uns über die Google-Play-Seite des Spiels." },
            ["OK"] = new[] { "TAMAM", "确定", "ACEPTAR", "OK", "확인", "OK" },

            // ── Leaderboard ──────────────────────────────────────────────────
            ["REFRESH"]          = new[] { "YENİLE", "刷新", "ACTUALIZAR", "更新", "새로고침", "AKTUALISIEREN" },
            ["Loading..."]       = new[] { "Yükleniyor...", "加载中...", "Cargando...", "読み込み中...", "로딩 중...", "Wird geladen..." },
            ["Can't reach online services — check your connection."] = new[] { "Online servislere ulaşılamıyor — bağlantını kontrol et.", "无法连接在线服务 — 请检查你的网络连接。", "No se puede acceder a los servicios en línea — comprueba tu conexión.", "オンラインサービスに接続できません — 接続を確認してください。", "온라인 서비스에 연결할 수 없습니다 — 연결 상태를 확인하세요.", "Online-Dienste nicht erreichbar — überprüfe deine Verbindung." },
            ["No trophies yet — play an online match to show up here!"] = new[] { "Henüz kupa yok — burada görünmek için bir online maç oyna!", "还没有奖杯 — 打一场在线对战即可上榜！", "Aún no hay trofeos — ¡juega una partida en línea para aparecer aquí!", "まだトロフィーがありません — オンライン対戦をプレイしてここに表示させよう！", "아직 트로피가 없습니다 — 온라인 대전을 플레이하면 여기에 표시됩니다!", "Noch keine Pokale — spiele ein Online-Match, um hier zu erscheinen!" },
            ["Your rank: #{0}   •   {1} trophies   •   {2}"] = new[] { "Sıralaman: #{0}   •   {1} kupa   •   {2}", "你的排名：#{0}   •   {1} 奖杯   •   {2}", "Tu posición: #{0}   •   {1} trofeos   •   {2}", "あなたの順位: #{0}   •   {1}トロフィー   •   {2}", "내 순위: #{0}   •   {1} 트로피   •   {2}", "Dein Rang: #{0}   •   {1} Pokale   •   {2}" },
            ["No ranked trophies yet   •   Local: {0} trophies"] = new[] { "Henüz dereceli kupan yok   •   Yerel: {0} kupa", "还没有排位奖杯   •   本地：{0} 奖杯", "Aún sin trofeos clasificatorios   •   Local: {0} trofeos", "ランク戦のトロフィーはまだありません   •   ローカル: {0}トロフィー", "아직 랭크 트로피가 없습니다   •   로컬: {0} 트로피", "Noch keine gewerteten Pokale   •   Lokal: {0} Pokale" },
            ["Player"]           = new[] { "Oyuncu", "玩家", "Jugador", "プレイヤー", "플레이어", "Spieler" },

            // ── Social ───────────────────────────────────────────────────────
            ["YOUR ID: ..."]     = new[] { "SENİN ID'N: ...", "你的ID：...", "TU ID: ...", "あなたのID: ...", "내 ID: ...", "DEINE ID: ..." },
            ["YOUR ID: —"]       = new[] { "SENİN ID'N: —", "你的ID：—", "TU ID: —", "あなたのID: —", "내 ID: —", "DEINE ID: —" },
            ["YOUR ID: {0}"]     = new[] { "SENİN ID'N: {0}", "你的ID：{0}", "TU ID: {0}", "あなたのID: {0}", "내 ID: {0}", "DEINE ID: {0}" },
            ["Copied!"]          = new[] { "Kopyalandı!", "已复制！", "¡Copiado!", "コピーしました！", "복사됨!", "Kopiert!" },
            ["Sending..."]       = new[] { "Gönderiliyor...", "发送中...", "Enviando...", "送信中...", "전송 중...", "Wird gesendet..." },
            ["Request sent!"]    = new[] { "İstek gönderildi!", "请求已发送！", "¡Solicitud enviada!", "リクエストを送信しました！", "요청을 보냈습니다!", "Anfrage gesendet!" },
            ["Friends system is currently unavailable."] = new[] { "Arkadaş sistemi şu an kullanılamıyor.", "好友系统当前不可用。", "El sistema de amigos no está disponible en este momento.", "現在フレンドシステムは利用できません。", "현재 친구 시스템을 사용할 수 없습니다.", "Das Freundesystem ist derzeit nicht verfügbar." },
            ["No pending requests."] = new[] { "Bekleyen davet yok.", "没有待处理的请求。", "No hay solicitudes pendientes.", "保留中のリクエストはありません。", "대기 중인 요청이 없습니다.", "Keine ausstehenden Anfragen." },
            ["You don't have any friends yet — add one by ID!"] = new[] { "Henüz arkadaşın yok — ID ile ekle!", "你还没有好友 — 通过ID添加一个吧！", "Aún no tienes amigos — ¡añade uno por ID!", "まだフレンドがいません — IDで追加しよう！", "아직 친구가 없습니다 — ID로 친구를 추가하세요!", "Du hast noch keine Freunde — füge einen per ID hinzu!" },
            ["Wants to add you as a friend"] = new[] { "Seni arkadaş olarak eklemek istiyor", "想添加你为好友", "Quiere añadirte como amigo", "あなたをフレンドに追加したがっています", "친구로 추가하고 싶어합니다", "Möchte dich als Freund hinzufügen" },
            ["In Match"]         = new[] { "Maçta", "对战中", "En partida", "対戦中", "대전 중", "Im Match" },
            ["Online"]           = new[] { "Çevrimiçi", "在线", "En línea", "オンライン", "온라인", "Online" },
            ["Away"]             = new[] { "Uzakta", "离开", "Ausente", "離席中", "자리 비움", "Abwesend" },
            ["Offline"]          = new[] { "Çevrimdışı", "离线", "Sin conexión", "オフライン", "오프라인", "Offline" },
            ["{0}  •  {1} trophies"] = new[] { "{0}  •  {1} kupa", "{0}  •  {1} 奖杯", "{0}  •  {1} trofeos", "{0}  •  {1}トロフィー", "{0}  •  {1} 트로피", "{0}  •  {1} Pokale" },
            ["ACCEPT"]           = new[] { "KABUL", "接受", "ACEPTAR", "承認", "수락", "ANNEHMEN" },
            ["DECLINE"]          = new[] { "REDDET", "拒绝", "RECHAZAR", "拒否", "거절", "ABLEHNEN" },
            ["INVITE TO GAME"]   = new[] { "OYUNA DAVET ET", "邀请对战", "INVITAR A JUGAR", "ゲームに招待", "게임에 초대", "ZUM SPIEL EINLADEN" },
            ["ARE YOU SURE?"]    = new[] { "EMİN MİSİN?", "确定吗？", "¿SEGURO?", "本当に？", "정말요?", "BIST DU SICHER?" },
            ["REMOVE"]           = new[] { "ÇIKAR", "移除", "ELIMINAR", "削除", "삭제", "ENTFERNEN" },
            ["COPY"]             = new[] { "KOPYALA", "复制", "COPIAR", "コピー", "복사", "KOPIEREN" },
            ["FRIENDS"]          = new[] { "ARKADAŞLAR", "好友", "AMIGOS", "フレンド", "친구", "FREUNDE" },
            ["REQUESTS"]         = new[] { "DAVETLER", "请求", "SOLICITUDES", "リクエスト", "요청", "ANFRAGEN" },
            ["Friend's ID (Name#1234)"] = new[] { "Arkadaşının ID'si (Ad#1234)", "好友ID（名字#1234）", "ID de tu amigo (Nombre#1234)", "フレンドのID（名前#1234）", "친구 ID (이름#1234)", "Freundes-ID (Name#1234)" },
            ["ADD"]              = new[] { "EKLE", "添加", "AÑADIR", "追加", "추가", "HINZUFÜGEN" },

            // ── Login screen ─────────────────────────────────────────────────
            ["Connecting with Google..."] = new[] { "Google ile bağlanılıyor...", "正在连接谷歌...", "Conectando con Google...", "Googleに接続中...", "Google에 연결 중...", "Verbindung mit Google wird hergestellt..." },
            ["Google sign-in failed."] = new[] { "Google girişi başarısız oldu.", "谷歌登录失败。", "Error al iniciar sesión con Google.", "Googleログインに失敗しました。", "Google 로그인에 실패했습니다.", "Google-Anmeldung fehlgeschlagen." },
            ["Sign in with your account to continue"] = new[] { "Devam etmek için hesabınla giriş yap", "登录你的账户以继续", "Inicia sesión con tu cuenta para continuar", "続けるにはアカウントでサインインしてください", "계속하려면 계정으로 로그인하세요", "Melde dich mit deinem Konto an, um fortzufahren" },
            ["CONTINUE WITH GOOGLE"] = new[] { "GOOGLE İLE DEVAM ET", "使用谷歌继续", "CONTINUAR CON GOOGLE", "Googleで続ける", "Google로 계속하기", "MIT GOOGLE FORTFAHREN" },
            ["SIGN IN WITH COSMIC ID"] = new[] { "COSMIC ID İLE GİRİŞ", "使用Cosmic ID登录", "INICIAR SESIÓN CON COSMIC ID", "Cosmic IDでサインイン", "Cosmic ID로 로그인", "MIT COSMIC ID ANMELDEN" },
            ["CONTINUE AS GUEST (TEST)"] = new[] { "MİSAFİR OLARAK DEVAM (TEST)", "以访客身份继续（测试）", "CONTINUAR COMO INVITADO (PRUEBA)", "ゲストとして続ける（テスト）", "게스트로 계속하기 (테스트)", "ALS GAST FORTFAHREN (TEST)" },

            // ── Login panel (Cosmic ID) ─────────────────────────────────────
            ["LINK YOUR ACCOUNT"] = new[] { "HESABINI BAĞLA", "绑定账户", "VINCULAR TU CUENTA", "アカウントを連携", "계정 연결", "KONTO VERKNÜPFEN" },
            ["SIGN IN"]          = new[] { "GİRİŞ", "登录", "INICIAR SESIÓN", "サインイン", "로그인", "ANMELDEN" },
            ["Linking an account keeps your progress saved and\nlets you continue from other devices."] = new[] {
                "Hesap bağlarsan ilerlemen hesabında saklanır ve\nbaşka cihazlardan da devam edebilirsin.",
                "绑定账户可保存你的游戏进度，\n并支持在其他设备上继续游戏。",
                "Vincular una cuenta guarda tu progreso y\nte permite continuar desde otros dispositivos.",
                "アカウントを連携すると進行状況が保存され、\n他のデバイスからも続きをプレイできます。",
                "계정을 연결하면 진행 상황이 저장되고\n다른 기기에서도 이어서 플레이할 수 있습니다.",
                "Durch die Kontoverknüpfung wird dein Fortschritt gespeichert und\ndu kannst auf anderen Geräten fortfahren." },
            ["Sign in to your account to continue\nor create a new one."] = new[] {
                "Devam etmek için hesabına gir\nveya yeni bir hesap oluştur.",
                "登录你的账户以继续，\n或创建一个新账户。",
                "Inicia sesión en tu cuenta para continuar\no crea una nueva.",
                "続けるにはアカウントにサインインするか、\n新しいアカウントを作成してください。",
                "계속하려면 계정에 로그인하거나\n새 계정을 만드세요.",
                "Melde dich an, um fortzufahren,\noder erstelle ein neues Konto." },
            ["Username"]         = new[] { "Kullanıcı adı", "用户名", "Usuario", "ユーザー名", "사용자 이름", "Benutzername" },
            ["Password"]         = new[] { "Şifre", "密码", "Contraseña", "パスワード", "비밀번호", "Passwort" },
            ["CREATE NEW ACCOUNT"] = new[] { "YENİ HESAP OLUŞTUR", "创建新账户", "CREAR NUEVA CUENTA", "新規アカウント作成", "새 계정 만들기", "NEUES KONTO ERSTELLEN" },
            ["A new account inherits your progress on this device as-is."] = new[] { "Yeni hesap, bu cihazdaki ilerlemeni olduğu gibi devralır.", "新账户将直接继承此设备上的游戏进度。", "Una cuenta nueva hereda tu progreso en este dispositivo tal cual.", "新しいアカウントは、このデバイスの進行状況をそのまま引き継ぎます。", "새 계정은 이 기기의 진행 상황을 그대로 이어받습니다.", "Ein neues Konto übernimmt deinen Fortschritt auf diesem Gerät unverändert." },
            ["FILL TEST CREDENTIALS"] = new[] { "TEST BİLGİLERİYLE DOLDUR", "填充测试信息", "RELLENAR CREDENCIALES DE PRUEBA", "テスト情報を入力", "테스트 정보 입력", "TEST-ANMELDEDATEN AUSFÜLLEN" },
            ["AuthManager not found."] = new[] { "AuthManager bulunamadı.", "未找到AuthManager。", "No se encontró AuthManager.", "AuthManagerが見つかりません。", "AuthManager를 찾을 수 없습니다.", "AuthManager nicht gefunden." },
            ["Username and password required."] = new[] { "Kullanıcı adı ve şifre gerekli.", "需要用户名和密码。", "Se requiere usuario y contraseña.", "ユーザー名とパスワードが必要です。", "사용자 이름과 비밀번호가 필요합니다.", "Benutzername und Passwort erforderlich." },
            ["Signing in..."]    = new[] { "Giriş yapılıyor...", "正在登录...", "Iniciando sesión...", "サインイン中...", "로그인 중...", "Anmeldung läuft..." },
            ["Creating account..."] = new[] { "Hesap oluşturuluyor...", "正在创建账户...", "Creando cuenta...", "アカウントを作成中...", "계정 생성 중...", "Konto wird erstellt..." },

            // ── Friend lobby (private match) ────────────────────────────────
            ["Setting up session..."] = new[] { "Oturum kuruluyor...", "正在建立会话...", "Configurando sesión...", "セッションを準備中...", "세션 설정 중...", "Sitzung wird eingerichtet..." },
            ["Couldn't set up the session, try again."] = new[] { "Oturum kurulamadı, tekrar dene.", "无法建立会话，请重试。", "No se pudo configurar la sesión, inténtalo de nuevo.", "セッションを準備できませんでした。もう一度お試しください。", "세션을 설정할 수 없습니다. 다시 시도하세요.", "Sitzung konnte nicht eingerichtet werden, versuche es erneut." },
            ["Invite sent, waiting for {0}..."] = new[] { "Davet gönderildi, {0} bekleniyor...", "邀请已发送，正在等待 {0}...", "Invitación enviada, esperando a {0}...", "招待を送信しました。{0}を待っています...", "초대를 보냈습니다. {0}님을 기다리는 중...", "Einladung gesendet, warte auf {0}..." },
            ["Couldn't send invite: {0}"] = new[] { "Davet gönderilemedi: {0}", "邀请发送失败：{0}", "No se pudo enviar la invitación: {0}", "招待を送信できませんでした: {0}", "초대를 보낼 수 없습니다: {0}", "Einladung konnte nicht gesendet werden: {0}" },
            ["Waiting for host to start..."] = new[] { "Host'un başlatması bekleniyor...", "等待房主开始...", "Esperando a que el anfitrión inicie...", "ホストの開始を待っています...", "호스트가 시작하기를 기다리는 중...", "Warte darauf, dass der Host startet..." },
            ["Waiting..."]       = new[] { "Bekleniyor...", "等待中...", "Esperando...", "待機中...", "대기 중...", "Warten..." },
            ["Opponent"]         = new[] { "Rakip", "对手", "Oponente", "対戦相手", "상대", "Gegner" },
            ["Ready! You can start the match."] = new[] { "Hazır! Maçı başlatabilirsin.", "准备就绪！你可以开始对战了。", "¡Listo! Puedes iniciar la partida.", "準備完了！対戦を開始できます。", "준비 완료! 대전을 시작할 수 있습니다.", "Bereit! Du kannst das Match starten." },
            ["Cancelling..."]    = new[] { "İptal ediliyor...", "正在取消...", "Cancelando...", "キャンセル中...", "취소 중...", "Wird abgebrochen..." },
            ["PRIVATE MATCH"]    = new[] { "ÖZEL MAÇ", "私人对战", "PARTIDA PRIVADA", "プライベートマッチ", "비공개 대전", "PRIVATES MATCH" },
            ["Friendly match — trophies unaffected"] = new[] { "Dostluk maçı — kupa değişmez", "友谊赛 — 不影响奖杯", "Partida amistosa — no afecta a los trofeos", "フレンドリーマッチ — トロフィーは変動しません", "친선 경기 — 트로피에 영향 없음", "Freundschaftsspiel — Pokale bleiben unverändert" },
            ["OPPONENT"]         = new[] { "RAKİP", "对手", "OPONENTE", "対戦相手", "상대", "GEGNER" },
            ["START"]            = new[] { "BAŞLAT", "开始", "INICIAR", "開始", "시작", "START" },
            ["CANCEL"]           = new[] { "İPTAL", "取消", "CANCELAR", "キャンセル", "취소", "ABBRECHEN" },

            // ── Online lobby (Quick Match) ──────────────────────────────────
            ["Cosmic Arena"] = new[] { "Kozmik Arena", "宇宙竞技场", "Arena cósmica", "コズミックアリーナ", "코스믹 아레나", "Kosmische Arena" },
            ["Twin Worlds"]  = new[] { "İkiz Dünyalar", "双子星", "Mundos gemelos", "ツインワールド", "쌍둥이 행성", "Zwillingswelten" },
            ["Triple Orbit"] = new[] { "Üçlü Yörünge", "三重轨道", "Triple órbita", "トリプルオービット", "삼중 궤도", "Dreifach-Orbit" },
            ["OPPONENTS"]    = new[] { "RAKİPLER", "对手", "RIVALES", "対戦相手", "상대", "GEGNER" },
            ["You against 1 bot"] = new[] { "Sen ve 1 bot", "你对战1个机器人", "Tú contra 1 bot", "あなた対ボット1体", "나 대 봇 1", "Du gegen 1 Bot" },
            ["You against {0} bots"] = new[] { "Sen ve {0} bot", "你对战{0}个机器人", "Tú contra {0} bots", "あなた対ボット{0}体", "나 대 봇 {0}", "Du gegen {0} Bots" },
            ["PLAY AGAIN"]   = new[] { "TEKRAR OYNA", "再来一局", "JUGAR DE NUEVO", "もう一度", "다시 하기", "NOCHMAL SPIELEN" },
            ["Free Camera"]  = new[] { "Serbest Kamera", "自由视角", "Cámara libre", "フリーカメラ", "자유 카메라", "Freie Kamera" },
            ["MATCH OVER"]   = new[] { "MAÇ BİTTİ", "比赛结束", "FIN DE LA PARTIDA", "試合終了", "경기 종료", "SPIEL VORBEI" },
            ["LOBBY"] = new[] { "LOBİ", "大厅", "SALA", "ロビー", "로비", "LOBBY" },
            ["CREATE LOBBY"] = new[] { "LOBİ OLUŞTUR", "创建大厅", "CREAR SALA", "ロビーを作成", "로비 생성", "LOBBY ERSTELLEN" },
            ["SELECT MAP"] = new[] { "HARİTA SEÇ", "选择地图", "SELECCIONAR MAPA", "マップを選択", "맵 선택", "KARTE WÄHLEN" },
            ["GAME MODE"] = new[] { "OYUN MODU", "游戏模式", "MODO DE JUEGO", "ゲームモード", "게임 모드", "SPIELMODUS" },
            ["START GAME"] = new[] { "OYUNU BAŞLAT", "开始游戏", "INICIAR PARTIDA", "ゲーム開始", "게임 시작", "SPIEL STARTEN" },
            ["Bot Count (Test)"] = new[] { "Bot Sayısı (Test)", "机器人数量（测试）", "Número de bots (prueba)", "ボット数（テスト）", "봇 수 (테스트)", "Bot-Anzahl (Test)" },
            ["ONLINE"] = new[] { "ÇEVRİMİÇİ", "在线", "EN LÍNEA", "オンライン", "온라인", "ONLINE" },
            ["Searching for opponent..."] = new[] { "Rakip aranıyor...", "正在寻找对手...", "Buscando oponente...", "対戦相手を探しています...", "상대를 찾는 중...", "Suche nach Gegner..." },
            ["Matchmaking failed, try again."] = new[] { "Eşleşme başarısız, tekrar dene.", "匹配失败，请重试。", "Error al emparejar, inténtalo de nuevo.", "マッチングに失敗しました。もう一度お試しください。", "매칭에 실패했습니다. 다시 시도하세요.", "Matchmaking fehlgeschlagen, versuche es erneut." },
            ["Waiting for opponent..."] = new[] { "Rakip bekleniyor...", "等待对手中...", "Esperando oponente...", "対戦相手を待っています...", "상대를 기다리는 중...", "Warte auf Gegner..." },
            ["Waiting for opponent... ({0})"] = new[] { "Rakip bekleniyor... ({0})", "等待对手中...（{0}）", "Esperando oponente... ({0})", "対戦相手を待っています...（{0}）", "상대를 기다리는 중... ({0})", "Warte auf Gegner... ({0})" },
            ["No opponent found - starting against a bot"] = new[] { "Rakip bulunamadı - bota karşı başlıyor", "未找到对手 - 将与机器人对战", "No se encontró oponente: empieza contra un bot", "対戦相手が見つかりません - ボットと対戦します", "상대를 찾지 못했습니다 - 봇과 대전합니다", "Kein Gegner gefunden - Start gegen einen Bot" },
            ["Opponent found, starting..."] = new[] { "Rakip bulundu, başlatılıyor...", "已找到对手，正在开始...", "Oponente encontrado, iniciando...", "対戦相手が見つかりました。開始しています...", "상대를 찾았습니다. 시작하는 중...", "Gegner gefunden, wird gestartet..." },
            ["QUICK MATCH — RANKED"] = new[] { "HIZLI EŞLEŞME — DERECELİ", "快速匹配 — 排位", "PARTIDA RÁPIDA — CLASIFICATORIA", "クイックマッチ — ランク戦", "빠른 대전 — 랭크전", "SCHNELLES SPIEL — GEWERTET" },
            ["Win +30 trophies  •  Loss −20 trophies"] = new[] { "Galibiyet +30 kupa  •  Mağlubiyet −20 kupa", "胜利 +30 奖杯  •  失败 −20 奖杯", "Victoria +30 trofeos  •  Derrota −20 trofeos", "勝利で+30トロフィー  •  敗北で−20トロフィー", "승리 시 +30 트로피  •  패배 시 −20 트로피", "Sieg +30 Pokale  •  Niederlage −20 Pokale" },
            ["Send an invite from the SOCIAL panel to play\nwith a friend — friendly match, trophies unaffected."] = new[] {
                "Arkadaşınla oynamak için SOSYAL panelinden\ndavet gönder — dostluk maçı, kupa değişmez.",
                "在社交面板中发送邀请即可\n与好友对战 — 友谊赛，不影响奖杯。",
                "Envía una invitación desde el panel SOCIAL para jugar\ncon un amigo — partida amistosa, no afecta a los trofeos.",
                "フレンドと遊ぶにはSOCIALパネルから\n招待を送ってください — フレンドリーマッチ、トロフィーは変動しません。",
                "친구와 플레이하려면 소셜 패널에서\n초대를 보내세요 — 친선 경기, 트로피에 영향 없음.",
                "Sende eine Einladung über das SOZIAL-Panel, um mit\neinem Freund zu spielen — Freundschaftsspiel, Pokale bleiben unverändert." },

            // ── Invite popup ─────────────────────────────────────────────────
            ["A friend"]         = new[] { "Bir arkadaşın", "一位好友", "Un amigo", "フレンド", "친구", "Ein Freund" },
            ["{0} invited you to a match!"] = new[] { "{0} seni maça davet etti!", "{0} 邀请你进行对战！", "¡{0} te ha invitado a una partida!", "{0}があなたを対戦に招待しました！", "{0}님이 대전에 초대했습니다!", "{0} hat dich zu einem Match eingeladen!" },
            ["This invite is no longer valid."] = new[] { "Davet artık geçerli değil.", "该邀请已失效。", "Esta invitación ya no es válida.", "この招待は無効になりました。", "이 초대는 더 이상 유효하지 않습니다.", "Diese Einladung ist nicht mehr gültig." },
            ["JOIN"]             = new[] { "KATIL", "加入", "UNIRSE", "参加", "참가", "BEITRETEN" },

            // ── In-game menu (ESC pause menu) ───────────────────────────────
            ["GAME MENU"]        = new[] { "OYUN MENÜSÜ", "游戏菜单", "MENÚ DEL JUEGO", "ゲームメニュー", "게임 메뉴", "SPIELMENÜ" },
            ["Resume"]           = new[] { "Devam Et", "继续", "Reanudar", "再開", "계속하기", "Fortsetzen" },
            ["Settings"]         = new[] { "Ayarlar", "设置", "Ajustes", "設定", "설정", "Einstellungen" },
            ["Return to Main Menu"] = new[] { "Ana Menüye Dön", "返回主菜单", "Volver al menú principal", "メインメニューに戻る", "메인 메뉴로 돌아가기", "Zurück zum Hauptmenü" },
            ["Audio"]            = new[] { "Ses", "音频", "Audio", "サウンド", "오디오", "Audio" },
            ["Graphics"]         = new[] { "Grafik", "画面", "Gráficos", "グラフィック", "그래픽", "Grafik" },
            ["Controls"]         = new[] { "Kontroller", "操作", "Controles", "操作設定", "조작", "Steuerung" },
            ["← Back"]           = new[] { "← Geri", "← 返回", "← Atrás", "← 戻る", "← 뒤로", "← Zurück" },
            ["SFX"]              = new[] { "Efektler", "音效", "Efectos", "効果音", "효과음", "Effekte" },
            ["Apply"]            = new[] { "Uygula", "应用", "Aplicar", "適用", "적용", "Übernehmen" },
            ["Click a button, then press the new key (Esc to cancel)"] = new[] { "Bir butona tıkla, sonra yeni tuşa bas (iptal için Esc)", "点击一个按钮，然后按下新按键（按Esc取消）", "Haz clic en un botón y luego pulsa la nueva tecla (Esc para cancelar)", "ボタンをクリックしてから新しいキーを押してください（Escでキャンセル）", "버튼을 클릭한 후 새 키를 누르세요 (취소하려면 Esc)", "Klicke auf eine Schaltfläche und drücke dann die neue Taste (Esc zum Abbrechen)" },

            // ── Reward toasts ────────────────────────────────────────────────
            ["Achievement: {0}"] = new[] { "Başarım: {0}", "成就：{0}", "Logro: {0}", "実績: {0}", "업적: {0}", "Erfolg: {0}" },
            ["Level Up!"]        = new[] { "Seviye Atladın!", "升级了！", "¡Subiste de nivel!", "レベルアップ！", "레벨 업!", "Level-Aufstieg!" },
            ["Prestige!"]        = new[] { "Prestij!", "威望提升！", "¡Prestigio!", "プレステージ！", "프레스티지!", "Prestige!" },
            ["New prestige rank: {0}"] = new[] { "Yeni prestij seviyesi: {0}", "新威望等级：{0}", "Nuevo rango de prestigio: {0}", "新しいプレステージランク: {0}", "새 프레스티지 등급: {0}", "Neuer Prestige-Rang: {0}" },
            ["+ Costume"]        = new[] { "+ Kostüm", "+ 装扮", "+ Disfraz", "+ コスチューム", "+ 코스튬", "+ Kostüm" },
            ["{0} Chest Opened"] = new[] { "{0} Sandık Açıldı", "{0}宝箱已开启", "Cofre {0} Abierto", "{0}チェストを開封", "{0} 상자 개봉", "{0}-Truhe geöffnet" },
            ["{0}-Day Login Streak!"] = new[] { "{0} Günlük Giriş Serisi!", "连续登录{0}天！", "¡Racha de inicio de sesión de {0} días!", "{0}日連続ログイン！", "{0}일 연속 로그인!", "{0}-Tage-Login-Serie!" },

            // ── Auth errors ──────────────────────────────────────────────────
            ["Not available on this platform."] = new[] { "Bu platformda kullanılamıyor.", "此平台不可用。", "No disponible en esta plataforma.", "このプラットフォームでは利用できません。", "이 플랫폼에서는 사용할 수 없습니다.", "Auf dieser Plattform nicht verfügbar." },
            ["Platform sign-in couldn't be completed."] = new[] { "Platform girişi tamamlanamadı.", "平台登录未能完成。", "No se pudo completar el inicio de sesión de la plataforma.", "プラットフォームサインインを完了できませんでした。", "플랫폼 로그인을 완료할 수 없습니다.", "Plattform-Anmeldung konnte nicht abgeschlossen werden." },
            ["Couldn't switch accounts: {0}"] = new[] { "Hesap değiştirilemedi: {0}", "无法切换账户：{0}", "No se pudo cambiar de cuenta: {0}", "アカウントを切り替えられませんでした: {0}", "계정을 전환할 수 없습니다: {0}", "Konto konnte nicht gewechselt werden: {0}" },
            ["Couldn't reach the server: {0}"] = new[] { "Sunucuya ulaşılamadı: {0}", "无法连接服务器：{0}", "No se pudo contactar con el servidor: {0}", "サーバーに接続できませんでした: {0}", "서버에 연결할 수 없습니다: {0}", "Server konnte nicht erreicht werden: {0}" },
            ["Unexpected error: {0}"] = new[] { "Beklenmeyen hata: {0}", "意外错误：{0}", "Error inesperado: {0}", "予期しないエラー: {0}", "예기치 않은 오류: {0}", "Unerwarteter Fehler: {0}" },
            ["Username must be 3-20 characters."] = new[] { "Kullanıcı adı 3-20 karakter olmalı.", "用户名长度必须为3-20个字符。", "El usuario debe tener entre 3 y 20 caracteres.", "ユーザー名は3〜20文字である必要があります。", "사용자 이름은 3~20자여야 합니다.", "Benutzername muss 3-20 Zeichen lang sein." },
            ["Password must be 8-30 characters."] = new[] { "Şifre 8-30 karakter olmalı.", "密码长度必须为8-30个字符。", "La contraseña debe tener entre 8 y 30 caracteres.", "パスワードは8〜30文字である必要があります。", "비밀번호는 8~30자여야 합니다.", "Passwort muss 8-30 Zeichen lang sein." },

            // ── Network status banner ───────────────────────────────────────
            ["Connection lost, reconnecting... (attempt {0}/{1})"] = new[] { "Bağlantı koptu, yeniden bağlanılıyor... (deneme {0}/{1})", "连接已断开，正在重新连接...（第{0}/{1}次尝试）", "Conexión perdida, reconectando... (intento {0}/{1})", "接続が切断されました。再接続中...（試行 {0}/{1}）", "연결이 끊겼습니다. 재연결 중... (시도 {0}/{1})", "Verbindung verloren, erneute Verbindung wird hergestellt... (Versuch {0}/{1})" },
            ["Connection lost, reconnecting..."] = new[] { "Bağlantı koptu, yeniden bağlanılıyor...", "连接已断开，正在重新连接...", "Conexión perdida, reconectando...", "接続が切断されました。再接続中...", "연결이 끊겼습니다. 재연결 중...", "Verbindung verloren, erneute Verbindung wird hergestellt..." },
            ["Host changed, reconnecting..."] = new[] { "Host değişti, yeniden bağlanılıyor...", "房主已更换，正在重新连接...", "El anfitrión ha cambiado, reconectando...", "ホストが変更されました。再接続中...", "호스트가 변경되었습니다. 재연결 중...", "Host gewechselt, erneute Verbindung wird hergestellt..." },
            ["Match could not be restored."] = new[] { "Maç geri yüklenemedi.", "无法恢复对战。", "No se pudo restaurar la partida.", "対戦を復元できませんでした。", "대전을 복원할 수 없습니다.", "Match konnte nicht wiederhergestellt werden." },
            ["Connection lost completely."] =new[] { "Bağlantı tamamen kesildi.", "连接已完全中断。", "Se ha perdido la conexión por completo.", "接続が完全に切断されました。", "연결이 완전히 끊겼습니다.", "Verbindung vollständig unterbrochen." },
            ["Opponent didn't return, match is ending..."] = new[] { "Rakip geri dönmedi, maç sona eriyor...", "对手未返回，对战即将结束...", "El oponente no regresó, la partida está terminando...", "対戦相手が戻りませんでした。対戦を終了します...", "상대가 돌아오지 않아 대전을 종료합니다...", "Gegner ist nicht zurückgekehrt, Match wird beendet..." },
            ["Opponent disconnected, waiting for reconnect..."] = new[] { "Rakip bağlantısı koptu, yeniden bağlanması bekleniyor...", "对手已断线，等待重新连接...", "El oponente se desconectó, esperando reconexión...", "対戦相手の接続が切断されました。再接続を待っています...", "상대의 연결이 끊겼습니다. 재연결을 기다리는 중...", "Gegner getrennt, warte auf Wiederverbindung..." },

            // ── Friends errors ───────────────────────────────────────────────
            ["Enter an ID."]     = new[] { "Bir ID gir.", "请输入ID。", "Introduce un ID.", "IDを入力してください。", "ID를 입력하세요.", "Gib eine ID ein." },
            ["No player found with this ID."] = new[] { "Bu ID ile bir oyuncu bulunamadı.", "未找到该ID对应的玩家。", "No se encontró ningún jugador con este ID.", "このIDのプレイヤーが見つかりません。", "이 ID를 가진 플레이어를 찾을 수 없습니다.", "Kein Spieler mit dieser ID gefunden." },
            ["This player is already your friend or a request was already sent."] = new[] { "Bu oyuncu zaten arkadaşın veya istek zaten gönderilmiş.", "该玩家已是你的好友，或请求已发送。", "Este jugador ya es tu amigo o ya se envió una solicitud.", "このプレイヤーはすでにフレンドか、リクエストが送信済みです。", "이 플레이어는 이미 친구이거나 요청이 이미 전송되었습니다.", "Dieser Spieler ist bereits dein Freund oder eine Anfrage wurde bereits gesendet." },
            ["You can't add yourself."] = new[] { "Kendini ekleyemezsin.", "不能添加你自己。", "No puedes añadirte a ti mismo.", "自分自身は追加できません。", "자기 자신은 추가할 수 없습니다.", "Du kannst dich nicht selbst hinzufügen." },
            ["This player is blocked."] = new[] { "Bu oyuncu engellenmiş.", "该玩家已被屏蔽。", "Este jugador está bloqueado.", "このプレイヤーはブロックされています。", "이 플레이어는 차단되었습니다.", "Dieser Spieler ist blockiert." },
            ["That ID doesn't look right."] = new[] { "Bu ID geçerli görünmüyor.", "该ID格式不正确。", "Ese ID no parece correcto.", "そのIDは正しくないようです。", "해당 ID가 올바르지 않습니다.", "Diese ID sieht nicht richtig aus." },
            ["No connection — check your internet."] = new[] { "Bağlantı yok — internetini kontrol et.", "无连接 — 请检查网络。", "Sin conexión — comprueba tu internet.", "接続がありません — インターネットを確認してください。", "연결 없음 — 인터넷을 확인하세요.", "Keine Verbindung — prüfe dein Internet." },
            ["Couldn't complete that — please try again."] = new[] { "İşlem tamamlanamadı — lütfen tekrar dene.", "操作未能完成 — 请重试。", "No se pudo completar — inténtalo de nuevo.", "完了できませんでした — もう一度お試しください。", "완료하지 못했습니다 — 다시 시도해 주세요.", "Konnte nicht abgeschlossen werden — bitte erneut versuchen." },
            ["Action failed: {0}"] = new[] { "İşlem başarısız: {0}", "操作失败：{0}", "Acción fallida: {0}", "操作に失敗しました: {0}", "작업 실패: {0}", "Aktion fehlgeschlagen: {0}" },

            // ── Language selector ────────────────────────────────────────────
            ["Language"]         = new[] { "Dil", "语言", "Idioma", "言語", "언어", "Sprache" },

            // ── Training mode ────────────────────────────────────────────────
            ["TRAINING"]         = new[] { "ANTRENMAN", "训练", "ENTRENAMIENTO", "トレーニング", "훈련", "TRAINING" },

            // ── Avatar picker ────────────────────────────────────────────────
            ["CHOOSE AVATAR"]    = new[] { "AVATAR SEÇ", "选择头像", "ELEGIR AVATAR", "アバターを選択", "아바타 선택", "AVATAR WÄHLEN" },
            ["SELECTED"]         = new[] { "SEÇİLİ", "已选择", "SELECCIONADO", "選択中", "선택됨", "AUSGEWÄHLT" },

            // ── Legal links ──────────────────────────────────────────────────
            ["Privacy Policy"]    = new[] { "Gizlilik Politikası", "隐私政策", "Política de Privacidad", "プライバシーポリシー", "개인정보 처리방침", "Datenschutzrichtlinie" },
        };
    }
}
