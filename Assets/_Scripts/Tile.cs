using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Tile : MonoBehaviour
{
    public Vector2Int tilePosition;
    public int tileIndex;
    public Sprite normalSprite;
    public Sprite highlightedSprite;

    public SpriteRenderer tileSpriteRenderer;
    public SpriteRenderer tileSkinRenderer;

    void Awake()
    {
        // tileSkinRenderer = GetComponentInChildren<SpriteRenderer>();
        //tileSpriteRenderer = GetComponent<SpriteRenderer>();
    }

    public void SetTilePositionAndIndex(int x, int y, int index, Sprite sprite)
    {
        tilePosition = new Vector2Int(x, y);
        tileIndex = index;
        tileSkinRenderer.sprite = sprite;
    }


    public void Highlight()
    {
        tileSpriteRenderer.sprite = highlightedSprite;
    }

    public void Unhighlight()
    {
        tileSpriteRenderer.sprite = normalSprite;
    }
}
