// BuildRoom_03_MessHall.cs
// Unity 6.6 Editor tool for generating the 03_MessHall room.
// Place this file anywhere under an "Editor" folder, e.g. Assets/Editor/BuildRoom_03_MessHall.cs.

using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShadowsFromOutside.EditorTools
{
    public static class BuildRoom_03_MessHall
    {
        private const string MenuPath = "Tools/ShadowsFromOutside/Build 03_MessHall";
        private const string RoomName = "Room_03_MessHall";
        private const float RoomHeight = 3.0f;
        private const float TileSize = 3.0f;

        private const string KitPrefabRoot = "Assets/Barking_Dog/3D Free Modular Kit/Prefabs/";
        private const string FloorPrefabPath = KitPrefabRoot + "Floor_01.prefab";
        private const string SmallFloorPrefabPath = KitPrefabRoot + "Floor_Small_01.prefab";
        private const string WallPrefabPath = KitPrefabRoot + "Wall_Simple_01.prefab";
        private const string ArchPrefabPath = KitPrefabRoot + "Door_Arch_01.prefab";
        private const string RoofPrefabPath = KitPrefabRoot + "Roof_01.prefab";
        private const string LightPrefabPath = KitPrefabRoot + "Light_01.prefab";
        private const string FanPrefabPath = KitPrefabRoot + "Fan_01.prefab";
        private const string HalfArcPrefabPath = KitPrefabRoot + "Wall_HalfArc_90_02.prefab";
        private const string ColumnPrefabPath = KitPrefabRoot + "Column_01_Top.prefab";

        // The requested room occupies X=[-9,0], Z=[0,9].
        private const float MinX = -9.0f;
        private const float MaxX = 0.0f;
        private const float MinZ = 0.0f;
        private const float MaxZ = 9.0f;

        [MenuItem(MenuPath)]
        public static void Build()
        {
            if (!ValidateKitAssets())
                return;

            GameObject doorPrefab = FindFutureDoorPrefab();
            if (doorPrefab == null)
            {
                EditorUtility.DisplayDialog(
                    "03_MessHall: Future Door not found",
                    "Не найден prefab Future_Door_Final.\nИмпортируйте Future Pad Door - FREE в проект Unity и повторите сборку.",
                    "OK");
                return;
            }

            GameObject existing = GameObject.Find(RoomName);
            if (existing != null)
            {
                bool replace = EditorUtility.DisplayDialog(
                    "03_MessHall already exists",
                    "Объект Room_03_MessHall уже существует. Заменить его новой сборкой?",
                    "Replace",
                    "Cancel");

                if (!replace)
                    return;
            }

            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Build 03_MessHall");

            try
            {
                if (existing != null)
                    Undo.DestroyObjectImmediate(existing);

                GameObject root = new GameObject(RoomName);
                root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                root.transform.localScale = Vector3.one;
                Undo.RegisterCreatedObjectUndo(root, "Create " + RoomName);

                Transform floor = CreateGroup(root.transform, "Floor");
                Transform walls = CreateGroup(root.transform, "Walls");
                Transform ceiling = CreateGroup(root.transform, "Ceiling");
                Transform doors = CreateGroup(root.transform, "Doors");
                Transform props = CreateGroup(root.transform, "Props");

                GameObject floorPrefab = LoadPrefab(FloorPrefabPath);
                GameObject smallFloorPrefab = LoadPrefab(SmallFloorPrefabPath);
                GameObject wallPrefab = LoadPrefab(WallPrefabPath);
                GameObject archPrefab = LoadPrefab(ArchPrefabPath);
                GameObject roofPrefab = LoadPrefab(RoofPrefabPath);
                GameObject lightPrefab = LoadPrefab(LightPrefabPath);
                GameObject fanPrefab = LoadPrefab(FanPrefabPath);
                GameObject halfArcPrefab = LoadPrefab(HalfArcPrefabPath);
                GameObject columnPrefab = LoadPrefab(ColumnPrefabPath);

                // 1) Floor: 3 x 3 tiles, X=-9..0 and Z=0..9.
                for (int x = 0; x < 3; x++)
                {
                    for (int z = 0; z < 3; z++)
                    {
                        Vector3 tileCenter = new Vector3(
                            MinX + (x + 0.5f) * TileSize,
                            0.0f,
                            MinZ + (z + 0.5f) * TileSize);

                        PlacePrefabByBoundsCenter(
                            floorPrefab, floor,
                            $"Floor_01_{x}_{z}",
                            tileCenter,
                            Quaternion.identity,
                            alignBottomToYZero: true);
                    }
                }

                // 2) Perimeter walls.
                // Each side has three 3 m spans. The central span is reserved
                // for the specified passage on East, North and South.
                // West has no passage and is fully closed.
                BuildWallSegment(wallPrefab, walls, "Wall_West_0", new Vector3(MinX, 0, 1.5f), 90f, WallSide.West);
                BuildWallSegment(wallPrefab, walls, "Wall_West_1", new Vector3(MinX, 0, 4.5f), 90f, WallSide.West);
                BuildWallSegment(wallPrefab, walls, "Wall_West_2", new Vector3(MinX, 0, 7.5f), 90f, WallSide.West);

                BuildWallSegment(wallPrefab, walls, "Wall_East_South", new Vector3(MaxX, 0, 1.5f), 90f, WallSide.East);
                BuildWallSegment(wallPrefab, walls, "Wall_East_North", new Vector3(MaxX, 0, 7.5f), 90f, WallSide.East);

                BuildWallSegment(wallPrefab, walls, "Wall_North_West", new Vector3(-7.5f, 0, MaxZ), 0f, WallSide.North);
                BuildWallSegment(wallPrefab, walls, "Wall_North_East", new Vector3(-1.5f, 0, MaxZ), 0f, WallSide.North);

                BuildWallSegment(wallPrefab, walls, "Wall_South_West", new Vector3(-7.5f, 0, MinZ), 0f, WallSide.South);
                BuildWallSegment(wallPrefab, walls, "Wall_South_East", new Vector3(-1.5f, 0, MinZ), 0f, WallSide.South);

                // 3) The three passages. The door prefab is kept at scale 1;
                // its combined renderer bounds are centered on the arch bounds.
                BuildPassage(
                    smallFloorPrefab, archPrefab, doorPrefab,
                    floor, walls, doors,
                    "Door_To_Atrium",
                    new Vector3(MaxX - 0.5f, 0f, 4.5f),
                    new Vector3(MaxX, 1.5f, 4.5f),
                    90f,
                    true);

                BuildPassage(
                    smallFloorPrefab, archPrefab, doorPrefab,
                    floor, walls, doors,
                    "Door_To_Quarters",
                    new Vector3(-4.5f, 0f, MaxZ - 0.5f),
                    new Vector3(-4.5f, 1.5f, MaxZ),
                    0f,
                    false);

                BuildPassage(
                    smallFloorPrefab, archPrefab, doorPrefab,
                    floor, walls, doors,
                    "Door_To_Generator",
                    new Vector3(-4.5f, 0f, MinZ + 0.5f),
                    new Vector3(-4.5f, 1.5f, MinZ),
                    0f,
                    false);

                // 4) Ceiling: nine roof modules, with their transform plane at Y=3.
                for (int x = 0; x < 3; x++)
                {
                    for (int z = 0; z < 3; z++)
                    {
                        Vector3 roofPosition = new Vector3(
                            MinX + (x + 0.5f) * TileSize,
                            RoomHeight,
                            MinZ + (z + 0.5f) * TileSize);

                        PlacePrefabAtTransform(
                            roofPrefab, ceiling,
                            $"Roof_01_{x}_{z}",
                            roofPosition,
                            Quaternion.identity);
                    }
                }

                // 5) Ceiling fixtures. Positions are centered on the room's
                // ceiling grid; the two lights are separated across the hall.
                PlacePrefabAtTransform(
                    lightPrefab, ceiling, "Light_01_Left",
                    new Vector3(-6.75f, RoomHeight, 3.0f),
                    Quaternion.identity);

                PlacePrefabAtTransform(
                    lightPrefab, ceiling, "Light_01_Right",
                    new Vector3(-2.25f, RoomHeight, 6.0f),
                    Quaternion.identity);

                PlacePrefabAtTransform(
                    fanPrefab, ceiling, "Fan_01_Center",
                    new Vector3(-4.5f, RoomHeight, 4.5f),
                    Quaternion.identity);

                // 6) Dining / storage divider and cover positions.
                // The half-arc pieces form a broken, non-linear divider around
                // the storage edge; columns provide stealth cover landmarks.
                PlacePrefabAtTransform(
                    halfArcPrefab, props, "Partition_HalfArc_A",
                    new Vector3(-6.0f, 0.0f, 3.0f),
                    Quaternion.Euler(0f, 0f, 0f));

                PlacePrefabAtTransform(
                    halfArcPrefab, props, "Partition_HalfArc_B",
                    new Vector3(-6.0f, 0.0f, 6.0f),
                    Quaternion.Euler(0f, 180f, 0f));

                PlacePrefabAtTransform(
                    columnPrefab, props, "Cover_Column_A",
                    new Vector3(-7.5f, 0.0f, 3.0f),
                    Quaternion.identity);

                PlacePrefabAtTransform(
                    columnPrefab, props, "Cover_Column_B",
                    new Vector3(-4.5f, 0.0f, 3.0f),
                    Quaternion.identity);

                PlacePrefabAtTransform(
                    columnPrefab, props, "Cover_Column_C",
                    new Vector3(-7.5f, 0.0f, 6.0f),
                    Quaternion.identity);

                PlacePrefabAtTransform(
                    columnPrefab, props, "Cover_Column_D",
                    new Vector3(-4.5f, 0.0f, 6.0f),
                    Quaternion.identity);

                // Named, empty interaction/spawn anchors for later gameplay wiring.
                CreateAnchor(props, "Spawn_Battery_01", new Vector3(-2.4f, 0.15f, 2.4f));
                CreateAnchor(props, "Spawn_Battery_02", new Vector3(-2.4f, 0.15f, 6.6f));
                CreateAnchor(props, "Spawn_Note_01", new Vector3(-7.2f, 0.15f, 4.5f));
                CreateAnchor(props, "Spawn_Resources_01", new Vector3(-3.0f, 0.15f, 4.5f));

                EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
                Selection.activeGameObject = root;
                Undo.CollapseUndoOperations(undoGroup);

                Debug.Log(
                    "[ShadowsFromOutside] Room_03_MessHall built. " +
                    "Bounds: X[-9,0], Z[0,9], ceiling Y=3. " +
                    "Passages: Atrium (East), Quarters (North), Generator (South).",
                    root);
            }
            catch (Exception exception)
            {
                Undo.RevertAllDownToGroup(undoGroup);
                Debug.LogException(exception);
                EditorUtility.DisplayDialog(
                    "03_MessHall build failed",
                    "Сборка прервана. Подробности находятся в Console.\n\n" + exception.Message,
                    "OK");
            }
        }

        private enum WallSide { West, East, North, South }

        private static void BuildWallSegment(
            GameObject prefab,
            Transform parent,
            string objectName,
            Vector3 nominalEdgePosition,
            float yaw,
            WallSide side)
        {
            GameObject instance = InstantiatePrefab(prefab, parent, objectName);
            if (instance == null)
                throw new InvalidOperationException($"Не удалось создать {objectName}.");

            instance.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            Bounds bounds = GetCombinedRendererBounds(instance);
            Vector3 center = bounds.center;

            // Move the wall's outside face to the room boundary while keeping
            // its thickness on the room side. Bounds are measured after yaw.
            switch (side)
            {
                case WallSide.West:
                    center.x = MinX + bounds.extents.x;
                    center.z = nominalEdgePosition.z;
                    center.y = bounds.extents.y;
                    break;
                case WallSide.East:
                    center.x = MaxX - bounds.extents.x;
                    center.z = nominalEdgePosition.z;
                    center.y = bounds.extents.y;
                    break;
                case WallSide.North:
                    center.x = nominalEdgePosition.x;
                    center.z = MaxZ - bounds.extents.z;
                    center.y = bounds.extents.y;
                    break;
                case WallSide.South:
                    center.x = nominalEdgePosition.x;
                    center.z = MinZ + bounds.extents.z;
                    center.y = bounds.extents.y;
                    break;
            }

            instance.transform.position += center - bounds.center;
        }

        private static void BuildPassage(
            GameObject smallFloorPrefab,
            GameObject archPrefab,
            GameObject doorPrefab,
            Transform floorParent,
            Transform wallParent,
            Transform doorParent,
            string doorName,
            Vector3 thresholdCenter,
            Vector3 archCenter,
            float yaw,
            bool rotateThreshold)
        {
            Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);

            PlacePrefabByBoundsCenter(
                smallFloorPrefab,
                floorParent,
                doorName + "_Threshold_Floor_Small_01",
                thresholdCenter,
                rotateThreshold ? rotation : Quaternion.identity,
                alignBottomToYZero: true);

            GameObject arch = PlacePrefabByBoundsCenter(
                archPrefab,
                wallParent,
                doorName + "_Door_Arch_01",
                archCenter,
                rotation,
                alignBottomToYZero: false);

            // The door prefab is centered to the arch's measured aggregate
            // renderer bounds. No guessed scale is applied: prefab root scale
            // remains (1,1,1), preserving its authored child transforms.
            Bounds archBounds = GetCombinedRendererBounds(arch);
            GameObject door = InstantiatePrefab(doorPrefab, doorParent, doorName);
            if (door == null)
                throw new InvalidOperationException($"Не удалось создать {doorName}.");

            door.transform.rotation = rotation;
            Bounds doorBounds = GetCombinedRendererBounds(door);
            door.transform.position += archBounds.center - doorBounds.center;
        }

        private static GameObject PlacePrefabByBoundsCenter(
            GameObject prefab,
            Transform parent,
            string objectName,
            Vector3 targetBoundsCenter,
            Quaternion rotation,
            bool alignBottomToYZero)
        {
            GameObject instance = InstantiatePrefab(prefab, parent, objectName);
            if (instance == null)
                throw new InvalidOperationException($"Не удалось создать {objectName}.");

            instance.transform.rotation = rotation;
            Bounds bounds = GetCombinedRendererBounds(instance);

            Vector3 target = targetBoundsCenter;
            if (alignBottomToYZero)
                target.y = bounds.extents.y;

            instance.transform.position += target - bounds.center;
            return instance;
        }

        private static GameObject PlacePrefabAtTransform(
            GameObject prefab,
            Transform parent,
            string objectName,
            Vector3 position,
            Quaternion rotation)
        {
            GameObject instance = InstantiatePrefab(prefab, parent, objectName);
            if (instance == null)
                throw new InvalidOperationException($"Не удалось создать {objectName}.");

            instance.transform.SetPositionAndRotation(position, rotation);
            return instance;
        }

        private static GameObject InstantiatePrefab(
            GameObject prefab,
            Transform parent,
            string objectName)
        {
            if (prefab == null)
                throw new ArgumentNullException(nameof(prefab), $"Prefab для {objectName} равен null.");

            GameObject instance = PrefabUtility.InstantiatePrefab(
                prefab,
                parent) as GameObject;

            if (instance == null)
                return null;

            instance.name = objectName;
            Undo.RegisterCreatedObjectUndo(instance, "Create " + objectName);
            return instance;
        }

        private static Transform CreateGroup(Transform parent, string groupName)
        {
            GameObject group = new GameObject(groupName);
            Undo.RegisterCreatedObjectUndo(group, "Create group " + groupName);
            group.transform.SetParent(parent, false);
            group.transform.localPosition = Vector3.zero;
            group.transform.localRotation = Quaternion.identity;
            group.transform.localScale = Vector3.one;
            return group.transform;
        }

        private static void CreateAnchor(Transform parent, string anchorName, Vector3 position)
        {
            GameObject anchor = new GameObject(anchorName);
            Undo.RegisterCreatedObjectUndo(anchor, "Create " + anchorName);
            anchor.transform.SetParent(parent, false);
            anchor.transform.localPosition = position;
            anchor.transform.localRotation = Quaternion.identity;
        }

        private static Bounds GetCombinedRendererBounds(GameObject root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers == null || renderers.Length == 0)
                throw new InvalidOperationException(
                    $"У prefab '{root.name}' нет Renderer. Невозможно вычислить габариты для выравнивания.");

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);

            return bounds;
        }

        private static GameObject LoadPrefab(string path)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
                throw new InvalidOperationException(
                    $"Не найден prefab по пути: {path}");
            return prefab;
        }

        private static GameObject FindFutureDoorPrefab()
        {
            string[] guids = AssetDatabase.FindAssets("Future_Door_Final t:Prefab");
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab != null && prefab.name == "Future_Door_Final")
                    return prefab;
            }

            return null;
        }

        private static bool ValidateKitAssets()
        {
            string[] required =
            {
                FloorPrefabPath,
                SmallFloorPrefabPath,
                WallPrefabPath,
                ArchPrefabPath,
                RoofPrefabPath,
                LightPrefabPath,
                FanPrefabPath,
                HalfArcPrefabPath,
                ColumnPrefabPath
            };

            string[] missing = required
                .Where(path => AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
                .ToArray();

            if (missing.Length == 0)
                return true;

            EditorUtility.DisplayDialog(
                "03_MessHall: Modular Kit missing",
                "Не найдены обязательные prefab-файлы:\n\n" +
                string.Join("\n", missing) +
                "\n\nПроверьте, что 3D Free Modular Kit импортирован в Assets/3D Free Modular Kit/.",
                "OK");

            return false;
        }
    }
}
