using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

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

    protected override void Awake()
    {
        base.Awake();
    }

    private void Start()
    {
        grid = GridManager.Instance;
        UpdateScoreText();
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
}
