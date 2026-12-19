using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using CosmicRumble.Localization;
using CosmicRumble.Data;

namespace CosmicRumble.Networking
{
    /// <summary>
    /// Online eşleşmenin oyuncu-spawn'ı — GameInitializer'ın yerel/offline path'inin networked
    /// karşılığı. Sadece server'da çalışır (offline hotseat'te NetworkManager hiç dinlemiyorsa
    /// tamamen no-op). Game sahnesi yüklendiğinde (host, 2. client bağlandıktan sonra
    /// NetworkManager.SceneManager.LoadScene çağırır) her bağlı client için bir Player prefab
    /// spawn eder, TurnManager'a kaydeder ve maçı başlatır.
    ///
    /// [DefaultExecutionOrder(150)]: TurnManager.Start() [+100] her zaman önce çalışıp boş
    /// characters listesiyle sessizce çıkar (offline path'i bozmadan) — asıl işi bu script yapar.
    ///
    /// Inspector ataması: Player Prefab (aynı prefab, artık kökünde NetworkObject de var).
    /// SampleScene'e boş bir GameObject ekleyip scripti yapıştır.
    ///
    /// Maç başladıktan sonraki bağlantı kopmaları da burada ele alınır: Player.prefab'ın
    /// NetworkObject'i artık DontDestroyWithOwner=true, yani sahibi kopunca karakter YOK
    /// EDİLMİYOR — "sahipsiz" (orphaned) olarak işaretlenip reconnectTimeout süresi boyunca
    /// bekletiliyor. O süre içinde biri yeniden bağlanırsa (aynı katılım koduyla) karakterin
    /// sahipliği yeni clientId'ye devrediliyor — yeni bir karakter spawn edilmiyor. Süre dolarsa
    /// karakter despawn edilir, TurnManager'ın mevcut characters.Count&lt;2 kontrolü maçı doğal
    /// şekilde bitirir. Host'un kendisinin kopması (host migration) kapsam dışı — o durumda
    /// oturumun tamamı zaten sona erer.
    /// </summary>
    [DefaultExecutionOrder(150)]
    public class NetworkPlayerSpawner : MonoBehaviour
    {
        [SerializeField] GameObject playerPrefab;
        [Tooltip("Bir oyuncu kopunca karakterinin sahipsiz bekletileceği azami süre (saniye) — bu süre içinde aynı katılım koduyla geri dönülürse karakter geri kazanılır.")]
        public float reconnectTimeout = 90f;

        readonly Dictionary<ulong, NetworkObject> _playerObjects = new Dictionary<ulong, NetworkObject>();
        readonly Dictionary<ulong, NetworkObject> _orphaned = new Dictionary<ulong, NetworkObject>();
        readonly Dictionary<ulong, float> _orphanedSince = new Dictionary<ulong, float>();
        // Eski clientId → kopmadan önce bildirilmiş UGS PlayerId (bkz. NetworkIdentityRegistry):
        // sahipsiz karakter yalnızca aynı kimlikle dönen bağlantıya devredilir.
        readonly Dictionary<ulong, string> _orphanUgsIds = new Dictionary<ulong, string>();
        // Bağlanmış ama kimliğini henüz bildirmemiş reconnect adayları.
        readonly HashSet<ulong> _pendingClaims = new HashSet<ulong>();
        bool _matchStarted;

        void Start()
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || !nm.IsListening) return; // offline hotseat — GameInitializer halleder

            if (!nm.IsServer)
            {
                // Host migration: bu makine host DEĞİL, ama host düşerse SDK onu yeni host olarak
                // seçebilir. O an sahne yeniden yüklenmediği için Start() bir daha çalışmaz —
                // yeniden kurmanın tek tetikleyicisi bu abonelik.
                nm.OnServerStarted += OnBecameServerAfterMigration;
                return;
            }

