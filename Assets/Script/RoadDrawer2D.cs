using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(LineRenderer))]
[RequireComponent(typeof(EdgeCollider2D))]
public class RoadDrawer2D : MonoBehaviour
{
    [Header("Refs")]
    public Camera cam;

    [Header("Draw")]
    public float minPointDistance = 0.10f;
    public LayerMask noDrawMask;       // set = NoDraw
    public float noDrawCheckRadius = 0.02f;

    private LineRenderer lr;
    private EdgeCollider2D ec;
    private readonly List<Vector2> points = new();

    [Header("Line Look")]
    public float lineWidth = 0.3f;
    public float widthStep = 0.05f;
    public float minWidth = 0.05f;
    public float maxWidth = 1.0f;


    void Awake()
    {
        lr = GetComponent<LineRenderer>();
        ec = GetComponent<EdgeCollider2D>();

        if (cam == null) cam = Camera.main;

        lr.useWorldSpace = true;
        lr.positionCount = 0;
        ec.points = System.Array.Empty<Vector2>();
    }

    void Update()
    {
        if (!TryGetPointer(out Vector2 screenPos, out bool pressed, out bool downThisFrame, out bool upThisFrame))
            return;

        if (downThisFrame) BeginStroke();
        if (pressed) TryAddPoint(ScreenToWorld2D(screenPos));
        if (upThisFrame) EndStroke();

        // demo: phím [ ] để giảm/tăng
        if (Keyboard.current != null)
        {
            if (Keyboard.current.leftBracketKey.wasPressedThisFrame)
                lineWidth = Mathf.Max(minWidth, lineWidth - widthStep);

            if (Keyboard.current.rightBracketKey.wasPressedThisFrame)
                lineWidth = Mathf.Min(maxWidth, lineWidth + widthStep);
        }

        lr.startWidth = lineWidth;
        lr.endWidth = lineWidth;

    }

    bool TryGetPointer(out Vector2 screenPos, out bool pressed, out bool down, out bool up)
    {
        screenPos = default;
        pressed = down = up = false;

        // Touch (mobile / touch screen)
        if (Touchscreen.current != null)
        {
            var t = Touchscreen.current.primaryTouch;
            pressed = t.press.isPressed;
            down = t.press.wasPressedThisFrame;
            up = t.press.wasReleasedThisFrame;

            if (pressed || down || up)
            {
                screenPos = t.position.ReadValue();
                return true;
            }
        }

        // Mouse (PC)
        if (Mouse.current != null)
        {
            var b = Mouse.current.leftButton;
            pressed = b.isPressed;
            down = b.wasPressedThisFrame;
            up = b.wasReleasedThisFrame;

            if (pressed || down || up)
            {
                screenPos = Mouse.current.position.ReadValue();
                return true;
            }
        }

        return false;
    }

    Vector2 ScreenToWorld2D(Vector2 screenPos)
    {
        // Z phải là khoảng cách từ camera tới mặt phẳng world z=0
        float z = -cam.transform.position.z;
        Vector3 w = cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, z));
        return new Vector2(w.x, w.y);
    }

    void BeginStroke()
    {
        points.Clear();
        lr.positionCount = 0;
        ec.points = System.Array.Empty<Vector2>();
    }

    void EndStroke() { }

    void TryAddPoint(Vector2 p)
    {
        // Không vẽ nếu point nằm trong NoDraw
        if (Physics2D.OverlapCircle(p, noDrawCheckRadius, noDrawMask) != null)
            return;

        // Không vẽ nếu đoạn nối cắt qua NoDraw + đảm bảo khoảng cách tối thiểu
        if (points.Count > 0)
        {
            Vector2 last = points[^1];

            if (Physics2D.Linecast(last, p, noDrawMask).collider != null)
                return;

            if (Vector2.Distance(last, p) < minPointDistance)
                return;
        }

        points.Add(p);
        RefreshRender();
    }

    void RefreshRender()
    {
        lr.positionCount = points.Count;
        for (int i = 0; i < points.Count; i++)
            lr.SetPosition(i, points[i]);

        ec.points = points.ToArray();
    }
}
