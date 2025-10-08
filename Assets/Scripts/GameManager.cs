using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Manages the overall game state, including score, game over, and restarting.
/// </summary>
public class GameManager : MonoBehaviour
{
    [Header("Core References")]
    public GridManager gridManager;
    public BlockSpawner blockSpawner;

    [Header("UI Canvases")]
    public GameObject gameOverCanvas;

    [Header("UI Text Fields")]
    public Text finalScoreText;
    public Text highScoreText;

    // A static instance to make it easily accessible from other scripts
    public static GameManager Instance { get; private set; }

    public bool isGameOver { get; private set; } = false;

    void Awake()
    {
        // Singleton pattern: ensure there is only one GameManager
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
        }
        else
        {
            Instance = this;
        }
    }

    void Start()
    {
        // Make sure the game over screen is hidden at the start
        if (gameOverCanvas != null)
        {
            gameOverCanvas.SetActive(false);
        }
    }

    /// <summary>
    /// This function is called when a block is placed too high.
    /// </summary>
    public void TriggerGameOver()
    {
        if (isGameOver) return; // Prevent this from being called multiple times

        isGameOver = true;
        Debug.Log("Game Over!");

        // Stop the currently falling piece, if any
        PieceController currentPiece = blockSpawner.GetCurrentPiece();
        if (currentPiece != null)
        {
            currentPiece.enabled = false; // Stop its Update loop
        }

        // --- High Score Logic ---
        int currentScore = gridManager.totalScore;
        int highScore = PlayerPrefs.GetInt("HighScore", 0);

        if (currentScore > highScore)
        {
            highScore = currentScore;
            PlayerPrefs.SetInt("HighScore", highScore);
            PlayerPrefs.Save(); // Don't forget to save!
        }

        // --- Update UI ---
        if (finalScoreText != null)
        {
            finalScoreText.text = "SCORE: " + currentScore;
        }
        if (highScoreText != null)
        {
            highScoreText.text = "HIGH SCORE: " + highScore;
        }
        if (gameOverCanvas != null)
        {
            gameOverCanvas.SetActive(true);
        }
    }

    /// <summary>
    /// This public function will be called by the 'Replay' button.
    /// </summary>
    public void ReplayGame()
    {
        // Reload the currently active scene
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}