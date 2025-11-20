using UnityEngine;

public class PlayerJumpingArrow : MonoBehaviour
{
    [Header("Arrow Settings")]
    public float headLength = 0.25f;   // Length of arrowhead
    public float headAngle = 20f;      // Angle (degrees) of arrowhead sides
    public float lineWidth = 0.05f;    // Thickness of the arrow line

    [SerializeField]
    private LineRenderer arrowLineRenderer;

    [SerializeField]
    private GameObject playerObject;
    
    /// <summary>
    /// Draws a 2D arrow between two points in the XY plane.
    /// </summary>
    public void DrawArrow(Vector2 start, Vector2 end)
    {
        Vector2 direction = end - start;
        float distance = direction.magnitude;

        if (distance <= Mathf.Epsilon)
        {
            arrowLineRenderer.positionCount = 0;
            return;
        }

        Vector2 dirNormalized = direction / distance;

        // Compute arrowhead base and sides
        Vector2 tip = end;
        Vector2 baseOfHead = end - dirNormalized * headLength;

        float angleRad = headAngle * Mathf.Deg2Rad;

        Vector2 leftDir = Rotate(dirNormalized, angleRad);
        Vector2 rightDir = Rotate(dirNormalized, -angleRad);

        Vector2 leftHead = tip - leftDir * headLength;
        Vector2 rightHead = tip - rightDir * headLength;

        // Define all 2D points, then convert to Vector3 for LineRenderer
        Vector2[] points2D = new Vector2[]
        {
            start,         // shaft start
            baseOfHead,    // shaft end (base of arrowhead)
            tip,           // arrow tip
            leftHead,      // left head side
            tip,           // tip again to connect to right side
            rightHead      // right head side
        };

        arrowLineRenderer.positionCount = points2D.Length;

        Vector3[] points3D = new Vector3[points2D.Length];
        for (int i = 0; i < points2D.Length; i++)
            points3D[i] = new Vector3(points2D[i].x, points2D[i].y, 0f);

        arrowLineRenderer.SetPositions(points3D);
        arrowLineRenderer.enabled = true;
    }
    
    public void HideArrow()
    {
        arrowLineRenderer.enabled = false;
    }

    /// <summary>
    /// Rotates a 2D vector by a given angle in radians.
    /// </summary>
    private Vector2 Rotate(Vector2 v, float angle)
    {
        float cos = Mathf.Cos(angle);
        float sin = Mathf.Sin(angle);
        return new Vector2(cos * v.x - sin * v.y, sin * v.x + cos * v.y);
    }

    void OnValidate()
    {
        if (arrowLineRenderer == null)
            arrowLineRenderer = GetComponent<LineRenderer>();

        Color playerColor = playerObject.GetComponent<ClimberMovement>().GetPlayerColor();
        arrowLineRenderer.startColor = playerColor;
        arrowLineRenderer.endColor = playerColor;
        arrowLineRenderer.startWidth = lineWidth;
        arrowLineRenderer.endWidth = lineWidth;
    }
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {

    }
}
