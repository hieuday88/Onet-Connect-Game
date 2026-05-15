using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    private GridManager grid;

    public Vector2Int? firstSelect = null;
    public Vector2Int? secondSelect = null;

    private bool isProcessingPair;



    private void Start()
    {
        grid = GetComponent<GridManager>();

        if (grid == null)
        {
            Debug.LogError("GameManager cần nằm cùng GameObject với GridManager.");
            return;
        }

        grid.GenerateGrid();
    }

    private void Update()
    {
        if (isProcessingPair)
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
}
