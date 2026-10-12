using UnityEngine;
using System.Collections.Generic;

public class Pathfinder
{
    private GridManager gridManager;

    public Pathfinder(GridManager gridManager)
    { 
        this.gridManager = gridManager;
    }

    public List<Vector2Int> FindPath(Vector2Int start, Vector2Int target, Character movingCharacter = null)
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
                // Do not path through tiles occupied by other characters.
                if (gridManager.IsOccupied(neighborPosition.x, neighborPosition.y, movingCharacter))
                    continue;
     
                // Caulculates the distance moved from the current node
                int xDistance = Mathf.Abs(neighborPosition.x - currentNode.position.x);
                int yDistance = Mathf.Abs(neighborPosition.y - currentNode.position.y);

                // Diagonal movement cost more than straight
                int moveCost;
                if (xDistance == 1 && yDistance == 1)
                    moveCost = 14;
                else
                    moveCost = 10;

                int newGCost = currentNode.gCost + moveCost;


                // If already seen this node, ignore any route to it
                // Prevent duplications in openList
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

    // Modified Manhattan Distance
    private int CalculateDistance(Vector2Int a, Vector2Int b) 
    {
        int xDistance = Mathf.Abs(a.x - b.x);
        int yDistance = Mathf.Abs(a.y - b.y);

        int diagonalDistance = Mathf.Min(xDistance, yDistance);
        int straightDistance = Mathf.Max(xDistance, yDistance) - diagonalDistance;

        return diagonalDistance * 14 + straightDistance * 10;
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