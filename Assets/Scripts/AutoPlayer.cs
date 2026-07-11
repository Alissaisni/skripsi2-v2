using UnityEngine;
using UnityEngine.AI;

public class AutoPlayer : MonoBehaviour
{
    public static AutoPlayer Instance { get; private set; }

    private NavMeshAgent agent;
    private System.Action onReachedDestination;
    public bool isMoving = false;

    private void Awake()
    {
        Instance = this;
        agent = GetComponent<NavMeshAgent>();
    }

    private void Update()
    {
        if (isMoving && agent != null)
        {
            if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance)
            {
                isMoving = false;
                onReachedDestination?.Invoke();
                onReachedDestination = null;
            }
        }
    }

    public void MoveTo(Vector3 destination, System.Action onArrived = null)
    {
        onReachedDestination = onArrived;
        agent.SetDestination(destination);
        isMoving = true;
    }

    public void SetSpeed(float speed)
    {
        if (agent != null) agent.speed = speed;
    }

    public float GetSpeed() => agent != null ? agent.speed : 3.5f;

    // public void EnsureOnNavMesh()
    // {
    //     if (agent == null) return;
    //     if (!agent.isOnNavMesh)
    //     {
    //         UnityEngine.AI.NavMeshHit hit;
    //         if (UnityEngine.AI.NavMesh.SamplePosition(transform.position, out hit, 5f, UnityEngine.AI.NavMesh.AllAreas))
    //             agent.Warp(hit.position);
    //     }
    // }

    public void Stop()
    {
        agent.ResetPath();
        isMoving = false;
    }
}