
using System.Collections;
using System;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;

public class EnemyAI : MonoBehaviour
{
    [Header("Игрок")]
    public Transform player;

    [Header("NavMesh")]
    public NavMeshSurface navMeshSurface;

    [Header("Зона видимости")]
    public float viewDistance = 10f;

    [Range(0, 360)]
    public float viewAngle = 120f;

    [Header("Преследование")]
    public float chaseDistance = 15f;
    public float stopDistance = 2f;

    private NavMeshAgent agent;
    private bool isChasing = false;
    private bool navMeshReady = false;
    private bool waitingForDoorUpdate = false;

    private Coroutine pathUpdateCoroutine;

    void OnEnable()
    {
        DoorNavMeshBlocker.NavMeshChanged += RecalculatePath;
    }

    void OnDisable()
    {
        DoorNavMeshBlocker.NavMeshChanged -= RecalculatePath;
    }

    IEnumerator Start()
    {
        agent = GetComponent<NavMeshAgent>();

        if (agent == null)
        {
            Debug.LogError("На мобе отсутствует NavMeshAgent!");
            yield break;
        }

        agent.autoRepath = true;
        agent.autoBraking = true;
        agent.obstacleAvoidanceType =
            ObstacleAvoidanceType.HighQualityObstacleAvoidance;

        agent.enabled = false;

        if (player == null)
        {
            GameObject playerObject =
                GameObject.FindGameObjectWithTag("Player");

            if (playerObject != null)
                player = playerObject.transform;
        }

        if (player == null)
        {
            Debug.LogError("Игрок не найден! Проверь тег Player.");
            yield break;
        }

        if (navMeshSurface == null)
            navMeshSurface = FindFirstObjectByType<NavMeshSurface>();

        if (navMeshSurface == null)
        {
            Debug.LogError("NavMeshSurface не найдена!");
            yield break;
        }

        NavMeshHit hit;
        float waitTime = 0f;

        while (waitTime < 10f)
        {
            if (NavMesh.SamplePosition(
                transform.position,
                out hit,
                5f,
                NavMesh.AllAreas))
            {
                agent.enabled = true;
                agent.Warp(hit.position);

                navMeshReady = true;

                Debug.Log("Моб подключён к NavMesh: " + gameObject.name);
                yield break;
            }

            waitTime += 0.25f;
            yield return new WaitForSeconds(0.25f);
        }

        Debug.LogError("Не удалось найти NavMesh рядом с мобом!");
    }

    void Update()
    {
        if (!navMeshReady || player == null)
            return;

        if (!agent.enabled || !agent.isOnNavMesh)
            return;



        float distance =
            Vector3.Distance(transform.position, player.position);

        if (!isChasing && CanSeePlayer())
        {
            isChasing = true;
            Debug.Log("Моб заметил игрока!");
        }

        if (!isChasing)
            return;

        if (distance > chaseDistance)
        {
            isChasing = false;
            agent.ResetPath();

            Debug.Log("Моб потерял игрока!");
            return;
        }

        if (distance > stopDistance)
        {
            agent.SetDestination(player.position);
        }
        else
        {
            agent.ResetPath();
        }
    }


    void RecalculatePath()
    {
        if (!navMeshReady || !isChasing || player == null)
            return;

        if (!agent.enabled || !agent.isOnNavMesh)
            return;

        if (pathUpdateCoroutine != null)
            StopCoroutine(pathUpdateCoroutine);

        pathUpdateCoroutine = StartCoroutine(UpdatePathAfterDoor());
    }

    IEnumerator UpdatePathAfterDoor()
    {
        // Не останавливаем противника и не сбрасываем старый маршрут.
        yield return new WaitForSeconds(0.2f);

        if (agent.enabled && agent.isOnNavMesh &&
            isChasing && player != null)
        {
            NavMeshPath newPath = new NavMeshPath();

            bool pathFound = agent.CalculatePath(
                player.position,
                newPath
            );

            if (pathFound &&
                newPath.status == NavMeshPathStatus.PathComplete)
            {
                agent.SetPath(newPath);
                Debug.Log("Маршрут обновлён без остановки!");
            }
            else
            {
                agent.SetDestination(player.position);
            }
        }

        pathUpdateCoroutine = null;
    }


    bool CanSeePlayer()
    {
        Vector3 targetPosition = player.position + Vector3.up;
        Vector3 rayStart = transform.position + Vector3.up;

        Vector3 direction = targetPosition - rayStart;
        float distance = direction.magnitude;

        if (distance > viewDistance)
            return false;

        float angle = Vector3.Angle(transform.forward, direction);

        if (angle > viewAngle / 2f)
            return false;

        RaycastHit[] hits = Physics.RaycastAll(
            rayStart,
            direction.normalized,
            distance
        );

        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            if (hit.transform == transform ||
                hit.transform.IsChildOf(transform))
                continue;

            if (hit.transform == player ||
                hit.transform.IsChildOf(player) ||
                hit.transform.root == player.root)
            {
                return true;
            }

            return false;
        }

        return false;
    }
}
