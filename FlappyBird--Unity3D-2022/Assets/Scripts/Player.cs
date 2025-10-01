using UnityEngine;

public class Player : MonoBehaviour
{
    public MainMenu mainMenu;
    [Tooltip("If not assigned, will auto-find one in the scene.")]
    public UdpListener udpListener;

    private SpriteRenderer spriteRenderer;
    public Sprite[] spriteArr;
    private int spriteIndex;

    [Header("Pressure → Height mapping")]
    public float minY = -2.5f;        // height at minPressure
    public float maxY = 4f;           // height at maxPressure
    public float minPressure = 0f;    // ADC low
    public float maxPressure = 1023f; // ADC high

    [Header("Motion smoothing")]
    [Tooltip("Time for SmoothDamp to get ~63% to target. Try 0.08–0.2.")]
    public float smoothTime = 0.12f;
    [Tooltip("Caps how fast we can move per second.")]
    public float maxSpeed = 50f;

    private float velY; // SmoothDamp internal velocity

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();

        // Start exactly at minY as requested
        var p = transform.position;
        p.y = minY;
        transform.position = p;

        // Auto-find UdpListener if not assigned
        if (udpListener == null)
        {
            udpListener = FindObjectOfType<UdpListener>();
            if (udpListener == null)
                Debug.LogError("[Player] No UdpListener found in scene. Add one or assign it in the inspector.");
            else
                Debug.Log("[Player] Auto-linked to UdpListener.");
        }
    }

    void Start()
    {
        InvokeRepeating(nameof(ChangeRenderSprite), 0.15f, 0.15f);
    }

    void Update()
    {
        if (udpListener == null) return;

        // Choose data source. If smoothing is enabled but we haven't seen a packet yet,
        // fall back to raw so we don't produce NaN.
        float raw = (udpListener.useSmoothedPressure && udpListener.hasPressure)
            ? udpListener.smoothedPressure
            : udpListener.currentPressure;

        // Hard guard against garbage inputs
        if (float.IsNaN(raw) || float.IsInfinity(raw))
            raw = minPressure;

        // Clamp within expected ADC range
        float clamped = Mathf.Clamp(raw, minPressure, maxPressure);

        // Map to 0..1 safely even if someone sets min==max
        float denom = maxPressure - minPressure;
        float t = denom > 1e-6f ? (clamped - minPressure) / denom : 0f;
        t = Mathf.Clamp01(t);

        // Convert to world-space Y
        float targetY = Mathf.Lerp(minY, maxY, t);

        // Smoothly glide to target
        float newY = Mathf.SmoothDamp(transform.position.y, targetY, ref velY, smoothTime, maxSpeed);
        transform.position = new Vector3(transform.position.x, newY, transform.position.z);
    }

    void ChangeRenderSprite()
    {
        if (spriteArr == null || spriteArr.Length == 0 || spriteRenderer == null) return;
        spriteIndex = (spriteIndex + 1) % spriteArr.Length;
        spriteRenderer.sprite = spriteArr[spriteIndex];
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("ScoreZone"))
        {
            FindObjectOfType<GameManager>().IncreaseScore();
            return;
        }

        // Ignore "Pipe" for game-over in this mode.
        // If you have other hazards tagged "Obstacle", keep this:
        if (other.CompareTag("Obstacle"))
        {
            FindObjectOfType<GameManager>().GameOver();
        }
    }

}
