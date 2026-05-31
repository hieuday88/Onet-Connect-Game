using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GridManager : Singleton<GridManager>
{
    [Header("Play Area")]
    [Min(2)] public int playWidth = 16;
    [Min(2)] public int playHeight = 9;

    [Header("Tile")]
    public float tileSizeX = 1f;
    public float tileSizeY = 1f;
    public GameObject tilePrefab;
    public Sprite[] tileAnimalSprites;
    public Sprite[] tileFoodSprites;

    [Header("Connect Line")]
    [SerializeField] private LineRenderer lineRenderer;
    [SerializeField] private float lineDuration = 0.2f;
    [SerializeField] private float lineZOffset = -0.1f;

    [Header("Generation")]
    [Tooltip("Số loại tile được dùng. Nếu lớn hơn số sprite hiện có thì tự lấy theo tileSprites.Length.")]
    [Min(1)] public int maxTileIndex = 35;

    [Tooltip("Khoảng cách Manhattan tối thiểu giữa 2 tile cùng cặp. Tăng số này để map khó nhìn hơn, nhưng quá cao sẽ khó sinh map.")]
    [Min(0)] public int minPairDistance = 0;

    [Tooltip("Số lần thử tạo lại toàn bộ map nếu thuật toán bị kẹt.")]
    [Min(1)] public int maxGenerationRestart = 20;

    [Tooltip("Giới hạn số node backtracking mỗi lần restart. Tăng nếu muốn map khó hơn nhưng sẽ tốn thời gian sinh hơn.")]
    [Min(1000)] public int maxBacktrackNodes = 150000;

    [Tooltip("Nếu thuật toán khó bị kẹt, tự sinh map an toàn bằng các cặp cạnh nhau để game không bị lỗi.")]
    public bool useSafeFallback = true;

    public Tile[,] tiles { get; private set; }
    public int[,] gridValues { get; private set; }

    public int Width => width;
    public int Height => height;
    public float LineDuration => lineDuration;

    private int width;
    private int height;

    private readonly List<PairData> solutionSteps = new List<PairData>();

    private static readonly Vector2Int[] Directions =
    {
        Vector2Int.left,
        Vector2Int.right,
        Vector2Int.up,
        Vector2Int.down
    };

    [System.Serializable]
    public struct PairData
    {
        public Vector2Int a;
        public Vector2Int b;
        public int tileValue;

        public PairData(Vector2Int a, Vector2Int b, int tileValue)
        {
            this.a = a;
            this.b = b;
            this.tileValue = tileValue;
        }
    }

    private int originalMaxTileIndex;
    private int originalMinPairDistance;
    private bool isFoodSkin = false;
    private int currentGravityType = 0;

    protected override void Awake()
    {
        base.Awake();
        originalMaxTileIndex = maxTileIndex;
        originalMinPairDistance = minPairDistance;
    }

    public IReadOnlyList<PairData> SolutionSteps => solutionSteps;

    public void GenerateGrid(int level)
    {
        maxTileIndex = Mathf.Clamp(originalMaxTileIndex + (level - 1) * 2, 1, tileAnimalSprites.Length);
        minPairDistance = Mathf.Clamp(originalMinPairDistance + (level - 1) / 2, 0, 3);
        maxBacktrackNodes = Mathf.Min(maxBacktrackNodes, 2000);
        maxGenerationRestart = Mathf.Min(maxGenerationRestart, 5);
        currentGravityType = (level - 1) % 5;

        width = playWidth + 2;
        height = playHeight + 2;

        if ((playWidth * playHeight) % 2 != 0)
        {
            Debug.LogError("Số ô chơi phải là số chẵn để sinh đủ cặp.");
            return;
        }

        if (tilePrefab == null)
        {
            Debug.LogError("Thiếu tilePrefab trong GridManager.");
            return;
        }

        if (tileAnimalSprites == null || tileAnimalSprites.Length == 0)
        {
            Debug.LogError("Thiếu tileSprites trong GridManager.");
            return;
        }

        ClearOldTiles();

        tiles = new Tile[width, height];
        gridValues = new int[width, height];

        bool generated = GenerateSolvableValues();

        if (!generated)
        {
            if (useSafeFallback)
            {
                Debug.LogWarning("Không sinh được map khó bằng backtracking. Đã dùng safe fallback: map vẫn có lời giải nhưng dễ hơn.");
                GenerateSafeAdjacentValues();
            }
            else
            {
                Debug.LogError("Không sinh được map có lời giải. Hãy giảm minPairDistance hoặc tăng maxGenerationRestart/maxBacktrackNodes.");
                return;
            }
        }

        CreateTileObjectsFromGrid();
        SetCamera();
    }

    private bool GenerateSolvableValues()
    {
        int usableTileTypeCount = GetUsableTileTypeCount();
        int playableCount = playWidth * playHeight;

        List<int> values = new List<int>(playableCount);
        for (int i = 0; i < playableCount / 2; i++)
        {
            int val = UnityEngine.Random.Range(1, usableTileTypeCount + 1);
            values.Add(val);
            values.Add(val);
        }

        for (int attempt = 0; attempt < 100; attempt++)
        {
            Shuffle(values);
            ResetGridValues();

            int index = 0;
            for (int x = 1; x < width - 1; x++)
            {
                for (int y = 1; y < height - 1; y++)
                {
                    gridValues[x, y] = values[index++];
                }
            }

            if (HasAnyValidMoves())
            {
                return true;
            }
        }

        return false;
    }

    private bool TryBuildSolvableMap(List<Vector2Int> emptyCells, int usableTileTypeCount, ref int nodeCount)
    {
        if (emptyCells.Count == 0)
            return true;

        nodeCount++;
        if (nodeCount > maxBacktrackNodes)
            return false;

        if (!TryChooseBestAnchor(emptyCells, out Vector2Int anchor, out List<Vector2Int> partners))
            return false;

        Shuffle(partners);

        foreach (Vector2Int partner in partners)
        {
            int anchorIndex = emptyCells.IndexOf(anchor);
            int partnerIndex = emptyCells.IndexOf(partner);

            if (anchorIndex < 0 || partnerIndex < 0)
                continue;

            int tileValue = Random.Range(1, usableTileTypeCount + 1);

            gridValues[anchor.x, anchor.y] = tileValue;
            gridValues[partner.x, partner.y] = tileValue;

            RemoveTwoCells(emptyCells, anchorIndex, partnerIndex);
            solutionSteps.Add(new PairData(anchor, partner, tileValue));

            if (TryBuildSolvableMap(emptyCells, usableTileTypeCount, ref nodeCount))
                return true;

            solutionSteps.RemoveAt(solutionSteps.Count - 1);
            RestoreTwoCells(emptyCells, anchorIndex, anchor, partnerIndex, partner);

            gridValues[anchor.x, anchor.y] = 0;
            gridValues[partner.x, partner.y] = 0;
        }

        return false;
    }

    private bool TryChooseBestAnchor(List<Vector2Int> emptyCells, out Vector2Int bestAnchor, out List<Vector2Int> bestPartners)
    {
        bestAnchor = Vector2Int.zero;
        bestPartners = null;

        int bestCount = int.MaxValue;

        for (int i = 0; i < emptyCells.Count; i++)
        {
            Vector2Int a = emptyCells[i];
            List<Vector2Int> partners = new List<Vector2Int>();

            for (int j = 0; j < emptyCells.Count; j++)
            {
                if (i == j)
                    continue;

                Vector2Int b = emptyCells[j];

                if (!IsDistanceValid(a, b))
                    continue;

                if (CanConnectPathOnly(a, b))
                    partners.Add(b);
            }

            if (partners.Count == 0)
                return false;

            if (partners.Count < bestCount)
            {
                bestCount = partners.Count;
                bestAnchor = a;
                bestPartners = partners;

                if (bestCount == 1)
                    return true;
            }
        }

        return bestPartners != null;
    }

    private void GenerateSafeAdjacentValues()
    {
        ResetGridValues();
        solutionSteps.Clear();

        int usableTileTypeCount = GetUsableTileTypeCount();

        if (playWidth % 2 == 0)
        {
            for (int y = 1; y < height - 1; y++)
            {
                for (int x = 1; x < width - 1; x += 2)
                {
                    PlaceSafePair(new Vector2Int(x, y), new Vector2Int(x + 1, y), usableTileTypeCount);
                }
            }
        }
        else
        {
            for (int x = 1; x < width - 1; x++)
            {
                for (int y = 1; y < height - 1; y += 2)
                {
                    PlaceSafePair(new Vector2Int(x, y), new Vector2Int(x, y + 1), usableTileTypeCount);
                }
            }
        }

        solutionSteps.Reverse();
    }

    private void PlaceSafePair(Vector2Int a, Vector2Int b, int usableTileTypeCount)
    {
        int tileValue = Random.Range(1, usableTileTypeCount + 1);

        gridValues[a.x, a.y] = tileValue;
        gridValues[b.x, b.y] = tileValue;

        solutionSteps.Add(new PairData(a, b, tileValue));
    }

    private int GetUsableTileTypeCount()
    {
        return Mathf.Clamp(maxTileIndex, 1, tileAnimalSprites.Length);
    }

    private void ResetGridValues()
    {
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                gridValues[x, y] = 0;
            }
        }
    }

    private List<Vector2Int> GetPlayableCells()
    {
        List<Vector2Int> cells = new List<Vector2Int>(playWidth * playHeight);

        for (int x = 1; x < width - 1; x++)
        {
            for (int y = 1; y < height - 1; y++)
            {
                cells.Add(new Vector2Int(x, y));
            }
        }

        Shuffle(cells);
        return cells;
    }

    private bool IsDistanceValid(Vector2Int a, Vector2Int b)
    {
        int distance = Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
        return distance >= minPairDistance;
    }

    private void CreateTileObjectsFromGrid()
    {
        for (int x = 1; x < width - 1; x++)
        {
            for (int y = 1; y < height - 1; y++)
            {
                int tileValue = gridValues[x, y];

                if (tileValue == 0)
                    continue;

                Vector3 position = GetWorldPosition(x, y);

                GameObject tileObj = Instantiate(tilePrefab, position, Quaternion.identity, transform);
                Tile tile = tileObj.GetComponent<Tile>();

                if (tile == null)
                {
                    Debug.LogError("tilePrefab thiếu component Tile.");
                    Destroy(tileObj);
                    continue;
                }

                int spriteIndex = tileValue - 1;

                // Tile.tileIndex đang dùng để so sprite index, còn gridValues dùng tileValue = spriteIndex + 1.
                tile.Init(x, y, spriteIndex, tileAnimalSprites[spriteIndex]);

                if (tile.tileSpriteRenderer != null)
                    //tile.tileSpriteRenderer.sortingOrder = GetTileSortingOrder(x, y);

                tiles[x, y] = tile;
            }
        }
    }

    private Vector3 GetWorldPosition(int x, int y)
    {
        return new Vector3(
            x * tileSizeX + tileSizeX * 0.5f,
            y * tileSizeY + tileSizeY * 0.5f,
            0f
        );
    }

    public Vector3 GridToWorldPosition(Vector2Int gridPos)
    {
        return new Vector3(
            gridPos.x * tileSizeX + tileSizeX * 0.5f,
            gridPos.y * tileSizeY + tileSizeY * 0.5f,
            lineZOffset
        );
    }

    private int GetTileSortingOrder(int x, int y)
    {
        return -y * (width + 1) + x;
    }

    public void RemoveTile(int x, int y)
    {
        if (!IsInsideGrid(x, y))
            return;

        Tile tile = tiles[x, y];

        if (tile != null)
            Destroy(tile.gameObject);

        tiles[x, y] = null;
        gridValues[x, y] = 0;
    }

    public Vector2Int GetMouseGridPosition()
    {
        Camera mainCamera = Camera.main;

        if (mainCamera == null)
            return new Vector2Int(-1, -1);

        Vector3 mouseWorldPos = mainCamera.ScreenToWorldPoint(Input.mousePosition);

        int x = Mathf.FloorToInt(mouseWorldPos.x / tileSizeX);
        int y = Mathf.FloorToInt(mouseWorldPos.y / tileSizeY);

        return new Vector2Int(x, y);
    }

    public Tile GetTileAtPosition(int x, int y)
    {
        if (!IsInsideGrid(x, y))
            return null;

        return tiles[x, y];
    }

    public bool CanConnect(Vector2Int a, Vector2Int b)
    {
        return TryGetConnectPath(a, b, out _);
    }

    public bool TryGetConnectPath(Vector2Int a, Vector2Int b, out List<Vector2Int> path)
    {
        path = null;

        if (!IsInsideGrid(a) || !IsInsideGrid(b))
            return false;

        if (a == b)
            return false;

        if (gridValues[a.x, a.y] == 0 || gridValues[b.x, b.y] == 0)
            return false;

        if (gridValues[a.x, a.y] != gridValues[b.x, b.y])
            return false;

        if (CheckStraight(a, b))
        {
            path = new List<Vector2Int> { a, b };
            return true;
        }

        if (CheckOneCornerPath(a, b, out path))
            return true;

        if (CheckTwoCornerPath(a, b, out path))
            return true;

        return false;
    }

    private bool CanConnectPathOnly(Vector2Int a, Vector2Int b)
    {
        return CheckStraight(a, b) ||
               CheckOneCorner(a, b) ||
               CheckTwoCorner(a, b);
    }

    private bool CheckStraight(Vector2Int a, Vector2Int b)
    {
        if (a == b)
            return false;

        if (a.x == b.x)
        {
            int minY = Mathf.Min(a.y, b.y);
            int maxY = Mathf.Max(a.y, b.y);

            for (int y = minY + 1; y < maxY; y++)
            {
                if (gridValues[a.x, y] != 0)
                    return false;
            }

            return true;
        }

        if (a.y == b.y)
        {
            int minX = Mathf.Min(a.x, b.x);
            int maxX = Mathf.Max(a.x, b.x);

            for (int x = minX + 1; x < maxX; x++)
            {
                if (gridValues[x, a.y] != 0)
                    return false;
            }

            return true;
        }

        return false;
    }

    private bool CheckOneCorner(Vector2Int a, Vector2Int b)
    {
        Vector2Int corner1 = new Vector2Int(a.x, b.y);
        Vector2Int corner2 = new Vector2Int(b.x, a.y);

        return CanUseCorner(a, corner1, b) ||
               CanUseCorner(a, corner2, b);
    }

    private bool CheckOneCornerPath(Vector2Int a, Vector2Int b, out List<Vector2Int> path)
    {
        path = null;

        Vector2Int corner1 = new Vector2Int(a.x, b.y);
        Vector2Int corner2 = new Vector2Int(b.x, a.y);

        if (CanUseCorner(a, corner1, b))
        {
            path = new List<Vector2Int> { a, corner1, b };
            return true;
        }

        if (CanUseCorner(a, corner2, b))
        {
            path = new List<Vector2Int> { a, corner2, b };
            return true;
        }

        return false;
    }

    private bool CanUseCorner(Vector2Int a, Vector2Int corner, Vector2Int b)
    {
        if (!IsInsideGrid(corner))
            return false;

        if (gridValues[corner.x, corner.y] != 0)
            return false;

        return CheckStraight(a, corner) && CheckStraight(corner, b);
    }

    private bool CheckTwoCorner(Vector2Int a, Vector2Int b)
    {
        foreach (Vector2Int direction in Directions)
        {
            Vector2Int current = a + direction;

            while (IsInsideGrid(current))
            {
                if (gridValues[current.x, current.y] != 0)
                    break;

                if (CheckOneCorner(current, b))
                    return true;

                current += direction;
            }
        }

        return false;
    }

    private bool CheckTwoCornerPath(Vector2Int a, Vector2Int b, out List<Vector2Int> path)
    {
        path = null;

        foreach (Vector2Int direction in Directions)
        {
            Vector2Int current = a + direction;

            while (IsInsideGrid(current))
            {
                if (gridValues[current.x, current.y] != 0)
                    break;

                if (CheckOneCornerPath(current, b, out List<Vector2Int> subPath))
                {
                    path = new List<Vector2Int> { a };

                    // subPath = current -> corner -> b
                    // Nếu corner trùng current do case đặc biệt thì vẫn chạy ổn, nhưng thường là 3 điểm.
                    for (int i = 0; i < subPath.Count; i++)
                    {
                        path.Add(subPath[i]);
                    }

                    return true;
                }

                current += direction;
            }
        }

        return false;
    }

    private bool IsInsideGrid(Vector2Int p)
    {
        return IsInsideGrid(p.x, p.y);
    }

    private bool IsInsideGrid(int x, int y)
    {
        return x >= 0 && x < width && y >= 0 && y < height;
    }

    private void SetCamera()
    {
        Camera mainCamera = Camera.main;

        if (mainCamera == null)
            return;

        Vector3 center = new Vector3(
            width * tileSizeX * 0.5f,
            height * tileSizeY * 0.5f,
            -10f
        );

        mainCamera.transform.position = center + new Vector3(0, 0.3f, 0);
    }

    public void DrawConnectLine(List<Vector2Int> path)
    {
        if (lineRenderer == null || path == null || path.Count < 2)
            return;

        lineRenderer.positionCount = path.Count;

        for (int i = 0; i < path.Count; i++)
        {
            lineRenderer.SetPosition(i, GridToWorldPosition(path[i]));
        }

        StopCoroutine(nameof(HideLineAfterDelay));
        StartCoroutine(nameof(HideLineAfterDelay));
    }

    public void ClearConnectLine()
    {
        if (lineRenderer != null)
            lineRenderer.positionCount = 0;
    }

    private IEnumerator HideLineAfterDelay()
    {
        yield return new WaitForSeconds(lineDuration);
        ClearConnectLine();
    }

    private void ClearOldTiles()
    {
        ClearConnectLine();

        if (tiles == null)
            return;

        for (int x = 0; x < tiles.GetLength(0); x++)
        {
            for (int y = 0; y < tiles.GetLength(1); y++)
            {
                if (tiles[x, y] != null)
                    Destroy(tiles[x, y].gameObject);
            }
        }
    }

    private void RemoveTwoCells(List<Vector2Int> cells, int indexA, int indexB)
    {
        int first = Mathf.Min(indexA, indexB);
        int second = Mathf.Max(indexA, indexB);

        cells.RemoveAt(second);
        cells.RemoveAt(first);
    }

    private void RestoreTwoCells(List<Vector2Int> cells, int indexA, Vector2Int cellA, int indexB, Vector2Int cellB)
    {
        int firstIndex = Mathf.Min(indexA, indexB);
        int secondIndex = Mathf.Max(indexA, indexB);

        Vector2Int firstCell = indexA < indexB ? cellA : cellB;
        Vector2Int secondCell = indexA < indexB ? cellB : cellA;

        cells.Insert(firstIndex, firstCell);
        cells.Insert(secondIndex, secondCell);
    }

    private void Shuffle<T>(List<T> list)
    {
        for (int i = 0; i < list.Count; i++)
        {
            int randomIndex = Random.Range(i, list.Count);

            T temp = list[i];
            list[i] = list[randomIndex];
            list[randomIndex] = temp;
        }
    }

    public void ChangeSprite(bool isChange)
    {
        isFoodSkin = isChange;
        if (isChange)
        {
            foreach (Tile tile in tiles)
            {
                if (tile != null)
                {
                    tile.tileSkinRenderer.sprite = tileFoodSprites[tile.tileIndex];
                }
            }
        }
        else
        {
            foreach (Tile tile in tiles)
            {
                if (tile != null)
                {
                    tile.tileSkinRenderer.sprite = tileAnimalSprites[tile.tileIndex];
                }
            }
        }
    }

    public bool CheckLevelCleared()
    {
        for (int x = 1; x < width - 1; x++)
        {
            for (int y = 1; y < height - 1; y++)
            {
                if (tiles[x, y] != null)
                {
                    return false;
                }
            }
        }
        return true;
    }

    public bool HasAnyValidMoves()
    {
        List<Vector2Int> occupiedCells = new List<Vector2Int>();
        for (int x = 1; x < width - 1; x++)
        {
            for (int y = 1; y < height - 1; y++)
            {
                if (gridValues[x, y] != 0)
                {
                    occupiedCells.Add(new Vector2Int(x, y));
                }
            }
        }

        for (int i = 0; i < occupiedCells.Count; i++)
        {
            for (int j = i + 1; j < occupiedCells.Count; j++)
            {
                Vector2Int a = occupiedCells[i];
                Vector2Int b = occupiedCells[j];
                if (gridValues[a.x, a.y] == gridValues[b.x, b.y])
                {
                    if (CanConnect(a, b))
                    {
                        return true;
                    }
                }
            }
        }
        return false;
    }

    public void ShuffleRemainingTiles()
    {
        List<Vector2Int> occupiedCells = new List<Vector2Int>();
        List<int> values = new List<int>();

        for (int x = 1; x < width - 1; x++)
        {
            for (int y = 1; y < height - 1; y++)
            {
                if (gridValues[x, y] != 0)
                {
                    occupiedCells.Add(new Vector2Int(x, y));
                    values.Add(gridValues[x, y]);
                }
            }
        }

        if (occupiedCells.Count <= 2)
            return;

        int shuffleAttempts = 0;
        bool hasMoves = false;

        while (!hasMoves && shuffleAttempts < 100)
        {
            shuffleAttempts++;
            Shuffle(values);

            for (int i = 0; i < occupiedCells.Count; i++)
            {
                Vector2Int cell = occupiedCells[i];
                gridValues[cell.x, cell.y] = values[i];
            }

            hasMoves = HasAnyValidMoves();
        }

        for (int x = 1; x < width - 1; x++)
        {
            for (int y = 1; y < height - 1; y++)
            {
                Tile tile = tiles[x, y];
                if (tile != null)
                {
                    int val = gridValues[x, y];
                    int spriteIndex = val - 1;
                    tile.tileIndex = spriteIndex;
                    tile.tileSkinRenderer.sprite = isFoodSkin ? tileFoodSprites[spriteIndex] : tileAnimalSprites[spriteIndex];
                }
            }
        }
    }

    public void ApplyGravity()
    {
        if (currentGravityType == 1) ApplyGravityDown();
        else if (currentGravityType == 2) ApplyGravityUp();
        else if (currentGravityType == 3) ApplyGravityLeft();
        else if (currentGravityType == 4) ApplyGravityRight();
    }

    private void ApplyGravityDown()
    {
        for (int x = 1; x < width - 1; x++)
        {
            int writeY = 1;
            for (int y = 1; y < height - 1; y++)
            {
                if (gridValues[x, y] != 0)
                {
                    if (y != writeY)
                    {
                        gridValues[x, writeY] = gridValues[x, y];
                        gridValues[x, y] = 0;
                        tiles[x, writeY] = tiles[x, y];
                        tiles[x, y] = null;
                        if (tiles[x, writeY] != null)
                        {
                            tiles[x, writeY].tilePosition = new Vector2Int(x, writeY);
                            StartCoroutine(SlideTileToPosition(tiles[x, writeY], GridToWorldPosition(new Vector2Int(x, writeY))));
                        }
                    }
                    writeY++;
                }
            }
        }
    }

    private void ApplyGravityUp()
    {
        for (int x = 1; x < width - 1; x++)
        {
            int writeY = height - 2;
            for (int y = height - 2; y >= 1; y--)
            {
                if (gridValues[x, y] != 0)
                {
                    if (y != writeY)
                    {
                        gridValues[x, writeY] = gridValues[x, y];
                        gridValues[x, y] = 0;
                        tiles[x, writeY] = tiles[x, y];
                        tiles[x, y] = null;
                        if (tiles[x, writeY] != null)
                        {
                            tiles[x, writeY].tilePosition = new Vector2Int(x, writeY);
                            StartCoroutine(SlideTileToPosition(tiles[x, writeY], GridToWorldPosition(new Vector2Int(x, writeY))));
                        }
                    }
                    writeY--;
                }
            }
        }
    }

    private void ApplyGravityLeft()
    {
        for (int y = 1; y < height - 1; y++)
        {
            int writeX = 1;
            for (int x = 1; x < width - 1; x++)
            {
                if (gridValues[x, y] != 0)
                {
                    if (x != writeX)
                    {
                        gridValues[writeX, y] = gridValues[x, y];
                        gridValues[x, y] = 0;
                        tiles[writeX, y] = tiles[x, y];
                        tiles[x, y] = null;
                        if (tiles[writeX, y] != null)
                        {
                            tiles[writeX, y].tilePosition = new Vector2Int(writeX, y);
                            StartCoroutine(SlideTileToPosition(tiles[writeX, y], GridToWorldPosition(new Vector2Int(writeX, y))));
                        }
                    }
                    writeX++;
                }
            }
        }
    }

    private void ApplyGravityRight()
    {
        for (int y = 1; y < height - 1; y++)
        {
            int writeX = width - 2;
            for (int x = width - 2; x >= 1; x--)
            {
                if (gridValues[x, y] != 0)
                {
                    if (x != writeX)
                    {
                        gridValues[writeX, y] = gridValues[x, y];
                        gridValues[x, y] = 0;
                        tiles[writeX, y] = tiles[x, y];
                        tiles[x, y] = null;
                        if (tiles[writeX, y] != null)
                        {
                            tiles[writeX, y].tilePosition = new Vector2Int(writeX, y);
                            StartCoroutine(SlideTileToPosition(tiles[writeX, y], GridToWorldPosition(new Vector2Int(writeX, y))));
                        }
                    }
                    writeX--;
                }
            }
        }
    }

    private IEnumerator SlideTileToPosition(Tile tile, Vector3 targetPos)
    {
        Vector3 startPos = tile.transform.position;
        float elapsed = 0f;
        float duration = 0.15f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            if (tile == null) yield break;
            tile.transform.position = Vector3.Lerp(startPos, targetPos, elapsed / duration);
            yield return null;
        }
        if (tile != null) tile.transform.position = targetPos;
    }
}

