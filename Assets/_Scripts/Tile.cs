using System.Collections;
using System.Collections.Generic;
using JetBrains.Annotations;
using UnityEngine;

public class Tile : MonoBehaviour
{
    public Vector2Int tilePosition;
    public int tileIndex;
    public Sprite normalSprite;
    public Sprite highlightedSprite;
    public Sprite hintSprite;

    public SpriteRenderer tileSpriteRenderer;
    public SpriteRenderer tileSkinRenderer;


    void Awake()
    {
        // tileSkinRenderer = GetComponentInChildren<SpriteRenderer>();
        //tileSpriteRenderer = GetComponent<SpriteRenderer>();
    }

    public void Init(int x, int y, int index, Sprite sprite)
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

    public void Hint()
    {
        tileSpriteRenderer.sprite = hintSprite;
    }
}
