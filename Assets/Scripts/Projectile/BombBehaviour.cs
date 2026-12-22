using UnityEngine;
using System.Collections;

public class BombBehaviour : MonoBehaviour
{
    private float fuse;
    private GameObject explosionPrefab;
    private bool hasExploded = false;
    private bool _settled = false;

    /// <param name="owner">Whoever threw it: the bomb leaves from inside its body and must not go off
    /// there.</param>
    public void Init(float fuseTime, GameObject expPrefab, GameObject owner)
    {
        if (owner != null && TryGetComponent<Collider2D>(out var mine))
            foreach (var theirs in owner.GetComponentsInChildren<Collider2D>())
                Physics2D.IgnoreCollision(mine, theirs, true);
        fuse = fuseTime;
        explosionPrefab = expPrefab;
        CameraController.OnProjectileSpawned(transform);
        TurnManager.Instance?.RegisterShot();
        TurnManager.NotifyProjectileLaunched();
        AudioManager.Instance?.PlayLoopingSfxOnObject(gameObject, "projectile_flight_bomb");
        StartCoroutine(FuseCoroutine());
    }

    IEnumerator FuseCoroutine()
    {
        yield return new WaitForSeconds(fuse);
        Explode();
    }

    void Explode()
    {
        if (hasExploded) return;
        hasExploded = true;
        if (explosionPrefab != null)
            Instantiate(explosionPrefab, transform.position, Quaternion.identity);
        // The blast (planet, push, damage) is BombExplosion's; it runs before the turn may go on.
        if (TryGetComponent<BombExplosion>(out var blast)) blast.Explode();
        CameraController.OnProjectileDestroyed();
        SettleOnce();
        NetworkPhysicsGuard.DespawnOrDestroy(gameObject, this);
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        Explode();
    }

    void OnDestroy()
    {
        SettleOnce();
    }

    private void SettleOnce()
    {
        if (_settled) return;
        _settled = true;
        TurnManager.NotifyProjectileSettled();
    }
}
