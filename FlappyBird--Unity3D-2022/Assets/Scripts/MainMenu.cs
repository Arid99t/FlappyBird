using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    public GameObject player;
    private SpriteRenderer spriteRenderer;
    public bool isOnMainMenu = false;
    public Sprite[] spriteArr;
    private int spriteIndex;

    void Awake()
    {
        spriteRenderer = player != null
            ? player.GetComponent<SpriteRenderer>()
            : null;

        if (player == null)
            Debug.LogError("[MainMenu] 'player' reference is null. Assign your Player GameObject in the inspector.");

        if (spriteRenderer == null)
            Debug.LogError("[MainMenu] Could not find SpriteRenderer on 'player'.");

        isOnMainMenu = true;
        Time.timeScale = 1f;
    }


    public void Start()
    {
        InvokeRepeating(nameof(FlappingWingsBird), 0.15f, 0.15f);
    }

    void FlappingWingsBird()
    {
        if (!isOnMainMenu) return;

        if (spriteRenderer == null)
        {
            Debug.LogError("[MainMenu] Missing SpriteRenderer. Did you assign 'player' in the inspector?");
            return;
        }

        if (spriteArr == null || spriteArr.Length == 0)
        {
            Debug.LogError("[MainMenu] spriteArr is empty. Drag your bird frames into the array in the inspector.");
            return;
        }

        spriteIndex = (spriteIndex + 1) % spriteArr.Length; // safe wrap
        spriteRenderer.sprite = spriteArr[spriteIndex];
    }


    public void PlayGame()
   {
        SceneManager.LoadScene("Game");
   }

   public void QuitGame()
   {
        Debug.LogWarning("Closing the game... (not visible in the editor)");
        Application.Quit();
   }
}
