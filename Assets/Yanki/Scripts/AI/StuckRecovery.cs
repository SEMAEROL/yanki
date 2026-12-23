using UnityEngine;
using UnityEngine.AI;

namespace Yanki
{
    /// <summary>
    /// NPC yürümek istediği halde ilerleyemiyorsa sırayla: yolu yeniden hesaplar, yana sıyrılır,
    /// en son en yakın boş NavMesh noktasına alır.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class StuckRecovery : MonoBehaviour
    {
        [SerializeField] float checkSeconds = 0.8f;
        [SerializeField] float minProgress = 0.12f;

        public int Recoveries { get; private set; }
        NavMeshAgent agent;
        Vector3 last;
        float next;
        int strikes;
        bool wantedLastTime;

        void Awake() => agent = GetComponent<NavMeshAgent>();

        void Update()
        {
            if (Time.time < next || !agent.enabled) return;
            next = Time.time + checkSeconds;
            Vector3 moved = transform.position - last;
            last = transform.position;
            if (!agent.isOnNavMesh) { Rescue(6f); return; }
            bool wantsToMove = !agent.isStopped && !agent.pathPending && agent.hasPath && agent.speed > 0.1f &&
                               agent.remainingDistance > agent.stoppingDistance + 0.4f;
            // Durakta bekleyip yeni yola çıkan NPC takılmış sayılmaz: iki denetim arasında hep yürümek istemiş olmalı.
            bool wantedWhole = wantsToMove && wantedLastTime;
            wantedLastTime = wantsToMove;
            strikes = wantedWhole && moved.magnitude < minProgress ? strikes + 1 : 0;
            if (strikes == 0) return;
            Recoveries++;
            Vector3 goal = agent.destination;
            if (strikes <= 2) { agent.ResetPath(); agent.SetDestination(goal); }
            else if (strikes <= 4)
            {
                Vector3 side = transform.right * (strikes % 2 == 0 ? 0.8f : -0.8f);
                if (NavMesh.SamplePosition(transform.position + side, out var hit, 1f, agent.areaMask)) agent.Move(hit.position - transform.position);
            }
            else Rescue(2.5f);
        }

        void Rescue(float range)
        {
            if (NavMesh.SamplePosition(transform.position, out var hit, range, NavMesh.AllAreas)) agent.Warp(hit.position);
            strikes = 0;
        }
    }
}
