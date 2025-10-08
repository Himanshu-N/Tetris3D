using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Spawner that is compatible with IMovable objects.
/// Maintains a typed currentPiece (PieceController) and a currentMovable (IMovable) for slider/wrapper calls.
/// </summary>
public class BlockSpawner : MonoBehaviour
{
    [Header("References")]
    public GameObject cubePrefab;
    public GameObject pieceContainerPrefab;
    public Transform spawnAnchor;
    public GridManager grid;

    [Header("Gameplay")]
    public float spawnDelay = 0.15f;
    public float cellSize = 1f;

    private PieceController currentPiece;
    private IMovable currentMovable;

    private List<Vector2Int[]> shapes = new List<Vector2Int[]>();

    void Awake() => BuildDefaultShapes();

    void Start()
    {
        if (grid == null) Debug.LogError("BlockSpawner: assign GridManager.");
        SpawnNextPiece();
    }

    void BuildDefaultShapes()
    {
        shapes.Clear();
        shapes.Add(new Vector2Int[] { new Vector2Int(-1, 0), new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0) }); // I
        shapes.Add(new Vector2Int[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(1, 1) }); // O
        shapes.Add(new Vector2Int[] { new Vector2Int(-1, 0), new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(0, 1) }); // T
        shapes.Add(new Vector2Int[] { new Vector2Int(-1, 0), new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(1, 1) }); // L
        shapes.Add(new Vector2Int[] { new Vector2Int(-1, 1), new Vector2Int(-1, 0), new Vector2Int(0, 0), new Vector2Int(1, 0) }); // J
        shapes.Add(new Vector2Int[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(-1, 1), new Vector2Int(0, 1) }); // S
        shapes.Add(new Vector2Int[] { new Vector2Int(-1, 0), new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(1, 1) }); // Z
    }

    public void SpawnNextPiece()
    {
        if (cubePrefab == null)
        {
            Debug.LogError("BlockSpawner: cubePrefab not set.");
            return;
        }

        int idx = Random.Range(0, shapes.Count);
        Vector2Int[] shape = shapes[idx];

        GameObject pieceRoot;
        if (pieceContainerPrefab != null)
        {
            pieceRoot = Instantiate(pieceContainerPrefab, spawnAnchor.position, Quaternion.identity);
        }
        else
        {
            pieceRoot = new GameObject("Piece");
            pieceRoot.transform.position = spawnAnchor != null ? spawnAnchor.position : Vector3.zero;
        }

        var pc = pieceRoot.GetComponent<PieceController>();
        if (pc == null) pc = pieceRoot.AddComponent<PieceController>();

        pc.Initialize(shape, grid, cubePrefab, cellSize, this);

        currentPiece = pc;
        // set currentMovable to the newly spawned piece if it implements IMovable
        currentMovable = pc as IMovable;
    }

    // typed access
    public PieceController GetCurrentPiece() => currentPiece;

    // IMovable access used by SliderController
    public IMovable GetCurrentBlock() => currentMovable;

    // Called by PieceController when placed
    public void OnPiecePlaced(PieceController placed)
    {
        if (placed == currentPiece) currentPiece = null;
        currentMovable = null;
        Invoke(nameof(SpawnNextPiece), spawnDelay);
    }

    // Legacy helper if you still have FallingBlock placing calls: spawn next on block placed
    public void OnBlockPlaced(FallingBlock fb)
    {
        // legacy compatibility: just spawn next after delay
        Invoke(nameof(SpawnNextPiece), spawnDelay);
    }

    public void RotateCurrentPiece()
    {
        var p = GetCurrentPiece();
        if (p != null) p.Rotate90();
    }
}
