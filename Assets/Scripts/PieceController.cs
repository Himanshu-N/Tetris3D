using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Robust grid-based PieceController (integer grid).
/// - Visual cubes are placed directly in world space (no parent transform repositioning).
/// - After any lateral/rotation input we reset dropTimer and enforce skipNextDrop (but do NOT return early).
/// - Input cooldown >= dropInterval after inputs to avoid chaining or racing with gravity.
/// </summary>
public class PieceController : MonoBehaviour, IMovable
{
    [Header("Timing")]
    public float fallSpeed = 2.5f;     // units/sec -> used to compute drop interval
    public float cellSize = 1f;

    [Header("Input/Movement tuning")]
    public float inputCooldown = 0.08f; // base cooldown for inputs
    private float inputCooldownTimer = 0f;

    private Vector2Int[] cells;      // relative integer coords for the shape
    private GridManager grid;
    private GameObject cubePrefab;
    private BlockSpawner spawner;

    private int pivotCol;
    private int pivotRow;

    private List<GameObject> visuals = new List<GameObject>();
    private bool placed = false;

    private float dropTimer = 0f;
    private float dropInterval => Mathf.Max(0.001f, cellSize / Mathf.Max(0.0001f, fallSpeed));

    // When true, the very next drop cycle is skipped (we reset dropTimer when this flag is set).
    private bool skipNextDrop = false;

    private Color pieceColor = Color.white;

    // -------------------------
    // Initialization
    // -------------------------
    public void Initialize(Vector2Int[] shape, GridManager grid, GameObject cubePrefab, float cellSize, BlockSpawner spawner)
    {
        this.cells = (Vector2Int[])shape.Clone();
        this.grid = grid;
        this.cubePrefab = cubePrefab;
        this.cellSize = cellSize;
        this.spawner = spawner;

        // single color per piece
        pieceColor = Random.ColorHSV(0f, 1f, 0.6f, 1f, 0.6f, 1f);

        CreateVisuals();

        pivotCol = grid.width / 2;
        pivotRow = grid.height - 1;

        // Immediately place visuals in the correct world spots
        UpdateVisualsPosition();
    }

