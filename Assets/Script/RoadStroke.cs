using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
[RequireComponent(typeof(EdgeCollider2D))]
public class RoadStroke : MonoBehaviour
{
    LineRenderer lr;
    EdgeCollider2D ec;

    readonly List<Vector2> worldPoints = new();

    void Awake()
    {
        lr = GetComponent<LineRenderer>();
        ec = GetComponent<EdgeCollider2D>();

        lr.useWorldSpace = true;
        lr.positionCount = 0;
        ec.points = System.Array.Empty<Vector2>();
    }

    public void Configure(Material mat, Color color, float width, string sortingLayer, int orderInLayer)
    {
        if (mat != null) lr.material = mat;
        lr.startColor = color;
        lr.endColor = color;
        lr.startWidth = width;
        lr.endWidth = width;

        if (!string.IsNullOrEmpty(sortingLayer))
            lr.sortingLayerName = sortingLayer;

        lr.sortingOrder = orderInLayer;
    }

    public int PointCount => worldPoints.Count;
    public Vector2 LastPoint => worldPoints[^1];

    public void AddWorldPoint(Vector2 p)
    {
        worldPoints.Add(p);

        lr.positionCount = worldPoints.Count;
        lr.SetPosition(worldPoints.Count - 1, p);

        // EdgeCollider2D dùng local-space; nếu stroke đứng yên ở (0,0) thì local≈world
        // Để chắc chắn: convert world -> local
        var local = new Vector2[worldPoints.Count];
        for (int i = 0; i < worldPoints.Count; i++)
        {
            Vector3 lp = transform.InverseTransformPoint(worldPoints[i]);
            local[i] = new Vector2(lp.x, lp.y);
        }
        ec.points = local;
    }
}
