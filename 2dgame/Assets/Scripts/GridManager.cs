using UnityEngine;
using System.Collections;
using System.Collections.Generic;

[System.Serializable]
public class ColorSet
{
    public string colorName;
    public Sprite defaultSprite, iconA, iconB, iconC;
}

public class GridManager : MonoBehaviour
{
    public static GridManager Instance;

    [Header("Board Settings")]
    public int M = 10; // Satýr
    public int N = 8;  // Sütun
    public int K = 6;  // Renk Sayýsý
    public int A = 4, B = 7, C = 9; // Ýkon Eþikleri

    [Header("References")]
    public Block blockPrefab;
    public List<ColorSet> colorSets;

    private Block[,] _grid;
    private bool _isProcessing = false;

    void Awake() => Instance = this;
    void Start() => GenerateBoard();

    public void GenerateBoard()
    {
        _grid = new Block[N, M];
        for (int x = 0; x < N; x++)
        {
            for (int y = 0; y < M; y++)
            {
                CreateBlockAt(x, y);
            }
        }
        CenterCamera();
        UpdateAllMatches();
    }

    void CreateBlockAt(int x, int y)
    {
        
        Block newBlock = ObjectPooler.Instance.GetBlock(); // YENÝ: Havuzdan al

        Vector3 spawnPos = new Vector3(x, M + 2, 0);
        newBlock.transform.position = spawnPos;
        newBlock.transform.rotation = Quaternion.identity;

        int rand = Random.Range(0, K);
        ColorSet set = colorSets[rand];
        newBlock.SetBlockData(x, y, rand, set.defaultSprite, set.iconA, set.iconB, set.iconC);

        _grid[x, y] = newBlock;
        StartCoroutine(MoveBlockSmoothly(newBlock, new Vector3(x, y, 0)));
    }

    IEnumerator MoveBlockSmoothly(Block b, Vector3 target)
    {
        float elapsed = 0, duration = 0.2f;
        Vector3 start = b.transform.position;
        while (elapsed < duration)
        {
            if (b == null) yield break;
            b.transform.position = Vector3.Lerp(start, target, elapsed / duration);
            elapsed += Time.deltaTime;
            yield return null;
        }
        if (b != null) b.transform.position = target;
    }

    public void OnBlockClicked(Block clicked)
    {
        if (_isProcessing) return;
        List<Block> group = GetMatchGroup(clicked);

        if (group.Count >= 2)
        {
            _isProcessing = true;
            foreach (Block b in group)
            {
                _grid[b.x, b.y] = null;
                
                ObjectPooler.Instance.ReturnBlock(b); 
            }
            ApplyGravity();
        }
    }

    public List<Block> GetMatchGroup(Block start)
    {
        List<Block> group = new List<Block>();
        if (start == null) return group;
        List<Block> toCheck = new List<Block> { start };
        int color = start.colorID;
        while (toCheck.Count > 0)
        {
            Block curr = toCheck[0];
            toCheck.RemoveAt(0);
            group.Add(curr);
            foreach (Block n in GetNeighbors(curr))
            {
                if (n != null && n.colorID == color && !group.Contains(n) && !toCheck.Contains(n))
                    toCheck.Add(n);
            }
        }
        return group;
    }

    List<Block> GetNeighbors(Block b)
    {
        List<Block> res = new List<Block>();
        if (b.x > 0) res.Add(_grid[b.x - 1, b.y]);
        if (b.x < N - 1) res.Add(_grid[b.x + 1, b.y]);
        if (b.y > 0) res.Add(_grid[b.x, b.y - 1]);
        if (b.y < M - 1) res.Add(_grid[b.x, b.y + 1]);
        return res;
    }

    public void ApplyGravity()
    {
        for (int x = 0; x < N; x++)
        {
            int empty = 0;
            for (int y = 0; y < M; y++)
            {
                if (_grid[x, y] == null) empty++;
                else if (empty > 0)
                {
                    Block b = _grid[x, y];
                    _grid[x, y - empty] = b;
                    _grid[x, y] = null;
                    b.y -= empty;
                    StartCoroutine(MoveBlockSmoothly(b, new Vector3(x, b.y, 0)));
                }
            }
            for (int i = 0; i < empty; i++) CreateBlockAt(x, M - empty + i);
        }
        StartCoroutine(PostMoveSequence());
    }

    IEnumerator PostMoveSequence()
    {
        yield return new WaitForSeconds(0.3f);
        UpdateAllMatches();
        CheckForDeadlock();
        _isProcessing = false;
    }

    void CheckForDeadlock()
    {
        for (int x = 0; x < N; x++)
        {
            for (int y = 0; y < M; y++)
            {
                if (GetMatchGroup(_grid[x, y]).Count >= 2) return;
            }
        }
        ShuffleBoard();
    }

    void ShuffleBoard()
    {
        List<int> colorsOnBoard = new List<int>();
        foreach (Block b in _grid) colorsOnBoard.Add(b.colorID);

        for (int i = 0; i < colorsOnBoard.Count; i++)
        {
            int temp = colorsOnBoard[i];
            int randomIndex = Random.Range(i, colorsOnBoard.Count);
            colorsOnBoard[i] = colorsOnBoard[randomIndex];
            colorsOnBoard[randomIndex] = temp;
        }

        int index = 0;
        for (int x = 0; x < N; x++)
        {
            for (int y = 0; y < M; y++)
            {
                int newColor = colorsOnBoard[index++];
                ColorSet set = colorSets[newColor];
                _grid[x, y].SetBlockData(x, y, newColor, set.defaultSprite, set.iconA, set.iconB, set.iconC);
            }
        }
        UpdateAllMatches();
        CheckForDeadlock();
    }

    public void UpdateAllMatches()
    {
        HashSet<Block> visited = new HashSet<Block>();
        for (int x = 0; x < N; x++)
        {
            for (int y = 0; y < M; y++)
            {
                Block b = _grid[x, y];
                if (b == null || visited.Contains(b)) continue;
                List<Block> group = GetMatchGroup(b);
                foreach (Block m in group)
                {
                    visited.Add(m);
                    m.UpdateVisual(group.Count, A, B, C);
                }
            }
        }
    }

    void CenterCamera()
    {
        // Izgaranýn tam orta noktasýný hesaplýyoruz: (N-1)/2 ve (M-1)/2
        float centerX = (float)N / 2f - 0.5f;
        float centerY = (float)M / 2f - 0.5f;

        // Kamerayý merkeze taþýyoruz, Z her zaman -10'da kalsýn
        Camera.main.transform.position = new Vector3(centerX, centerY, -3);


        // Ekranýn enine mi boyuna mý olduðunu kontrol ederek tahtayý sýðdýrýyoruz
        // OrthographicSize, kameranýn dikey görüþ alanýnýn yarýsýdýr.
        float aspectRatio = (float)Screen.width / Screen.height;
        float verticalSize = (float)M / 2f + 1f; // +1f boþluk (padding) býrakýr
        float horizontalSize = ((float)N / 2f + 1f) / aspectRatio;

        Camera.main.orthographicSize = Mathf.Max(verticalSize, horizontalSize);
    }
}