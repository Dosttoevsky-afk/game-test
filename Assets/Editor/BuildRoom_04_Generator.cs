// =====================================================================================================
//  BuildRoom_04_Generator.cs      «Shadows from Outside»  ·  Unity 6.6 (URP)
//  Положить в:  Assets/Editor/BuildRoom_04_Generator.cs
//  Меню:        Tools > ShadowsFromOutside > Build 04_Generator
//
//  Отсек №4 «Генераторная» (цель: восстановить питание), вентиляция B2.
//  Модули: «3D Free Modular Kit» + дверь Future_Door_Final («Future Pad Door - FREE»).
//
//  ЛОКАЛЬНАЯ СЕТКА КОМНАТЫ (как в ТЗ): 3×3 плитки Floor_01, X ∈ [-9 .. 0], Z ∈ [0 .. 9], высота стен 3.0 м.
//  МИРОВОЕ ПОЛОЖЕНИЕ = локальные координаты + (OriginX, 0, OriginZ).
//  По умолчанию (-4, -3): тогда восточный проход Z[3..6] попадает ровно на западный проход готового Шлюза
//  (его порог/арка стоят в мире на X[-4..-3], Z[0..3]). Для автономной сборки в начале координат: OriginX = OriginZ = 0.
//  Корневой объект Room_04_Generator стоит в (0,0,0).
//
//  ПРОХОДЫ (только те, что есть на схеме):
//     +X  Шлюз       Door_To_Airlock    локально Z[3..6]
//     +Z  Столовая   Door_To_MessHall   локально X[-6..-3]
//     -Z  вент. шахта B2 (в Ангар)      локально X[-3..0]: ниша из двух Wall_HalfArc_90_02 + маркер Vent_B2_Entrance
//
//  5 ПРАВИЛ ЗАЩИТЫ:
//   1. Нет Mesh.CombineMeshes и правок .fbx — каждый модуль отдельный PrefabUtility.InstantiatePrefab().
//   2. Нет отрицательного масштаба. Стены, крыша, пол — scale (1,1,1)·RoomScale, поворот только Euler(0, yaw, 0).
//      Исключения (всё равно строго положительные): дверь Future_Door_Final (подгонка в проём) и торцевая заглушка
//      одинарного прохода (UseEndCaps).
//   3. Пол/стены/крыша — формулы пивотов из ТЗ. Крыша только Roof_01: pos = (tx, ceilingY, tz+3), yaw = 0.
//   4. У двери удаляются Missing Script (GameObjectUtility.RemoveMonoBehavioursWithMissingScript),
//      подгонка в проём Door_Arch_01 только положительным масштабом.
//   5. В конце проверяются коллайдеры пола/стен/крыши; если нет — вешается BoxCollider.
// =====================================================================================================
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShadowsFromOutside.EditorTools
{
    public static class BuildRoom_04_Generator
    {
        // ------------------------------------------------------------------------------------------------
        //  НАСТРОЙКИ
        // ------------------------------------------------------------------------------------------------
        const string KitPrefabDir = "Assets/Barking_Dog/3D Free Modular Kit/Prefabs/";
        const string DoorPrefabName = "Future_Door_Final";
        const string RootName = "Room_04_Generator";
        const string AirlockRootName = "Room_01_Airlock";
        const string UndoName = "Build 04_Generator";

        /// Сдвиг локальной сетки комнаты в мир (родные единицы). См. шапку файла.
        const float OriginX = -4f;
        const float OriginZ = -3f;

        /// Единый масштаб отсека (1 = родной размер кита, сетка 3 м). Должен совпадать с остальными комнатами.
        const float RoomScale = 1.0f;

        const float CeilingY    = 3.0f;    // ceilingY из ТЗ = верх стен = база Roof_01
        const float CeilingLamp = 0.80f;   // плоскость потолка Roof_01 = CeilingY + 0.75; Light_01 крепится на +0.80, Fan_01 на +0.75
        const float CeilingFan  = 0.75f;
        const float WallH       = 3.0f;
        const float WallT       = 0.25f;
        const float DoorOpenH   = 3.5f;    // высота проёма Door_Arch_01
        const float StripDepth  = 1.0f;    // глубина порога / арки

        // Подгонка Future_Door_Final в проём Door_Arch_01 (калибровка: рамка двери 1.5 × 2.1976 × 0.25, проём 2.75 × 3.5, паз 0.408)
        const float DoorFrameW = 1.5f, DoorFrameH = 2.1976f;
        const float DoorFitX = 2.75f / DoorFrameW;        // 1.8333
        const float DoorFitY = DoorOpenH / DoorFrameH;    // 1.5927
        const float DoorFitZ = DoorFitY;                  // толщина 0.398 при пазе 0.408
        const float DoorOffsetX = -1.625f;                // центр проёма в системе арки
        const float DoorOffsetZ = 0.5f;                   // центр паза
        /// Знак Signal на двери смотрит в +Z её корня. true = развернуть дверь на 180°, чтобы знак смотрел в комнату.
        const bool SignalFacesIntoRoom = true;

        /// Добавлять двери коллайдеры (в префабе их нет): два косяка, перемычка и две створки (закрытое положение).
        const bool AddDoorColliders = true;

        /// Заделать щель 0.75 м между верхом стены (3.0) и потолком (3.75) там, где у плитки Roof_01 нет обода.
        /// У Roof_01 обод на одном ребре (корневой +X, при yaw 0 — восточное). Поэтому на W, N, S сторонах
        /// ставится второй ярус Wall_Simple_01 (scale 1,1,1) на Y = 3.0. Над восточной стороной обод есть — яруса нет.
        const bool SealCeilingGaps = true;

        /// Торцевая заглушка открытого торца одинарной арки: Wall_Simple_01, обрезанная по длине до 0.75 м
        /// и поднятая до 3.5 м (положительный scale). Без неё за открытым торцом остаётся пустой карман.
        const bool UseEndCaps = true;

        /// Если в сцене уже есть Room_01_Airlock с аркой Door_Arch_01_W на том же месте — не дублировать порог/арку,
        /// а вставить Future_Door_Final в готовую арку и скрыть старую створку Door_Left_01_W (SetActive(false), обратимо).
        const bool ReuseAirlockPassage = true;

        // ------------------------------------------------------------------------------------------------
        //  МОДУЛИ КИТА: AABB в системе координат корня префаба (kit_report.json)
        // ------------------------------------------------------------------------------------------------
        sealed class Module
        {
            public readonly string Name; public readonly Vector3 Min, Max; public readonly bool NeedsCollider;
            public Module(string name, Vector3 min, Vector3 max, bool needsCollider)
            { Name = name; Min = min; Max = max; NeedsCollider = needsCollider; }
        }

        static readonly Module Floor      = new Module("Floor_01",           new Vector3(-3f, 0f, 0f),    new Vector3(0f, 0f, 3f),      true);
        static readonly Module FloorSmall = new Module("Floor_Small_01",     new Vector3(-3f, 0f, 0f),    new Vector3(0f, 0f, 1f),      true);
        static readonly Module Wall       = new Module("Wall_Simple_01",     new Vector3(-0.25f, 0f, 0f), new Vector3(0f, 3f, 3f),      true);
        static readonly Module Arch       = new Module("Door_Arch_01",       new Vector3(-3f, 0f, 0f),    new Vector3(0f, 3.75f, 1f),   false); // свои коллайдеры
        static readonly Module Roof       = new Module("Roof_01",            new Vector3(-3f, 0f, -3f),   new Vector3(0f, 0.75f, 0f),   true);
        static readonly Module HalfArc    = new Module("Wall_HalfArc_90_02", new Vector3(0f, 0f, -1.5f),  new Vector3(1.5f, 3f, 0f),    true);
        static readonly Module Arc01      = new Module("Wall_Arc_90_01",     new Vector3(-3f, 0f, -3f),   new Vector3(0f, 3f, 0f),      true);
        static readonly Module Arc02      = new Module("Wall_Arc_90_02",     new Vector3(-3f, 0f, -3f),   new Vector3(0f, 3f, 0f),      true);
        static readonly Module ColumnTop  = new Module("Column_01_Top",      new Vector3(0f, 3f, -1.5f),  new Vector3(1.5f, 3.75f, 0f), true);
        static readonly Module LightM     = new Module("Light_01",           new Vector3(-0.497f, -0.194f, -0.497f), new Vector3(0.497f, -0.05f, 0.497f), false);
        static readonly Module FanM       = new Module("Fan_01",             new Vector3(-0.75f, -0.152f, -0.75f),   new Vector3(0.75f, 0f, 0.75f),       false);

        static readonly Module[] AllModules = { Floor, FloorSmall, Wall, Arch, Roof, HalfArc, Arc01, Arc02, ColumnTop, LightM, FanM };

        // Плитки: пивот (tx, tz); плитка занимает X[tx-3 .. tx], Z[tz .. tz+3]  (локальные координаты)
        static readonly int[] ColsX = { -6, -3, 0 };
        static readonly int[] RowsZ = { 0, 3, 6 };

        const int EastDoorRowZ = 3;     // тайл (0,3): восток, Z[3..6]  -> Шлюз
        const int NorthDoorColX = -3;   // тайл (-3,6): север, X[-6..-3] -> Столовая
        const int NicheColX = 0;        // тайл (0,0): юг, X[-3..0] -> вент. шахта B2
        const int ReactorTx = -3, ReactorTz = 3;   // центральная плитка X[-6..-3], Z[3..6]

        enum Edge { West, North, East, South }

        // ------------------------------------------------------------------------------------------------
        //  СОСТОЯНИЕ СБОРКИ
        // ------------------------------------------------------------------------------------------------
        static readonly Dictionary<string, GameObject> PrefabCache = new Dictionary<string, GameObject>();
        static readonly List<KeyValuePair<GameObject, Module>> Placed = new List<KeyValuePair<GameObject, Module>>();
        static readonly List<GameObject> FloorTiles = new List<GameObject>();
        static GameObject _doorPrefab;
        static int _count, _failed;

        // ------------------------------------------------------------------------------------------------
        //  ТОЧКА ВХОДА
        // ------------------------------------------------------------------------------------------------
        [MenuItem("Tools/ShadowsFromOutside/Build 04_Generator")]
        public static void Build()
        {
            // 1. Все префабы должны существовать ДО того, как мы тронем сцену.
            PrefabCache.Clear(); Placed.Clear(); FloorTiles.Clear(); _count = 0; _failed = 0;
            var missing = new List<string>();
            foreach (var m in AllModules)
            {
                string path = KitPrefabDir + m.Name + ".prefab";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) missing.Add(path); else PrefabCache[m.Name] = prefab;
            }
            _doorPrefab = FindDoorPrefab();
            if (_doorPrefab == null) missing.Add(DoorPrefabName + ".prefab (поиск: AssetDatabase.FindAssets(\"" + DoorPrefabName + " t:Prefab\"))");
            if (missing.Count > 0)
            {
                Debug.LogError("[04_Generator] Не найдены префабы, сборка отменена:\n  " + string.Join("\n  ", missing));
                return;
            }

            // 2. Уже есть такая комната? Спросим.
            var scene = EditorSceneManager.GetActiveScene();
            GameObject existing = null;
            foreach (var go in scene.GetRootGameObjects())
                if (go.name == RootName) { existing = go; break; }
            if (existing != null &&
                !EditorUtility.DisplayDialog("04_Generator", "В сцене уже есть '" + RootName + "'. Заменить её новой сборкой?", "Заменить", "Отмена"))
                return;

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName(UndoName);
            int undoGroup = Undo.GetCurrentGroup();
            if (existing != null) Undo.DestroyObjectImmediate(existing);

            // 3. Иерархия
            var root = NewGroup(RootName, null);
            root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var gFloor = NewGroup("Floor",   root.transform);
            var gWalls = NewGroup("Walls",   root.transform);
            var gCeil  = NewGroup("Ceiling", root.transform);
            var gDoors = NewGroup("Doors",   root.transform);
            var gProps = NewGroup("Props",   root.transform);

            // 4. Сборка
            BuildFloor(gFloor.transform);
            BuildWalls(gWalls.transform);
            BuildVentNiche(gFloor.transform, gWalls.transform, gProps.transform);
            BuildPassages(gFloor.transform, gWalls.transform, gDoors.transform);
            BuildCeiling(gCeil.transform);
            BuildProps(gProps.transform);

            // 5. Правило №5: коллайдеры
            int addedColliders = EnsureColliders();

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = root;
            ReportFloorBounds();

            if (_failed > 0) Debug.LogError("[04_Generator] Не удалось создать объектов: " + _failed);
            else Debug.Log("[04_Generator] Готово. Объектов создано: " + _count + ". BoxCollider добавлено: " + addedColliders);
        }

        // ------------------------------------------------------------------------------------------------
        //  ПОЛ
        // ------------------------------------------------------------------------------------------------
        static void BuildFloor(Transform parent)
        {
            foreach (int tx in ColsX)
                foreach (int tz in RowsZ)
                {
                    var go = PlacePivot(Floor, parent, "Floor_01_(" + tx + "," + tz + ")", new Vector3(tx, 0f, tz), 0f);
                    if (go != null) FloorTiles.Add(go);
                }
        }

        // ------------------------------------------------------------------------------------------------
        //  СТЕНЫ: стена снаружи плитки вплотную к ребру (формулы из ТЗ)
        //     W: (tx-3, y, tz) yaw 0   ·   N: (tx-3, y, tz+3) yaw 90   ·   E: (tx, y, tz+3) yaw 180   ·   S: (tx, y, tz) yaw 270
        // ------------------------------------------------------------------------------------------------
        static GameObject WallOnEdge(Transform parent, int tx, int tz, Edge e, string label, float y)
        {
            Vector3 pos; float yaw;
            switch (e)
            {
                case Edge.West:  pos = new Vector3(tx - 3, y, tz);     yaw = 0f;   break;
                case Edge.North: pos = new Vector3(tx - 3, y, tz + 3); yaw = 90f;  break;
                case Edge.East:  pos = new Vector3(tx,     y, tz + 3); yaw = 180f; break;
                default:         pos = new Vector3(tx,     y, tz);     yaw = 270f; break;
            }
            return PlacePivot(Wall, parent, label, pos, yaw);
        }

        static void WallWithOptionalTier(Transform parent, int tx, int tz, Edge e, bool upperTier)
        {
            string tag = "Wall_" + e.ToString()[0] + "_(" + tx + "," + tz + ")";
            WallOnEdge(parent, tx, tz, e, tag, 0f);
            if (upperTier && SealCeilingGaps) WallOnEdge(parent, tx, tz, e, tag + "_Upper", CeilingY);
        }

        static void BuildWalls(Transform parent)
        {
            // Запад: глухая стена по всем трём пролётам
            foreach (int tz in RowsZ) WallWithOptionalTier(parent, ColsX[0], tz, Edge.West, true);

            // Север: пролёт X[-6..-3] — проход в Столовую, остальные глухие
            foreach (int tx in ColsX)
                if (tx != NorthDoorColX) WallWithOptionalTier(parent, tx, RowsZ[2], Edge.North, true);

            // Восток: пролёт Z[3..6] — проход в Шлюз, остальные глухие. Обод Roof_01 (yaw 0) на этой стороне — второго яруса не нужно.
            foreach (int tz in RowsZ)
                if (tz != EastDoorRowZ) WallWithOptionalTier(parent, ColsX[2], tz, Edge.East, false);

            // Юг: пролёт X[-3..0] — ниша вент. шахты B2 (BuildVentNiche), остальные глухие
            foreach (int tx in ColsX)
                if (tx != NicheColX) WallWithOptionalTier(parent, tx, RowsZ[0], Edge.South, true);
        }

        // ------------------------------------------------------------------------------------------------
        //  ВЕНТ-НИША B2 (юг, X[-3..0]): полукруглая ниша радиусом 1.5 м из двух Wall_HalfArc_90_02, центр (-1.5, 0).
        //  Левая дуга yaw 0, правая yaw 270 (углы проверены расчётом). Пол — два Floor_Small_01 (3×1) подряд.
        // ------------------------------------------------------------------------------------------------
        static void BuildVentNiche(Transform floors, Transform walls, Transform props)
        {
            PlaceInBox(FloorSmall, floors, "Floor_Small_01_Vent_B2_a", 0f, new Vector3(-3f, 0f, -1f));
            PlaceInBox(FloorSmall, floors, "Floor_Small_01_Vent_B2_b", 0f, new Vector3(-3f, 0f, -2f));   // добирает пол до глубины 1.5 м

            PlaceInBox(HalfArc, walls, "Wall_HalfArc_90_02_Vent_L", 0f,   new Vector3(-3f,   0f, -1.5f));
            PlaceInBox(HalfArc, walls, "Wall_HalfArc_90_02_Vent_R", 270f, new Vector3(-1.5f, 0f, -1.5f));
            if (SealCeilingGaps)
            {
                PlaceInBox(HalfArc, walls, "Wall_HalfArc_90_02_Vent_L_Upper", 0f,   new Vector3(-3f,   CeilingY, -1.5f));
                PlaceInBox(HalfArc, walls, "Wall_HalfArc_90_02_Vent_R_Upper", 270f, new Vector3(-1.5f, CeilingY, -1.5f));
            }

            // Маркер входа в шахту: центр ниши, высота 0.2 м (как люки/решётки в диздоке)
            NewMarker("Vent_B2_Entrance", props, ToWorld(new Vector3(-1.5f, 0.2f, -0.75f)), Quaternion.Euler(0f, 0f, 0f));
        }

        // ------------------------------------------------------------------------------------------------
        //  ПРОХОДЫ с Future_Door_Final
        //  Door_Arch_01 — несимметричная полуарка: косяк со стороны корневого +X, открытый торец со стороны -X.
        //  Одинарный проход: открытый торец закрывает торцевая заглушка (UseEndCaps).
        // ------------------------------------------------------------------------------------------------
        static void BuildPassages(Transform floors, Transform walls, Transform doors)
        {
            // Восток -> Шлюз. Ячейка X[0..1], Z[3..6] (ход вдоль X): yaw 90, косяк на южном конце, открытый торец на севере (Z=6).
            BuildPassage("Door_To_Airlock", new Vector3(0f, 0f, 3f), 90f,
                         new Vector3(0.25f, 0f, 6f), 90f, true, floors, walls, doors);

            // Север -> Столовая. Ячейка X[-6..-3], Z[9..10] (ход вдоль Z): yaw 0, косяк на восточном конце, открытый торец на западе (X=-6).
            BuildPassage("Door_To_MessHall", new Vector3(-6f, 0f, 9f), 0f,
                         new Vector3(-6.25f, 0f, 9.25f), 0f, false, floors, walls, doors);
        }

        static void BuildPassage(string doorName, Vector3 cellMinLocal, float archYaw, Vector3 capMinLocal, float capYaw,
                                 bool mayReuseAirlock, Transform floors, Transform walls, Transform doors)
        {
            Transform arch = null;
            if (mayReuseAirlock && ReuseAirlockPassage) arch = TryReuseAirlockArch(ToWorld(cellMinLocal));

            if (arch == null)
            {
                PlaceInBox(FloorSmall, floors, doorName + "_Floor", archYaw, cellMinLocal);
                var a = PlaceInBox(Arch, doors, doorName + "_Arch", archYaw, cellMinLocal);
                if (a == null) return;
                arch = a.transform;
                AddArchColliders(arch);
                if (UseEndCaps)
                {
                    var capScale = new Vector3(1f, DoorOpenH / WallH, (StripDepth - WallT) / 3f);   // 1 × 1.167 × 0.25: длина 0.75, высота 3.5
                    PlaceInBox(Wall, walls, doorName + "_EndCap", capYaw, capMinLocal, capScale);
                }
            }

            SpawnFutureDoor(doorName, doors, arch);
        }

        /// Ищет готовую арку Шлюза Door_Arch_01_W. Совпадает только если стоит ровно на ожидаемом месте.
        static Transform TryReuseAirlockArch(Vector3 expectedWorldMin)
        {
            foreach (var r in EditorSceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (r.name != AirlockRootName) continue;
                var arch = FindDeep(r.transform, "Door_Arch_01_W");
                if (arch == null) return null;
                var rs = arch.GetComponentsInChildren<Renderer>();
                if (rs.Length == 0) return null;
                Bounds b = rs[0].bounds;
                for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
                if (Vector3.Distance(b.min, expectedWorldMin) > 0.05f * RoomScale)
                {
                    Debug.LogWarning("[04_Generator] Арка Шлюза Door_Arch_01_W стоит не там, где ожидалось (" + b.min.ToString("F2") +
                                     " вместо " + expectedWorldMin.ToString("F2") + "). Проверьте OriginX/OriginZ. Строю собственный порог и арку.");
                    return null;
                }
                var oldLeaf = arch.parent != null ? arch.parent.Find("Door_Left_01_W") : null;
                if (oldLeaf != null && oldLeaf.gameObject.activeSelf)
                {
                    Undo.RecordObject(oldLeaf.gameObject, UndoName);
                    oldLeaf.gameObject.SetActive(false);
                }
                Debug.Log("[04_Generator] Проход Шлюз<->Генераторная: использую готовую арку Шлюза, старая створка Door_Left_01_W скрыта.");
                return arch;
            }
            return null;
        }

        // Future_Door_Final: пивот — низ-центр рамки, «лицо» (Signal) на +Z. Положение и масштаб — из калибровки.
        static GameObject SpawnFutureDoor(string doorName, Transform parent, Transform arch)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(_doorPrefab, parent);
            if (go == null) { Debug.LogError("[04_Generator] InstantiatePrefab вернул null: " + DoorPrefabName); _failed++; return null; }
            Undo.RegisterCreatedObjectUndo(go, UndoName);
            go.name = doorName;

            Vector3 scale = Vector3.Scale(arch.localScale, new Vector3(DoorFitX, DoorFitY, DoorFitZ));
            if (scale.x <= 0f || scale.y <= 0f || scale.z <= 0f) Debug.LogError("[04_Generator] Масштаб двери должен быть положительным: " + scale);

            go.transform.SetPositionAndRotation(
                arch.TransformPoint(new Vector3(DoorOffsetX, 0f, DoorOffsetZ)),
                arch.rotation * (SignalFacesIntoRoom ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity));
            go.transform.localScale = scale;

            RemoveMissingScripts(go);                                  // правило №4
            if (AddDoorColliders) AddFutureDoorColliders(go.transform);
            _count++;
            return go;
        }

        static void RemoveMissingScripts(GameObject go)
        {
            int total = 0;
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
                total += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
            if (total == 0) return;

            // Компоненты, пришедшие из префаба, нельзя удалить на инстансе — сначала распаковываем.
            if (PrefabUtility.IsPartOfPrefabInstance(go))
                PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
            int removed = 0;
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
                removed += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
            Debug.LogWarning("[04_Generator] " + go.name + ": удалено Missing Script: " + removed);
        }

        // Коллайдеры двери (локальные размеры до масштаба; дети без поворота, чтобы не перекашивались): косяки, перемычка, створки.
        static void AddFutureDoorColliders(Transform door)
        {
            AddBox(door, "Collider_Jamb_L",   new Vector3(-0.625f, 1.099f, 0f),  new Vector3(0.25f, 2.198f, 0.25f));
            AddBox(door, "Collider_Jamb_R",   new Vector3( 0.625f, 1.099f, 0f),  new Vector3(0.25f, 2.198f, 0.25f));
            AddBox(door, "Collider_Header",   new Vector3(0f, 2.0985f, 0f),      new Vector3(1.0f, 0.1976f, 0.25f));
            AddBox(door, "Collider_Leaf_R",   new Vector3(-0.237f, 1.0f, 0f),    new Vector3(0.525f, 2.0f, 0.1f));
            AddBox(door, "Collider_Leaf_L",   new Vector3( 0.2375f, 1.0f, 0f),   new Vector3(0.525f, 2.0f, 0.1f));
        }

        // У Door_Arch_01 в префабе коллайдеров нет: косяк (x -0.25..0) и перемычка (y 3.5..3.75). Проём остаётся свободным.
        static void AddArchColliders(Transform arch)
        {
            AddBox(arch, "Collider_Jamb",   new Vector3(-0.125f, 1.875f, 0.5f), new Vector3(0.25f, 3.75f, 1f));
            AddBox(arch, "Collider_Header", new Vector3(-1.5f, 3.625f, 0.5f),   new Vector3(3f, 0.25f, 1f));
        }

        static void AddBox(Transform parent, string name, Vector3 center, Vector3 size)
        {
            var go = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(go, UndoName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            var bc = go.AddComponent<BoxCollider>();
            bc.size = size;
        }

        // ------------------------------------------------------------------------------------------------
        //  ПОТОЛОК: Roof_01 строго pos = (tx, ceilingY, tz+3), yaw = 0 над каждой плиткой + над нишей вент-шахты
        // ------------------------------------------------------------------------------------------------
        static void BuildCeiling(Transform parent)
        {
            foreach (int tx in ColsX)
                foreach (int tz in RowsZ)
                    PlacePivot(Roof, parent, "Roof_01_(" + tx + "," + tz + ")", new Vector3(tx, CeilingY, tz + 3), 0f);

            // Крыша над нишей (плитка-призрак (0,-3), та же формула)
            PlacePivot(Roof, parent, "Roof_01_VentNiche", new Vector3(NicheColX, CeilingY, 0f), 0f);
        }

        // ------------------------------------------------------------------------------------------------
        //  НАПОЛНЕНИЕ
        // ------------------------------------------------------------------------------------------------
        static void BuildProps(Transform parent)
        {
            // ---- Реакторный блок в центральной плитке X[-6..-3], Z[3..6]
            //      «Лепесток» из двух дуг радиусом 3 м между противоположными углами плитки: Arc_01 (yaw 0) и Arc_02 (yaw 180).
            var tileMin = new Vector3(ReactorTx - 3, 0f, ReactorTz);
            PlaceInBox(Arc01, parent, "Reactor_Wall_Arc_90_01", 0f,   tileMin);
            PlaceInBox(Arc02, parent, "Reactor_Wall_Arc_90_02", 180f, tileMin);

            //      Колпак из четырёх Column_01_Top (четверти окружности R 1.5 м, Y 3.0..3.75) вокруг центра плитки.
            float cx = ReactorTx - 1.5f, cz = ReactorTz + 1.5f;
            PlaceInBox(ColumnTop, parent, "Reactor_Column_01_Top_NE", 180f, new Vector3(cx,        3f, cz));
            PlaceInBox(ColumnTop, parent, "Reactor_Column_01_Top_NW", 90f,  new Vector3(cx - 1.5f, 3f, cz));
            PlaceInBox(ColumnTop, parent, "Reactor_Column_01_Top_SW", 0f,   new Vector3(cx - 1.5f, 3f, cz - 1.5f));
            PlaceInBox(ColumnTop, parent, "Reactor_Column_01_Top_SE", 270f, new Vector3(cx,        3f, cz - 1.5f));

            //      Маркер выключателя питания: снаружи юго-восточной выпуклости «лепестка», лицом наружу (направление +X, -Z -> yaw 135).
            NewMarker("Interact_PowerSwitch", parent, ToWorld(new Vector3(cx + 0.97f, 1.2f, cz - 0.97f)), Quaternion.Euler(0f, 135f, 0f));

            // ---- Потолок: 2 светильника и 2 вентилятора под плоскостью Roof_01 (CeilingY + 0.75)
            PlacePivot(LightM, parent, "Light_01_West", new Vector3(-7.5f, CeilingY + CeilingLamp, 4.5f), 0f);
            PlacePivot(LightM, parent, "Light_01_East", new Vector3(-1.5f, CeilingY + CeilingLamp, 4.5f), 0f);
            PlacePivot(FanM,   parent, "Fan_01_South",  new Vector3(-4.5f, CeilingY + CeilingFan, 1.5f), 0f);
            PlacePivot(FanM,   parent, "Fan_01_North",  new Vector3(-4.5f, CeilingY + CeilingFan, 7.5f), 0f);
        }

        // ------------------------------------------------------------------------------------------------
        //  РАЗМЕЩЕНИЕ
        // ------------------------------------------------------------------------------------------------
        static Vector3 ToWorld(Vector3 local) { return (local + new Vector3(OriginX, 0f, OriginZ)) * RoomScale; }

        /// По пивоту: localPos в локальных координатах комнаты.
        static GameObject PlacePivot(Module m, Transform parent, string label, Vector3 localPos, float yaw)
        {
            return Spawn(m, parent, label, ToWorld(localPos), Quaternion.Euler(0f, yaw, 0f), Vector3.one * RoomScale);
        }

        /// По габаритам: после поворота и масштабирования минимальный угол AABB модуля попадает в localMin.
        static GameObject PlaceInBox(Module m, Transform parent, string label, float yaw, Vector3 localMin, Vector3? scale = null)
        {
            Vector3 s = (scale ?? Vector3.one) * RoomScale;
            Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
            Vector3 rMin = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            for (int i = 0; i < 8; i++)
            {
                var c = new Vector3((i & 1) == 0 ? m.Min.x : m.Max.x,
                                    (i & 2) == 0 ? m.Min.y : m.Max.y,
                                    (i & 4) == 0 ? m.Min.z : m.Max.z);
                rMin = Vector3.Min(rMin, rot * Vector3.Scale(c, s));
            }
            return Spawn(m, parent, label, ToWorld(localMin) - rMin, rot, s);
        }

        static GameObject Spawn(Module m, Transform parent, string label, Vector3 pos, Quaternion rot, Vector3 scale)
        {
            GameObject prefab;
            if (!PrefabCache.TryGetValue(m.Name, out prefab) || prefab == null)
            {
                Debug.LogError("[04_Generator] Нет префаба в кэше: " + m.Name); _failed++; return null;
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            if (go == null) { Debug.LogError("[04_Generator] InstantiatePrefab вернул null: " + m.Name); _failed++; return null; }
            Undo.RegisterCreatedObjectUndo(go, UndoName);
            go.name = label;
            go.transform.SetPositionAndRotation(pos, rot);   // родитель в (0,0,0), без поворота и масштаба -> мир = локаль
            go.transform.localScale = scale;
            if (m.NeedsCollider) Placed.Add(new KeyValuePair<GameObject, Module>(go, m));
            _count++;
            return go;
        }

        static GameObject NewGroup(string name, Transform parent)
        {
            var go = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(go, UndoName);
            if (parent != null) go.transform.SetParent(parent, false);
            return go;
        }

        static void NewMarker(string name, Transform parent, Vector3 worldPos, Quaternion rot)
        {
            var go = NewGroup(name, parent);
            go.transform.SetPositionAndRotation(worldPos, rot);
        }

        static GameObject FindDoorPrefab()
        {
            foreach (string guid in AssetDatabase.FindAssets(DoorPrefabName + " t:Prefab"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path) == DoorPrefabName)
                    return AssetDatabase.LoadAssetAtPath<GameObject>(path);
            }
            return null;
        }

        static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            for (int i = 0; i < t.childCount; i++)
            {
                var r = FindDeep(t.GetChild(i), name);
                if (r != null) return r;
            }
            return null;
        }

        // ------------------------------------------------------------------------------------------------
        //  ПРАВИЛО №5: коллайдеры у пола, стен, крыши
        //  У Roof_01 и Column_01_Top в префабах коллайдеров нет — вешаем BoxCollider по габаритам модуля (в осях корня инстанса).
        // ------------------------------------------------------------------------------------------------
        static int EnsureColliders()
        {
            int added = 0;
            foreach (var kv in Placed)
            {
                var go = kv.Key; var m = kv.Value;
                if (go == null || go.GetComponentInChildren<Collider>(true) != null) continue;
                var bc = Undo.AddComponent<BoxCollider>(go);
                Vector3 size = m.Max - m.Min;
                bc.size = new Vector3(Mathf.Max(size.x, 0.02f), Mathf.Max(size.y, 0.02f), Mathf.Max(size.z, 0.02f));
                bc.center = (m.Min + m.Max) * 0.5f;
                added++;
            }
            return added;
        }

        // ------------------------------------------------------------------------------------------------
        //  ПРОВЕРКА: габариты пола должны быть 9×9 м в ожидаемом месте
        // ------------------------------------------------------------------------------------------------
        static void ReportFloorBounds()
        {
            if (FloorTiles.Count == 0) return;
            Bounds b = new Bounds(); bool first = true;
            foreach (var go in FloorTiles)
                foreach (var r in go.GetComponentsInChildren<Renderer>())
                { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }

            Vector3 expMin = ToWorld(new Vector3(-9f, 0f, 0f)), expMax = ToWorld(new Vector3(0f, 0f, 9f));
            bool ok = Mathf.Abs(b.min.x - expMin.x) < 0.05f && Mathf.Abs(b.min.z - expMin.z) < 0.05f &&
                      Mathf.Abs(b.max.x - expMax.x) < 0.05f && Mathf.Abs(b.max.z - expMax.z) < 0.05f;
            string msg = "[04_Generator] Пол: min " + b.min.ToString("F2") + " max " + b.max.ToString("F2") +
                         " (ожидалось X " + expMin.x.ToString("F2") + ".." + expMax.x.ToString("F2") +
                         ", Z " + expMin.z.ToString("F2") + ".." + expMax.z.ToString("F2") + ")";
            if (ok) Debug.Log(msg); else Debug.LogWarning(msg + "\nПол не там, где ожидалось — проверьте префабы кита.");
        }
    }
}
