using System.Collections.Generic;
using UnityEngine;

public class DronePathfindingAStar : MonoBehaviour
{
    [Header("Objetivo y Movimiento del Dron")]
    [SerializeField] private Transform target; 
    [SerializeField] private float moveSpeed = 3.5f;
    [SerializeField] private float stopDistance = 0.6f;
    [SerializeField] private float pathUpdateInterval = 0.25f;

    [Header("Configuración de la Grilla A* (2D)")]
    [SerializeField] private Vector2 gridCenter = Vector2.zero;
    [SerializeField] private Vector2 gridWorldSize = new Vector2(26f, 16f);
    [SerializeField] private float nodeRadius = 0.35f;
    [SerializeField] private LayerMask obstacleLayer; 

    [Header("Colisión con Rayo de Iron Man")]
    [SerializeField] private string rayoTag = "Rayo";
    [SerializeField] private bool destruirRayoAlImpactar = true;

    [Header("Visualización para Pruebas y Video (Gizmos)")]
    [SerializeField] private bool showObstaclesGrid = true;
    [SerializeField] private bool showCalculatedPath = true;

    private Node[,] grid;
    private float nodeDiameter;
    private int gridSizeX, gridSizeY;

    private List<Vector2> currentPath = new List<Vector2>();
    private int currentWaypointIndex;
    private float pathTimer;

    private class Node
    {
        public bool walkable;
        public Vector2 worldPosition;
        public int gridX;
        public int gridY;
        public int gCost; 
        public int hCost; 
        public Node parent;

        public int FCost => gCost + hCost;

        public Node(bool walkable, Vector2 worldPos, int x, int y)
        {
            this.walkable = walkable;
            this.worldPosition = worldPos;
            this.gridX = x;
            this.gridY = y;
        }
    }

    private void Start()
    {
        nodeDiameter = nodeRadius * 2f;
        gridSizeX = Mathf.RoundToInt(gridWorldSize.x / nodeDiameter);
        gridSizeY = Mathf.RoundToInt(gridWorldSize.y / nodeDiameter);
        CreateGrid();
    }

    private void Update()
    {
        if (target == null) return;

        pathTimer -= Time.deltaTime;
        if (pathTimer <= 0f)
        {
            pathTimer = pathUpdateInterval;
            FindPath(transform.position, target.position);
        }

        FollowPath();
    }

    private void CreateGrid()
    {
        grid = new Node[gridSizeX, gridSizeY];
        Vector2 worldBottomLeft = gridCenter
                                  - Vector2.right * (gridWorldSize.x / 2f)
                                  - Vector2.up * (gridWorldSize.y / 2f);

        for (int x = 0; x < gridSizeX; x++)
        {
            for (int y = 0; y < gridSizeY; y++)
            {
                Vector2 worldPoint = worldBottomLeft
                                     + Vector2.right * (x * nodeDiameter + nodeRadius)
                                     + Vector2.up * (y * nodeDiameter + nodeRadius);

                
                bool isWalkable = Physics2D.OverlapCircle(worldPoint, nodeRadius * 0.85f, obstacleLayer) == null;
                grid[x, y] = new Node(isWalkable, worldPoint, x, y);
            }
        }
    }

    private void FindPath(Vector2 startPos, Vector2 targetPos)
    {
        Node startNode = NodeFromWorldPoint(startPos);
        Node targetNode = NodeFromWorldPoint(targetPos);

        if (!startNode.walkable) startNode = GetClosestWalkableNode(startNode);
        if (!targetNode.walkable) targetNode = GetClosestWalkableNode(targetNode);
        if (startNode == null || targetNode == null) return;

        List<Node> openSet = new List<Node> { startNode };
        HashSet<Node> closedSet = new HashSet<Node>();

        for (int x = 0; x < gridSizeX; x++)
        {
            for (int y = 0; y < gridSizeY; y++)
            {
                grid[x, y].gCost = int.MaxValue;
                grid[x, y].parent = null;
            }
        }

        startNode.gCost = 0;
        startNode.hCost = GetDistance(startNode, targetNode);

        while (openSet.Count > 0)
        {
            Node currentNode = openSet[0];
            for (int i = 1; i < openSet.Count; i++)
            {
                if (openSet[i].FCost < currentNode.FCost ||
                   (openSet[i].FCost == currentNode.FCost && openSet[i].hCost < currentNode.hCost))
                {
                    currentNode = openSet[i];
                }
            }

            openSet.Remove(currentNode);
            closedSet.Add(currentNode);

            if (currentNode == targetNode)
            {
                RetracePath(startNode, targetNode);
                return;
            }

            foreach (Node neighbor in GetNeighbors(currentNode))
            {
                if (!neighbor.walkable || closedSet.Contains(neighbor)) continue;

                int newMovementCostToNeighbor = currentNode.gCost + GetDistance(currentNode, neighbor);
                if (newMovementCostToNeighbor < neighbor.gCost || !openSet.Contains(neighbor))
                {
                    neighbor.gCost = newMovementCostToNeighbor;
                    neighbor.hCost = GetDistance(neighbor, targetNode);
                    neighbor.parent = currentNode;

                    if (!openSet.Contains(neighbor))
                        openSet.Add(neighbor);
                }
            }
        }
    }

