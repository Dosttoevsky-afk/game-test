
using UnityEngine;

namespace DoorScript
{
    public class SlidingKeyDoor : MonoBehaviour
    {
        [Header("NavMesh")]
        public DoorNavMeshBlocker navMeshBlocker;

        [Header("Створки двери")]
        public Transform leftDoor;
        public Transform rightDoor;

        [Header("Настройки движения")]
        public float openDistance = 1.5f;
        public float speed = 2f;

        [Header("Тип ключа")]
        public KeyType requiredKeyType = KeyType.BlueKey;

        [Header("Состояние двери")]
        public bool isOpen = false;
        public bool unlocked = false;

        private Vector3 leftClosedPosition;
        private Vector3 rightClosedPosition;

        private Vector3 leftOpenPosition;
        private Vector3 rightOpenPosition;

        private bool blockerStateApplied = false;

        void Start()
        {
            if (leftDoor == null || rightDoor == null)
            {
                Debug.LogError("Назначь левую и правую створки двери!");
                enabled = false;
                return;
            }

            if (navMeshBlocker == null)
                navMeshBlocker = GetComponentInChildren<DoorNavMeshBlocker>(true);

            if (navMeshBlocker == null)
                Debug.LogError("DoorNavMeshBlocker не найден: " + gameObject.name);

            leftClosedPosition = leftDoor.localPosition;
            rightClosedPosition = rightDoor.localPosition;

            leftOpenPosition = leftClosedPosition + Vector3.left * openDistance;
            rightOpenPosition = rightClosedPosition + Vector3.right * openDistance;

            // Пока створки не разъехались, проход считается закрытым.
            ApplyBlockerState(true);

            Debug.Log("SlidingKeyDoor запущен: " + gameObject.name);
        }

        void Update()
        {
            Vector3 leftTarget = isOpen ? leftOpenPosition : leftClosedPosition;
            Vector3 rightTarget = isOpen ? rightOpenPosition : rightClosedPosition;

            leftDoor.localPosition = Vector3.MoveTowards(
                leftDoor.localPosition,
                leftTarget,
                Time.deltaTime * speed
            );

            rightDoor.localPosition = Vector3.MoveTowards(
                rightDoor.localPosition,
                rightTarget,
                Time.deltaTime * speed
            );

            bool doorsReachedTarget =
                Vector3.Distance(leftDoor.localPosition, leftTarget) < 0.01f &&
                Vector3.Distance(rightDoor.localPosition, rightTarget) < 0.01f;

            // Меняем NavMesh только после завершения движения створок.
            if (doorsReachedTarget)
                ApplyBlockerState(!isOpen);
        }

        void ApplyBlockerState(bool blocked)
        {
            if (navMeshBlocker == null || blockerStateApplied == blocked)
                return;

            navMeshBlocker.SetBlocked(blocked);
            blockerStateApplied = blocked;
        }

        public void Interact(KeyInventory inventory)
        {
            if (unlocked)
            {
                isOpen = !isOpen;
                return;
            }

            if (inventory != null && inventory.HasKey(requiredKeyType))
            {
                unlocked = true;
                isOpen = true;

                Debug.Log("Раздвижная дверь открыта ключом: " + requiredKeyType);
            }
            else
            {
                Debug.Log("Для этой двери нужен ключ: " + requiredKeyType);
            }
        }
        public void UnlockWithCode()
        {
            unlocked = true;
            isOpen = true;

            Debug.Log("Дверь открыта правильным цветовым кодом!");
        }
    }
}
