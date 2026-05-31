using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    private GridManager grid;

    public Vector2Int? firstSelect = null;
    public Vector2Int? secondSelect = null;

    private bool isProcessingPair;

    private bool isAutoPlay = false;
    public float autoPlayDelay = 0.2f;
    private Coroutine autoPlayCoroutine;

    private void Start()
    {
        grid = GetComponent<GridManager>();

        if (grid == null)
        {
            Debug.LogError("GameManager cần nằm cùng GameObject với GridManager.");
            return;
        }
    }

    private void Update()
    {
        if (!EventManager.Instance.IsGameActive || EventManager.Instance.IsPaused)
            return;

        if (isProcessingPair || isAutoPlay)
            return;

        if (Input.GetMouseButtonDown(0))
            HandleMouseClick();
    }

    private void HandleMouseClick()
    {
        Vector2Int gridPos = grid.GetMouseGridPosition();
        Tile clickedTile = grid.GetTileAtPosition(gridPos.x, gridPos.y);

        if (clickedTile == null)
            return;

        if (firstSelect == null)
        {
            SelectFirstTile(gridPos, clickedTile);
            return;
        }

        if (secondSelect == null)
        {
            if (gridPos == firstSelect.Value)
            {
                // Click lại ô đang chọn: bỏ chọn.
                clickedTile.Unhighlight();
                firstSelect = null;
                return;
            }

            SelectSecondTile(gridPos, clickedTile);
        }
    }

    private void SelectFirstTile(Vector2Int gridPos, Tile tile)
    {
        firstSelect = gridPos;
        tile.Highlight();
        AudioManager.Instance.PlaySFX("Click", 0.5f);
        Debug.Log($"First select: {gridPos}");
    }

    private void SelectSecondTile(Vector2Int gridPos, Tile tile)
    {
        secondSelect = gridPos;
        tile.Highlight();
        AudioManager.Instance.PlaySFX("Click", 0.5f);
        Debug.Log($"Second select: {gridPos}");

        StartCoroutine(CheckSelectedTilesRoutine());
    }

    private IEnumerator CheckSelectedTilesRoutine()
    {
        isProcessingPair = true;

        Vector2Int first = firstSelect.Value;
        Vector2Int second = secondSelect.Value;

        if (grid.TryGetConnectPath(first, second, out List<Vector2Int> path))
        {
            grid.DrawConnectLine(path);
            AudioManager.Instance.PlaySFX("Can_Move", 0.5f);
            
            EventManager.Instance.AddScore(20);

            yield return new WaitForSeconds(grid.LineDuration);

            grid.RemoveTile(first.x, first.y);
            grid.RemoveTile(second.x, second.y);

            grid.ApplyGravity();

            if (grid.CheckLevelCleared())
            {
                firstSelect = null;
                secondSelect = null;
                isProcessingPair = false;
                yield return new WaitForSeconds(0.2f);
                EventManager.Instance.OnLevelCleared();
                yield break;
            }

            yield return new WaitForSeconds(0.15f);

            if (!grid.HasAnyValidMoves())
            {
                grid.ShuffleRemainingTiles();
            }
        }
        else
        {
            AudioManager.Instance.PlaySFX("Cant_Move", 0.5f);
            Tile firstTile = grid.GetTileAtPosition(first.x, first.y);
            Tile secondTile = grid.GetTileAtPosition(second.x, second.y);

            if (firstTile != null)
                firstTile.Unhighlight();

            if (secondTile != null)
                secondTile.Unhighlight();
        }

        firstSelect = null;
        secondSelect = null;

        isProcessingPair = false;
    }

    public void ToggleAutoPlay()
    {
        isAutoPlay = !isAutoPlay;
        if (isAutoPlay)
        {
            if (autoPlayCoroutine != null)
            {
                StopCoroutine(autoPlayCoroutine);
            }
            autoPlayCoroutine = StartCoroutine(AutoPlayRoutine());
        }
        else
        {
            if (autoPlayCoroutine != null)
            {
                StopCoroutine(autoPlayCoroutine);
                autoPlayCoroutine = null;
            }
            if (firstSelect != null)
            {
                Tile tile = grid.GetTileAtPosition(firstSelect.Value.x, firstSelect.Value.y);
                if (tile != null)
                {
                    tile.Unhighlight();
                }
                firstSelect = null;
            }
            if (secondSelect != null)
            {
                Tile tile = grid.GetTileAtPosition(secondSelect.Value.x, secondSelect.Value.y);
                if (tile != null)
                {
                    tile.Unhighlight();
                }
                secondSelect = null;
            }
        }
    }

    private IEnumerator AutoPlayRoutine()
    {
        while (isAutoPlay)
        {
            while (isProcessingPair || !EventManager.Instance.IsGameActive || EventManager.Instance.IsPaused)
            {
                yield return null;
            }

            yield return new WaitForSeconds(autoPlayDelay);

            if (!isAutoPlay)
            {
                break;
            }

            if (TryFindConnectablePair(out Vector2Int a, out Vector2Int b))
            {
                Tile tileA = grid.GetTileAtPosition(a.x, a.y);
                if (tileA != null)
                {
                    firstSelect = a;
                    tileA.Highlight();
                    AudioManager.Instance.PlaySFX("Click", 0.5f);
                }

                yield return new WaitForSeconds(0.2f);

                if (!isAutoPlay)
                {
                    break;
                }

                Tile tileB = grid.GetTileAtPosition(b.x, b.y);
                if (tileB != null)
                {
                    secondSelect = b;
                    tileB.Highlight();
                    AudioManager.Instance.PlaySFX("Click", 0.5f);
                }

                yield return StartCoroutine(CheckSelectedTilesRoutine());
            }
            else
            {
                yield return new WaitForSeconds(0.5f);
            }
        }
    }

    private bool TryFindConnectablePair(out Vector2Int a, out Vector2Int b)
    {
        a = Vector2Int.zero;
        b = Vector2Int.zero;

        int width = grid.Width;
        int height = grid.Height;
        List<Tile> availableTiles = new List<Tile>();

        for (int x = 1; x < width - 1; x++)
        {
            for (int y = 1; y < height - 1; y++)
            {
                Tile t = grid.GetTileAtPosition(x, y);
                if (t != null)
                {
                    availableTiles.Add(t);
                }
            }
        }

        for (int i = 0; i < availableTiles.Count; i++)
        {
            for (int j = i + 1; j < availableTiles.Count; j++)
            {
                Tile t1 = availableTiles[i];
                Tile t2 = availableTiles[j];

                if (t1.tileIndex == t2.tileIndex)
                {
                    if (grid.CanConnect(t1.tilePosition, t2.tilePosition))
                    {
                        a = t1.tilePosition;
                        b = t2.tilePosition;
                        return true;
                    }
                }
            }
        }

        return false;
    }
}
