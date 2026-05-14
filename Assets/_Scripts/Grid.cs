using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Grid : MonoBehaviour
{
    public int width = 16;
    public int height = 9;
    public float tileSize = 1f;
    public GameObject tilePrefab;
    public Tile[,] tiles;

    public int maxTileIndex = 35;
    public Sprite[] tileSprites;
    void Start()
    {
        GenerateGrid();
    }

    void GenerateGrid()
    {
        tiles = new Tile[width, height];

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                Vector3 position = new Vector3(x * tileSize, y * tileSize, 0);
                GameObject tileObj = Instantiate(tilePrefab, position, Quaternion.identity);
                tileObj.transform.parent = transform;
                Tile tile = tileObj.GetComponent<Tile>();
                int tileIndex = Random.Range(0, maxTileIndex);
                Debug.Log($"Generated tile index: {tileIndex} at position ({x}, {y})");
                tile.SetTilePositionAndIndex(x, y, tileIndex, tileSprites[tileIndex]);
                tile.tileSpriteRenderer.sortingOrder = x + y;
                tiles[x, y] = tile;
            }
        }
        SetCamera();
    }

    private void SetCamera()
    {
        Camera.main.transform.position = new Vector3((width - 1) * tileSize / 2, (height - 1) * tileSize / 2, -10);
    }
}
