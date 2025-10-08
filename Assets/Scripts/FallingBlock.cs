using System.Collections;
using UnityEngine;

/// <summary>
/// Handles falling motion, discrete lateral moves and "placing" when reaching floor.
/// This is intentionally simple (transform-based falling) to keep prototype predictable.
/// </summary>
[RequireComponent(typeof(MeshRenderer))]
public class FallingBlock : MonoBehaviour
{
    [Header("Fall settings")]
    public float fallSpeed = 3f;            // units per second
    public float placeY = 0.5f;             // final Y when placed (half of a 1-unit cube)
    public float lateralMoveTime = 0.12f;   // time to animate a single unit sideways

    private BlockSpawner spawner;
    private float cellSize;
    private int minX, maxX;
    private bool isPlaced = false;

    // used to prevent overlapping lateral coroutines
    private Coroutine lateralCoroutine;

    public void Initialize(BlockSpawner spawner, float cellSize, int minX, int maxX)
    {
        this.spawner = spawner;
        this.cellSize = cellSize;
        this.minX = minX;
        this.maxX = maxX;

        // random color for visual variance (creates instance material)
        RandomizeColor();
    }

    void Update()
    {
        if (isPlaced) return;

        // simple transform-based fall:
        transform.position += Vector3.down * fallSpeed * Time.deltaTime;

        // check for hitting the floor (y threshold)
        if (transform.position.y <= placeY)
        {
            Place();
        }
    }

    /// <summary>
    /// Move horizontally by one grid unit (direction -1 left, +1 right).
    /// If the requested target is out of bounds, movement is clamped.
    /// Movement is animated smoothly while allowing falling to continue.
    /// </summary>
    public void MoveHorizontal(int direction)
    {
        if (isPlaced) return;
        if (direction == 0) return;

        // compute current grid X index (rounded)
        int currentIndex = Mathf.RoundToInt(transform.position.x / cellSize);
        int targetIndex = Mathf.Clamp(currentIndex + direction, minX, maxX);

        // if no change, do nothing
        if (targetIndex == currentIndex) return;

        float targetX = targetIndex * cellSize;

        // stop previous lateral motion if still running
        if (lateralCoroutine != null) StopCoroutine(lateralCoroutine);
        lateralCoroutine = StartCoroutine(SmoothLateralMove(targetX, lateralMoveTime));
    }
    // Add this method to your FallingBlock class (inside the class)
    public void MoveHorizontalInstant(int direction)
    {
        if (isPlaced) return;
        if (direction == 0) return;

        // compute current grid X index (rounded)
        float safeCell = (Mathf.Approximately(cellSize, 0f) || !float.IsFinite(cellSize)) ? 1f : cellSize;
        int currentIndex = Mathf.RoundToInt(transform.position.x / safeCell);
        int targetIndex = Mathf.Clamp(currentIndex + direction, minX, maxX);

        if (targetIndex == currentIndex) return;

        float targetX = targetIndex * safeCell;

        // immediate snap on X (do not touch Y or Z)
        Vector3 pos = transform.position;
        pos.x = targetX;
        transform.position = pos;
    }

    private IEnumerator SmoothLateralMove(float targetX, float duration)
    {
        float startX = transform.position.x;
        float elapsed = 0f;
        float z = transform.position.z;
        while (elapsed < duration)
        {
            float x = Mathf.Lerp(startX, targetX, elapsed / duration);
            // keep current falling Y while animating X
            transform.position = new Vector3(x, transform.position.y, z);
            elapsed += Time.deltaTime;
            yield return null;
        }
        transform.position = new Vector3(targetX, transform.position.y, z);
        lateralCoroutine = null;
    }

    private void Place()
    {
        isPlaced = true;

        // snap to grid X, set final Y exactly
        float snappedX = Mathf.Round(transform.position.x / cellSize) * cellSize;
        transform.position = new Vector3(snappedX, placeY, transform.position.z);

        // disable this script so block no longer moves
        enabled = false;

        // notify spawner (so it can spawn next)
        if (spawner != null) spawner.OnBlockPlaced(this);
    }

    private void RandomizeColor()
    {
        var mr = GetComponent<MeshRenderer>();
        if (mr != null)
        {
            // create an instance of the material so color changes won't affect other blocks
            mr.material = new Material(mr.sharedMaterial);
            mr.material.color = Random.ColorHSV(0f, 1f, 0.6f, 1f, 0.6f, 1f); // bright-ish colors
        }
    }
}
