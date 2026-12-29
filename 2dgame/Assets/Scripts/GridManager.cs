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
    public int M = 10; // Satir
    public int N = 8;  // Sutun
    public int K = 6;  // Renk Sayisi
    public int A = 4, B = 7, C = 9; // Icon thresholds

    [Header("References")]
    public Block blockPrefab;
    public List<ColorSet> colorSets;

    [Header("Level Settings")]
    public int currentLevel = 1;
    public int targetScore = 1200;
    public int movesRemaining = 25;
    private bool _isLevelActive = true;

    private Block[,] _grid;
    private bool _isProcessing = false;

    private int _score = 0;
    private UnityEngine.UI.Text _levelText;
    private UnityEngine.UI.Text _movesText;
    private UnityEngine.UI.Text _scoreText;
    private UnityEngine.UI.Image _progressBarFill;
    private UnityEngine.UI.Text _progressBarText;
    private GameObject _overlayPanel;
    private UnityEngine.UI.Text _overlayTitleText;
    private UnityEngine.UI.Text _overlayButtonText;
    private Coroutine _scorePulseCoroutine;

    private RectTransform _shineRect;
    private float _shineSpeed = 280f; // Speed of the sliding shine
    private Coroutine _barAnimCoroutine;
    
    private int _lastWidth = 0;
    private int _lastHeight = 0;

    void Awake() => Instance = this;

    void Start()
    {
        InitializeUI();
        LoadLevel(1);
    }

    void Update()
    {
        if (Screen.width != _lastWidth || Screen.height != _lastHeight)
        {
            _lastWidth = Screen.width;
            _lastHeight = Screen.height;
            CenterCamera();
        }

        // Animate the progress bar shine overlay
        if (_shineRect != null && _progressBarFill != null)
        {
            float fillWidth = _progressBarFill.rectTransform.rect.width;
            if (fillWidth > 0f)
            {
                Vector2 pos = _shineRect.anchoredPosition;
                pos.x += _shineSpeed * Time.deltaTime;
                
                // Loop back once it slides past the filled green area
                if (pos.x > fillWidth + 50f)
                {
                    pos.x = -60f;
                }
                _shineRect.anchoredPosition = pos;
            }
        }
    }

    public void LoadLevel(int levelNum)
    {
        currentLevel = levelNum;

        // Calculate dynamic difficulty
        N = Mathf.Clamp(6 + (currentLevel / 5), 6, 10);
        M = Mathf.Clamp(6 + (currentLevel / 4), 6, 10);
        K = Mathf.Clamp(3 + (currentLevel / 3), 3, 6);

        targetScore = 1200 + (currentLevel - 1) * 1000;
        movesRemaining = Mathf.Clamp(25 - (currentLevel / 5), 15, 30);

        _score = 0;
        _isLevelActive = true;
        _isProcessing = false;

        ClearBoard();
        GenerateBoard();
        UpdateUI();
    }

    void ClearBoard()
    {
        if (_grid == null) return;
        foreach (Block b in _grid)
        {
            if (b != null)
            {
                ObjectPooler.Instance.ReturnBlock(b);
            }
        }
        _grid = null;
    }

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
        Block newBlock = ObjectPooler.Instance.GetBlock();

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

    void InitializeUI()
    {
        // Load custom bubbly game font (Lilita One) from Resources/Fonts
        Font defaultFont = Resources.Load<Font>("Fonts/LilitaOne-Regular");
        if (defaultFont == null)
        {
            try
            {
                defaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            catch {}
        }
        if (defaultFont == null)
        {
            defaultFont = Font.CreateDynamicFontFromOSFont("Arial", 40);
        }

        // 1. Create Canvas
        GameObject canvasGo = new GameObject("ScoreCanvas");
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasGo.AddComponent<UnityEngine.UI.CanvasScaler>().uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasGo.AddComponent<UnityEngine.UI.GraphicRaycaster>();

        // Create EventSystem if missing in the scene
        if (UnityEngine.EventSystems.EventSystem.current == null)
        {
            GameObject eventSystemGo = new GameObject("EventSystem");
            eventSystemGo.AddComponent<UnityEngine.EventSystems.EventSystem>();
            eventSystemGo.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        }

        // 2. Create Header Background Panel
        GameObject headerPanel = new GameObject("HeaderPanel");
        headerPanel.transform.SetParent(canvasGo.transform, false);
        RectTransform headerRect = headerPanel.AddComponent<RectTransform>();
        headerRect.anchorMin = new Vector2(0f, 1f);
        headerRect.anchorMax = new Vector2(1f, 1f);
        headerRect.pivot = new Vector2(0.5f, 1f);
        headerRect.anchoredPosition = new Vector2(0, 0);
        headerRect.sizeDelta = new Vector2(0, 160);
        
        UnityEngine.UI.Image headerImg = headerPanel.AddComponent<UnityEngine.UI.Image>();
        headerImg.color = new Color(0.08f, 0.08f, 0.1f, 0.7f);

        // 3. Create Level Text (Top-Left)
        GameObject levelGo = new GameObject("LevelText");
        levelGo.transform.SetParent(headerPanel.transform, false);
        _levelText = levelGo.AddComponent<UnityEngine.UI.Text>();
        _levelText.font = defaultFont;
        _levelText.fontSize = 42;
        _levelText.alignment = TextAnchor.MiddleLeft;
        _levelText.color = Color.white;
        _levelText.text = "Level: 1";
        
        RectTransform levelRect = levelGo.GetComponent<RectTransform>();
        levelRect.anchorMin = new Vector2(0f, 0.5f);
        levelRect.anchorMax = new Vector2(0f, 0.5f);
        levelRect.pivot = new Vector2(0f, 0.5f);
        levelRect.anchoredPosition = new Vector2(40, 10);
        levelRect.sizeDelta = new Vector2(250, 100);
        
        levelGo.AddComponent<UnityEngine.UI.Shadow>().effectColor = new Color(0,0,0,0.5f);

        // 4. Create Moves Text (Top-Right)
        GameObject movesGo = new GameObject("MovesText");
        movesGo.transform.SetParent(headerPanel.transform, false);
        _movesText = movesGo.AddComponent<UnityEngine.UI.Text>();
        _movesText.font = defaultFont;
        _movesText.fontSize = 42;
        _movesText.alignment = TextAnchor.MiddleRight;
        _movesText.color = new Color(1f, 0.85f, 0.2f, 1f); // Golden yellow
        _movesText.text = "Moves: 25";
        
        RectTransform movesRect = movesGo.GetComponent<RectTransform>();
        movesRect.anchorMin = new Vector2(1f, 0.5f);
        movesRect.anchorMax = new Vector2(1f, 0.5f);
        movesRect.pivot = new Vector2(1f, 0.5f);
        movesRect.anchoredPosition = new Vector2(-40, 10);
        movesRect.sizeDelta = new Vector2(250, 100);
        
        movesGo.AddComponent<UnityEngine.UI.Shadow>().effectColor = new Color(0,0,0,0.5f);

        // 5. Create Score Text (Top-Center)
        GameObject textGo = new GameObject("ScoreText");
        textGo.transform.SetParent(headerPanel.transform, false);
        _scoreText = textGo.AddComponent<UnityEngine.UI.Text>();
        _scoreText.font = defaultFont;
        _scoreText.fontSize = 40;
        _scoreText.alignment = TextAnchor.MiddleCenter;
        _scoreText.color = Color.white;
        _scoreText.text = "Score: 0";

        RectTransform rect = textGo.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0, -20);
        rect.sizeDelta = new Vector2(300, 60);

        textGo.AddComponent<UnityEngine.UI.Shadow>().effectColor = new Color(0f, 0f, 0f, 0.6f);

        // 6. Create Full-Width Progress Bar Background (Bottom of Header)
        GameObject barBgGo = new GameObject("ProgressBarBg");
        barBgGo.transform.SetParent(headerPanel.transform, false);
        RectTransform barBgRect = barBgGo.AddComponent<RectTransform>();
        
        barBgRect.anchorMin = new Vector2(0f, 0f); // Bottom-left
        barBgRect.anchorMax = new Vector2(1f, 0f); // Bottom-right
        barBgRect.pivot = new Vector2(0.5f, 0f); // Bottom center
        barBgRect.anchoredPosition = new Vector2(0, 0); // Bottom edge
        barBgRect.sizeDelta = new Vector2(0, 24); // Full width, 24px height
        
        UnityEngine.UI.Image bgImg = barBgGo.AddComponent<UnityEngine.UI.Image>();
        bgImg.color = new Color(0.12f, 0.12f, 0.15f, 0.95f);
        
        barBgGo.AddComponent<UnityEngine.UI.Mask>().showMaskGraphic = true;

        // 7. Create Progress Bar Fill
        GameObject barFillGo = new GameObject("ProgressBarFill");
        barFillGo.transform.SetParent(barBgGo.transform, false);
        RectTransform barFillRect = barFillGo.AddComponent<RectTransform>();
        barFillRect.anchorMin = new Vector2(0f, 0f);
        barFillRect.anchorMax = new Vector2(0f, 1f); // Start at 0 width
        barFillRect.pivot = new Vector2(0f, 0.5f);
        barFillRect.offsetMin = Vector2.zero;
        barFillRect.offsetMax = Vector2.zero;
        
        _progressBarFill = barFillGo.AddComponent<UnityEngine.UI.Image>();
        _progressBarFill.color = new Color(0.18f, 0.8f, 0.25f, 1f); // Vibrant green
        _progressBarFill.type = UnityEngine.UI.Image.Type.Simple;

        // 7b. Create Progress Bar Shine Overlay (Sliding highlight)
        GameObject shineGo = new GameObject("ProgressBarShine");
        shineGo.transform.SetParent(_progressBarFill.transform, false);
        _shineRect = shineGo.AddComponent<RectTransform>();
        _shineRect.anchorMin = new Vector2(0f, 0f);
        _shineRect.anchorMax = new Vector2(0f, 1f);
        _shineRect.pivot = new Vector2(0.5f, 0.5f);
        _shineRect.sizeDelta = new Vector2(60, 0); // 60px width, stretches vertically
        _shineRect.anchoredPosition = new Vector2(-30, 0);

        UnityEngine.UI.Image shineImg = shineGo.AddComponent<UnityEngine.UI.Image>();
        shineImg.color = new Color(1f, 1f, 1f, 0.25f); // Soft white glow

        // 8. Create Progress Bar Target Text
        GameObject barTextGo = new GameObject("ProgressBarText");
        barTextGo.transform.SetParent(barBgGo.transform, false);
        _progressBarText = barTextGo.AddComponent<UnityEngine.UI.Text>();
        _progressBarText.font = defaultFont;
        _progressBarText.fontSize = 18;
        _progressBarText.alignment = TextAnchor.MiddleCenter;
        _progressBarText.color = Color.white;
        _progressBarText.text = "0 / 1200";
        
        RectTransform barTextRect = barTextGo.GetComponent<RectTransform>();
        barTextRect.anchorMin = new Vector2(0f, 0f);
        barTextRect.anchorMax = new Vector2(1f, 1f);
        barTextRect.sizeDelta = new Vector2(0, 0);
        
        barTextGo.AddComponent<UnityEngine.UI.Shadow>().effectColor = new Color(0,0,0,0.5f);

        // 9. Create Win/Loss Overlay Panel
        _overlayPanel = new GameObject("OverlayPanel");
        _overlayPanel.transform.SetParent(canvasGo.transform, false);
        RectTransform overlayRect = _overlayPanel.AddComponent<RectTransform>();
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.sizeDelta = Vector2.zero;
        
        UnityEngine.UI.Image overlayImg = _overlayPanel.AddComponent<UnityEngine.UI.Image>();
        overlayImg.color = new Color(0.05f, 0.05f, 0.08f, 0.92f);
        
        _overlayPanel.AddComponent<CanvasGroup>();

        // 10. Create Title Text in Overlay
        GameObject titleGo = new GameObject("OverlayTitleText");
        titleGo.transform.SetParent(_overlayPanel.transform, false);
        _overlayTitleText = titleGo.AddComponent<UnityEngine.UI.Text>();
        _overlayTitleText.font = defaultFont;
        _overlayTitleText.fontSize = 62;
        _overlayTitleText.alignment = TextAnchor.MiddleCenter;
        _overlayTitleText.color = Color.white;
        _overlayTitleText.text = "LEVEL COMPLETE!";
        
        RectTransform titleRect = titleGo.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.5f, 0.5f);
        titleRect.anchorMax = new Vector2(0.5f, 0.5f);
        titleRect.pivot = new Vector2(0.5f, 0.5f);
        titleRect.anchoredPosition = new Vector2(0, 80);
        titleRect.sizeDelta = new Vector2(600, 100);
        
        titleGo.AddComponent<UnityEngine.UI.Shadow>().effectColor = new Color(0,0,0,0.6f);

        // 11. Create Button in Overlay
        GameObject buttonGo = new GameObject("OverlayButton");
        buttonGo.transform.SetParent(_overlayPanel.transform, false);
        RectTransform btnRect = buttonGo.AddComponent<RectTransform>();
        btnRect.anchorMin = new Vector2(0.5f, 0.5f);
        btnRect.anchorMax = new Vector2(0.5f, 0.5f);
        btnRect.pivot = new Vector2(0.5f, 0.5f);
        btnRect.anchoredPosition = new Vector2(0, -60);
        btnRect.sizeDelta = new Vector2(280, 75);
        
        UnityEngine.UI.Image btnImg = buttonGo.AddComponent<UnityEngine.UI.Image>();
        btnImg.color = new Color(0.12f, 0.58f, 0.95f, 1f); // Blue
        
        UnityEngine.UI.Button btn = buttonGo.AddComponent<UnityEngine.UI.Button>();
        btn.onClick.AddListener(OnOverlayButtonClicked);

        // 12. Create Button Text
        GameObject btnTextGo = new GameObject("OverlayButtonText");
        btnTextGo.transform.SetParent(buttonGo.transform, false);
        _overlayButtonText = btnTextGo.AddComponent<UnityEngine.UI.Text>();
        _overlayButtonText.font = defaultFont;
        _overlayButtonText.fontSize = 30;
        _overlayButtonText.alignment = TextAnchor.MiddleCenter;
        _overlayButtonText.color = Color.white;
        _overlayButtonText.text = "Next Level";
        
        RectTransform btnTextRect = btnTextGo.GetComponent<RectTransform>();
        btnTextRect.anchorMin = Vector2.zero;
        btnTextRect.anchorMax = Vector2.one;
        btnTextRect.sizeDelta = Vector2.zero;

        _overlayPanel.SetActive(false);
    }

    void UpdateUI()
    {
        if (_levelText != null) _levelText.text = "Level: " + currentLevel;
        if (_movesText != null) _movesText.text = "Moves: " + movesRemaining;
        if (_scoreText != null) _scoreText.text = "Score: " + _score;
        if (_progressBarFill != null)
        {
            float targetFill = Mathf.Clamp01((float)_score / targetScore);
            AnimateProgressBar(targetFill);
        }
        if (_progressBarText != null)
        {
            _progressBarText.text = _score + " / " + targetScore;
        }
    }

    void AnimateProgressBar(float targetFill)
    {
        if (_barAnimCoroutine != null) StopCoroutine(_barAnimCoroutine);
        _barAnimCoroutine = StartCoroutine(ProgressBarLerp(targetFill));
    }

    IEnumerator ProgressBarLerp(float targetFill)
    {
        if (_progressBarFill == null) yield break;
        float startFill = _progressBarFill.rectTransform.anchorMax.x;
        float elapsed = 0f;
        float duration = 0.25f;
        while (elapsed < duration)
        {
            if (_progressBarFill == null) yield break;
            float currentFill = Mathf.Lerp(startFill, targetFill, elapsed / duration);
            _progressBarFill.rectTransform.anchorMax = new Vector2(currentFill, 1f);
            _progressBarFill.rectTransform.offsetMin = Vector2.zero;
            _progressBarFill.rectTransform.offsetMax = Vector2.zero;
            elapsed += Time.deltaTime;
            yield return null;
        }
        if (_progressBarFill != null)
        {
            _progressBarFill.rectTransform.anchorMax = new Vector2(targetFill, 1f);
            _progressBarFill.rectTransform.offsetMin = Vector2.zero;
            _progressBarFill.rectTransform.offsetMax = Vector2.zero;
        }
    }

    void AddScore(int amount)
    {
        _score += amount;
        UpdateUI();
        if (_scoreText != null)
        {
            if (_scorePulseCoroutine != null) StopCoroutine(_scorePulseCoroutine);
            _scorePulseCoroutine = StartCoroutine(PulseScoreText());
        }
        CheckLevelState();
    }

    IEnumerator PulseScoreText()
    {
        if (_scoreText == null) yield break;
        RectTransform rect = _scoreText.GetComponent<RectTransform>();
        float elapsed = 0f;
        float duration = 0.22f;
        Vector3 baseScale = Vector3.one;
        Vector3 peakScale = Vector3.one * 1.25f;

        while (elapsed < duration * 0.5f)
        {
            rect.localScale = Vector3.Lerp(baseScale, peakScale, elapsed / (duration * 0.5f));
            elapsed += Time.deltaTime;
            yield return null;
        }
        
        elapsed = 0f;
        while (elapsed < duration * 0.5f)
        {
            rect.localScale = Vector3.Lerp(peakScale, baseScale, elapsed / (duration * 0.5f));
            elapsed += Time.deltaTime;
            yield return null;
        }
        rect.localScale = baseScale;
    }

    void CheckLevelState()
    {
        if (!_isLevelActive) return;

        if (_score >= targetScore)
        {
            _isLevelActive = false;
            StartCoroutine(ShowOverlaySequence(true));
        }
        else if (movesRemaining <= 0 && !_isProcessing)
        {
            _isLevelActive = false;
            StartCoroutine(ShowOverlaySequence(false));
        }
    }

    IEnumerator ShowOverlaySequence(bool win)
    {
        yield return new WaitForSeconds(0.6f);
        _overlayPanel.SetActive(true);
        CanvasGroup cg = _overlayPanel.GetComponent<CanvasGroup>();
        cg.alpha = 0f;

        if (win)
        {
            _overlayTitleText.text = "LEVEL COMPLETE!";
            _overlayTitleText.color = new Color(0.18f, 0.8f, 0.25f, 1f); // Bubbly green
            _overlayButtonText.text = "Next Level";
        }
        else
        {
            _overlayTitleText.text = "GAME OVER";
            _overlayTitleText.color = new Color(0.9f, 0.18f, 0.2f, 1f); // Red
            _overlayButtonText.text = "Try Again";
        }

        float elapsed = 0f;
        float duration = 0.35f;
        while (elapsed < duration)
        {
            cg.alpha = Mathf.Lerp(0f, 1f, elapsed / duration);
            elapsed += Time.deltaTime;
            yield return null;
        }
        cg.alpha = 1f;
    }

    void OnOverlayButtonClicked()
    {
        _overlayPanel.SetActive(false);
        if (_score >= targetScore)
        {
            LoadLevel(currentLevel + 1);
        }
        else
        {
            LoadLevel(currentLevel);
        }
    }

    public void OnBlockClicked(Block clicked)
    {
        if (_isProcessing || !_isLevelActive) return;
        List<Block> group = GetMatchGroup(clicked);

        if (group.Count >= 2)
        {
            _isProcessing = true;
            
            // Decrement Moves
            movesRemaining = Mathf.Max(0, movesRemaining - 1);
            UpdateUI();

            // Calculate points: 100 points per block in the group
            int points = group.Count * 100;
            AddScore(points);

            // Start Blast Sequence (only the matched group is blasted)
            StartCoroutine(BlastSequence(group));
        }
    }

    IEnumerator BlastSequence(List<Block> group)
    {
        foreach (Block b in group)
        {
            SpawnBlastParticles(b);
            StartCoroutine(ScaleDownBlock(b));
        }

        yield return new WaitForSeconds(0.15f);

        foreach (Block b in group)
        {
            _grid[b.x, b.y] = null;
            ObjectPooler.Instance.ReturnBlock(b);
        }

        ApplyGravity();
    }

    IEnumerator ScaleDownBlock(Block b)
    {
        float elapsed = 0f;
        float duration = 0.15f;
        Vector3 originalScale = b.transform.localScale;

        while (elapsed < duration)
        {
            if (b == null) yield break;
            b.transform.localScale = Vector3.Lerp(originalScale, Vector3.zero, elapsed / duration);
            elapsed += Time.deltaTime;
            yield return null;
        }
        
        if (b != null)
        {
            b.transform.localScale = originalScale;
        }
    }

    void SpawnBlastParticles(Block b)
    {
        SpriteRenderer sr = b.GetComponent<SpriteRenderer>();
        if (sr == null || sr.sprite == null) return;

        Color particleColor = Color.white; 

        int count = Random.Range(6, 9);
        for (int i = 0; i < count; i++)
        {
            GameObject particleGo = new GameObject("BlastParticle");
            BlastParticle p = particleGo.AddComponent<BlastParticle>();
            
            Sprite particleSprite = null;
            if (b.colorID >= 0 && b.colorID < colorSets.Count)
            {
                particleSprite = colorSets[b.colorID].defaultSprite;
            }
            if (particleSprite == null)
            {
                particleSprite = sr.sprite;
            }

            p.Initialize(particleSprite, particleColor, b.transform.position);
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
        CheckLevelState();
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
        if (_grid == null) return;
        for (int x = 0; x < N; x++)
        {
            for (int y = 0; y < M; y++)
            {
                if (_grid[x, y] == null) continue;
                Block b = _grid[x, y];
                if (visited.Contains(b)) continue;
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
        float centerX = (float)N / 2f - 0.5f;
        float centerY = (float)M / 2f - 0.5f;

        Camera.main.transform.position = new Vector3(centerX, centerY, -3);

        float aspectRatio = (float)Screen.width / Screen.height;
        float verticalSize = (float)M / 2f + 1f; 
        float horizontalSize = ((float)N / 2f + 1f) / aspectRatio;

        Camera.main.orthographicSize = Mathf.Max(verticalSize, horizontalSize);
    }
}
