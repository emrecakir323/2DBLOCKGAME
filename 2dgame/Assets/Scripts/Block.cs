using UnityEngine;

public class Block : MonoBehaviour
{
    public int x, y;
    public int colorID;

    private Sprite _defaultSprite, _iconA, _iconB, _iconC;
    private SpriteRenderer _renderer;

    void Awake() => _renderer = GetComponent<SpriteRenderer>();

    public void SetBlockData(int xPos, int yPos, int color, Sprite def, Sprite a, Sprite b, Sprite c)
    {
        x = xPos;
        y = yPos;
        colorID = color;
        _defaultSprite = def;
        _iconA = a;
        _iconB = b;
        _iconC = c;
        _renderer.sprite = _defaultSprite;
    }

    public void UpdateVisual(int groupSize, int A, int B, int C)
    {
        if (groupSize >= C) _renderer.sprite = _iconC;
        else if (groupSize >= B) _renderer.sprite = _iconB;
        else if (groupSize >= A) _renderer.sprite = _iconA;
        else _renderer.sprite = _defaultSprite;
    }

    private void OnMouseDown()
    {
        if (GridManager.Instance != null)
            GridManager.Instance.OnBlockClicked(this);
    }
}