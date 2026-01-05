using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class RoadDrawerMulti : MonoBehaviour
{
    [Header("Refs")]
    public Camera cam;
    public RoadStroke strokePrefab;
    public Transform strokesParent; // optional (để gọn hierarchy)

    [Header("No Draw (Obstacle)")]
    public LayerMask noDrawMask;
    public float noDrawCheckRadius = 0.03f;

    [Header("Stroke Look")]
    public Material strokeMaterial;
    public Color strokeColor = Color.black;
    public float strokeWidth = 0.35f;
    public string sortingLayer = "Road";
    public int orderInLayer = 10;

    [Header("Sampling")]
    public float minPointDistance = 0.10f;

    RoadStroke current;

    void Awake()
    {
        if (cam == null) cam = Camera.main;
    }

    void Update()
    {
        if (!TryGetPointer(out Vector2 screenPos, out bool pressed, out bool down, out bool up, out int pointerId))
            return;

        if (IsPointerOverUI(pointerId))
            return;

        if (down) BeginStroke();
        if (pressed) DragStroke(ScreenToWorld2D(screenPos));
        if (up) EndStroke();
    }

    void BeginStroke()
    {
        if (strokePrefab == null) return;

        current = Instantiate(strokePrefab, Vector3.zero, Quaternion.identity,
            strokesParent != null ? strokesParent : transform);

        current.Configure(strokeMaterial, strokeColor, strokeWidth, sortingLayer, orderInLayer);
    }

    void DragStroke(Vector2 worldPos)
    {
        if (current == null) return;

        // 1) không vẽ nếu point nằm trong NoDraw
        if (Physics2D.OverlapCircle(worldPos, noDrawCheckRadius, noDrawMask) != null)
            return;

        // 2) nếu đã có điểm trước đó: kiểm tra khoảng cách + không cắt qua NoDraw
        if (current.PointCount > 0)
        {
            Vector2 last = current.LastPoint;

            if (Vector2.Distance(last, worldPos) < minPointDistance)
                return;

            if (Physics2D.Linecast(last, worldPos, noDrawMask).collider != null)
                return;
        }

        current.AddWorldPoint(worldPos);
    }

    void EndStroke()
    {
        // Nếu stroke quá ngắn (1 điểm) thì xoá
        if (current != null && current.PointCount < 2)
            Destroy(current.gameObject);

        current = null;
    }

    public void ClearAll()
    {
        current = null;
        Transform parent = strokesParent != null ? strokesParent : transform;

        for (int i = parent.childCount - 1; i >= 0; i--)
            Destroy(parent.GetChild(i).gameObject);
    }

    // ---------- Input System helpers ----------
    bool TryGetPointer(out Vector2 screenPos, out bool pressed, out bool down, out bool up, out int pointerId)
    {
        screenPos = default;
        pressed = down = up = false;
        pointerId = -1;

        // Touch
        if (Touchscreen.current != null)
        {
            var t = Touchscreen.current.primaryTouch;
            pressed = t.press.isPressed;
            down = t.press.wasPressedThisFrame;
            up = t.press.wasReleasedThisFrame;

            if (pressed || down || up)
            {
                screenPos = t.position.ReadValue();
                pointerId = 0; // primary touch
                return true;
            }
        }

        // Mouse
        if (Mouse.current != null)
        {
            var b = Mouse.current.leftButton;
            pressed = b.isPressed;
            down = b.wasPressedThisFrame;
            up = b.wasReleasedThisFrame;

            if (pressed || down || up)
            {
                screenPos = Mouse.current.position.ReadValue();
                pointerId = -1; // mouse
                return true;
            }
        }

        return false;
    }

    Vector2 ScreenToWorld2D(Vector2 screenPos)
    {
        float z = -cam.transform.position.z;
        Vector3 w = cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, z));
        return new Vector2(w.x, w.y);
    }

    bool IsPointerOverUI(int pointerId)
    {
        if (EventSystem.current == null) return false;

        // mouse
        if (pointerId == -1)
            return EventSystem.current.IsPointerOverGameObject();

        // touch id
        return EventSystem.current.IsPointerOverGameObject(pointerId);
    }
}
