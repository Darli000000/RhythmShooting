using Pathfinding.BehaviourTrees;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class BehTestCircle : MonoBehaviour
{
    [SerializeField] List<Transform> waypoints = new();
    BehaviourTree tree;
    NavMeshAgent agent;
    // Start is called before the first frame update
    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        tree = new BehaviourTree("TestCircle");
        tree.AddChild(new Leaf("Patrol", new PatrolStrategy(this.transform, agent, waypoints)));
    }

    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        tree.Process();
    }
}
