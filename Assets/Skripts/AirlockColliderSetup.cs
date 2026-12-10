using UnityEngine;

public static class AirlockColliderSetup
{
    // Call after importing/instantiating the GLB:
    // AirlockColliderSetup.Apply(importedRoot.transform);
    public static void Apply(Transform root)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            if (!t.name.StartsWith("Collider_")) continue;

            var renderer = t.GetComponent<Renderer>();
            if (renderer != null) renderer.enabled = false;

            var filter = t.GetComponent<MeshFilter>();
            var box = t.GetComponent<BoxCollider>();
            if (box == null) box = t.gameObject.AddComponent<BoxCollider>();

            if (filter != null && filter.sharedMesh != null)
            {
                box.center = filter.sharedMesh.bounds.center;
                box.size = filter.sharedMesh.bounds.size;
            }
            box.isTrigger = false;
        }
    }
}