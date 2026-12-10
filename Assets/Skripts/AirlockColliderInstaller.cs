
using UnityEngine;

public class AirlockColliderInstaller : MonoBehaviour
{
    [SerializeField] private Transform roomRoot;

    private void Awake()
    {
        Transform target = roomRoot != null
            ? roomRoot
            : transform;

        AirlockColliderSetup.Apply(target);

        Debug.Log("Airlock colliders initialized!");
    }
}