    private void RetracePath(Node startNode, Node endNode)
    {
        List<Vector2> waypoints = new List<Vector2>();
        Node currentNode = endNode;

        while (currentNode != startNode)
        {
            waypoints.Add(currentNode.worldPosition);
            currentNode = currentNode.parent;
        }

        waypoints.Reverse();
        currentPath = waypoints;
        currentWaypointIndex = 0;
    }

    private void FollowPath()
    {
        if (currentPath == null || currentPath.Count == 0) return;
        if (Vector2.Distance(transform.position, target.position) <= stopDistance) return;

        if (currentWaypointIndex < currentPath.Count)
        {
            Vector2 waypoint = currentPath[currentWaypointIndex];
            transform.position = Vector2.MoveTowards(transform.position, waypoint, moveSpeed * Time.deltaTime);

            
            float dirX = waypoint.x - transform.position.x;
            if (Mathf.Abs(dirX) > 0.05f)
            {
                Vector3 scale = transform.localScale;
                scale.x = Mathf.Abs(scale.x) * (dirX > 0 ? 1f : -1f);
                transform.localScale = scale;
            }

            if (Vector2.Distance(transform.position, waypoint) < 0.12f)
            {
                currentWaypointIndex++;
            }
        }
    }

    private List<Node> GetNeighbors(Node node)
    {
        List<Node> neighbors = new List<Node>();

        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                if (dx == 0 && dy == 0) continue;

                int checkX = node.gridX + dx;
                int checkY = node.gridY + dy;

                if (checkX >= 0 && checkX < gridSizeX && checkY >= 0 && checkY < gridSizeY)
                {
                    
                    if (dx != 0 && dy != 0)
                    {
                        if (!grid[node.gridX + dx, node.gridY].walkable ||
                            !grid[node.gridX, node.gridY + dy].walkable)
                        {
                            continue;
                        }
                    }
                    neighbors.Add(grid[checkX, checkY]);
                }
            }
        }
        return neighbors;
    }

    private Node NodeFromWorldPoint(Vector2 worldPosition)
    {
        float percentX = Mathf.Clamp01((worldPosition.x - gridCenter.x + gridWorldSize.x / 2f) / gridWorldSize.x);
        float percentY = Mathf.Clamp01((worldPosition.y - gridCenter.y + gridWorldSize.y / 2f) / gridWorldSize.y);

        int x = Mathf.Clamp(Mathf.FloorToInt(percentX * gridSizeX), 0, gridSizeX - 1);
        int y = Mathf.Clamp(Mathf.FloorToInt(percentY * gridSizeY), 0, gridSizeY - 1);
        return grid[x, y];
    }

    private Node GetClosestWalkableNode(Node origin)
    {
        for (int radius = 1; radius <= 3; radius++)
        {
            for (int dx = -radius; dx <= radius; dx++)
            {
                for (int dy = -radius; dy <= radius; dy++)
                {
                    int checkX = origin.gridX + dx;
                    int checkY = origin.gridY + dy;
                    if (checkX >= 0 && checkX < gridSizeX && checkY >= 0 && checkY < gridSizeY)
                    {
                        if (grid[checkX, checkY].walkable)
                            return grid[checkX, checkY];
                    }
                }
            }
        }
        return null;
    }

    private int GetDistance(Node a, Node b)
    {
        int dstX = Mathf.Abs(a.gridX - b.gridX);
        int dstY = Mathf.Abs(a.gridY - b.gridY);
        if (dstX > dstY)
            return 14 * dstY + 10 * (dstX - dstY);
        return 14 * dstX + 10 * (dstY - dstX);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (EsRayoDeIronMan(other.gameObject))
        {
            if (destruirRayoAlImpactar) Destroy(other.gameObject);
            Destroy(gameObject);
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (EsRayoDeIronMan(collision.gameObject))
        {
            if (destruirRayoAlImpactar) Destroy(collision.gameObject);
            Destroy(gameObject);
        }
    }

    private bool EsRayoDeIronMan(GameObject obj)
    {
        string nombre = obj.name.ToLower();
        return (!string.IsNullOrEmpty(rayoTag) && obj.CompareTag(rayoTag))
               || nombre.Contains("rayo")
               || nombre.Contains("laser")
               || nombre.Contains("disparo")
               || nombre.Contains("bala");
    }

    private void OnDrawGizmos()
    {
        
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(gridCenter, gridWorldSize);

        if (grid != null && showObstaclesGrid)
        {
            foreach (Node n in grid)
            {
                if (!n.walkable)
                {
                    Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.35f);
                    Gizmos.DrawCube(n.worldPosition, Vector3.one * (nodeDiameter - 0.05f));
                }
            }
        }

        if (showCalculatedPath && currentPath != null && currentPath.Count > 0)
        {
            Gizmos.color = Color.cyan;
            Vector3 prevPoint = transform.position;
            foreach (Vector2 point in currentPath)
            {
                Gizmos.DrawLine(prevPoint, point);
                prevPoint = point;
            }
        }
    }
}