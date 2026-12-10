// =====================================================================================================
//  BuildRoom_01_Airlock.cs        «Shadows from Outside»  ·  Unity 6.6 (URP)
//  Положить в:  Assets/Editor/BuildRoom_01_Airlock.cs
//  Меню:        Tools > ShadowsFromOutside > Build 01_Airlock
//
//  Собирает отсек №1 «Шлюз» (старт / безопасная зона) из префабов «3D Free Modular Kit».
//  Префабы берутся из  Assets/3D Free Modular Kit/Prefabs/
//
//  Габариты в родных единицах кита (1 ед. = 1 м, сетка 3 м):
//      комната 6 × 9 м:  X ∈ [-3 .. 3],  Z ∈ [-3 .. 6],  центр ≈ (0, 0, 1.5)
//      вместе с порогами и переборками: X ∈ [-4 .. 4], Y ∈ [0 .. 3.75], Z ∈ [-3.25 .. 7]
//
//  Выходы (строго по схеме станции):
//      +Z (север)  Атриум       двойной портал 6 м (две Door_Arch_01 навстречу + две створки Door_Left_01)
//      -X (запад)  Генераторная одинарный проход 3 м в пролёте Z[0..3]
//      +X (восток) Ангар        одинарный проход 3 м в пролёте Z[0..3]
//      -Z (юг)     глухая стыковочная переборка (место стыковки корабля игрока)
// =====================================================================================================
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShadowsFromOutside.EditorTools
{
    public static class BuildRoom_01_Airlock
    {
        // 1. Укажите актуальный путь к префабам 3D Free Modular Kit
        const string KitPrefabDir = "Assets/Barking_Dog/3D Free Modular Kit/Prefabs/";
        // 2. Укажите актуальный путь к распакованной двери из архива
        const string FutureDoorPath = "Assets/Future Pad Door - FREE/Assets/Prefabs/Future_Door_Final.prefab";

        const string RootName = "Room_01_Airlock";
        const float RoomScale = 1.0f;

        const float WallH = 3.0f;
        const float CeilingY = 3.75f;
        const float LightY = 3.70f;
        const float FanY = 3.72f;

        static readonly Dictionary<string, GameObject> PrefabCache = new Dictionary<string, GameObject>();

        // Сетка комнаты 2x3 плитки (6x9 м): X в [-3..3], Z в [-3..6]
        static readonly int[] ColsX = { 0, 3 };
        static readonly int[] RowsZ = { -3, 0, 3 };

        [MenuItem("Tools/ShadowsFromOutside/Build 01_Airlock")]
        public static void Build()
        {
            PrefabCache.Clear();
            string[] required = { "Floor_01", "Wall_Simple_01", "Roof_01", "Light_01", "Fan_01" };

            foreach (var name in required)
            {
                var p = AssetDatabase.LoadAssetAtPath<GameObject>(KitPrefabDir + name + ".prefab");
                if (p == null)
                {
                    Debug.LogError("[01_Airlock] Не найден префаб: " + KitPrefabDir + name + ".prefab");
                    return;
                }
                PrefabCache[name] = p;
            }

            var futureDoor = AssetDatabase.LoadAssetAtPath<GameObject>(FutureDoorPath);
            if (futureDoor == null)
            {
                Debug.LogError("[01_Airlock] Не найден префаб двери: " + FutureDoorPath);
                return;
            }
            PrefabCache["FutureDoor"] = futureDoor;

            var scene = EditorSceneManager.GetActiveScene();
            var existing = GameObject.Find(RootName);
            if (existing != null) Undo.DestroyObjectImmediate(existing);

            var root = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(root, "Build 01_Airlock");

            var gFloor = CreateGroup("Floor", root.transform);
            var gWalls = CreateGroup("Walls", root.transform);
            var gCeil  = CreateGroup("Ceiling", root.transform);
            var gDoors = CreateGroup("Doors", root.transform);
            var gProps = CreateGroup("Ceiling_Props", root.transform);

            BuildFloor(gFloor.transform);
            BuildWalls(gWalls.transform);
            BuildCeiling(gCeil.transform, gWalls.transform);
            BuildNorthDoorOnly(gDoors.transform);
            BuildProps(gProps.transform);

            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = root;
            Debug.Log("[01_Airlock] Комната собрана: глухие стены W/E/S и выход Future_Door_Final только на севере (N).");
        }

        static void BuildFloor(Transform parent)
        {
            foreach (int tx in ColsX)
                foreach (int tz in RowsZ)
                    Spawn("Floor_01", parent, $"Floor_({tx},{tz})", new Vector3(tx, 0f, tz), Quaternion.identity, Vector3.one);
        }

        static void BuildWalls(Transform parent)
        {
            // Запад (X = -3): все 3 пролёта глухие
            foreach (int tz in RowsZ)
                Spawn("Wall_Simple_01", parent, $"Wall_W_{tz}", new Vector3(-3f, 0f, tz), Quaternion.Euler(0f, 0f, 0f), Vector3.one);

            // Восток (X = +3): все 3 пролёта глухие
            foreach (int tz in RowsZ)
                Spawn("Wall_Simple_01", parent, $"Wall_E_{tz}", new Vector3(3f, 0f, tz + 3f), Quaternion.Euler(0f, 180f, 0f), Vector3.one);

            // Юг (Z = -3): оба пролёта глухие
            foreach (int tx in ColsX)
                Spawn("Wall_Simple_01", parent, $"Wall_S_{tx}", new Vector3(tx, 0f, -3f), Quaternion.Euler(0f, 270f, 0f), Vector3.one);

            // Север (Z = +6): открыт под двери
        }

        static void BuildCeiling(Transform parent, Transform walls)
        {
            // Разворот на 180° по X делает потолок видимым снизу
            foreach (int tx in ColsX)
                foreach (int tz in RowsZ)
                {
                    Spawn("Roof_01", parent, $"Roof_({tx},{tz})",
                        new Vector3(tx, CeilingY, tz),
                        Quaternion.Euler(180f, 0f, 0f),
                        Vector3.one);
                }

            // Закрываем зазор 0.75 м между стенами (Y=3.0) и потолком (Y=3.75) по всему периметру
            Vector3 gapScale = new Vector3(1f, (CeilingY - WallH) / WallH, 1f);
            foreach (int tz in RowsZ)
            {
                Spawn("Wall_Simple_01", walls, $"TopGap_W_{tz}", new Vector3(-3f, WallH, tz), Quaternion.Euler(0f, 0f, 0f), gapScale);
                Spawn("Wall_Simple_01", walls, $"TopGap_E_{tz}", new Vector3(3f, WallH, tz + 3f), Quaternion.Euler(0f, 180f, 0f), gapScale);
            }
            foreach (int tx in ColsX)
            {
                Spawn("Wall_Simple_01", walls, $"TopGap_S_{tx}", new Vector3(tx, WallH, -3f), Quaternion.Euler(0f, 270f, 0f), gapScale);
                Spawn("Wall_Simple_01", walls, $"TopGap_N_{tx}", new Vector3(tx - 3f, WallH, 6f), Quaternion.Euler(0f, 90f, 0f), gapScale);
            }
        }

        static void BuildNorthDoorOnly(Transform parent)
        {
            // Две двери Future_Door_Final на севере (Z = 6): западная половина X[-3..0] и восточная X[0..3]
            // Каждая масштабируется ровно под проём 3.0 x 3.0 м без искажения пропорций
            PlaceFittedDoor(parent, "Door_North_West", new Vector3(-1.5f, 0f, 6f), yaw: 0f, targetWidth: 3.0f, targetHeight: 3.0f);
            PlaceFittedDoor(parent, "Door_North_East", new Vector3( 1.5f, 0f, 6f), yaw: 0f, targetWidth: 3.0f, targetHeight: 3.0f);
        }

        static void PlaceFittedDoor(Transform parent, string name, Vector3 centerBottomPos, float yaw, float targetWidth, float targetHeight)
        {
            var go = Spawn("FutureDoor", parent, name, centerBottomPos, Quaternion.Euler(0f, yaw, 0f), Vector3.one);
            if (go == null) return;

            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;

            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);

            // Если модель в FBX изначально развёрнута боком (глубина больше ширины), разворачиваем её на 90°
            if (b.size.z > b.size.x * 1.5f)
            {
                go.transform.Rotate(0f, 90f, 0f, Space.World);
                b = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            }

            if (b.size.x > 0.01f && b.size.y > 0.01f)
            {
                Vector3 s = go.transform.localScale;
                s.x *= (targetWidth / b.size.x);
                s.y *= (targetHeight / b.size.y);
                go.transform.localScale = s;
            }

            // Выравниваем центр низа двери строго в точку centerBottomPos (убирает смещение пивота FBX)
            b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);

            Vector3 bottomCenter = new Vector3(b.center.x, b.min.y, b.center.z);
            go.transform.position += (centerBottomPos - bottomCenter);
        }

        static void BuildProps(Transform parent)
        {
            Spawn("Light_01", parent, "Light_South", new Vector3(0f, LightY, -1.5f), Quaternion.identity, Vector3.one);
            Spawn("Light_01", parent, "Light_North", new Vector3(0f, LightY, 4.5f),  Quaternion.identity, Vector3.one);
            Spawn("Fan_01",   parent, "Fan_Center",  new Vector3(0f, FanY, 1.5f),    Quaternion.identity, Vector3.one);
        }

        static GameObject Spawn(string key, Transform parent, string name, Vector3 pos, Quaternion rot, Vector3 scale)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(PrefabCache[key], parent);
            Undo.RegisterCreatedObjectUndo(go, "Build 01_Airlock");
            go.name = name;
            go.transform.SetPositionAndRotation(pos * RoomScale, rot);
            go.transform.localScale = scale * RoomScale;
            return go;
        }

        static GameObject CreateGroup(string name, Transform parent)
        {
            var go = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(go, "Build 01_Airlock");
            go.transform.SetParent(parent, false);
            return go;
        }
    }
}
