using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Pathfinding.BehaviourTrees
{
    public interface IStrategy
    {
        Node.Status Process();
        void Reset();
    }

    public class PatrolStrategy : IStrategy
    {
        readonly Transform entity;
        readonly NavMeshAgent agent;
        readonly List<Transform> patrolpoints;
        readonly float patrolSpeed;
        int currentIndex;
        bool isPathCalculated;

        public PatrolStrategy(Transform entity, NavMeshAgent agent, List<Transform> patrolpoints, float patrolSpeed = 2f)
        {
            this.entity = entity;
            this.agent = agent;
            this.patrolpoints = patrolpoints;
            this.patrolSpeed = patrolSpeed;
            
        }

        public Node.Status Process() {
            if (currentIndex == patrolpoints.Count)
            {
                return Node.Status.Success; // No patrol points to process
            }

            var target = patrolpoints[currentIndex];
            agent.SetDestination(target.position);
            entity.LookAt(target);

            if(isPathCalculated && agent.remainingDistance< 0.1f)
            {
                currentIndex++;
                isPathCalculated = false;
            }

            if(agent.pathPending)
            {
                isPathCalculated = true;
                
            }

            return Node.Status.Running; // Path is still being calculated

        }

        public void Reset() => currentIndex = 0;

    }
}


