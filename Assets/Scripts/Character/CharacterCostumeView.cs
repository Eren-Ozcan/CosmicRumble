// Assets/Scripts/Character/CharacterCostumeView.cs
using UnityEngine;
using CosmicRumble.Economy;

/// <summary>
/// Shows a character's costume in a match by swapping the body SpriteRenderer's sprite for the
/// costume's <see cref="CostumeDefinition.matchSprite"/>.
///
/// Only the sprite is touched, never the colour: ShieldSkill owns SpriteRenderer.color for its
/// shield tint, and PlayerController2D owns flipX. An empty, unknown, non-character or art-less
/// costume id falls back to the sprite the prefab was spawned with, so bots, old saves and
/// costumes still waiting for in-match art all draw the default body.
///
/// Added at runtime (like CharacterNameTag), so it is a plain MonoBehaviour: the costume id is
/// replicated by <see cref="GravityBody.costumeId"/>, this component only draws it.
/// Offline: GameInitializer applies the local equipped costume to the human character.
/// Online: GravityBody applies whatever id the owner published, on every peer.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer))]
public class CharacterCostumeView : MonoBehaviour
{
    const string DatabaseResourcePath = "Economy/CostumeDatabase"; // same path CostumeManager loads

    static CostumeDatabase s_database;
    static bool            s_databaseLoaded;

    SpriteRenderer _renderer;
    Sprite         _defaultSprite;

    /// <summary>The costume whose sprite is drawn now; empty while the default body is shown.</summary>
    public string AppliedCostumeId { get; private set; } = string.Empty;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        s_database       = null;
        s_databaseLoaded = false;
    }

    void Awake()
    {
        _renderer = GetComponent<SpriteRenderer>();
        // AddComponent runs Awake at once, before anything has swapped the sprite, so this is
        // the prefab's own body sprite: the fallback for every id that has no in-match art.
        _defaultSprite = _renderer != null ? _renderer.sprite : null;
    }

    /// <summary>Applies a costume to a character, adding the view on first use.</summary>
    public static void Apply(GameObject character, string costumeId)
    {
        if (character == null) return;
        var view = character.GetComponent<CharacterCostumeView>();
        if (view == null) view = character.AddComponent<CharacterCostumeView>();
        view.ApplyCostume(costumeId);
    }

    /// <summary>Draws the costume's in-match sprite, or the default body when it has none.</summary>
    public void ApplyCostume(string costumeId)
    {
        if (_renderer == null) return;
        var sprite = ResolveMatchSprite(costumeId);
        _renderer.sprite = sprite != null ? sprite : _defaultSprite;
        AppliedCostumeId = sprite != null ? costumeId : string.Empty;
    }

    /// <summary>The local player's equipped character costume id, or empty when there is none
    /// (no CostumeManager in this scene, nothing equipped).</summary>
    public static string LocalEquippedCostumeId()
    {
        var manager = CostumeManager.Instance;
        if (manager == null) return string.Empty;
        var def = manager.GetEquipped(CostumeType.Character);
        return def != null && !string.IsNullOrEmpty(def.costumeId) ? def.costumeId : string.Empty;
    }

    /// <summary>
    /// The in-match sprite for a costume id, or null when the default body should be drawn:
    /// empty id, id not in the database (a bot, an old save, a newer client's costume), a weapon
    /// costume, or a costume without in-match art yet. Ownership is not checked here: the owner's
    /// own client only ever publishes a costume it has equipped, and a remote player's
    /// inventory is not known on this machine.
    /// </summary>
    public static Sprite ResolveMatchSprite(string costumeId)
    {
        if (string.IsNullOrEmpty(costumeId)) return null;

        var db = Database();
        if (db == null) return null;

        var def = db.GetById(costumeId);
        if (def == null || def.costumeType != CostumeType.Character) return null;
        return def.matchSprite;
    }

    /// <summary>The costume database this view resolves ids against (also used by the match smoke test).</summary>
    internal static CostumeDatabase Database()
    {
        if (!s_databaseLoaded)
        {
            s_database       = Resources.Load<CostumeDatabase>(DatabaseResourcePath);
            s_databaseLoaded = true;
        }
        return s_database;
    }
}
