using UnityEngine;

/// <summary>
/// Plays a projectile's flight frames and tumbles thrown ones through the air. It is only a picture:
/// the body, the collider and the flight stay as they are, and every machine in an online match runs
/// it for itself.
/// </summary>
public class ProjectileVisual : MonoBehaviour
{
    [SerializeField] private SpriteRenderer target;
    [SerializeField] private Sprite[] frames;
    [SerializeField] private float framesPerSecond = 14f;
    [Tooltip("Tumbling in flight, until the first contact. The target must then be a child, so that the body does not turn.")]
    [SerializeField] private float spinDegreesPerSecond;

    private float   _age;
    private bool    _landed;
    private float   _spinSign;
    private Vector3 _start;

    private void Start() => _start = transform.position;

    private void Update()
    {
        if (target == null) return;
        _age += Time.deltaTime;

        if (frames != null && frames.Length > 0)
            target.sprite = frames[(int)(_age * framesPerSecond) % frames.Length];

        if (_landed || spinDegreesPerSecond == 0f) return;
        // Tumble forwards, whichever way it was thrown.
        if (_spinSign == 0f)
        {
            float along = Vector3.Dot(transform.position - _start, transform.right);
            if (Mathf.Abs(along) > 0.05f) _spinSign = -Mathf.Sign(along);
        }
        target.transform.Rotate(0f, 0f, _spinSign * spinDegreesPerSecond * Time.deltaTime);
    }

    private void OnCollisionEnter2D(Collision2D _) => _landed = true;
}
