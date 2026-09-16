// Assets/Editor/PartyInviteSelfTest.cs
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CosmicRumble.EditorTools
{
    /// <summary>
    /// Davet listesi bindirmesi + Back tusu yonlendirmesi testini play mode'da surer ve
    /// raporu dosyaya yazar. (Testin kendisi runtime tarafinda: <see cref="PartyInviteTestRunner"/>.)
    ///
    /// Menuden: Tools > UI > Run Party Invite Test (Play Mode)
    /// Headless:
    ///   Unity.exe -batchmode -projectPath &lt;proje&gt; \
    ///     -executeMethod CosmicRumble.EditorTools.PartyInviteSelfTest.RunBatch
    /// Rapor: &lt;proje&gt;/party-invite-report.txt. Hata varsa editor 1 ile cikar.
    /// </summary>
    public static class PartyInviteSelfTest
    {
        const string k_StageKey = "cosmicrumble.partyinvite.stage";
        const string k_BatchKey = "cosmicrumble.partyinvite.batch";
        const string k_MenuScenePath = "Assets/Scenes/MenuScene.unity";

        [MenuItem("Tools/UI/Run Party Invite Test (Play Mode)")]
        public static void RunFromMenu() => Start(false);

        public static void RunBatch() => Start(true);

        static void Start(bool batch)
        {
            SessionState.SetString(k_StageKey, "entering");
            SessionState.SetBool(k_BatchKey, batch);

            if (EditorApplication.isPlaying) { SpawnRunner(); return; }

            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != k_MenuScenePath)
                EditorSceneManager.OpenScene(k_MenuScenePath, OpenSceneMode.Single);
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        static void Hook()
        {
            if (SessionState.GetString(k_StageKey, "") == "") return;

            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;

            if (EditorApplication.isPlaying && SessionState.GetString(k_StageKey, "") == "entering")
                SpawnRunner();
        }

        static void OnPlayModeChanged(PlayModeStateChange change)
        {
            string stage = SessionState.GetString(k_StageKey, "");
            if (stage == "") return;

            if (change == PlayModeStateChange.EnteredPlayMode && stage == "entering")
                SpawnRunner();

            if (change == PlayModeStateChange.EnteredEditMode && stage == "running")
                Finish();
        }

        static void SpawnRunner()
        {
            SessionState.SetString(k_StageKey, "running");
            if (Object.FindFirstObjectByType<PartyInviteTestRunner>() != null) return;
            var go = new GameObject("PartyInviteTestRunner");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<PartyInviteTestRunner>();
        }

        static void Finish()
        {
            SessionState.SetString(k_StageKey, "");

            string path   = Path.Combine(Directory.GetCurrentDirectory(), PartyInviteTestRunner.ReportFileName);
            string report = File.Exists(path) ? File.ReadAllText(path) : "[party invite] rapor dosyasi yazilmadi";
            int failures  = ParseFailureCount(report);

            if (failures == 0) Debug.Log(report);
            else               Debug.LogError(report);

            if (SessionState.GetBool(k_BatchKey, false))
                EditorApplication.Exit(failures == 0 ? 0 : 1);
        }

        /// <summary>Raporun son satirindaki "FAILURES: n" sayacini okur (-1 = rapor yok/bozuk).</summary>
        static int ParseFailureCount(string report)
        {
            int i = report.LastIndexOf(PartyInviteTestRunner.CountPrefix, System.StringComparison.Ordinal);
            if (i < 0) return -1;
            string tail = report.Substring(i + PartyInviteTestRunner.CountPrefix.Length).Trim();
            return int.TryParse(tail, out int n) ? n : -1;
        }
    }
}
