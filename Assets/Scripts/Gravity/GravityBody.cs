// Assets/Scripts/Gravity/GravityBody.cs
using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using CosmicRumble.Utilities;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class GravityBody : NetworkBehaviour
{
    // Sadece server yazar (TurnManager) — offline hotseat'te (IsSpawned=false) network'ten
    // bağımsız normal bir bool gibi davranır, hiçbir NetworkManager/spawn gerektirmez.
    public NetworkVariable<bool> isActive =
        new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    // Takım kimliği — takımsız modlarda (Duel1v1/Ffa) her oyuncuya kendi tekil değeri atanır
    // (0..N-1), takım modlarında (2v2, 3v3, ...) aynı takımdaki karakterler aynı değeri paylaşır.
    // isActive ile aynı desen: yalnızca server yazar, offline hotseat'te (IsSpawned=false) spawn
    // gerektirmeden düz bir int gibi davranır. Spawn sırasında GameInitializer/NetworkPlayerSpawner
    // tarafından set edilir (bkz. TeamColors, TurnManager.CheckGameOver).
    public NetworkVariable<int> teamId =
        new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    // Görünen oyuncu adı — sahibi kendi makinesinde PlayerIdentity'den doldurur, herkese replike
    // olur. Online spawn yolu (NetworkPlayerSpawner) isim etiketi hiç eklemiyordu: karakterler
    // "Player_0" gibi iç adlarla dolaşıyor, maç sonu ekranı da "Player_1 Wins!" gösteriyordu.
    // Offline'da GameInitializer isimleri doğrudan atadığı için bu değişken hiç devreye girmez.
    public NetworkVariable<FixedString64Bytes> playerName =
        new NetworkVariable<FixedString64Bytes>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    // Equipped character costume id, drawn by CharacterCostumeView on every peer. Written by the
    // owner, like playerName and unlike teamId: the equipped costume lives in the owner's local
    // save (CostumeManager), which the server cannot see. Bots never write it, so they keep the
    // default body. It is cosmetic only, so a client claiming a costume it does not own changes
    // nothing but its own look. Offline (IsSpawned=false) it is unused: GameInitializer applies the
    // local costume directly.
    public NetworkVariable<FixedString32Bytes> costumeId =
        new NetworkVariable<FixedString32Bytes>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    /// <summary>
    /// Offline hot-seat'te BotSpawner'in ürettiği karakterler için true (GameInitializer
    /// set eder). Bot da yerel oyuncu tarafından oynanır, bu yüzden girişi kısıtlamaz —
    /// yalnızca UI'ın "YOUR TURN" yerine "TURN" gösterebilmesi için bir işarettir.
    /// Online yolda hiç kullanılmaz; sahiplik NetworkObject.IsOwner'dan okunur.
    /// </summary>
    [HideInInspector] public bool isBot = false;

    /// <summary>Server only: the player dropped out and may come back. NGO gives the character to the
    /// host meanwhile, but it is not the host's: it takes no input and earns the host nothing.</summary>
    [HideInInspector] public bool isAbandoned = false;

    /// <summary>No person steers this character at the moment.</summary>
    public bool HasNoPlayer => isBot || isAbandoned;

    /// <summary>Botun yurume girisi (-1..1) — insan oyuncunun klavye/dokunmatik ekseninin
    /// yerine gecer. BotBrain her karede yazar, tur bitince 0'a doner.
    /// Isaret duzeni klavyeyle ayni: +1 = MoveAxis yonu.</summary>
    [HideInInspector] public float botMoveInput = 0f;

    /// <summary>Botun bu karede ziplamak istedigi. BotBrain set eder, Update tuketir.</summary>
    [HideInInspector] public bool botWantsJump = false;

    /// <summary>Yuzey boyunca "pozitif yurume" yonu (yercekimine dik). BotBrain hedefe hangi
    /// isaretle yurumesi gerektigini bundan cikarir; FixedUpdate'teki moveDir ile aynidir.</summary>
    public Vector2 MoveAxis => new Vector2(_gravDir.y, -_gravDir.x);

    /// <summary>true iken yürüme ve zıplama inputu engellenir; silah ateşleme etkilenmez.</summary>
    [HideInInspector] public bool movementLocked = false;

    /// <summary>
    /// Super jump gerçekleştiğinde tetiklenir. UI temizliği için SuperJumpSkill subscribe olur.
    /// </summary>
    public event Action onSuperJumpConsumed;

    private Rigidbody2D rb;

    // Tüm aktif çekim kaynakları — vektörel toplama için
    private readonly List<GravitySource> activeSources = new List<GravitySource>();

    private readonly Vector2[] _rayOrigins = new Vector2[3];

    // En güçlü kaynak — zıplama yönü ve hareket tanjantı için
    public GravitySource DominantSource { get; private set; }

    [Header("Yürüme Ayarları")]
    public float maxWalkSpeed = 3f;
    public float maxAirSpeed = 3f;
    [Range(0f, 1f)]
    public float smoothing = 0f;

    [Header("Zıplama Ayarları")]
    public float jumpForce = 5f;
    public float superMultiplier = 2f;
    public float jumpCooldown = 10f;

    private float cooldownTimer = 0f;
    public bool nextJumpIsSuper = false;

    private GravitySource _superJumpFrom;   // planet left with a super jump, until landing on another

    private int jumpCount = 0;
    private bool canDoubleJump = true;

    // Input Update'te okunur, FixedUpdate'te uygulanır (Kural #7)
    private float cachedHorizontalInput = 0f;

    // Net yerçekimi yönü — iki gezegen arası tangent kararlılığı için cache'lenir
    private Vector2 _gravDir = Vector2.down;

    [Header("Surface Angles")]
    public float walkAngleLimit  = 60f;
    public float stableAngleLimit = 75f;
    public float slideForce      = 5f;
    public float rotationSmoothSpeed = 15f;
    public float edgeTolerance = 0.1f;

    // ── Grounded detection ─────────────────────────────────────────────────────
    // GetContacts  → hasContact   (fizik motorundan, uçurum kenarında anında false)
    // edgeTimer    → _isGrounded  (coyote window — uçurum kenarında kısa tolerans)
    // 3× Raycast   → surfaceNormal (sol/orta/sağ — küçük deliklerde titreme engeli)
    // ──────────────────────────────────────────────────────────────────────────
    private bool  _isGrounded = false;
    private float _edgeTimer  = 0f;
    private int   _planetMask;

    /// <summary>GravitySource.FixedUpdate, uyuyan (Rigidbody2D.IsSleeping) body'lere performans için
    /// kuvvet uygulamayı atlıyor — ama bu yalnızca GERÇEKTEN zemine değen bir body için güvenli.
    /// Karmaşık/çentikli terrain collider'ında (ör. bir notch/çukur kenarında) bir karakter zemine
    /// tam temas etmeden düşük hızda uyuyabilir; bu durumda bir daha hiç kuvvet almaz ve havada
    /// kalıcı olarak asılı kalır (hiçbir şey onu tekrar uyandırmaz). GravitySource bu property'i
    /// kontrol ederek yalnızca gerçekten grounded body'lerin uykusuna dokunmaz.</summary>
    public bool IsGrounded => _isGrounded;

    private Collider2D            _col;
    private readonly ContactPoint2D[] _contacts = new ContactPoint2D[8];
    private readonly RaycastHit2D[]   _rayHits  = new RaycastHit2D[4];

    // Yüzey normal raycasti için sabitler
    private const float SurfaceRayOriginOffset = 0.3f;  // merkezden ayağa doğru offset
    private const float SurfaceRayDistance     = 0.9f;

    private void Awake()
    {
        rb   = GetComponent<Rigidbody2D>();
        _col = GetComponent<Collider2D>();
        rb.freezeRotation = true;
        _planetMask = LayerMask.GetMask("Planet");
    }

    private void Start()
    {
        // NetworkRigidbody2D.Awake() (AutoUpdateKinematicState=true) her zaman Kinematic'e zorlar ve
        // bunu sadece OnNetworkSpawn()/UpdateOwnershipAuthority() düzeltir — offline hotseat'te
        // NetworkObject hiç spawn edilmediği için bu düzeltme hiç çalışmaz, karakter kalıcı olarak
        // Kinematic kalır ve rb.AddForce() (zıplama, patlama kuvveti, knockback — kod tabanındaki her
        // AddForce çağrısı) sessizce no-op'a döner. Start() tüm Awake()'lerden sonra çalıştığı için
        // (component sırasından bağımsız) burada güvenle düzeltilebilir; networked modda (IsSpawned
        // sonradan true olacak) hiçbir şey yapmadan çıkar, OnNetworkSpawn kendi mantığını uygular.
        if (!IsSpawned)
            rb.bodyType = RigidbodyType2D.Dynamic;
    }

    public override void OnNetworkSpawn()
    {
        isActive.OnValueChanged += (oldValue, newValue) =>
        {
            Debug.Log($"[TURN] {name} isActive {oldValue}->{newValue} IsOwner={IsOwner} frame={Time.frameCount}");
            // TurnManager sunucu-yetkili (IsSpawned && !IsServer → Start() erken döner), yani
            // ActivateCharacter() ve oradaki CameraController çağrısı client'ta HİÇ çalışmıyordu —
            // client'ın kamerası sıra kendine gelse bile hep ilk konumunda (harita ortasında)
            // kalıyordu. NetworkVariable değişimi ise her peer'da tetiklendiği için (bkz. yukarıdaki
            // log, host ve client'ta aynı anda görülüyor) burası her makinede kamerayı doğru
            // karaktere yönlendirmek için güvenilir tek nokta. Host'ta zaten ActivateCharacter
            // aynı çağrıyı yapmış olur — tekrar çağırmak zararsız (idempotent).
            if (newValue)
                CameraController.Instance?.SetActiveCharacter(transform);
        };

        // Geç katılan/spectator client'lar teamId'nin senkron değerini spawn sonrası alır —
        // renk o an uygulanmalı. Host/server tarafında teamId zaten spawn öncesi set edildiği
        // için burada bir kez de anında uygulanır (OnValueChanged ilk değişimi kaçırmasın diye).
        teamId.OnValueChanged += (oldValue, newValue) => ApplyTeamColor();
        ApplyTeamColor();

        // İsim yalnızca gerçek karakterlerde anlamlı (GravityBody bazı mermi prefab'larında da
        // var). OnValueChanged yazan tarafta da tetiklendiği için owner'ın kendi etiketi de
        // aynı yoldan kurulur.
        if (GetComponent<CharacterHealth>() != null)
        {
            playerName.OnValueChanged += (oldValue, newValue) => ApplyPlayerName(newValue.ToString());
            // IsOwner tek basina yetmiyor: dolgu botlari sunucunun sahip oldugu objeler olarak
            // spawn ediliyor, dolayisiyla host'ta onlar da IsOwner. Duzeltilmeden once bot,
            // host'un takma adini aliyor (ve ApplyPlayerName GameObject'i de yeniden
            // adlandiriyordu) — maçta iki karakter de "Roket548" gorunuyordu. Gercek oyuncu
            // objesi SpawnAsPlayerObject ile geliyor, bot Spawn() ile; ayrimi IsPlayerObject verir.
            if (IsOwner && NetworkObject.IsPlayerObject)
                playerName.Value = PlayerIdentity.Get();
            else if (!playerName.Value.IsEmpty)
                ApplyPlayerName(playerName.Value.ToString());

            // Same split as the name: the player's own object publishes the local costume, every
            // other peer draws the replicated value (a late joiner gets it with the spawn).
            costumeId.OnValueChanged += (oldValue, newValue) =>
                CharacterCostumeView.Apply(gameObject, newValue.ToString());
            if (IsOwner && NetworkObject.IsPlayerObject)
                PublishLocalCostume();
            else
                CharacterCostumeView.Apply(gameObject, costumeId.Value.ToString());
        }
    }

    /// <summary>
    /// After a host migration the new host respawns an absent player's character as a
    /// server-owned orphan and hands it back with ChangeOwnership when that player reconnects
    /// (NetworkPlayerSpawner). That object is not a player object, so the spawn-time publish
    /// above never ran on the returning client: publish its costume once it owns the character.
    /// Server-owned objects (bots, the host's own character) are excluded by !IsServer.
    /// </summary>
    public override void OnGainedOwnership()
    {
        base.OnGainedOwnership();
        if (IsSpawned && IsOwner && !IsServer && GetComponent<CharacterHealth>() != null)
            PublishLocalCostume();
    }

    /// <summary>Owner only: writes the local equipped costume to <see cref="costumeId"/> and draws
    /// it here (OnValueChanged does not fire when the value is unchanged, e.g. no costume).</summary>
    void PublishLocalCostume()
    {
        string id = CharacterCostumeView.LocalEquippedCostumeId();
        // A FixedString32Bytes holds 29 UTF-8 bytes and throws on overflow; ids are "c1_1"-style,
        // so a longer one is a data error: fall back to the default body instead of failing spawn.
        if (System.Text.Encoding.UTF8.GetByteCount(id) > FixedString32Bytes.UTF8MaxLengthInBytes)
            id = string.Empty;
        costumeId.Value = new FixedString32Bytes(id);
        CharacterCostumeView.Apply(gameObject, id);
    }

    /// <summary>Replike edilen görünen adı objeye ve isim etiketine uygular (etiket yoksa kurar).</summary>
    private void ApplyPlayerName(string newName)
    {
        if (string.IsNullOrEmpty(newName)) return;
        gameObject.name = newName;
        var tag = GetComponent<CharacterNameTag>();
        if (tag == null) tag = gameObject.AddComponent<CharacterNameTag>();
        tag.SetName(newName);
        ApplyTeamColor(); // yeni kurulan etiket takım rengini de alsın
    }

    /// <summary>teamId.Value'ya göre isim etiketini renklendirir. Atayan taraf (GameInitializer
    /// offline / NetworkPlayerSpawner online) teamId.Value'yu set ettikten hemen sonra da
    /// doğrudan çağırabilir — offline hotseat'te OnNetworkSpawn hiç tetiklenmediği için bu tek
    /// güvenilir uygulama noktasıdır. Not: gövde SpriteRenderer'ı BİLEREK boyanmıyor —
    /// ShieldSkill.cs aynı SpriteRenderer.color'ı kalkan efekti için kullanıyor
    /// (shielded ? mavi : Color.white), ikisi çakışırsa kalkan kapanınca takım rengi silinirdi.</summary>
    public void ApplyTeamColor()
    {
        var tag = GetComponent<CharacterNameTag>();
        if (tag != null) tag.SetColor(TeamColors.Get(teamId.Value));
    }

    private void Update()
    {
        if (cooldownTimer > 0f)
            cooldownTimer -= Time.deltaTime;

        // IsSpawned=false → offline hotseat, herkes tek makineden kontrol edilir (eski davranış).
        // IsSpawned=true  → networked, sadece bu GravityBody'nin sahibi kendi input'unu uygulayabilir
        // (aksi halde her client'in klavyesi kimin sirasi olursa olsun o karakteri hareket ettirirdi).
        if (!isActive.Value || (IsSpawned && !IsOwner))
            return;

        if (movementLocked)
        {
            cachedHorizontalInput = 0f;
            botMoveInput = 0f;
            return;
        }

        // Input is cached this frame in Update (keys are rebindable via GameConfig)
        var cfg = GameConfig.Instance;
        KeyCode leftKey  = cfg != null ? cfg.MoveLeftKey  : KeyCode.A;
        KeyCode rightKey = cfg != null ? cfg.MoveRightKey : KeyCode.D;
        KeyCode jumpKey  = cfg != null ? cfg.JumpKey      : KeyCode.Space;

        float h = 0f;
        bool  wantsJump;

        if (HasNoPlayer)
        {
            // Bot karakterler klavyeyi/dokunmatigi hic okumaz — yoksa hotseat'te insanin
            // tuslari sira bottayken botu da surerdi. Tek giris kaynagi BotBrain.
            h = Mathf.Clamp(botMoveInput, -1f, 1f);
            wantsJump = botWantsJump;
            botWantsJump = false;
        }
        else
        {
            if (Input.GetKey(leftKey))  h += 1f;
            if (Input.GetKey(rightKey)) h -= 1f;
            // Mobilde klavye yok: ekran üstü ◀ ▶ butonları aynı isaret duzeniyle katkida bulunur
            // (bkz. TouchControlsUI — masaustunde hic olusturulmaz, o yuzden burasi 0 kalir).
            if (Mathf.Approximately(h, 0f)) h = TouchControlsUI.Horizontal;
            wantsJump = Input.GetKeyDown(jumpKey) || TouchControlsUI.ConsumeJump();
        }

        cachedHorizontalInput = h;

        bool grounded = _isGrounded;

        if (cooldownTimer <= 0f && wantsJump)
        {
            if (grounded)
            {
                PerformJump(nextJumpIsSuper);
                jumpCount    = 1;
                canDoubleJump = true;
            }
            else if (jumpCount == 1 && canDoubleJump)
            {
                PerformJump(nextJumpIsSuper);
                jumpCount    = 2;
                canDoubleJump = false;
            }
            else
            {
                return;
            }

            cooldownTimer = jumpCooldown;
            nextJumpIsSuper = false;
        }
    }

    private void FixedUpdate()
    {
        // Networked modda non-owner peer'larda Rigidbody2D NetworkRigidbody2D tarafından kinematik
        // yapılır (dış kuvvetleri zaten yok sayar), ama doğrudan linearVelocity ataması hâlâ
        // etkili olurdu — bu satır olmadan aşağıdaki zone-tabanlı hız ayarları NetworkTransform'un
        // replike ettiği pozisyonla çakışırdı. Offline hotseat'te (IsSpawned=false) devre dışı.
        if (IsSpawned && !IsOwner) return;

        // ── 1. Yerçekimi yönü ve baskın kaynak ────────────────────────────────
        // Null kaynakları temizle
        for (int i = activeSources.Count - 1; i >= 0; i--)
            if (activeSources[i] == null) activeSources.RemoveAt(i);

        Vector2 netGravity = (GravityManager.Instance != null && GravityManager.Instance.Strategy != null)
            ? GravityManager.Instance.Strategy.CalculateAcceleration(transform.position)
            : Vector2.zero;

        // Baskın kaynak = bize en yakın gezegen (gravityRadius içindekiler önceliklidir).
        // Eskiden körlemesine AllSources[0] alınıyordu — çok gezegenli sahnede ikinci gezegenin
        // üzerindeyken zıplama yönü ve kamera rotasyonu ilk gezegene göre (yanlış) hesaplanıyordu.
        var allSrc = GravitySource.AllSources;
        {
            GravitySource best = null;
            float bestSqr = float.PositiveInfinity;
            bool bestInRange = false;
            Vector2 myPos = transform.position;

            for (int i = 0; i < allSrc.Count; i++)
            {
                var src = allSrc[i];
                if (!src) continue;

                float sqr = ((Vector2)src.transform.position - myPos).sqrMagnitude;
                bool inRange = sqr <= src.gravityRadius * src.gravityRadius;

                if ((inRange && !bestInRange) || (inRange == bestInRange && sqr < bestSqr))
                {
                    best = src;
                    bestSqr = sqr;
                    bestInRange = inRange;
                }
            }
            DominantSource = best;
        }

        if (netGravity.sqrMagnitude > 0.001f)
            _gravDir = netGravity.normalized;

        // ── 2. Grounded tespiti — GetContacts + edge tolerance (coyote time) ──
        // hasContact: fizik motorundan gerçek temas (uçurum kenarında anında false)
        // _edgeTimer: kenardan ayrılınca kısa tolerans penceresi
        int contactCount = _col.GetContacts(_contacts);
        bool hasContact = false;
        for (int i = 0; i < contactCount; i++)
        {
            if ((_planetMask & (1 << _contacts[i].collider.gameObject.layer)) != 0)
            {
                hasContact = true;
                break;
            }
        }
        if (hasContact)
        {
            _isGrounded = true;
            _edgeTimer  = edgeTolerance;
            if (_superJumpFrom != null && DominantSource != null && DominantSource != _superJumpFrom)
            {
                _superJumpFrom = null;
                if (!HasNoPlayer && !CosmicRumble.Achievements.PlayerCredit.InTraining)
                    CosmicRumble.Achievements.PlayerCredit.ChangedPlanet = true;
            }
        }
        else
        {
            _edgeTimer -= Time.fixedDeltaTime;
            if (_edgeTimer <= 0f)
                _isGrounded = false;
        }

        // ── 3. Yüzey normali — 3× Raycast (sol/orta/sağ, titreme engeli) ────────
        // Planet_Interior'ın solid CircleCollider2D'si her zaman radyal normal döndürür.
        // Planet_External'ın trigger PolygonCollider2D'si gerçek yüzey normaline sahip.
        // Üç ray'ın ortalaması: küçük delikler veya köşe geçişlerinde rotasyon titremesini engeller.
        Vector2 moveDir = new Vector2(_gravDir.y, -_gravDir.x);

        var filter = new ContactFilter2D();
        filter.SetLayerMask(_planetMask);
        filter.useTriggers = true;

        _rayOrigins[0] = (Vector2)transform.position + moveDir * 0.3f  + _gravDir * SurfaceRayOriginOffset;
        _rayOrigins[1] = (Vector2)transform.position                   + _gravDir * SurfaceRayOriginOffset;
        _rayOrigins[2] = (Vector2)transform.position - moveDir * 0.3f  + _gravDir * SurfaceRayOriginOffset;

        Vector2 normalSum  = Vector2.zero;
        int     normalCount = 0;
        for (int r = 0; r < 3; r++)
        {
            int hitCount = Physics2D.Raycast(_rayOrigins[r], _gravDir, filter, _rayHits, SurfaceRayDistance);

            // PolygonCollider2D'yi önce ara; bulunamazsa solid CircleCollider2D'ye düş
            RaycastHit2D best = default;
            RaycastHit2D fallback = default;
            for (int i = 0; i < hitCount; i++)
            {
                if (_rayHits[i].collider is PolygonCollider2D)
                { best = _rayHits[i]; break; }
                else if (fallback.collider == null)
                    fallback = _rayHits[i];
            }
            if (best.collider == null) best = fallback;

            if (best.collider != null)
            {
                normalSum += best.normal;
                normalCount++;
            }
        }

        Vector2 surfaceNormal = normalCount > 0 ? (normalSum / normalCount).normalized : (Vector2)(-_gravDir);
        float   surfaceAngle  = normalCount > 0
            ? Vector2.Angle(surfaceNormal, -_gravDir)
            : 0f;

        // ── 4. Rotasyon ───────────────────────────────────────────────────────
        // Zone 1-2 (≤75°): yüzey normaline doğru smooth lerp → ayaklar yüzeye dik
        // Zone 3 (>75°) / havada: yerçekimi yönüne göre radyal
        // Force is applied by GravitySource.FixedUpdate — only update orientation here
        Vector2 targetUp = (_isGrounded && surfaceAngle <= stableAngleLimit)
            ? surfaceNormal
            : (Vector2)(-_gravDir);
        transform.up = Vector2.Lerp((Vector2)transform.up, targetUp,
                                    rotationSmoothSpeed * Time.fixedDeltaTime);

        // ── 5. Hareket yönü ───────────────────────────────────────────────────
        // moveDir step 3'te tanımlandı — burada tekrar tanımlanmaz

        // ── 6. Sıra dışı: Zone 1-2'de tangential hızı sıfırla (kayma engeli) ──
        // Bu, tur senkronu (isActive) durumuna göre TÜM client'larda aynı şekilde uygulanır —
        // sahiplik kontrolü gerekmez, sadece "bu karakter aktif değil" fiziksel sabitlemesi.
        if (!isActive.Value)
        {
            if (_isGrounded && surfaceAngle <= stableAngleLimit)
            {
                Vector2 v = rb.linearVelocity;
                rb.linearVelocity = v - moveDir * Vector2.Dot(v, moveDir);
            }
            return;
        }

        // ── 7. Aktif hareket zone'ları ─────────────────────────────────────────
        Vector2 vel         = rb.linearVelocity;
        float   currMoveVel = Vector2.Dot(vel, moveDir);
        Vector2 normalComp  = vel - moveDir * currMoveVel;

        if (!_isGrounded)
        {
            // Havada: input varsa yönlendir, yoksa fizik tamamen serbest.
            // Tangential momentum SIFIRLANMAZ — uçurumdan doğal düşüş sağlar.
            if (!Mathf.Approximately(cachedHorizontalInput, 0f))
            {
                float newMoveVel = Mathf.Lerp(currMoveVel, cachedHorizontalInput * maxAirSpeed, 1f - smoothing);
                rb.linearVelocity = normalComp + moveDir * newMoveVel;
            }
        }
        else if (surfaceAngle < walkAngleLimit)
        {
            // Zone 1 — Yürünebilir: hareket yüzey tanjantı boyunca uygulanır.
            // moveDir (yerçekimine dik, yatay) değil surfaceTangent (yüzey normaline dik)
            // kullanılır — eğime karşı yürüyünce karakterin yüzeyden kalkması engellenir.
            Vector2 surfaceTangent = new Vector2(surfaceNormal.y, -surfaceNormal.x);
            if (Vector2.Dot(surfaceTangent, moveDir) < 0f)
                surfaceTangent = -surfaceTangent;

            float   tangVel       = Vector2.Dot(vel, surfaceTangent);
            Vector2 surfNormalComp = vel - surfaceTangent * tangVel;   // yüzeye dik bileşen korunur

            if (Mathf.Approximately(cachedHorizontalInput, 0f))
                rb.linearVelocity = surfNormalComp;
            else
                rb.linearVelocity = surfNormalComp + surfaceTangent * (cachedHorizontalInput * maxWalkSpeed);
        }
        else if (surfaceAngle <= stableAngleLimit)
        {
            // Zone 2 — Stabil: hareket yok, kayma yok
            rb.linearVelocity = normalComp;
        }
        else
        {
            // Zone 3 — Kaygan: yüzey boyunca aşağı kuvvet, input yok
            Vector2 downhill = _gravDir - Vector2.Dot(_gravDir, surfaceNormal) * surfaceNormal;
            if (downhill.sqrMagnitude > 0.001f)
                rb.AddForce(downhill.normalized * slideForce, ForceMode2D.Force);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        var gs = other.GetComponentInParent<GravitySource>();
        if (gs != null)
        {
            bool wasAirborne = activeSources.Count == 0;
            if (!activeSources.Contains(gs))
                activeSources.Add(gs);

            // Zıplama sayacını yalnızca gerçekten iniş yapıldığında sıfırla
            // (önceden başka bir gravity zone'da grounded idiyse sıfırlama — exploit kapatılır)
            if (wasAirborne)
            {
                jumpCount    = 0;
                canDoubleJump = true;
            }
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        var gs = other.GetComponentInParent<GravitySource>();
        if (gs != null)
        {
            activeSources.Remove(gs);

            // Tüm gravity zone'lardan çıkıldıysa (havaya kalkış): yere basmadan çıkıldıysa
            // jumpCount=0 anlamına gelir — yerden zıplamak gibi sayılır ki
            // havada double-jump hakkı doğru şekilde kalsın.
            if (activeSources.Count == 0 && jumpCount == 0)
                jumpCount = 1;
        }
    }

    private void PerformJump(bool isSuper)
    {
        Vector2 outDir;
        if (DominantSource != null)
            outDir = (transform.position - DominantSource.transform.position).normalized;
        else
            outDir = transform.up; // Uzayda — mevcut "yukarı" yönünde zıpla

        float force = isSuper ? jumpForce * superMultiplier : jumpForce;
        rb.AddForce(outDir * force, ForceMode2D.Impulse);

        if (isSuper) _superJumpFrom = DominantSource;
        if (isSuper)
            onSuperJumpConsumed?.Invoke();
    }

    public void ZeroHorizontalVelocity()
    {
        Vector2 vel     = rb.linearVelocity;
        Vector2 moveDir = new Vector2(_gravDir.y, -_gravDir.x);
        float   along   = Vector2.Dot(vel, moveDir);
        rb.linearVelocity = vel - moveDir * along;
    }

    public void OnTurnStart()
    {
        cooldownTimer   = 0f;
        nextJumpIsSuper = false;
        botMoveInput    = 0f;
        botWantsJump    = false;
        ZeroHorizontalVelocity();
        jumpCount    = 0;
        canDoubleJump = true;

        var ch = GetComponent<CharacterHealth>();
        if (ch != null)
            ch.SetShielded(false);
    }

    // ── Cross-machine effect helpers ───────────────────────────────────────
    // BlackHoleZone'un çekimi, BatHammerSkill'in knockback'i ve TeleportOrbProjectile'ın
    // ışınlaması hep bu karakterin Rigidbody2D'sine doğrudan yazıyordu — offline'da (tek process)
    // sorunsuz çalışır, ama networked modda bu etkiler sadece server'da tetiklenir (bkz. ilgili
    // ServerRpc'ler) ve Player.prefab'ın NetworkTransform'u Owner Authoritative: server'ın (veya
    // herhangi bir non-owner peer'ın) bu karakterin Rigidbody2D'sine yaptığı doğrudan yazı ya hiç
    // etki etmez (AddForce, NetworkRigidbody2D'nin non-owner'da otomatik kinematic yaptığı body'de
    // no-op'tur) ya da gerçek sahibin bir sonraki authoritative güncellemesiyle ezilir (position).
    // Çözüm: sahibi DEĞİLSEK ama server isek, gerçek sahibin makinesine hedefli bir ClientRpc ile
    // "bunu sen uygula" de — offline'da veya zaten sahibiysek (örn. host kendi karakterini
    // etkiliyorsa) doğrudan uygulanır, ekstra round-trip yok.
    public void ApplyForce(Vector2 force, ForceMode2D mode)
    {
        if (!IsSpawned || IsOwner)
        {
            rb.AddForce(force, mode);
            return;
        }
        if (IsServer)
        {
            var rpcParams = new ClientRpcParams
            { Send = new ClientRpcSendParams { TargetClientIds = new[] { OwnerClientId } } };
            ApplyForceClientRpc(force, mode, rpcParams);
        }
    }

    /// <summary>Pushes any body with an impulse; a character of another player through its owner,
    /// because on this machine it is only a kinematic copy.</summary>
    public static void Push(Rigidbody2D body, Vector2 impulse)
    {
        if (!body.TryGetComponent<GravityBody>(out var character)) { body.AddForce(impulse, ForceMode2D.Impulse); return; }
        // A client's copy of the projectile hits too; the push that counts comes from the server.
        if (character.IsSpawned && !character.IsServer) return;
        character.ApplyForce(impulse, ForceMode2D.Impulse);
    }

    [ClientRpc]
    private void ApplyForceClientRpc(Vector2 force, ForceMode2D mode, ClientRpcParams rpcParams = default)
    {
        if (!IsOwner) return; // güvenlik: hedefli RPC zaten sadece sahibine gider
        rb.AddForce(force, mode);
    }

    public void Teleport(Vector2 position, Vector2 up)
    {
        if (!IsSpawned || IsOwner)
        {
            ApplyTeleportLocal(position, up);
            return;
        }
        if (IsServer)
        {
            var rpcParams = new ClientRpcParams
            { Send = new ClientRpcSendParams { TargetClientIds = new[] { OwnerClientId } } };
            TeleportClientRpc(position, up, rpcParams);
        }
    }

    [ClientRpc]
    private void TeleportClientRpc(Vector2 position, Vector2 up, ClientRpcParams rpcParams = default)
    {
        if (!IsOwner) return;
        ApplyTeleportLocal(position, up);
    }

    private void ApplyTeleportLocal(Vector2 position, Vector2 up)
    {
        rb.position = position;
        rb.linearVelocity = Vector2.zero;
        transform.up = up;
    }
}
