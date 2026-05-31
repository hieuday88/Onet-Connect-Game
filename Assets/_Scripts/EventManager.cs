using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class EventManager : Singleton<EventManager>
{
    private GridManager grid;

    [Header("Score")]
    public TextMeshProUGUI txtScore;
    private int currentScore = 0;

    [Header("Change Skin")]
    public UnityEngine.UI.Image imgChangeSkin;
    public Sprite changeAnimalSprite;
    public Sprite changeFoodSprite;
    private bool isChangeSkin = false;

    [Header("Audio")]
    public UnityEngine.UI.Image imgMute;
    public Sprite muteSprite;
    public Sprite unmuteSprite;
    private bool isMuted = false;

    [Header("Pause / Resume")]
    public UnityEngine.UI.Image imgPause;
    public Sprite pauseSprite;
    public Sprite resumeSprite;
    private bool isPaused = false;

    [Header("Level Manager")]
    public TextMeshProUGUI txtLevel;
    private int currentLevel = 1;

    [Header("Time Manager")]
    public UnityEngine.UI.Image imgTimeBar;
    public float baseTime = 300f;
    public float timeDecreasePerLevel = 10f;
    public float minTimeLimit = 150f;
    private float timeRemaining;
    private float maxTimeForCurrentLevel;
    private bool isGameActive = false;

    public bool IsGameActive => isGameActive;
    public bool IsPaused => isPaused;

    [Header("Game Over Popup")]
    public GameObject gameOverPopup;
    public Text txtGameOverLevel;
    public Text txtGameOverScore;

    protected override void Awake()
    {
        base.Awake();
    }

    private void Start()
    {
        grid = GridManager.Instance;
        baseTime = 300f;
        minTimeLimit = 150f;
        UpdateScoreText();
        StartNewLevel();
    }

    private void Update()
    {
        if (isGameActive && !isPaused)
        {
            timeRemaining -= Time.deltaTime;
            if (timeRemaining <= 0)
            {
                timeRemaining = 0;
                OnGameOver();
            }
            UpdateTimeBar();
        }
    }

    public void AddScore(int points)
    {
        currentScore += points;
        UpdateScoreText();
    }

    private void UpdateScoreText()
    {
        if (txtScore != null)
        {
            txtScore.text = currentScore.ToString();
        }
    }

    private void StartNewLevel()
    {
        if (gameOverPopup != null)
        {
            gameOverPopup.SetActive(false);
        }

        UpdateLevelText();
        UpdateScoreText();

        maxTimeForCurrentLevel = Mathf.Max(baseTime - (currentLevel - 1) * timeDecreasePerLevel, minTimeLimit);
        timeRemaining = maxTimeForCurrentLevel;
        UpdateTimeBar();

        isGameActive = true;

        if (grid != null)
        {
            grid.GenerateGrid(currentLevel);
        }
    }

    private void UpdateLevelText()
    {
        if (txtLevel != null)
        {
            txtLevel.text = "Level " + currentLevel;
        }
    }

    private void UpdateTimeBar()
    {
        if (imgTimeBar != null && maxTimeForCurrentLevel > 0)
        {
            imgTimeBar.fillAmount = timeRemaining / maxTimeForCurrentLevel;
        }
    }

    public void OnLevelCleared()
    {
        isGameActive = false;
        currentLevel++;
        StartNewLevel();
    }

    private void OnGameOver()
    {
        isGameActive = false;
        if (gameOverPopup != null)
        {
            gameOverPopup.SetActive(true);
        }
        if (txtGameOverLevel != null)
        {
            txtGameOverLevel.text = "Level " + currentLevel;
        }
        if (txtGameOverScore != null)
        {
            txtGameOverScore.text = "Score: " + currentScore;
        }
    }

    public void OnGameOverOkClicked()
    {
        currentLevel = 1;
        currentScore = 0;
        StartNewLevel();
    }

    public void ChangeSprite()
    {
        isChangeSkin = !isChangeSkin;
        grid.ChangeSprite(isChangeSkin);

        if (imgChangeSkin != null)
        {
            imgChangeSkin.sprite = isChangeSkin ? changeFoodSprite : changeAnimalSprite;
        }
    }

    public void Hint()
    {
        Tile[,] tiles = grid.tiles;
        int width = grid.Width;
        int height = grid.Height;

        List<Tile> availableTiles = new List<Tile>();
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (tiles[x, y] != null)
                {
                    availableTiles.Add(tiles[x, y]);
                }
            }
        }

        for (int i = 0; i < availableTiles.Count; i++)
        {
            for (int j = i + 1; j < availableTiles.Count; j++)
            {
                Tile a = availableTiles[i];
                Tile b = availableTiles[j];

                if (a.tileIndex == b.tileIndex)
                {
                    if (grid.CanConnect(a.tilePosition, b.tilePosition))
                    {
                        a.Hint();
                        b.Hint();
                        return;
                    }
                }
            }
        }
    }

    public void Pause()
    {
        isPaused = !isPaused;
        Time.timeScale = isPaused ? 0 : 1;
        if (imgPause != null)
        {
            imgPause.sprite = isPaused ? resumeSprite : pauseSprite;
        }
    }

    public void ExitGame()
    {
        Application.Quit();
    }

    public void NewGame()
    {
        Time.timeScale = 1;
        UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
    }

    public void Mute()
    {
        isMuted = !isMuted;
        AudioManager.Instance.ToggleSFX(isMuted);

        if (imgMute != null)
        {
            imgMute.sprite = isMuted ? unmuteSprite : muteSprite;
        }
    }

    public void ToggleAutoPlay()
    {
        GameManager gameManager = FindObjectOfType<GameManager>();
        if (gameManager != null)
        {
            gameManager.ToggleAutoPlay();
        }
    }
}
