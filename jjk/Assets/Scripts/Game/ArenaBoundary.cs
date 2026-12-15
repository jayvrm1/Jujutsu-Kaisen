using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Enforces the exact octagonal OctagonFloor perimeter using:
/// 1. Eight physical invisible BoxCollider + NavMeshObstacle walls around the octagon's inner perimeter.
/// 2. Exact 8-half-plane mathematical clamping accounting for character radius.
/// </summary>
public class ArenaBoundary : MonoBehaviour
{
    public static ArenaBoundary Instance { get; private set; }

    [Header("Octagon Geometry")]
    [SerializeField] private string floorObjectName = "OctagonFloor";
    [SerializeField] private float octagonApothem = 6.52f;
    [SerializeField] private float safetyMargin = 0.55f;
    [SerializeField] private float characterRadiusMargin = 0.40f;
    [SerializeField] private float wallHeight = 12f;
    [SerializeField] private float wallThickness = 1.2f;

    private Vector2 _center;
    private readonly Vector2[] _normals = new Vector2[8];
    private readonly float[] _maxProjections = new float[8];
    private bool _initialized;
    private GameObject _wallsRoot;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatic()
    {
        Instance = null;
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        InitializeBoundary();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void InitializeBoundary()
    {
        _center = Vector2.zero;
        float floorY = -1.03f;

        GameObject floor = GameObject.Find(floorObjectName);
        if (floor != null)
        {
            Collider floorCol = floor.GetComponent<Collider>();
            if (floorCol != null)
            {
                _center = new Vector2(floorCol.bounds.center.x, floorCol.bounds.center.z);
                floorY = floorCol.bounds.max.y;
            }
            else
            {
                _center = new Vector2(floor.transform.position.x, floor.transform.position.z);
            }
        }

        float wallInnerApothem = Mathf.Max(1.5f, octagonApothem - safetyMargin);
        float clampApothem = Mathf.Max(1.0f, wallInnerApothem - characterRadiusMargin);

        for (int i = 0; i < 8; i++)
        {
            float rad = i * 45f * Mathf.Deg2Rad;
            _normals[i] = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
            _maxProjections[i] = clampApothem;
        }

        BuildPhysicalOctagonWalls(wallInnerApothem, floorY);
        _initialized = true;
    }

    private void BuildPhysicalOctagonWalls(float wallInnerApothem, float floorY)
    {
        if (_wallsRoot != null) return;

        _wallsRoot = new GameObject("OctagonPerimeterWalls");
        _wallsRoot.transform.SetParent(transform, false);

        // Side length of a regular octagon with apothem A is 2 * A * tan(22.5 deg)
        float sideLength = 2f * wallInnerApothem * Mathf.Tan(22.5f * Mathf.Deg2Rad) + wallThickness;
        float centerDist = wallInnerApothem + wallThickness * 0.5f;
        float centerY = floorY + wallHeight * 0.35f;

        for (int i = 0; i < 8; i++)
        {
            Vector2 n = _normals[i];
            GameObject wall = new GameObject($"OctagonWall_{i}");
            wall.transform.SetParent(_wallsRoot.transform, false);
            wall.transform.position = new Vector3(_center.x + n.x * centerDist, centerY, _center.y + n.y * centerDist);
            wall.transform.rotation = Quaternion.LookRotation(new Vector3(n.x, 0f, n.y), Vector3.up);

            BoxCollider box = wall.AddComponent<BoxCollider>();
            box.size = new Vector3(sideLength, wallHeight, wallThickness);
            box.isTrigger = false;

            NavMeshObstacle obs = wall.AddComponent<NavMeshObstacle>();
            obs.shape = NavMeshObstacleShape.Box;
            obs.size = new Vector3(sideLength, wallHeight, wallThickness);
            obs.carving = true;
            obs.carveOnlyStationary = true;
        }
    }

    public bool IsInside(Vector3 worldPos)
    {
        if (!_initialized) InitializeBoundary();
        Vector2 p = new Vector2(worldPos.x, worldPos.z) - _center;
        for (int i = 0; i < 8; i++)
        {
            if (Vector2.Dot(p, _normals[i]) > _maxProjections[i] + 0.05f)
            {
                return false;
            }
        }
        return true;
    }

    public Vector3 ClampPosition(Vector3 worldPos)
    {
        if (!_initialized) InitializeBoundary();
        Vector2 p = new Vector2(worldPos.x, worldPos.z) - _center;

        for (int pass = 0; pass < 3; pass++)
        {
            for (int i = 0; i < 8; i++)
            {
                float d = Vector2.Dot(p, _normals[i]);
                if (d > _maxProjections[i])
                {
                    p -= _normals[i] * (d - _maxProjections[i]);
                }
            }
        }

        return new Vector3(_center.x + p.x, worldPos.y, _center.y + p.y);
    }

    public Vector3 ClampDelta(Vector3 currentPos, Vector3 desiredDelta)
    {
        Vector3 target = currentPos + desiredDelta;
        Vector3 clamped = ClampPosition(target);
        return new Vector3(clamped.x - currentPos.x, desiredDelta.y, clamped.z - currentPos.z);
    }
}