            BeginServerSession(nm);
            SpawnAllConnectedClients(nm);
            _matchStarted = true;
        }

        void OnDestroy()
        {
            CosmicRumble.Utilities.NetworkIdentityRegistry.OnIdentityReported -= OnIdentityReported;
            var nm = NetworkManager.Singleton;
            if (nm != null)
            {
                nm.OnServerStarted -= OnBecameServerAfterMigration;
                nm.OnClientConnectedCallback -= OnClientConnectedAfterMatchStart;
                nm.OnClientDisconnectCallback -= OnClientDisconnectedMidMatch;
            }
        }

        /// <summary>Server rolüne geçerken kurulan ortak kancalar — hem ilk host hem migration
        /// sonrası yeni host aynı yolu kullanır.</summary>
        void BeginServerSession(NetworkManager nm)
        {
            // clientId'ler oturumlar arasında yeniden kullanılır — bayat kimlikler taşınmasın.
            CosmicRumble.Utilities.NetworkIdentityRegistry.Clear();
            CosmicRumble.Utilities.NetworkIdentityRegistry.OnIdentityReported += OnIdentityReported;

            nm.OnClientConnectedCallback  += OnClientConnectedAfterMatchStart;
            nm.OnClientDisconnectCallback += OnClientDisconnectedMidMatch;
        }

        void Update()
        {
            if (_orphaned.Count == 0) return;

            List<ulong> expired = null;
            foreach (var kvp in _orphanedSince)
            {
                if (Time.time - kvp.Value > reconnectTimeout)
                    (expired ??= new List<ulong>()).Add(kvp.Key);
            }
            if (expired == null) return;

            foreach (var clientId in expired)
            {
                if (_orphaned.TryGetValue(clientId, out var obj) && obj != null)
                {
                    Debug.Log($"[NET] Reconnect window expired for former clientId={clientId} ({obj.name}) — despawning.");
                    NetworkBootstrap.Instance?.ShowStatus(Loc.T("Opponent didn't return, match is ending..."));
                    obj.Despawn(true);
                }
                _orphaned.Remove(clientId);
                _orphanedSince.Remove(clientId);
                _orphanUgsIds.Remove(clientId);
            }
        }

        void SpawnAllConnectedClients(NetworkManager nm)
        {
            if (playerPrefab == null)
            {
                Debug.LogError("[NetworkPlayerSpawner] playerPrefab atanmamış!");
                return;
            }

            var sortedPlanets = SpawnPositioning.GetSortedPlanets();
            var clientIds = nm.ConnectedClientsIds;

            // Dolgu botlari da bir yuzey slotu hak ediyor. Slot sayisi yalnizca bagli client'lara
            // gore hesaplaninca tek kisilik bir hizli maçta bota slot kalmiyor ve yedek konuma
            // ((0,3,0) — gezegenin ICI) dusuyordu: bot gezegene gomulu dogdugu icin her simule
            // atisi namlu ucunda katiya carpiyor ve butun adaylar ayni puanda beraberlige giriyordu
            // (cihaz logunda on turda da miss=12.86). Slotlar oyuncu + bot toplamina gore uretilir.
            int botFill     = Mathf.Max(0, LobbyData.OnlineBotFill);
            int totalSpawns = clientIds.Count + botFill;
            var slots = SpawnPositioning.CalculateSpawnPositions(totalSpawns, sortedPlanets);

            while (slots.Count < totalSpawns)
                slots.Add(new SpawnPositioning.SpawnSlot { position = Vector3.up * 3f, upDir = Vector3.up });

            // Takım modlarında (2v2 vb.) katılım sırasına göre round-robin dağıtılır (i % TeamCount)
            // — host'un lobide seçtiği spesifik eşleştirmeleri (kim kiminle aynı takımda) uygulamak
            // clientId↔PlayerId eşlemesi gerektirir ki bu henüz yok (bkz. PartyLobbyPanelUI notu);
            // takımsız modlarda (Duel1v1/Ffa) zaten her oyuncu kendi tekil takımıdır, davranış değişmez.
            GameModeCatalog.All.TryGetValue(LobbyData.SelectedMode, out var modeDef);
            bool isTeamMode = modeDef.IsTeamMode;

            var allPlayers = new List<GravityBody>();
            int i = 0;
            foreach (var clientId in clientIds)
            {
                var s = slots[i];
                var go = Instantiate(playerPrefab, s.position, Quaternion.identity);
                go.name = $"Player_{clientId}";
                go.transform.up = s.upDir;

                var netObj = go.GetComponent<NetworkObject>();
                if (netObj == null)
                {
                    Debug.LogError("[NetworkPlayerSpawner] playerPrefab'ta NetworkObject yok!");
                    Destroy(go);
                    i++;
                    continue;
                }
                netObj.SpawnAsPlayerObject(clientId);
                _playerObjects[clientId] = netObj;

                var gb = go.GetComponent<GravityBody>();
                if (gb != null)
                {
                    gb.teamId.Value = isTeamMode ? (i % modeDef.TeamCount) : i;
                    gb.ApplyTeamColor();
                    allPlayers.Add(gb);
                }

                Debug.Log($"[NET] Spawned player for clientId={clientId} at {s.position}");
                i++;
            }

            SpawnFillBots(botFill, slots, allPlayers, modeDef, isTeamMode, ref i);

            TurnManager.Instance?.RegisterPlayers(allPlayers);
            TurnManager.Instance?.BeginMatch();
        }

        /// <summary>Hızlı eşleşmede rakip çıkmadığında maçı tek başına oynanır kılan botlar.
        /// Sunucu sahipliğinde spawn edilirler (bir client'ın onları sürmesi yetkisiz olurdu) ve
        /// BotBrain yalnızca sunucuda çalışır. Maçın kendisi bu durumda dereceli DEĞİLDİR —
        /// bkz. OnlineLobbyPanelUI bot geri dönüşü.</summary>
        void SpawnFillBots(int wanted, List<SpawnPositioning.SpawnSlot> slots,
                           List<GravityBody> allPlayers, GameModeDefinition modeDef,
                           bool isTeamMode, ref int i)
        {
            LobbyData.OnlineBotFill = 0;   // tek maçlık — sonraki maça sızmasın
            if (wanted <= 0) return;

            for (int b = 0; b < wanted; b++)
            {
                var s = i < slots.Count
                    ? slots[i]
                    : new SpawnPositioning.SpawnSlot { position = Vector3.up * 3f, upDir = Vector3.up };

                var go = Instantiate(playerPrefab, s.position, Quaternion.identity);
                go.name         = $"Bot_{b + 1}";
                go.transform.up = s.upDir;

                var netObj = go.GetComponent<NetworkObject>();
                if (netObj == null) { Destroy(go); i++; continue; }
                netObj.Spawn();   // sunucu sahipliği: SpawnAsPlayerObject DEĞİL, botun client'ı yok

                var gb = go.GetComponent<GravityBody>();
                if (gb != null)
                {
                    gb.isBot        = true;
                    gb.teamId.Value = isTeamMode ? (i % modeDef.TeamCount) : i;
                    gb.ApplyTeamColor();
                    gb.playerName.Value = go.name;   // isim etiketi her makinede replike olsun
                    allPlayers.Add(gb);
                }

                // BotBrain ağa bağlı bir bileşen değil; yalnızca sunucuda gerekiyor ve
                // zaten yalnızca sunucuda karar veriyor (bkz. BotBrain.HasAuthority).
                if (go.GetComponent<BotBrain>() == null) go.AddComponent<BotBrain>();

                Debug.Log($"[NET] Spawned fill bot {go.name} at {s.position}");
                i++;
            }
        }

        // ── Host migration: yeni host'ta maçı yeniden kurma ────────────────────────────────

        /// <summary>
        /// SDK bu makineyi yeni host seçtiğinde çalışır. NetworkManager yeni bir Relay
        /// allocation'ıyla host olarak başlamıştır; eski oturumun NetworkObject'leri kapanışta
        /// yok olduğu için sahnede hiç karakter yoktur — hepsi snapshot'tan yeniden kurulur.
        /// </summary>
        void OnBecameServerAfterMigration()
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || !nm.IsServer) return;

            nm.OnServerStarted -= OnBecameServerAfterMigration;

            var snapshot = HostMigrationDataHandler.Pending;
            if (snapshot == null || snapshot.Players.Count == 0)
            {
                // Snapshot yoksa maçı uydurmak, herkesi tam canla rastgele yerlere koymak demek
                // olurdu — sessizce yanlış bir maç sürdürmektense durumu bildirip bırakmak doğru.
                Debug.LogWarning("[HM] Became host but no migration snapshot is pending — cannot rebuild the match.");
                NetworkBootstrap.Instance?.ShowStatus(Loc.T("Match could not be restored."));
                return;
            }

            BeginServerSession(nm);
            StartCoroutine(RebuildWhenReady(nm, snapshot));
        }

        /// <summary>TurnManager sahne NetworkObject'i host başlarken spawn edilir; sırası
        /// OnServerStarted'a göre garanti değil, o yüzden hazır olana kadar beklenir.</summary>
        System.Collections.IEnumerator RebuildWhenReady(NetworkManager nm, HostMigrationSnapshot snapshot)
        {
            float deadline = Time.time + 5f;
            while (TurnManager.Instance == null && Time.time < deadline)
                yield return null;

            if (TurnManager.Instance == null)
            {
                Debug.LogError("[HM] TurnManager never appeared after migration — match cannot be rebuilt.");
                yield break;
            }

            RebuildFromMigrationSnapshot(nm, snapshot);

            // FAZ 3: bu makinenin gezegenleri de bakir yeniden başladı (Start()) — snapshot'taki
            // patlama geçmişini önce yerel sayaca (sonraki Generate() çağrıları için) sonra da
            // o an bağlı tüm makinelere (yeni host dahil, kendi ClientRpc'si üstünden) uygular.
            TurnManager.Instance.SeedExplosionHistory(snapshot.Explosions);
            TurnManager.ReplayExplosionHistoryToAll();

            HostMigrationDataHandler.ConsumePending();
            _matchStarted = true;
        }

        void RebuildFromMigrationSnapshot(NetworkManager nm, HostMigrationSnapshot snapshot)
        {
            if (playerPrefab == null)
            {
                Debug.LogError("[NetworkPlayerSpawner] playerPrefab atanmamış — migration sonrası yeniden kurulamıyor!");
                return;
            }

            string myUgsId = null;
            try { myUgsId = Unity.Services.Authentication.AuthenticationService.Instance.PlayerId; }
            catch { /* auth kapalıysa host kendi karakterini sahiplenemez, aşağıda sahipsiz kalır */ }

            // Sahipsiz karakterlere verilecek sahte clientId'ler: gerçek clientId'lerle (0,1,2…)
            // çakışmaması için yukarıdan aşağı sayılır. Devir yine kimlik doğrulamalı yoldan
            // (TryResolveClaim) yapılır, tek fark anahtarın artık eski bir bağlantı değil bir
            // snapshot satırı olması.
            ulong syntheticKey = ulong.MaxValue;

            var allPlayers = new List<GravityBody>();

            foreach (var state in snapshot.Players)
            {
                var go = Instantiate(playerPrefab, state.Position, Quaternion.identity);
                go.transform.up = state.UpDirection;

                var netObj = go.GetComponent<NetworkObject>();
                if (netObj == null)
                {
                    Debug.LogError("[NetworkPlayerSpawner] playerPrefab'ta NetworkObject yok!");
                    Destroy(go);
                    continue;
                }

                bool isMine = !string.IsNullOrEmpty(myUgsId) && state.UgsPlayerId == myUgsId;
                if (isMine)
                {
                    go.name = $"Player_{nm.LocalClientId}";
                    netObj.SpawnAsPlayerObject(nm.LocalClientId);
                    _playerObjects[nm.LocalClientId] = netObj;
                }
                else
                {
                    // Sahibi henüz geri bağlanmadı: karakter server sahipliğinde spawn edilir ve
                    // aynı UGS kimliğiyle dönen bağlantıya devredilmek üzere sahipsiz işaretlenir.
                    go.name = $"Player_orphan_{state.UgsPlayerId}";
                    netObj.Spawn();

                    if (go.TryGetComponent<GravityBody>(out var orphan)) orphan.isAbandoned = true;

                    ulong key = syntheticKey--;
                    _orphaned[key]      = netObj;
                    _orphanedSince[key] = Time.time;
                    _orphanUgsIds[key]  = state.UgsPlayerId;
                }

                ApplyPlayerState(go, state);

                var gb = go.GetComponent<GravityBody>();
                if (gb != null) allPlayers.Add(gb);
            }

            TurnManager.Instance.RegisterPlayers(allPlayers);
            TurnManager.Instance.ResumeMatchAfterMigration(
                snapshot.ActiveTurnIndex, snapshot.RemainingTurnTime, snapshot.TurnNumber);

            Debug.Log($"[HM] Rebuilt {allPlayers.Count} players on the new host " +
                      $"({_orphaned.Count} awaiting reconnect): {snapshot}");
        }

        /// <summary>Snapshot'taki tek bir oyuncunun durumunu yeni spawn edilmiş karaktere basar.
        /// Spawn anında CharacterHealth/CharacterAbilities kendini "tam can, dolu cephane" olarak
        /// kurar; buradaki geri yükleme onların üzerine yazar.</summary>
        void ApplyPlayerState(GameObject go, HostMigrationPlayerState state)
        {
            var gb = go.GetComponent<GravityBody>();
            if (gb != null)
            {
                gb.teamId.Value = state.TeamId;
                gb.ApplyTeamColor();
            }

            var rb = go.GetComponent<Rigidbody2D>();
            if (rb != null) rb.linearVelocity = state.Velocity;

            go.GetComponent<CharacterHealth>()?.RestoreState(state.Health, state.IsShielded);
            go.GetComponent<CharacterAbilities>()?.RestoreState(state.Ammo, state.HasUsedSkillThisTurn);
        }

        /// <summary>
        /// Maç başladıktan sonra gelen HER yeni bağlantı bir reconnect adayıdır (ilk 2 oyuncu
        /// zaten SpawnAllConnectedClients ile spawn edildi, bu callback yalnızca ondan SONRA
        /// abone olunuyor). Devir ARTIK KİMLİK DOĞRULAMALI: eskiden ilk sahipsiz karakter,
        /// kimliğine bakılmadan gelen ilk bağlantıya veriliyordu — katılım kodunu bilen üçüncü
        /// bir kişi kopan oyuncunun karakterini devralabilirdi. Şimdi bağlantının TurnManager
        /// spawn'ında bildirdiği UGS PlayerId, karakterin kopmadan önceki kimliğiyle birebir
        /// eşleşmek zorunda.
        /// </summary>
        void OnClientConnectedAfterMatchStart(ulong clientId)
        {
            if (_playerObjects.ContainsKey(clientId)) return; // beklenmedik ama güvenlik

            if (_orphaned.Count == 0)
            {
                Debug.LogWarning($"[NET] clientId={clientId} bağlandı ama geri alınacak sahipsiz karakter yok (2 oyuncu zaten dolu ya da hiç kopma yok).");
                return;
            }

            _pendingClaims.Add(clientId);
            TryResolveClaim(clientId); // kimlik bağlantıdan önce gelmiş olabilir (sıra garantisi yok)
        }

        void OnIdentityReported(ulong clientId, string ugsPlayerId)
        {
            if (_pendingClaims.Contains(clientId))
                TryResolveClaim(clientId);
        }

        void TryResolveClaim(ulong clientId)
        {
            string ugsId = CosmicRumble.Utilities.NetworkIdentityRegistry.Get(clientId);
            if (ugsId == null) return; // kimlik bildirilince OnIdentityReported tekrar dener

            _pendingClaims.Remove(clientId);

            ulong orphanKey = 0;
            NetworkObject orphanObj = null;
            bool found = false;
            foreach (var kvp in _orphaned)
            {
                _orphanUgsIds.TryGetValue(kvp.Key, out var expectedId);
                if (expectedId != null && expectedId == ugsId)
                {
                    orphanKey = kvp.Key;
                    orphanObj = kvp.Value;
                    found = true;
                    break;
                }
            }

            if (!found)
            {
                Debug.LogWarning($"[NET] clientId={clientId} kimliği hiçbir sahipsiz karakterle eşleşmedi — devir yapılmadı.");
                return;
            }

            _orphaned.Remove(orphanKey);
            _orphanedSince.Remove(orphanKey);
            _orphanUgsIds.Remove(orphanKey);

            if (orphanObj == null) return; // bu arada despawn olmuş olabilir

            if (orphanObj.TryGetComponent<GravityBody>(out var body)) body.isAbandoned = false;
            orphanObj.ChangeOwnership(clientId);
            _playerObjects[clientId] = orphanObj;

            // Bu client sahnesini az önce baştan yükledi — gezegenleri bakir. O ana kadarki tüm
            // patlamaları yalnız ona hedefli tekrar oynat (genel yayını kaçırmış olabilir).
            TurnManager.ReplayExplosionHistoryTo(clientId);

            Debug.Log($"[NET] Reconnect: clientId={clientId} {orphanObj.name} karakterini geri kazandı (eski clientId={orphanKey}, kimlik doğrulandı).");
            NetworkBootstrap.Instance?.HideStatus();
        }

        void OnClientDisconnectedMidMatch(ulong clientId)
        {
            if (!_playerObjects.TryGetValue(clientId, out var netObj)) return;
            _playerObjects.Remove(clientId);
            if (netObj == null) return; // zaten yok olmuş

            if (netObj.TryGetComponent<GravityBody>(out var body)) body.isAbandoned = true;

            string ugsId = CosmicRumble.Utilities.NetworkIdentityRegistry.Get(clientId);
            _orphaned[clientId] = netObj;
            _orphanedSince[clientId] = Time.time;
            _orphanUgsIds[clientId] = ugsId;

            Debug.Log($"[NET] clientId={clientId} koptu — {netObj.name} sahipsiz bırakıldı, {reconnectTimeout}s içinde geri dönülebilir.");
            NetworkBootstrap.Instance?.ShowStatus(Loc.T("Opponent disconnected, waiting for reconnect..."));

            // NGO'nun disconnect'i sadece transport bağlantısını koparır -- UGS Session/Lobby'nin
            // kendi üyelik kaydı ayrı bir katman ve otomatik silinmiyor. Bunu açıkça temizlemezsek
            // aynı kimlikle bir rejoin denemesi "already a member of the lobby" hatasıyla
            // sürekli başarısız olur (canlı testte doğrulandı). ugsId ile hedeflenir — birden fazla
            // rakip olan modlarda (party/FFA) "ben olmayan ilk oyuncu" yanlış kişiyi atabilirdi.
            _ = NetworkBootstrap.Instance?.RemoveDisconnectedPeerAsync(ugsId);
        }
    }
}
