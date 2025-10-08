using UnityEngine;
using UnityEngine.EventSystems;

public class SliderController : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    [Header("UI references")]
    public RectTransform knob;          // actual handle RectTransform (leaf)
    public float maxDistance = 200f;    // allowed travel in parent local units (pixels)
    public float pixelsPerUnit = 60f;   // pixels threshold to trigger one step (tune so 0.2 of bar equals one step)
    public float recoilSpeed = 10f;     // speed of knob returning to center

    [Header("Gameplay")]
    public BlockSpawner blockSpawner;

    private RectTransform backgroundRect;    // this object's RectTransform (drag area)
    private Vector2 knobInitialAnchoredPos;
    private bool isDragging = false;
    private bool isRecoiling = false;
    private bool triggeredThisDrag = false;  // ensure only one move per drag

    private float pointerDownTime;
    private Vector2 pointerDownPos;
    public float clickMaxTime = 0.25f;
    public float clickMaxDistance = 8f; // pixels

    void Awake()
    {
        backgroundRect = GetComponent<RectTransform>();
        if (backgroundRect == null)
        {
            Debug.LogError("SliderController must be on a UI element with RectTransform (Background).");
            enabled = false;
            return;
        }
        if (knob == null)
        {
            Debug.LogError("SliderController: assign a knob RectTransform (the handle).");
            enabled = false;
            return;
        }
        knobInitialAnchoredPos = knob.anchoredPosition;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isDragging) return;
        UpdateKnobFromPointer(eventData);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        isDragging = false;
        isRecoiling = true;

        float duration = Time.time - pointerDownTime;
        float dist = Vector2.Distance(pointerDownPos, eventData.position);
        if (!triggeredThisDrag && duration <= clickMaxTime && dist <= clickMaxDistance)
        {
            // treat as click -> rotate current piece
            if (blockSpawner != null) blockSpawner.RotateCurrentPiece();
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        isDragging = true;
        isRecoiling = false;
        triggeredThisDrag = false;
        pointerDownTime = Time.time;
        pointerDownPos = eventData.position;
        UpdateKnobFromPointer(eventData);
    }

    private void UpdateKnobFromPointer(PointerEventData eventData)
    {
        // Convert pointer position to local coordinates relative to knob.parent RectTransform
        RectTransform knobParent = knob.parent as RectTransform;
        Camera cam = eventData.pressEventCamera; // null for Screen Space - Overlay

        Vector2 localPointInParent;
        bool ok = RectTransformUtility.ScreenPointToLocalPointInRectangle(
            knobParent,
            eventData.position,
            cam,
            out localPointInParent);

        if (!ok) return;

        // clamp x travel
        float clampedX = Mathf.Clamp(localPointInParent.x, -maxDistance, maxDistance);

        // set knob anchored position relative to its parent
        Vector2 anchored = knobInitialAnchoredPos;
        anchored.x = clampedX;
        knob.anchoredPosition = anchored;

        // discrete threshold logic:
        if (!triggeredThisDrag)
        {
            int moves = Mathf.FloorToInt(Mathf.Abs(clampedX) / pixelsPerUnit);
            if (moves >= 1)
            {
                int direction = (clampedX >= 0) ? 1 : -1;
                // NOTE: GetCurrentBlock() must return IMovable
                IMovable block = blockSpawner != null ? blockSpawner.GetCurrentBlock() : null;
                if (block != null)
                {
                    // trigger exactly one unit move (NO smooth lateral). Block script below snaps immediately.
                    block.MoveHorizontalInstant(direction);
                }
                triggeredThisDrag = true;
            }
        }
    }

    void Update()
    {
        if (isRecoiling && !isDragging)
        {
            // smooth recoil back to initial anchored position
            knob.anchoredPosition = Vector2.Lerp(knob.anchoredPosition, knobInitialAnchoredPos, Time.deltaTime * recoilSpeed);

            // stop when close
            if ((knob.anchoredPosition - knobInitialAnchoredPos).sqrMagnitude < 0.25f)
            {
                knob.anchoredPosition = knobInitialAnchoredPos;
                isRecoiling = false;
                triggeredThisDrag = false;
            }
        }
    }

#if UNITY_EDITOR
    // optional editor test
    public void SimulateLeft() { IMovable b = blockSpawner?.GetCurrentBlock(); if (b != null) b.MoveHorizontalInstant(-1); }
    public void SimulateRight() { IMovable b = blockSpawner?.GetCurrentBlock(); if (b != null) b.MoveHorizontalInstant(1); }
#endif
}
