using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// WaypointGraphNode: A single node in the waypoint graph.
/// Stores a Transform and a list of connected neighbour indices.
/// </summary>
public class WaypointGraphNode
{
    public Transform Waypoint;
    public List<int> Neighbours; // indices of connected nodes

    public WaypointGraphNode(Transform waypoint)
    {
        Waypoint = waypoint;
        Neighbours = new List<int>();
    }
}

/// <summary>
/// WaypointGraph: Generic graph ADT for boss enemy patrol paths.
/// Supports branching paths — at each node the boss randomly picks
/// one of the available neighbour nodes to travel to next.
///
/// SETUP (Inspector on BossEnemy):
///   - Add waypoint Transforms in order.
///   - Add edges via AddEdge(from, to) calls or the EdgeEntry list.
///
/// Example graph (A=0, B=1, C=2, D=3, F=4):
///   A -> B, A -> C
///   B -> D, C -> D
///   D -> F, F -> A
/// At node A the boss randomly goes to B or C, then converges back to D.
/// </summary>
public class WaypointGraph
{
    private List<WaypointGraphNode> _nodes = new List<WaypointGraphNode>();

    public int Count => _nodes.Count;
    public bool IsEmpty => _nodes.Count == 0;

    // -----------------------------------------------------------------------
    // Build
    // -----------------------------------------------------------------------

    /// <summary>Adds a waypoint as a new node and returns its index.</summary>
    public int AddNode(Transform waypoint)
    {
        _nodes.Add(new WaypointGraphNode(waypoint));
        return _nodes.Count - 1;
    }

    /// <summary>Creates a directed edge from nodeA to nodeB.</summary>
    public void AddEdge(int fromIndex, int toIndex)
    {
        if (!ValidIndex(fromIndex) || !ValidIndex(toIndex))
        {
            Debug.LogWarning($"[WaypointGraph] AddEdge: invalid indices {fromIndex} -> {toIndex}");
            return;
        }
        if (!_nodes[fromIndex].Neighbours.Contains(toIndex))
            _nodes[fromIndex].Neighbours.Add(toIndex);
    }

    // -----------------------------------------------------------------------
    // Access
    // -----------------------------------------------------------------------

    /// <summary>Returns the waypoint Transform at nodeIndex.</summary>
    public Transform GetWaypoint(int nodeIndex)
    {
        if (!ValidIndex(nodeIndex)) return null;
        return _nodes[nodeIndex].Waypoint;
    }

    /// <summary>
    /// Returns a randomly chosen neighbour index from nodeIndex.
    /// If the node has no neighbours, wraps back to node 0.
    /// This is the core behaviour: boss randomly picks a branch.
    /// </summary>
    public int GetRandomNextIndex(int currentIndex)
    {
        if (!ValidIndex(currentIndex)) return 0;

        List<int> neighbours = _nodes[currentIndex].Neighbours;

        if (neighbours == null || neighbours.Count == 0)
        {
            Debug.LogWarning($"[WaypointGraph] Node {currentIndex} has no neighbours — looping to 0.");
            return 0;
        }

        // Randomly pick one of the available directions
        int pick = Random.Range(0, neighbours.Count);
        return neighbours[pick];
    }

    /// <summary>Returns all neighbour indices for a node (for debug/UI).</summary>
    public List<int> GetNeighbours(int nodeIndex)
    {
        if (!ValidIndex(nodeIndex)) return new List<int>();
        return _nodes[nodeIndex].Neighbours;
    }

    // -----------------------------------------------------------------------
    // Debug
    // -----------------------------------------------------------------------

    public void PrintAll()
    {
        if (IsEmpty) { Debug.Log("[WaypointGraph] Empty."); return; }
        for (int i = 0; i < _nodes.Count; i++)
        {
            string neighbours = string.Join(", ", _nodes[i].Neighbours);
            Debug.Log($"  Node[{i}] '{_nodes[i].Waypoint?.name}' -> [{neighbours}]");
        }
    }

    private bool ValidIndex(int index) => index >= 0 && index < _nodes.Count;
}