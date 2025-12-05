using UnityEngine;

public class Enemy : MonoBehaviour
{
    [Header("FOV Settings")]
    [SerializeField] private float viewRadius = 10f;
    [SerializeField][Range(0, 360)] private float viewAngle = 90f;

    [Header("Target")]
    [SerializeField] private Transform player;

    [Header("Obstacle Detection")]
    [SerializeField] private LayerMask obstacleLayer;

    [Header("Rotation Settings")]
    [SerializeField] private float rotationSpeed = 5f;

    [Header("Visualization")]
    [SerializeField] private int rayCount = 30;
    [SerializeField] private Color fovColor = new Color(1f, 0f, 0f, 0.3f);
    [SerializeField] private Color detectedColor = new Color(0f, 1f, 0f, 0.5f);

    private bool canSeePlayer = false;
    private Mesh fovMesh;
    private MeshFilter meshFilter;
    private GameObject fovVisualizer;

    void Start()
    {
        //create visualizer
        fovVisualizer = new GameObject("FOV Visualizer");
        fovVisualizer.transform.parent = transform;
        fovVisualizer.transform.localPosition = Vector3.zero;
        fovVisualizer.transform.localRotation = Quaternion.identity;

        meshFilter = fovVisualizer.AddComponent<MeshFilter>();
        MeshRenderer meshRenderer = fovVisualizer.AddComponent<MeshRenderer>();

        fovMesh = new Mesh();
        meshFilter.mesh = fovMesh;

        //create material for FOV
        Material fovMaterial = new Material(Shader.Find("Unlit/Color"));
        fovMaterial.color = fovColor;
        meshRenderer.material = fovMaterial;

        //find player if not assigned
        if (player == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                player = playerObj.transform;
            }
        }
    }

    void Update()
    {
        if (player != null)
        {
            DetectPlayer();

            if (canSeePlayer)
            {
                RotateTowardsPlayer();
            }
        }

        DrawFieldOfView();
    }

    void DetectPlayer()
    {
        Vector3 directionToPlayer = (player.position - transform.position).normalized;
        float distanceToPlayer = Vector3.Distance(transform.position, player.position);

        //check player if within radius
        if (distanceToPlayer > viewRadius)
        {
            canSeePlayer = false;
            return;
        }

        //check if player within FOV
        float dotProduct = Vector3.Dot(transform.forward, directionToPlayer);
        float angleThreshold = Mathf.Cos(viewAngle * 0.5f * Mathf.Deg2Rad);

        if (dotProduct < angleThreshold)
        {
            canSeePlayer = false;
            return;
        }

        //check obstacles
        RaycastHit hit;
        if (Physics.Raycast(transform.position, directionToPlayer, out hit, viewRadius, ~0))
        {
            if (hit.transform == player)
            {
                canSeePlayer = true;
            }
            else if (((1 << hit.transform.gameObject.layer) & obstacleLayer) != 0)
            {
                canSeePlayer = false;
            }
            else
            {
                canSeePlayer = true;
            }
        }
        else
        {
            canSeePlayer = false;
        }
    }

    void RotateTowardsPlayer()
    {
        Vector3 direction = (player.position - transform.position).normalized;
        direction.y = 0;

        if (direction != Vector3.zero)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }
    }

    void DrawFieldOfView()
    {
        int vertexCount = rayCount + 2;
        Vector3[] vertices = new Vector3[vertexCount];
        int[] triangles = new int[(rayCount) * 3];

        vertices[0] = Vector3.zero;

        float angleStep = viewAngle / rayCount;
        float currentAngle = -viewAngle / 2f;

        for (int i = 0; i <= rayCount; i++)
        {
            // Calculate direction in world space relative to enemy's forward
            Vector3 direction = Quaternion.Euler(0, currentAngle, 0) * Vector3.forward;

            RaycastHit hit;
            float rayDistance = viewRadius;

            // Raycast in world space using enemy's rotation
            Vector3 worldDirection = transform.TransformDirection(direction);
            if (Physics.Raycast(transform.position, worldDirection, out hit, viewRadius, obstacleLayer))
            {
                rayDistance = hit.distance;
            }

            // Store vertices in local space
            vertices[i + 1] = direction * rayDistance;

            if (i < rayCount)
            {
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = i + 1;
                triangles[i * 3 + 2] = i + 2;
            }

            currentAngle += angleStep;
        }

        fovMesh.Clear();
        fovMesh.vertices = vertices;
        fovMesh.triangles = triangles;
        fovMesh.RecalculateNormals();

        //change color based on detection
        MeshRenderer renderer = meshFilter.GetComponent<MeshRenderer>();
        if (renderer != null)
        {
            renderer.material.color = canSeePlayer ? detectedColor : fovColor;
        }
    }

    void OnDrawGizmos()
    {
        Gizmos.color = Color.white;
        Gizmos.DrawWireSphere(transform.position, viewRadius);

        Vector3 leftBoundary = Quaternion.Euler(0, -viewAngle / 2f, 0) * transform.forward * viewRadius;
        Vector3 rightBoundary = Quaternion.Euler(0, viewAngle / 2f, 0) * transform.forward * viewRadius;

        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(transform.position, transform.position + leftBoundary);
        Gizmos.DrawLine(transform.position, transform.position + rightBoundary);

        if (player != null && canSeePlayer)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawLine(transform.position, player.position);
        }
    }
}