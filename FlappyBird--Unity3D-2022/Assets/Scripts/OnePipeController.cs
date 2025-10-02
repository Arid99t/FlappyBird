using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class OnePipeController : MonoBehaviour
{
    public GameManager gameManager;   // optional for scoring
    public Transform player;          // optional for “miss” detection

    [Header("Movement")]
    public float speed = 5f;
    public float extraScreenPadding = 0.5f;

    [Header("Random Y per pass")]
    public float minY = -3.2f;
    public float maxY = 5.3f;

    [Header("Optional size/orientation")]
    public bool rotateNinety = false;   // tick only if your art is vertical
    public float lengthX = 8f;          // X scale (length)
    public float thicknessY = 0.6f;     // Y scale (thickness)

    [Header("Spawn pacing")]
    public float spawnDelay = 0f;

    [Header("Alignment scoring")]
    public float yTolerance = 0.35f;      // how close in Y counts as "same level"
    [Range(0.5f, 1f)]
    public float requiredCoverage = 0.9f; // % of the pass player must be aligned
    float livedTime = 0f;
    float alignedTime = 0f;
    bool scoredThisPass = false;

    // internals
    Camera cam;
    float leftEdge, rightEdge;
    float halfWidth;
    bool waitingRespawn = false;
    bool collidedThisPass = false;
    float lastX;

    Collider2D col;
    SpriteRenderer sr;

    void Awake()
    {
        if (gameManager == null) gameManager = FindObjectOfType<GameManager>();
        if (player == null)
        {
            var p = GameObject.FindWithTag("Player");
            if (p) player = p.transform;
        }

        col = GetComponent<Collider2D>();
        col.isTrigger = true;
        sr = GetComponent<SpriteRenderer>();

        if (rotateNinety) transform.rotation = Quaternion.Euler(0, 0, 90);

        // apply manual size
        transform.localScale = new Vector3(lengthX, thicknessY, 1f);

        cam = Camera.main;
        if (cam == null) Debug.LogError("[OnePipe] No Main Camera tagged in scene.");
    }

    void Start()
    {
        ComputeEdges();
        RecomputeHalfWidth();

        RespawnImmediate();   // start just off the right
        lastX = transform.position.x;
    }

    void Update()
    {
        if (waitingRespawn) return;

        transform.position += Vector3.left * speed * Time.deltaTime;

        // optional “miss” detection
        if (player != null)
        {
            if (Mathf.Abs(player.position.y - transform.position.y) <= yTolerance)
                alignedTime += Time.deltaTime;
            if (lastX > player.position.x && transform.position.x <= player.position.x)
            {
                if (!collidedThisPass && gameManager != null)
                    gameManager.DecreaseScore();
                collidedThisPass = false;
            }
        }

        // fully off-screen when right edge < leftEdge
        float rightmost = transform.position.x + halfWidth;
        if (rightmost < leftEdge)
        /* {
             if (spawnDelay > 0f)
             {
                 waitingRespawn = true;
                 Invoke(nameof(RespawnImmediate), spawnDelay);
             }
             else
             {
                 RespawnImmediate();
             }
         }*/

        {
            // decide score based on coverage
            if (!scoredThisPass && livedTime > 0f)
            {
                float coverage = alignedTime / livedTime;
                if (coverage >= requiredCoverage && gameManager != null)
                    gameManager.IncreaseScore(1);
                // Debug.Log($"[OnePipe] coverage={coverage:P0}, aligned={alignedTime:F2}s of {livedTime:F2}s");
                scoredThisPass = true;
            }

            if (spawnDelay > 0f)
            {
                waitingRespawn = true;
                Invoke(nameof(RespawnImmediate), spawnDelay);
            }
            else
            {
                RespawnImmediate();
            }
        }

        lastX = transform.position.x;
    }

    void RespawnImmediate()
    {
        ComputeEdges();
        RecomputeHalfWidth();

        var pos = transform.position;
        pos.x = rightEdge + halfWidth;
        pos.y = Random.Range(minY, maxY);
        pos.z = 1f;
        transform.position = pos;

        livedTime = 0f;
        alignedTime = 0f;
        scoredThisPass = false;
        collidedThisPass = false;
        waitingRespawn = false;

        Debug.Log($"[OnePipe] Spawn at X={pos.x:F2}, Y={pos.y:F2} | edges L={leftEdge:F2} R={rightEdge:F2}, halfW={halfWidth:F2}");
    }

    void ComputeEdges()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null) return;

        // robust orthographic bounds
        float vert = cam.orthographicSize;         // half-height in world units
        float horz = vert * cam.aspect;            // half-width
        float cx = cam.transform.position.x;

        leftEdge = cx - horz - extraScreenPadding;
        rightEdge = cx + horz + extraScreenPadding;
    }

    void RecomputeHalfWidth()
    {
        // prefer renderer width, fallback to collider
        if (sr != null && sr.sprite != null)
            halfWidth = sr.bounds.extents.x;
        else
            halfWidth = col.bounds.extents.x;

        // if someone nuked the sprite/collider scale to 0, keep a tiny width
        if (halfWidth < 0.01f) halfWidth = 0.01f;
    }

    /*    void OnTriggerEnter2D(Collider2D other)
        {
            if (player != null && other.transform == player)
            {
                if (!collidedThisPass && gameManager != null)
                {
                    gameManager.IncreaseScore();
                    StartCoroutine(DisruptAndRespawn());
                }    
                collidedThisPass = true;
            }
        }*/

    void OnTriggerEnter2D(Collider2D other)
    {
        if (player != null && other.transform == player)
        {
            /*if (gameManager != null)
                gameManager.IncreaseScore(1);*/

            collidedThisPass = true;
           /* StartCoroutine(DisruptAndRespawn());  */// start the coroutine
        }
    }

    IEnumerator DisruptAndRespawn()
    {
        sr.enabled = false;
        col.enabled = false;

        yield return new WaitForSeconds(0.3f);

        sr.enabled = true;
        col.enabled = true;
        RespawnImmediate();
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        if (Camera.main == null) return;
        // visualize edges
        float vert = Camera.main.orthographicSize;
        float horz = vert * Camera.main.aspect;
        float cx = Camera.main.transform.position.x;

        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(new Vector3(cx - horz - extraScreenPadding, -100, 0), new Vector3(cx - horz - extraScreenPadding, 100, 0));
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(new Vector3(cx + horz + extraScreenPadding, -100, 0), new Vector3(cx + horz + extraScreenPadding, 100, 0));
    }
#endif
}
