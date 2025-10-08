using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class GridManager : MonoBehaviour
{
    [Header("Grid")]
    public int width = 9;   // columns
    public int height = 20; // rows
    public float cellSize = 1f;
    public Transform blocksParent; // parent for placed block GameObjects

    [Header("Clear animation")]
    public float clearAnimationTime = 0.25f;
    public AnimationCurve clearScaleCurve = AnimationCurve.EaseInOut(0, 1, 1, 0); // optional

    [Header("Scoring & Audio")]
    public int pointsPerBlock = 100;        // points gained per removed block
    public Text scoreText;                  // assign a UI Text from your Canvas
    public AudioClip clearSFX;              // small sound effect to play per destroyed block
    public float sfxVolume = 0.6f;

    [Header("Optional: floating score prefab")]
    public GameObject floatingScorePrefab;  // optional small UI prefab that shows "+100" and fades

    // internal storage
    private GameObject[,] gridObjects;
    private AudioSource audioSource;
    public int totalScore = 0;

    void Awake()
    {
        gridObjects = new GameObject[width, height];
        if (blocksParent == null) blocksParent = transform;

        // create an AudioSource for playing SFX if missing
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f; // 2D sound
        }

        UpdateScoreUI();
    }

    #region position helpers
    public Vector3 GridToWorld(int col, int row)
    {
        float centerOffset = (width - 1) * 0.5f;
        float x = (col - centerOffset) * cellSize;
        float y = row * cellSize + cellSize * 0.5f;
        return new Vector3(x, y, 0f);
    }

    public int WorldToCol(float worldX)
    {
        float centerOffset = (width - 1) * 0.5f;
        float colF = worldX / cellSize + centerOffset;
        return Mathf.RoundToInt(colF);
    }

    public bool IsInside(int col, int row)
    {
        return col >= 0 && col < width && row >= 0 && row < height;
    }

    public bool IsCellEmpty(int col, int row)
    {
        if (!IsInside(col, row)) return false;
        return gridObjects[col, row] == null;
    }

    public void SetCell(int col, int row, GameObject placed)
    {
        if (!IsInside(col, row))
        {
            Debug.LogWarning($"GridManager.SetCell out of bounds: {col},{row}");
            return;
        }
        gridObjects[col, row] = placed;
        if (placed != null) placed.transform.SetParent(blocksParent, true);
    }
    #endregion

    #region clearing rows
    /// <summary>
    /// Checks full rows, clears them (with a simple animation) and collapses above rows.
    /// Call this after placing a piece.
    /// </summary>
    public void CheckAndClearFullRows()
    {
        List<int> fullRows = new List<int>();
        for (int r = 0; r < height; r++)
        {
            bool full = true;
            for (int c = 0; c < width; c++)
            {
                if (gridObjects[c, r] == null)
                {
                    full = false;
                    break;
                }
            }
            if (full) fullRows.Add(r);
        }

        if (fullRows.Count == 0) return;

        // clear rows (anim + destroy) then collapse above
        StartCoroutine(ClearAndCollapseCoroutine(fullRows));
    }

    // inside GridManager class - replace existing ClearAndCollapseCoroutine with this

    private IEnumerator ClearAndCollapseCoroutine(List<int> fullRows)
    {
        // sort rows ascending (lowest first)
        fullRows.Sort();

        // gather objects to destroy per row
        List<GameObject> toDestroy = new List<GameObject>();
        List<Vector3> destroyWorldPos = new List<Vector3>();
        foreach (int row in fullRows)
        {
            for (int c = 0; c < width; c++)
            {
                var go = gridObjects[c, row];
                if (go != null)
                {
                    toDestroy.Add(go);
                    destroyWorldPos.Add(go.transform.position);
                }
                gridObjects[c, row] = null; // clear now to avoid collision checks while animating
            }
        }

        // animate scale down (and optionally alpha) for all destroyed blocks
        float t = 0f;
        Vector3[] initialScales = new Vector3[toDestroy.Count];
        for (int i = 0; i < toDestroy.Count; i++) initialScales[i] = toDestroy[i].transform.localScale;

        while (t < clearAnimationTime)
        {
            t += Time.deltaTime;
            float normalized = Mathf.Clamp01(t / clearAnimationTime);
            float s = clearScaleCurve.Evaluate(normalized);
            for (int i = 0; i < toDestroy.Count; i++)
            {
                var go = toDestroy[i];
                if (go != null) go.transform.localScale = initialScales[i] * s;
            }
            yield return null;
        }

        // Destroy cleared blocks (we'll treat scoring per cleared *line* not per block)
        for (int i = 0; i < toDestroy.Count; i++)
        {
            if (toDestroy[i] != null) Destroy(toDestroy[i]);
        }

        // compute combined points for this clear (based on how many rows were cleared at once)
        int linesCleared = fullRows.Count;
        int pointsForThisClear = CalculatePointsForLines(linesCleared);

        // increment score once and update UI
        totalScore += pointsForThisClear;
        UpdateScoreUI();

        // spawn one floating score UI at average cleared-row position (if configured)
        if (floatingScorePrefab != null && scoreText != null)
        {
            var canvas = scoreText.canvas;
            if (canvas != null)
            {
                // compute average world position of cleared rows (use center column)
                float avgRow = 0f;
                foreach (var r in fullRows) avgRow += r;
                avgRow /= fullRows.Count;
                Vector3 avgWorld = GridToWorld(width / 2, Mathf.RoundToInt(avgRow));

                var fs = Instantiate(floatingScorePrefab, canvas.transform);
                Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(Camera.main, avgWorld);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    canvas.transform as RectTransform, screenPoint, canvas.worldCamera, out Vector2 localPos);
                var rtf = fs.GetComponent<RectTransform>();
                if (rtf != null) rtf.anchoredPosition = localPos;
                var txt = fs.GetComponentInChildren<Text>();
                if (txt != null) txt.text = $"+{pointsForThisClear}";
            }
        }

        // play a single SFX for the clear (instead of per-block)
        if (clearSFX != null && audioSource != null)
        {
            audioSource.PlayOneShot(clearSFX, sfxVolume);
        }

        // collapse: compute clearedBelow as before
        int[] clearedBelow = new int[height];
        int clearedCount = 0;
        int fullIndex = 0;
        for (int r = 0; r < height; r++)
        {
            if (fullIndex < fullRows.Count && fullRows[fullIndex] == r)
            {
                clearedCount++;
                fullIndex++;
            }
            clearedBelow[r] = clearedCount;
        }

        GameObject[,] newGrid = new GameObject[width, height];
        for (int r = 0; r < height; r++)
        {
            int shift = clearedBelow[r];
            for (int c = 0; c < width; c++)
            {
                if (gridObjects[c, r] != null)
                {
                    int newR = r - shift;
                    if (newR >= 0)
                    {
                        newGrid[c, newR] = gridObjects[c, r];
                    }
                    else
                    {
                        Destroy(gridObjects[c, r]);
                    }
                }
            }
        }

        gridObjects = newGrid;

        // update world positions of moved objects to match new grid positions (snap)
        for (int r = 0; r < height; r++)
        {
            for (int c = 0; c < width; c++)
            {
                var go = gridObjects[c, r];
                if (go != null)
                {
                    go.transform.position = GridToWorld(c, r);
                    go.transform.localScale = Vector3.one * 0.98f;
                    go.transform.SetParent(blocksParent, true);
                }
            }
        }

        yield break;
    }

    // add this helper method in GridManager class
    private int CalculatePointsForLines(int lines)
    {
        // common Tetris scoring (example): single=100, double=300, triple=500, tetris(4)=800
        if (lines <= 0) return 0;
        if (lines == 1) return 100;
        if (lines == 2) return 300;
        if (lines == 3) return 500;
        if (lines == 4) return 800;
        // beyond 4 lines (rare): scale linearly
        return 800 + (lines - 4) * 300;
    }

    #endregion

    #region score UI
    private void UpdateScoreUI()
    {
        if (scoreText != null)
        {
            scoreText.text = totalScore.ToString();
        }
    }

    public void ResetScore()
    {
        totalScore = 0;
        UpdateScoreUI();
    }
    #endregion

    #region debug / editor
    public void ClearGrid()
    {
        for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
            {
                if (gridObjects[x, y] != null)
                    DestroyImmediate(gridObjects[x, y]);
                gridObjects[x, y] = null;
            }
    }
    #endregion
}