    void CreateVisuals()
    {
        foreach (var v in visuals) if (v) Destroy(v);
        visuals.Clear();

        for (int i = 0; i < cells.Length; i++)
        {
            var go = Instantiate(cubePrefab);
            go.transform.localScale = Vector3.one * 0.98f;
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.material = new Material(mr.sharedMaterial);
                mr.material.color = pieceColor;
            }
            visuals.Add(go);
        }
    }

    void Update()
    {
        if (placed) return;

        // Update input cooldown
        if (inputCooldownTimer > 0f) inputCooldownTimer -= Time.deltaTime;

        // If we requested to skip the next drop, consume the flag and reset dropTimer but DO NOT return.
        if (skipNextDrop)
        {
            skipNextDrop = false;
            dropTimer = 0f;
            // continue so the rest of the frame's logic (like input handling) stays consistent
        }

        // Timed grid drop
        dropTimer += Time.deltaTime;
        if (dropTimer >= dropInterval)
        {
            dropTimer -= dropInterval;

            if (CanMoveVertical(-1))
            {
                pivotRow -= 1;
                UpdateVisualsPosition();
            }
            else
            {
                PlacePiece();
                return;
            }
        }
    }

    // -------------------------
    // Movement & Rotation
    // -------------------------
    bool CanMoveVertical(int dy)
    {
        for (int i = 0; i < cells.Length; i++)
        {
            int col = pivotCol + cells[i].x;
            int row = pivotRow + cells[i].y + dy;
            if (!grid.IsInside(col, row) || !grid.IsCellEmpty(col, row))
                return false;
        }
        return true;
    }

    public void MoveHorizontalInstant(int direction)
    {
        if (placed) return;
        if (direction == 0) return;

        // throttle inputs
        if (inputCooldownTimer > 0f) return;

        // test target columns for collision (atomic check)
        for (int i = 0; i < cells.Length; i++)
        {
            int targetCol = pivotCol + cells[i].x + direction;
            int row = pivotRow + cells[i].y;
            if (!grid.IsInside(targetCol, row) || !grid.IsCellEmpty(targetCol, row))
            {
                return; // blocked
            }
        }

        // apply move
        pivotCol += direction;
        UpdateVisualsPosition();

        // avoid immediate drop racing: reset dropTimer and request skip of next drop
        dropTimer = 0f;
        skipNextDrop = true;

        // enforce cooldown at least equal to one drop interval to prevent chained moves
        inputCooldownTimer = Mathf.Max(inputCooldownTimer, dropInterval);
    }

    public void Rotate90()
    {
        if (placed) return;
        if (inputCooldownTimer > 0f) return;

        Vector2Int[] rotated = new Vector2Int[cells.Length];
        for (int i = 0; i < cells.Length; i++)
        {
            Vector2Int c = cells[i];
            rotated[i] = new Vector2Int(c.y, -c.x);
        }

        // collision test
        for (int i = 0; i < rotated.Length; i++)
        {
            int col = pivotCol + rotated[i].x;
            int row = pivotRow + rotated[i].y;
            if (!grid.IsInside(col, row) || !grid.IsCellEmpty(col, row))
            {
                return; // blocked
            }
        }

        // accept rotation
        cells = rotated;
        UpdateVisualsPosition();

        // avoid immediate drop racing:
        dropTimer = 0f;
        skipNextDrop = true;
        inputCooldownTimer = Mathf.Max(inputCooldownTimer, dropInterval);
    }

    // -------------------------
    // Placement
    // -------------------------
    void PlacePiece()
    {
        // create placed cubes and register in grid
        for (int i = 0; i < cells.Length; i++)
        {
            int col = pivotCol + cells[i].x;
            int row = pivotRow + cells[i].y;



            // GEMINIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIII
            if (!grid.IsInside(col, row))
            {
                // If a piece is placed even partially out of bounds at the top, it's game over.
                if (row >= grid.height)
                {
                    GameManager.Instance.TriggerGameOver();
                    // Stop this method immediately to prevent errors
                    // and leave the failed piece visible.
                    Destroy(gameObject); // Destroy the controller, but visuals remain
                    return;
                }

                col = Mathf.Clamp(col, 0, grid.width - 1);
                row = Mathf.Clamp(row, 0, grid.height - 1);
            }

            // --- ADD THE NEW CHECK HERE ---
            // If any part of the piece is placed in the top-most visible row, trigger game over.
            if (row >= grid.height - 1)
            {
                GameManager.Instance.TriggerGameOver();
                // We must destroy the controller script, but let the visuals remain as proof
                // The GameManager will handle stopping new spawns.
                Destroy(gameObject);
                return;
            }
            // GEMINIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIII




            Vector3 finalPos = grid.GridToWorld(col, row);
            GameObject placed = Instantiate(cubePrefab, finalPos, Quaternion.identity, grid.transform);
            placed.transform.localScale = Vector3.one * 0.98f;
            var mrPlaced = placed.GetComponent<MeshRenderer>();
            if (mrPlaced != null)
            {
                mrPlaced.material = new Material(mrPlaced.sharedMaterial);
                mrPlaced.material.color = pieceColor;
            }
            grid.SetCell(col, row, placed);
        }

        // destroy the visual cubes that were used for the falling piece
        foreach (var v in visuals) if (v != null) Destroy(v);
        visuals.Clear();

        placed = true;

        if (grid != null) grid.CheckAndClearFullRows();
        spawner.OnPiecePlaced(this);

        // destroy this container
        Destroy(gameObject);
    }

    // -------------------------
    // Rendering helpers
    // -------------------------
    void UpdateVisualsPosition()
    {
        // Snap each visual to the exact grid world position for its cell.
        for (int i = 0; i < cells.Length; i++)
        {
            int col = pivotCol + cells[i].x;
            int row = pivotRow + cells[i].y;
            Vector3 world = grid.GridToWorld(col, row);
            // put visual directly at world position (no parent offset)
            if (visuals[i] != null)
                visuals[i].transform.position = world;
        }
    }

    // optional: called by external debug to destroy visuals safely
    void OnDestroy()
    {
        // ensure visuals are cleaned if piece destroyed unexpectedly
        foreach (var v in visuals) if (v != null) Destroy(v);
        visuals.Clear();
    }
}
