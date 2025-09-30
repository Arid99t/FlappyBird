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
    public float minY = -2.5f;       // starting height at pressure = minPressure
    public float maxY = 10f;          // top height at pressure = maxPressure
    public float minPressure = 0f;   // ADC low
    public float maxPressure = 600f;// ADC high

    [Header("Motion smoothing")]
    [Tooltip("Time for SmoothDamp to get ~63% to target. Try 0.08–0.2.")]
    public float smoothTime = 0.05f;
    [Tooltip("Caps how fast we can move per second.")]
    public float maxSpeed = 90f;

    private float velY; // SmoothDamp internal velocity

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();

        // Lock starting position to minY
        Vector3 p = transform.position;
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

        // Choose smoothed if enabled
        float raw = udpListener.useSmoothedPressure ? udpListener.smoothedPressure
                                                    : udpListener.currentPressure;

        // Clamp, normalize, map to world Y
        float clamped = Mathf.Clamp(raw, minPressure, maxPressure);
        float t = Mathf.InverseLerp(minPressure, maxPressure, clamped);
        float targetY = Mathf.Lerp(minY, maxY, t);

        // SmoothDamp to glide to target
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
        if (other.CompareTag("Pipe") || other.CompareTag("Obstacle"))
            FindObjectOfType<GameManager>().GameOver();
        else if (other.CompareTag("ScoreZone"))
            FindObjectOfType<GameManager>().IncreaseScore();
    }
}
