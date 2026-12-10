using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CosmicRumble.Localization;

namespace CosmicRumble.Tutorial
{
    /// <summary>
    /// İlk oturum onboarding: bu cihazda oynanan ilk offline maçta (hotseat veya Antrenman —
    /// GameInitializer'ın spawn ettiği yerel karakter) hareket/atış ipuçlarını gösteren küçük,
    /// engellemeyen bir kart dizisi. The last step teaches the bent shot (pillar 1): it appears
    /// while the player aims and completes on the player's own aimed shot.
    /// Online (Quick Match/özel maç) akışına bilerek bağlanmadı —
    /// oraya ulaşan bir oyuncu zaten en az bir offline maç oynamış olur (Online butonu ana
    /// menüde, Antrenman/hotseat'ten sonra keşfedilir).
    /// Tek seferlik: <see cref="HasSeenTutorial"/> PlayerPrefs'te kalıcı, bir daha gösterilmez.
    /// </summary>
    public class TutorialManager : MonoBehaviour
    {
        public static TutorialManager Instance { get; private set; }

        const string SeenKey = "cr_tutorial_seen";
        const float  CardSeconds = 4.5f;

        // Bent-shot step: a shot counts when the player was still dragging on the previous frame
        // (one frame of slack) with at least this much power. Bots never draw the aim dots, so
        // their shots cannot complete the step.
        const int   AimToShotFrames = 2;
        const float MinAimPower     = 0.15f;
        // Keeps the sentence on screen while the player watches the shot bend.
        const float ShotHoldSeconds = 2.5f;

        const string BentShotTip = "The planet pulls your shot: the dots show the curve";

        // Dokunmatik cihazda klavye/fare ipuclari yaniltici oluyordu ("aim with the mouse"
        // telefonda gorunuyordu); ayni adimlar ekrandaki kontrollere gore anlatilir.
        static readonly string[] TipKeysKeyboard =
        {
            "Move with A/D",
            "Jump with SPACE",
            "Pick a weapon, aim with the mouse, then fire",
        };

        static readonly string[] TipKeysTouch =
        {
            "Move with the arrows",
            "Tap the jump button",
            "Pick a weapon, drag to aim, release to fire",
        };

        static string[] TipKeys =>
            Application.isMobilePlatform || UnityEngine.InputSystem.Touchscreen.current != null
                ? TipKeysTouch : TipKeysKeyboard;

        GameObject      _root;
        TextMeshProUGUI _tipText;
        Coroutine       _sequence;
        bool            _hasAimed;
        bool            _hasFired;
        int             _lastAimFrame = int.MinValue / 2;
        float           _lastAimPower;

        public static bool HasSeenTutorial => PlayerPrefs.GetInt(SeenKey, 0) == 1;

        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            BuildUI();
            _root.SetActive(false);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void OnEnable()
        {
            TrajectoryDots.AimChanged += OnAimChanged;
            CosmicRumble.Achievements.AchievementEvents.OnWeaponUsed += OnWeaponUsed;
        }

        void OnDisable()
        {
            TrajectoryDots.AimChanged -= OnAimChanged;
            CosmicRumble.Achievements.AchievementEvents.OnWeaponUsed -= OnWeaponUsed;
        }

        void OnAimChanged(float power01, float angleDeg)
        {
            _hasAimed     = true;
            _lastAimFrame = Time.frameCount;
            _lastAimPower = power01;
        }

        void OnWeaponUsed(string weaponId)
        {
            if (Time.frameCount - _lastAimFrame <= AimToShotFrames && _lastAimPower >= MinAimPower)
                _hasFired = true;
        }

        /// <summary>Daha önce görülmediyse ipucu kartlarını gösterir; görülmüşse no-op.</summary>
        public void ShowIfFirstTime()
        {
            if (HasSeenTutorial) return;
            _root.SetActive(true);
            if (_sequence != null) StopCoroutine(_sequence);
            _sequence = StartCoroutine(RunSequence());
        }

        IEnumerator RunSequence()
        {
            // The last card (pick a weapon and aim) waits for the player; the others are timed.
            // Aiming early jumps straight to the bent-shot step, while the dots are on screen.
            string[] tips = TipKeys;
            for (int i = 0; i < tips.Length && !_hasAimed; i++)
            {
                _tipText.text = Loc.T(tips[i]);
                bool  waitForAim = i == tips.Length - 1;
                float until      = Time.realtimeSinceStartup + CardSeconds;
                while (!_hasAimed && (waitForAim || Time.realtimeSinceStartup < until))
                    yield return null;
            }

            _tipText.text = Loc.T(BentShotTip);
            while (!_hasFired) yield return null;

            Finish(skipped: false);
            yield return new WaitForSecondsRealtime(ShotHoldSeconds);
            _sequence = null;
            _root.SetActive(false);
        }

