using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class GameManagerUI : MonoBehaviour
{
    public static GameManagerUI instance;

    public enum Turn { X, O }
    public Turn currentTurn = Turn.X;

    [Header("Sprites (assign)")]
    public Sprite spriteX;
    public Sprite spriteO;

    [Header("Canvas (assign — optional, auto-find if empty)")]
    public Canvas uiCanvas;

    [Header("Win line container (assign)")]
    public RectTransform winLineContainer; // parent where lines will be created

    [Header("Tiles (assign 9 tile GameObjects)")]
    public GameObject[] tiles = new GameObject[9];

    [Header("Win line prefab (UI Image)")]
    public GameObject winLinePrefab; // should be a UI Image prefab (RectTransform + Image)

    [HideInInspector] public bool gameOver = false;
    int[] board = new int[9]; // 0 empty, 1 X, 2 O

    List<GameObject> spawnedLines = new List<GameObject>();

    readonly int[][] winCombos = new int[][]
    {
        new int[]{0,1,2}, new int[]{3,4,5}, new int[]{6,7,8},
        new int[]{0,3,6}, new int[]{1,4,7}, new int[]{2,5,8},
        new int[]{0,4,8}, new int[]{2,4,6}
    };

    void Awake()
    {
        if (instance == null) instance = this;
        else { Destroy(gameObject); return; }

        // Auto-find canvas if not assigned
        if (uiCanvas == null)
        {
            uiCanvas = FindObjectOfType<Canvas>();
            if (uiCanvas == null) Debug.LogWarning("GameManagerUI: No Canvas found in scene.");
        }

        // If winLineContainer not assigned, use canvas root
        if (winLineContainer == null && uiCanvas != null)
            winLineContainer = uiCanvas.transform as RectTransform;

        for (int i = 0; i < board.Length; i++) board[i] = 0;

        // Try auto-assign tiles by name if none assigned
        bool anyAssigned = false;
        for (int i = 0; i < tiles.Length; i++) if (tiles[i] != null) { anyAssigned = true; break; }
        if (!anyAssigned) AutoAssignTilesByName();

        // Set tileIndex on TileClickUI components
        for (int i = 0; i < tiles.Length && i < 9; i++)
        {
            if (tiles[i] == null) { Debug.LogWarning("GameManagerUI: tiles[" + i + "] not assigned."); continue; }
            var tc = tiles[i].GetComponentInChildren<TileClickUI>();
            if (tc != null) tc.tileIndex = i;
            else Debug.LogWarning("GameManagerUI: tiles[" + i + "] missing TileClickUI: " + tiles[i].name);
        }

        if (spriteX == null || spriteO == null)
            Debug.LogWarning("GameManagerUI: spriteX or spriteO not assigned in Inspector.");

        if (winLinePrefab != null)
        {
            if (winLinePrefab.GetComponent<RectTransform>() == null || winLinePrefab.GetComponent<Image>() == null)
                Debug.LogWarning("winLinePrefab should be a UI Image prefab (RectTransform + Image).");
        }
    }

    // Called by TileClickUI when a tile is clicked
    public bool HandleTileClick(int index, Image symbolImage, Image backgroundImage = null)
    {
        if (gameOver) return false;
        if (index < 0 || index > 8) return false;
        if (board[index] != 0) return false;
        if (spriteX == null || spriteO == null)
        {
            Debug.LogError("Assign spriteX and spriteO in GameManagerUI inspector.");
            return false;
        }

        int value = (currentTurn == Turn.X) ? 1 : 2;
        board[index] = value;

        // set sprite on symbolImage preferred
        if (symbolImage != null)
        {
            symbolImage.sprite = (value == 1) ? spriteX : spriteO;
            symbolImage.preserveAspect = true;
            symbolImage.color = Color.white;
        }
        else if (backgroundImage != null)
        {
            // fallback
            backgroundImage.sprite = (value == 1) ? spriteX : spriteO;
            backgroundImage.preserveAspect = true;
            backgroundImage.color = Color.white;
        }

        if (backgroundImage != null) backgroundImage.color = new Color(0.9f, 0.95f, 1f);

        // check win
        int[] combo = GetWinningCombo();
        if (combo != null)
        {
            gameOver = true;
            DrawWinLineRobust(combo);
            Debug.Log("Winner: " + (board[combo[0]] == 1 ? "X" : "O"));
            return true;
        }

        // check draw
        if (IsBoardFull())
        {
            gameOver = true;
            Debug.Log("Draw!");
            return true;
        }

        // switch turn
        currentTurn = (currentTurn == Turn.X) ? Turn.O : Turn.X;
        return true;
    }

    int[] GetWinningCombo()
    {
        foreach (var c in winCombos)
        {
            int a = board[c[0]], b = board[c[1]], d = board[c[2]];
            if (a != 0 && a == b && b == d) return c;
        }
        return null;
    }

    bool IsBoardFull()
    {
        for (int i = 0; i < board.Length; i++) if (board[i] == 0) return false;
        return true;
    }

    // ---- THE FIXED DRAW METHOD (uses screen -> container local conversion) ----
    // Replace your existing DrawWinLineRobust with this
void DrawWinLineRobust(int[] combo)
{
    if (winLinePrefab == null)
    {
        Debug.Log("No winLinePrefab assigned — skipping line draw.");
        return;
    }

    if (uiCanvas == null)
    {
        uiCanvas = FindObjectOfType<Canvas>();
        if (uiCanvas == null) { Debug.LogWarning("No Canvas found. Line skipped."); return; }
    }

    if (winLineContainer == null) winLineContainer = uiCanvas.transform as RectTransform;
    if (winLineContainer == null) { Debug.LogWarning("No winLineContainer. Line skipped."); return; }

    // gather world positions of tile centers
    Vector3[] worldPos = new Vector3[3];
    RectTransform[] tileRT = new RectTransform[3];
    Vector2 maxTileSize = Vector2.zero;
    for (int i = 0; i < 3; i++)
    {
        var tile = tiles[combo[i]];
        if (tile == null) { Debug.LogWarning("DrawWinLine: tile missing index " + combo[i]); return; }
        var rt = tile.GetComponent<RectTransform>();
        if (rt == null) { Debug.LogWarning("DrawWinLine: tile has no RectTransform: " + tile.name); return; }
        tileRT[i] = rt;
        worldPos[i] = rt.position;

        // track tile visual size (in screen/local) - we'll use for padding
        Vector2 tileSize = rt.rect.size;
        if (tileSize.x > maxTileSize.x) maxTileSize.x = tileSize.x;
        if (tileSize.y > maxTileSize.y) maxTileSize.y = tileSize.y;
    }

    // convert world positions -> screen points -> local points in container
    Vector2[] localPoints = new Vector2[3];
    for (int i = 0; i < 3; i++)
    {
        Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(uiCanvas.worldCamera, worldPos[i]);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(winLineContainer, screenPoint, uiCanvas.worldCamera, out localPoints[i]);
    }

    // find farthest pair in local space
    float maxDist = -1f;
    int aIdx = 0, bIdx = 1;
    for (int i = 0; i < 3; i++)
        for (int j = i + 1; j < 3; j++)
        {
            float d = Vector2.Distance(localPoints[i], localPoints[j]);
            if (d > maxDist) { maxDist = d; aIdx = i; bIdx = j; }
        }

    Vector2 startLocal = localPoints[aIdx];
    Vector2 endLocal   = localPoints[bIdx];

    // instantiate line prefab under container (preserve local)
    GameObject line = Instantiate(winLinePrefab);
    line.transform.SetParent(winLineContainer, false);
    spawnedLines.Add(line);

    RectTransform rLine = line.GetComponent<RectTransform>();
    if (rLine == null) { Debug.LogWarning("DrawWinLine: winLinePrefab missing RectTransform"); Destroy(line); return; }

    rLine.localScale = Vector3.one;
    rLine.pivot = new Vector2(0.5f, 0.5f);

    // midpoint in container local space
    Vector2 midLocal = (startLocal + endLocal) * 0.5f;
    rLine.anchoredPosition = midLocal;

    // direction & distance in local space
    Vector2 dir = endLocal - startLocal;
    float distBetween = dir.magnitude;
    if (distBetween <= 0.001f) { Destroy(line); return; }

    float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
    rLine.localRotation = Quaternion.Euler(0f, 0f, angle);

    // ===== NEW: add padding based on tile visual size so line fully crosses the tile
    // tile rect size is in local container units — choose padding as fraction of max tile dimension
    float tileDiag = Mathf.Max(maxTileSize.x, maxTileSize.y);
    float padding = tileDiag * 3f; // increase if you want more overflow
    float width = distBetween + padding;

    // thickness scaled to distance but clamped (tweak multipliers as needed)
    float thickness = Mathf.Clamp(distBetween * 0.07f, 0.5f, 60f);

    rLine.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
    rLine.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, thickness);

    // ensure visible on top
    line.transform.SetAsLastSibling();

    // don't block UI clicks
    var img = line.GetComponent<Image>();
    if (img != null) img.raycastTarget = false;
}

    // Resets the board and UI
    public void ClearBoard()
    {
        for (int i = 0; i < board.Length; i++) board[i] = 0;
        for (int i = 0; i < tiles.Length && i < 9; i++)
        {
            var tile = tiles[i];
            if (tile == null) continue;

            var tc = tile.GetComponentInChildren<TileClickUI>();
            if (tc != null) { tc.ResetTile(); continue; }

            var sym = tile.transform.Find("Symbol");
            if (sym != null)
            {
                var img = sym.GetComponent<Image>();
                if (img != null) img.sprite = null;
            }
            var bg = tile.GetComponent<Image>();
            if (bg != null) { bg.sprite = null; bg.color = Color.white; }
        }

        foreach (var l in spawnedLines) if (l != null) Destroy(l);
        spawnedLines.Clear();

        gameOver = false;
        currentTurn = Turn.X;
    }

    // Auto-assign tiles by name Tile1..Tile9
    public void AutoAssignTilesByName()
    {
        for (int i = 0; i < 9; i++)
        {
            string name = "Tile" + (i + 1);
            GameObject found = GameObject.Find(name);
            tiles[i] = found;
            if (found != null)
            {
                var tc = found.GetComponentInChildren<TileClickUI>();
                if (tc != null) tc.tileIndex = i;
            }
        }
    }
}