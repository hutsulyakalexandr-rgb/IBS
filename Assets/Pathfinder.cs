using UnityEngine;
using System.Collections.Generic;

public class Pathfinder
{
    private GridManager gridManager;

    public Pathfinder(GridManager gridManager)
    { 
        this.gridManager = gridManager;
    }

    public List<Vector2Int> FindPath(Vector2Int start, Vector2Int target)
    {
        List<PathNode> openList = new List<PathNode>();
        List<PathNode> closedList = new List<PathNode>();

        PathNode startNode = new PathNode(start);

        startNode.gCost = 0;
        startNode.hCost = CalculateDistance(start, target);

        openList.Add(startNode);

        // A* Will repeat itself until exhaust all open nodes, or finds target
        while (openList.Count > 0)
        {
            PathNode currentNode = openList[0];

            // Goes through every node, and pick the first lower cost one
            // Finds the cheaper fCost node
            foreach (PathNode node in openList)
            {
                if (node.fCost < currentNode.fCost)
                    currentNode = node;
            }

            // updates the explored and unexplored nodes
            openList.Remove(currentNode);
            closedList.Add(currentNode);

            // Ends search if on target
            if (currentNode.position == target)
                return RetracePath(startNode, currentNode);

            List<Vector2Int> neighbors = gridManager.GetNeighbors(currentNode.position.x, currentNode.position.y);

            // Explore neighbors
            foreach (Vector2Int neighborPosition in neighbors)
            {
                bool alreadyClosed = false;

                foreach (PathNode closeNode in closedList) // Ignore this node if is already close; skip to next neighbor
                {
                    if (closeNode.position == neighborPosition)
                    {
                        alreadyClosed = true;
                        break;
                    }
                }

                if (alreadyClosed) 
                    continue;

                // If already seen this node, ignore any route to it
                // Prevent duplications in openList
                int newGCost = currentNode.gCost + 1;

                PathNode existingNode = GetNodeFromList(openList, neighborPosition);
                
                if (existingNode != null)
                {
                    if (newGCost < existingNode.gCost) // Compare gCost, and updates if it's better
                    {
                        existingNode.gCost = newGCost;
                        existingNode.parent = currentNode;
                    }

                    continue;
                }


                PathNode neighborNode = new PathNode(neighborPosition);

                neighborNode.parent = currentNode;

                neighborNode.gCost = newGCost;
                neighborNode.hCost = CalculateDistance(neighborPosition, target);

                openList.Add(neighborNode);
            }
        }
        return new List<Vector2Int>();
    }

    // Manhattan Distance
    private int CalculateDistance(Vector2Int a, Vector2Int b) 
    {
        int xDistance = Mathf.Abs(a.x - b.x);
        int yDistance = Mathf.Abs(a.y - b.y);

        return xDistance + yDistance;
    }

    // Backtracks the found path by parent
    private List<Vector2Int> RetracePath(PathNode startNode, PathNode targetNode)
    {
        List<Vector2Int> path = new List<Vector2Int>();

        PathNode currentNode = targetNode;

        while (currentNode != startNode)
        {
            path.Add(currentNode.position);
            currentNode = currentNode.parent;
        }

        path.Reverse();

        return path;
    }

    // Returns PathNode if the node is in the list, otherwise null
    private PathNode GetNodeFromList(List<PathNode> list, Vector2Int position)
    {
        foreach (PathNode node in list)
        {
            if (node.position == position)
                return node;
        }

        return null;
    }
}