        /// <summary>Close button: ends the tutorial early, or just hides the card after the shot.</summary>
        void Dismiss()
        {
            if (_sequence != null) { StopCoroutine(_sequence); _sequence = null; }
            _root.SetActive(false);
            Finish(skipped: true);
        }

        void Finish(bool skipped)
        {
            if (HasSeenTutorial) return;
            PlayerPrefs.SetInt(SeenKey, 1);
            PlayerPrefs.Save();
            CosmicRumble.Analytics.AnalyticsManager.Instance?.RecordTutorialFinished(skipped);

            // OGRETMEN: bizi davet eden bir mentor varsa krediyi ona yolla. Mentor o an
            // cevrimdisiysa gonderim tutmaz ve sonraki acilista yeniden denenir.
            CosmicRumble.Social.MentorLink.TryDeliverCredit();
        }

        void BuildUI()
        {
            var canvasGO = new GameObject("TutorialCanvas");
            canvasGO.transform.SetParent(transform, false);
            var canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 60; // gameplay HUD üstü, ama pause/game-over menülerinin altı
            var scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight  = 0.5f;
            canvasGO.AddComponent<GraphicRaycaster>();

            var safe = new GameObject("SafeArea", typeof(RectTransform));
            safe.transform.SetParent(canvasGO.transform, false);
            var safeRt = (RectTransform)safe.transform;
            safeRt.anchorMin = Vector2.zero;
            safeRt.anchorMax = Vector2.one;
            safeRt.offsetMin = safeRt.offsetMax = Vector2.zero;
            safe.AddComponent<SafeArea>();

            // Left side, under the turn banner: the top centre holds the turn timer and its SKIP
            // button, and the middle must stay clear so the aim dots are visible.
            _root = new GameObject("TipCard");
            _root.transform.SetParent(safe.transform, false);
            var bg = _root.AddComponent<Image>();
            bg.color = UiTheme.Card;
            bg.raycastTarget = false;
            UiKit.Round(bg);
            UiKit.Shadow(_root, 5f, 0.45f);
            UiKit.Stroke(_root, UiTheme.Stroke);
            var rt = bg.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot     = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(680f, 150f);
            rt.anchoredPosition = new Vector2(24f, -128f);

            _tipText = new GameObject("Tip").AddComponent<TextMeshProUGUI>();
            _tipText.transform.SetParent(_root.transform, false);
            _tipText.fontSize  = UiTheme.FontPanelTitle;
            _tipText.color     = UiTheme.Gold;
            _tipText.alignment = TextAlignmentOptions.Center;
            _tipText.textWrappingMode = TextWrappingModes.Normal;
            _tipText.raycastTarget = false;
            var tipRt = _tipText.rectTransform;
            tipRt.anchorMin = Vector2.zero;
            tipRt.anchorMax = Vector2.one;
            tipRt.offsetMin = new Vector2(24f, 10f);
            tipRt.offsetMax = new Vector2(-112f, -10f);
            UiKit.Readable(_tipText);
            UiKit.BrawlText(_tipText);

            var skipGO = new GameObject("Skip");
            skipGO.transform.SetParent(_root.transform, false);
            var skipImg = skipGO.AddComponent<Image>();
            skipImg.color = UiTheme.Slot;
            UiKit.Round(skipImg);
            var skipBtn = skipGO.AddComponent<Button>();
            skipBtn.targetGraphic = skipImg;
            skipBtn.colors = UiKit.ButtonColors(UiTheme.Slot);
            skipBtn.onClick.AddListener(Dismiss);
            UiKit.Press(skipGO);
            UiKit.Hover(skipGO);
            var skipRt = skipImg.rectTransform;
            skipRt.anchorMin = skipRt.anchorMax = new Vector2(1f, 0.5f);
            skipRt.sizeDelta = new Vector2(80f, 80f);
            skipRt.anchoredPosition = new Vector2(-56f, 0f);

            var skipLbl = new GameObject("Lbl").AddComponent<TextMeshProUGUI>();
            skipLbl.transform.SetParent(skipGO.transform, false);
            skipLbl.text      = "X";
            skipLbl.fontSize  = UiTheme.FontPanelTitle;
            skipLbl.color     = UiTheme.TextDim;
            skipLbl.alignment = TextAlignmentOptions.Center;
            skipLbl.raycastTarget = false;
            var skipLblRt = skipLbl.rectTransform;
            skipLblRt.anchorMin = Vector2.zero;
            skipLblRt.anchorMax = Vector2.one;
            skipLblRt.offsetMin = skipLblRt.offsetMax = Vector2.zero;
        }
    }
}
