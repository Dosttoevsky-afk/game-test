
using System;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;

public class DoorNavMeshBlocker : MonoBehaviour
{
    private NavMeshObstacle obstacle;

    [Header("Связь через дверной проём")]
    public NavMeshLink doorLink;

    public static event Action NavMeshChanged;

    void Awake()
    {
        obstacle = GetComponent<NavMeshObstacle>();

        if (obstacle == null)
            Debug.LogError("NavMeshObstacle не найден!");
        else
            Debug.Log("NavMeshObstacle найден!");

        if (doorLink == null)
            Debug.LogError("Не назначен NavMeshLink!");
    }

    public void SetBlocked(bool blocked)
    {
        if (obstacle != null)
            obstacle.enabled = blocked;

        if (doorLink != null)
            doorLink.enabled = !blocked;

        Debug.Log(blocked
            ? "Дверь закрыта для противника"
            : "Проход через дверь открыт");

        NavMeshChanged?.Invoke();
    }
}
