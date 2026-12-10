// =====================================================================================================
//  BuildRoom_02_Atrium.cs        «Shadows from Outside»  ·  Unity 6.6 (URP)
//  Положить в:  Assets/Editor/BuildRoom_02_Atrium.cs
//  Меню:        Tools > ShadowsFromOutside > Build 02_Atrium
//
//  Собирает отсек №2 «Атриум (Главный хаб)» из «3D Free Modular Kit» и «Future Pad Door».
//  Габариты зала: 12 × 15 м (сетка 4 × 5 плиток Floor_01: X ∈ [-6 .. +6], Z ∈ [0 .. 15]), высота 6.0 м.
//
//  Все 6 входов и связей (по схеме станции):
//      -Z (юг, Z=0)      Шлюз (Старт)          широкий портал 6 м (X[-3..+3], две Future_Door_Final)
//      +Z (север, Z=15)   Мостик                проход 3 м в X[0..3]  -> Door_To_Bridge_Locked
//      -X (запад, X=-6)   Каюты                 проход 3 м в Z[9..12] -> Door_To_Cabins
//      -X (запад, X=-6)   Столовая              проход 3 м в Z[3..6]  -> Door_To_MessHall
//      +X (восток, X=+6)  Лаборатория (Угроза)  проход 3 м в Z[9..12] -> Door_To_Lab
//      +X (восток, X=+6)  Хранилище (Угроза)    проход 3 м в Z[3..6]  -> Door_To_Storage_Locked
// =====================================================================================================
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShadowsFromOutside.EditorTools
{
    public static class BuildRoom_02_Atrium
    {
        // ------------------------------------------------------------------------------------------------
        //  ПУТИ И НАСТРОЙКИ
        // ------------------------------------------------------------------------------------------------
        const string KitPrefabDir = "Assets/Barking_Dog/3D Free Modular Kit/Prefabs/";
        const string FutureDoorPath = "Assets/Future Pad Door - FREE/Assets/Prefabs/Future_Door_Final.prefab";
        const string RootName = "Room_02_Atrium";

        const float RoomScale = 1.0f;
        const float WallH     = 3.0f;
        const float CeilingY  = 6.0f;
        const float DoorW     = 3.0f;
        const float DoorH     = 3.0f;

        // В Unity 6.6 Roof_01 и элементы колонн при инстанцировании имеют инвертированную ориентацию по X
        const bool FlipCeiling = true;
        const bool FlipPillars = true;

        // Сетка 4 × 5 плиток (шаг 3 м): плитка (tx, 0, tz) занимает X[tx-3 .. tx], Z[tz .. tz+3]
        static readonly int[] ColsX = { -3, 0, 3, 6 };
        static readonly int[] RowsZ = { 0, 3, 6, 9, 12 };

        enum Edge { West, North, East, South }

        static readonly Dictionary<string, GameObject> PrefabCache = new Dictionary<string, GameObject>();
        static int _placed;
        static int _failed;

        // ------------------------------------------------------------------------------------------------
        //  ТОЧКА ВХОДА
        // ------------------------------------------------------------------------------------------------
        [MenuItem("Tools/ShadowsFromOutside/Build 02_Atrium")]
        public static void Build()
        {
            PrefabCache.Clear();
            _placed = 0;
            _failed = 0;

            string[] requiredKit = { "Floor_01", "Floor_Small_01", "Wall_Simple_01", "Roof_01", "Light_01", "Fan_01" };
            var missing = new List<string>();

            foreach (var name in requiredKit)
            {
                var prefab = FindPrefab(KitPrefabDir + name + ".prefab", name);
                if (prefab == null) missing.Add(KitPrefabDir + name + ".prefab");
                else PrefabCache[name] = prefab;
            }

            var futureDoor = FindPrefab(FutureDoorPath, "Future_Door_Final");
            if (futureDoor == null) missing.Add(FutureDoorPath);
            else PrefabCache["FutureDoor"] = futureDoor;

            // Опциональные декоративные префабы для колонн-пилонов
            TryCacheOptional("Wall_Arc_90_01");
            TryCacheOptional("Wall_HalfArc_90_02");
            TryCacheOptional("Wall_Arc_90_02");
            TryCacheOptional("Column_01_Top");
            TryCacheOptional("Column_01");

            if (missing.Count > 0)
            {
                Debug.LogError("[02_Atrium] Не найдены обязательные префабы, сборка отменена:" + string.Join("", missing));
                return;
            }

            var scene = EditorSceneManager.GetActiveScene();
            GameObject existing = null;
            foreach (var go in scene.GetRootGameObjects())
                if (go.name == RootName) { existing = go; break; }

            if (existing != null)
            {
                bool replace = EditorUtility.DisplayDialog("02_Atrium",
                    "В сцене уже есть '" + RootName + "'. Заменить её новой сборкой?", "Заменить", "Отмена");
                if (!replace) return;
            }

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Build 02_Atrium");
            int undoGroup = Undo.GetCurrentGroup();
            if (existing != null) Undo.DestroyObjectImmediate(existing);

            // Иерархия отсека
            var root        = NewGroup(RootName, null);
            root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

            var gFloor      = NewGroup("Floor", root.transform);
            var gWallsLower = NewGroup("Walls_Lower", root.transform);
            var gWallsUpper = NewGroup("Walls_Upper", root.transform);
            var gCeiling    = NewGroup("Ceiling", root.transform);
            var gDoors      = NewGroup("Doors", root.transform);
            var gProps      = NewGroup("Pillars_And_Props", root.transform);

            // Сборка конструктива
            BuildFloor(gFloor.transform);
            BuildPerimeterWalls(gWallsLower.transform, gWallsUpper.transform);
            BuildAllDoors(gDoors.transform, gFloor.transform);
            BuildCeiling(gCeiling.transform);
            BuildPillarsAndProps(gProps.transform);

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = root;

            if (_failed > 0)
                Debug.LogError("[02_Atrium] Сборка завершена с ошибками. Не создано объектов: " + _failed);
            else
                Debug.Log("[02_Atrium] Готово. Отсек 02_Atrium (12×15×6 м, 6 выходов Future Pad Door) собран. Объектов: " + _placed);
        }

        // ------------------------------------------------------------------------------------------------
        //  1. ПОЛ (12 × 15 м: 4 × 5 плиток Floor_01)
        // ------------------------------------------------------------------------------------------------
        static void BuildFloor(Transform parent)
        {
            foreach (int tx in ColsX)
                foreach (int tz in RowsZ)
                    Spawn("Floor_01", parent, $"Floor_01_({tx},{tz})", new Vector3(tx, 0f, tz), Quaternion.identity, Vector3.one);
        }

        // ------------------------------------------------------------------------------------------------
        //  2. ПЕРИМЕТР СТЕН (Нижний ярус Y = 0..3 м + сплошной верхний ярус Y = 3..6 м)
        // ------------------------------------------------------------------------------------------------
        static void BuildPerimeterWalls(Transform wallsLower, Transform wallsUpper)
        {
            // --- ЮЖНАЯ СТЕНА (-Z, граница Z = 0):
            //     X[-3..+3] — широкий портал 6 м из Шлюза (без нижних стен);
            //     X[-6..-3] (tx=-3) и X[3..6] (tx=6) — глухие стены в 2 яруса;
            //     Над порталом (Y = 3.0) — верхний ярус стен по всей ширине.
            foreach (int tx in ColsX)
            {
                bool isPortal = (tx == 0 || tx == 3);
                if (!isPortal)
                    PlaceWallOnEdge(wallsLower, tx, 0, Edge.South, $"Wall_S_Low_({tx},0)", 0f);

                PlaceWallOnEdge(wallsUpper, tx, 0, Edge.South, $"Wall_S_Up_({tx},0)", WallH);
            }

            // --- СЕВЕРНАЯ СТЕНА (+Z, граница Z = 15, tz = 12):
            //     X[0..3] (tx=3) — запертый проход на Мостик (Door_To_Bridge_Locked);
            //     Остальные пролёты — глухие в 2 яруса; сверху над дверью — верхний ярус.
            foreach (int tx in ColsX)
            {
                bool isBridgeDoor = (tx == 3);
                if (!isBridgeDoor)
                    PlaceWallOnEdge(wallsLower, tx, 12, Edge.North, $"Wall_N_Low_({tx},12)", 0f);

                PlaceWallOnEdge(wallsUpper, tx, 12, Edge.North, $"Wall_N_Up_({tx},12)", WallH);
            }

            // --- ЗАПАДНАЯ СТЕНА (-X, граница X = -6, tx = -3):
            //     Z[3..6] (tz=3) — проход в Столовую;
            //     Z[9..12] (tz=9) — проход в Каюты;
            //     Z[0..3], Z[6..9], Z[12..15] — глухие в 2 яруса; сверху сплошной второй ярус.
            foreach (int tz in RowsZ)
            {
                bool isDoor = (tz == 3 || tz == 9);
                if (!isDoor)
                    PlaceWallOnEdge(wallsLower, -3, tz, Edge.West, $"Wall_W_Low_(-3,{tz})", 0f);

                PlaceWallOnEdge(wallsUpper, -3, tz, Edge.West, $"Wall_W_Up_(-3,{tz})", WallH);
            }

            // --- ВОСТОЧНАЯ СТЕНА (+X, граница X = +6, tx = 6):
            //     Z[3..6] (tz=3) — запертый проход в Хранилище;
            //     Z[9..12] (tz=9) — открытый проход в Лабораторию;
            //     Z[0..3], Z[6..9], Z[12..15] — глухие в 2 яруса; сверху сплошной второй ярус.
            foreach (int tz in RowsZ)
            {
                bool isDoor = (tz == 3 || tz == 9);
                if (!isDoor)
                    PlaceWallOnEdge(wallsLower, 6, tz, Edge.East, $"Wall_E_Low_(6,{tz})", 0f);

                PlaceWallOnEdge(wallsUpper, 6, tz, Edge.East, $"Wall_E_Up_(6,{tz})", WallH);
            }
        }

        static GameObject PlaceWallOnEdge(Transform parent, int tx, int tz, Edge edge, string label, float y)
        {
            Vector3 pos;
            float yaw;
            switch (edge)
            {
                case Edge.West:  pos = new Vector3(tx - 3, y, tz);     yaw = 0f;   break;
                case Edge.North: pos = new Vector3(tx - 3, y, tz + 3); yaw = 90f;  break;
                case Edge.East:  pos = new Vector3(tx,     y, tz + 3); yaw = 180f; break;
                default:         pos = new Vector3(tx,     y, tz);     yaw = 270f; break;
            }
            return Spawn("Wall_Simple_01", parent, label, pos, Quaternion.Euler(0f, yaw, 0f), Vector3.one);
        }

        // ------------------------------------------------------------------------------------------------
        //  3. ВСЕ 6 ПРОХОДОВ С FUTURE PAD DOOR + ПОРОГИ Floor_Small_01
        // ------------------------------------------------------------------------------------------------
        static void BuildAllDoors(Transform doors, Transform floors)
        {
            // 1) ЮГ (-Z, Z = 0): Широкий двойной портал 6 м из Шлюза (X[-3..0] и X[0..3])
            //    Без порогов наружу, чтобы стыковаться вплотную к северному краю Room_01_Airlock (Z = 0)
            PlaceFutureDoorFitted(doors, "Portal_From_Airlock_W", new Vector3(-1.5f, 0f, 0f), yaw: 180f, DoorW, DoorH);
            PlaceFutureDoorFitted(doors, "Portal_From_Airlock_E", new Vector3( 1.5f, 0f, 0f), yaw: 180f, DoorW, DoorH);

            // 2) СЕВЕР (+Z, Z = 15): Выход на Мостик в X[0..3] (запертая дверь)
            Spawn("Floor_Small_01", floors, "Threshold_To_Bridge", new Vector3(3f, 0f, 15f), Quaternion.identity, Vector3.one);
            PlaceFutureDoorFitted(doors, "Door_To_Bridge_Locked", new Vector3(1.5f, 0f, 15f), yaw: 0f, DoorW, DoorH);

            // 3) ЗАПАД (-X, X = -6):
            //    Ближе к северу Z[9..12] -> Каюты (открытый проход)
            Spawn("Floor_Small_01", floors, "Threshold_To_Cabins", new Vector3(-7f, 0f, 9f), Quaternion.Euler(0f, 90f, 0f), Vector3.one);
            PlaceFutureDoorFitted(doors, "Door_To_Cabins", new Vector3(-6f, 0f, 10.5f), yaw: -90f, DoorW, DoorH);

            //    Ближе к югу Z[3..6] -> Столовая (открытый проход)
            Spawn("Floor_Small_01", floors, "Threshold_To_MessHall", new Vector3(-7f, 0f, 3f), Quaternion.Euler(0f, 90f, 0f), Vector3.one);
            PlaceFutureDoorFitted(doors, "Door_To_MessHall", new Vector3(-6f, 0f, 4.5f), yaw: -90f, DoorW, DoorH);

            // 4) ВОСТОК (+X, X = +6):
            //    Ближе к северу Z[9..12] -> Лаборатория (открытый проход)
            Spawn("Floor_Small_01", floors, "Threshold_To_Lab", new Vector3(6f, 0f, 9f), Quaternion.Euler(0f, 90f, 0f), Vector3.one);
            PlaceFutureDoorFitted(doors, "Door_To_Lab", new Vector3(6f, 0f, 10.5f), yaw: 90f, DoorW, DoorH);

            //    Ближе к югу Z[3..6] -> Хранилище (запертый проход)
            Spawn("Floor_Small_01", floors, "Threshold_To_Storage", new Vector3(6f, 0f, 3f), Quaternion.Euler(0f, 90f, 0f), Vector3.one);
            PlaceFutureDoorFitted(doors, "Door_To_Storage_Locked", new Vector3(6f, 0f, 4.5f), yaw: 90f, DoorW, DoorH);
        }

        static void PlaceFutureDoorFitted(Transform parent, string label, Vector3 bottomCenterPos, float yaw, float targetWidth, float targetHeight)
        {
            var go = Spawn("FutureDoor", parent, label, bottomCenterPos, Quaternion.Euler(0f, yaw, 0f), Vector3.one);
            if (go == null) return;

            Bounds b = CalcWorldBounds(go);
            if (b.size == Vector3.zero) return;

            // Ширина двери в зависимости от ориентации вдоль X или Z
            bool alongZ = Mathf.Abs(Mathf.Round(yaw)) == 90 || Mathf.Abs(Mathf.Round(yaw)) == 270;
            float curWidth  = alongZ ? b.size.z : b.size.x;
            float curHeight = b.size.y;

            if (curWidth > 0.01f && curHeight > 0.01f)
            {
                Vector3 s = go.transform.localScale;
                s.x *= (targetWidth / curWidth);
                s.y *= (targetHeight / curHeight);
                go.transform.localScale = s;
            }

            // Компенсация смещения пивота FBX: ставим центр основания двери ровно в bottomCenterPos
            b = CalcWorldBounds(go);
            Vector3 actualBottomCenter = new Vector3(b.center.x, b.min.y, b.center.z);
            go.transform.position += (bottomCenterPos * RoomScale - actualBottomCenter);
        }

        // ------------------------------------------------------------------------------------------------
        //  4. ПОТОЛОК (Y = 6.0 м, с учётом переворота Roof_01 в Unity 6.6)
        // ------------------------------------------------------------------------------------------------
        static void BuildCeiling(Transform parent)
        {
            foreach (int tx in ColsX)
            {
                foreach (int tz in RowsZ)
                {
                    if (FlipCeiling)
                    {
                        // Разворот на 180° по X: локальный Z[-3..0] переходит в Z[0..+3], а лицевая плоскость смотрит вниз
                        var roof = Spawn("Roof_01", parent, $"Roof_01_({tx},{tz})",
                            new Vector3(tx, CeilingY, tz),
                            Quaternion.Euler(180f, 0f, 0f),
                            Vector3.one);

                        // Выравниваем нижнюю плоскость потолка строго на Y = CeilingY (6.0 м)
                        if (roof != null)
                        {
                            Bounds b = CalcWorldBounds(roof);
                            if (b.size != Vector3.zero)
                                roof.transform.position += new Vector3(0f, CeilingY * RoomScale - b.min.y, 0f);
                        }
                    }
                    else
                    {
                        Spawn("Roof_01", parent, $"Roof_01_({tx},{tz})",
                            new Vector3(tx, CeilingY, tz + 3f),
                            Quaternion.identity,
                            Vector3.one);
                    }
                }
            }
        }

        // ------------------------------------------------------------------------------------------------
        //  5. КОЛОННЫ-ПИЛОНЫ (УКРЫТИЯ ДЛЯ СТЕЛСА) + СВЕТ И ВЕНТИЛЯЦИЯ НА ПОТОЛКЕ
        // ------------------------------------------------------------------------------------------------
        static void BuildPillarsAndProps(Transform parent)
        {
            // 4 массивные колонны по углам центральной зоны (X = ±3, Z = 6 и Z = 9)
            Vector2[] pillarCoords =
            {
                new Vector2(-3f, 6f),
                new Vector2( 3f, 6f),
                new Vector2(-3f, 9f),
                new Vector2( 3f, 9f)
            };

            for (int i = 0; i < pillarCoords.Length; i++)
            {
                BuildStealthPillar(parent, $"Pillar_Cover_0{i + 1}", pillarCoords[i].x, pillarCoords[i].y);
            }

            // 4 светильника Light_01 над углами центральной зоны (Y = 6.0)
            Vector3[] lightPositions =
            {
                new Vector3(-3f, CeilingY, 4.5f),
                new Vector3( 3f, CeilingY, 4.5f),
                new Vector3(-3f, CeilingY, 10.5f),
                new Vector3( 3f, CeilingY, 10.5f)
            };

            for (int i = 0; i < lightPositions.Length; i++)
            {
                var light = Spawn("Light_01", parent, $"Light_01_0{i + 1}", lightPositions[i], Quaternion.identity, Vector3.one);
                SnapTopToCeiling(light);
            }

            // 2 вентилятора Fan_01 по центральной оси X = 0 (Y = 6.0)
            Vector3[] fanPositions =
            {
                new Vector3(0f, CeilingY, 4.5f),
                new Vector3(0f, CeilingY, 10.5f)
            };

            for (int i = 0; i < fanPositions.Length; i++)
            {
                var fan = Spawn("Fan_01", parent, $"Fan_01_0{i + 1}", fanPositions[i], Quaternion.identity, Vector3.one);
                SnapTopToCeiling(fan);
            }
        }

        static void BuildStealthPillar(Transform parent, string name, float cx, float cz)
        {
            var pillarRoot = NewGroup(name, parent);
            pillarRoot.transform.localPosition = new Vector3(cx, 0f, cz) * RoomScale;

            // Выбираем доступный модульный элемент колонны/арки из кита
            string shaftPrefab = HasPrefab("Wall_Arc_90_01") ? "Wall_Arc_90_01"
                               : HasPrefab("Wall_HalfArc_90_02") ? "Wall_HalfArc_90_02"
                               : HasPrefab("Wall_Arc_90_02") ? "Wall_Arc_90_02"
                               : "Wall_Simple_01";

            // Если используется плоская стена как фолбэк — собираем квадратный пилон 1.0 × 1.0 м на всю высоту 6 м
            if (shaftPrefab == "Wall_Simple_01")
            {
                var col = Spawn("Wall_Simple_01", pillarRoot.transform, "Pillar_Core",
                    new Vector3(cx, 0f, cz), Quaternion.identity, new Vector3(4f, 2f, 1f / 3f));
                CenterPartOnXZAndFloor(col, cx, cz, 0f);
                return;
            }

            // Собираем составной пилон из 4 сегментов по кругу (нижний и верхний ярусы) с учётом FlipPillars
            float[] yaws = { 0f, 90f, 180f, 270f };
            float flipX = FlipPillars ? 180f : 0f;

            for (int tier = 0; tier < 2; tier++)
            {
                float tierY = tier * WallH;
                for (int k = 0; k < 4; k++)
                {
                    var seg = Spawn(shaftPrefab, pillarRoot.transform, $"Seg_T{tier + 1}_{k}",
                        new Vector3(cx, tierY, cz),
                        Quaternion.Euler(flipX, yaws[k], 0f),
                        Vector3.one);

                    if (seg != null && FlipPillars)
                    {
                        Bounds b = CalcWorldBounds(seg);
                        if (b.size != Vector3.zero)
                            seg.transform.position += new Vector3(0f, tierY * RoomScale - b.min.y, 0f);
                    }
                }
            }

            // Капитель колонны сверху (Column_01_Top) у потолка Y = 6.0 м
            if (HasPrefab("Column_01_Top"))
            {
                var cap = Spawn("Column_01_Top", pillarRoot.transform, "Column_Cap_Top",
                    new Vector3(cx, CeilingY, cz),
                    Quaternion.Euler(flipX, 0f, 0f),
                    Vector3.one);

                if (cap != null)
                {
                    Bounds b = CalcWorldBounds(cap);
                    if (b.size != Vector3.zero)
                    {
                        Vector3 targetTopCenter = new Vector3(cx * RoomScale, CeilingY * RoomScale, cz * RoomScale);
                        Vector3 curTopCenter    = new Vector3(b.center.x, b.max.y, b.center.z);
                        cap.transform.position += (targetTopCenter - curTopCenter);
                    }
                }
            }
        }

        static void CenterPartOnXZAndFloor(GameObject go, float cx, float cz, float floorY)
        {
            if (go == null) return;
            Bounds b = CalcWorldBounds(go);
            if (b.size == Vector3.zero) return;

            Vector3 target = new Vector3(cx * RoomScale, floorY * RoomScale, cz * RoomScale);
            Vector3 actual = new Vector3(b.center.x, b.min.y, b.center.z);
            go.transform.position += (target - actual);
        }

        static void SnapTopToCeiling(GameObject go)
        {
            if (go == null) return;
            Bounds b = CalcWorldBounds(go);
            if (b.size == Vector3.zero) return;

            float deltaY = (CeilingY * RoomScale) - b.max.y;
            go.transform.position += new Vector3(0f, deltaY, 0f);
        }

        // ------------------------------------------------------------------------------------------------
        //  УТИЛИТЫ ЗАГРУЗКИ И РАЗМЕЩЕНИЯ
        // ------------------------------------------------------------------------------------------------
        static GameObject FindPrefab(string exactPath, string assetName)
        {
            var direct = AssetDatabase.LoadAssetAtPath<GameObject>(exactPath);
            if (direct != null) return direct;

            string[] guids = AssetDatabase.FindAssets(assetName + " t:Prefab");
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileNameWithoutExtension(path) == assetName)
                {
                    var found = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (found != null) return found;
                }
            }
            return null;
        }

        static void TryCacheOptional(string assetName)
        {
            var p = FindPrefab(KitPrefabDir + assetName + ".prefab", assetName);
            if (p != null) PrefabCache[assetName] = p;
        }

        static bool HasPrefab(string key) => PrefabCache.ContainsKey(key) && PrefabCache[key] != null;

        static GameObject Spawn(string key, Transform parent, string label, Vector3 pos, Quaternion rot, Vector3 scale)
        {
            if (!HasPrefab(key))
            {
                Debug.LogError("[02_Atrium] Префаб не загружен: " + key);
                _failed++;
                return null;
            }

            var go = (GameObject)PrefabUtility.InstantiatePrefab(PrefabCache[key], parent);
            if (go == null)
            {
                Debug.LogError("[02_Atrium] InstantiatePrefab вернул null: " + key);
                _failed++;
                return null;
            }

            Undo.RegisterCreatedObjectUndo(go, "Build 02_Atrium");
            go.name = label;
            go.transform.SetPositionAndRotation(pos * RoomScale, rot);
            go.transform.localScale = scale * RoomScale;
            _placed++;
            return go;
        }

        static GameObject NewGroup(string name, Transform parent)
        {
            var go = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(go, "Build 02_Atrium");
            if (parent != null) go.transform.SetParent(parent, false);
            return go;
        }

        static Bounds CalcWorldBounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            Bounds b = new Bounds(go.transform.position, Vector3.zero);
            bool hasAny = false;
            foreach (var r in renderers)
            {
                if (!hasAny) { b = r.bounds; hasAny = true; }
                else b.Encapsulate(r.bounds);
            }
            return b;
        }
    }
}
