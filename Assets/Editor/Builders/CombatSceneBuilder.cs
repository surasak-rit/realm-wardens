using RealmWardens.Character;
using RealmWardens.Classes;
using RealmWardens.Combat;
using RealmWardens.Core.Combat;
using RealmWardens.Enemies;
using RealmWardens.Player;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
#if RW_AI_NAVIGATION
using Unity.AI.Navigation;
#endif

namespace RealmWardens.EditorTools
{
    /// <summary>
    /// Adds Phase 3 combat to the Sandbox scene (called by <see cref="SceneBuilder"/>): combat services and
    /// damage numbers, player HP / basic attack / respawn, an enemy camp (fortress that shoots back, two
    /// spawners, breakable palisade) and the runtime NavMesh bake.
    /// </summary>
    public static class CombatSceneBuilder
    {
        public static readonly Vector3 CampPosition = new Vector3(14f, 0f, 34f);

        public static void AddCombatServices(CombatDataBuilder.Result data)
        {
            var go = new GameObject("CombatServices");
            var services = go.AddComponent<CombatServices>();
            CreationSceneBuilder.Wire(services, "_tuning", data.Tuning);

            var numbers = new GameObject("DamageNumbers");
            numbers.transform.SetParent(go.transform, false);
            numbers.AddComponent<DamageNumbers>();
        }

        public static void AddPlayerCombat(GameObject player, CombatDataBuilder.Result data)
        {
            var health = player.AddComponent<HealthComponent>();
            var so = new SerializedObject(health);
            so.FindProperty("_team").enumValueIndex = (int)Team.Player;
            so.FindProperty("_category").enumValueIndex = (int)TargetCategory.Unit;
            so.FindProperty("_radius").floatValue = 0.35f;
            so.FindProperty("_aimHeight").floatValue = 0.8f;
            so.ApplyModifiedPropertiesWithoutUndo();

            player.AddComponent<BasicAttack>();
            var combat = player.AddComponent<PlayerCombat>();
            CreationSceneBuilder.Wire(combat, "_controller", player.GetComponent<PlayerController>());
            CreationSceneBuilder.Wire(combat, "_animator", player.GetComponent<PlayerAnimator>());
            CreationSceneBuilder.Wire(combat, "_appearance", player.GetComponent<CharacterAppearance>());
            player.AddComponent<PlayerRespawn>();

            var bar = player.AddComponent<WorldHealthBar>();
            bar.Material = data.HealthBarMaterial;
            bar.Height = 1.95f;
            var barSo = new SerializedObject(bar);
            barSo.FindProperty("_hideWhenFull").boolValue = false; // GDD 2: green bar over the player's head
            barSo.ApplyModifiedPropertiesWithoutUndo();

            CreationSceneBuilder.Wire(player.GetComponent<PlayerCharacterLoader>(), "_combat", combat);
        }

        /// <summary>NavMesh over the environment, baked when the scene starts (AI Navigation package).</summary>
        public static void AddNavMesh(GameObject environment)
        {
#if RW_AI_NAVIGATION
            var surface = environment.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children; // the player is not part of the walkable world
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
#else
            Debug.LogWarning("[Setup] AI Navigation is not installed: enemies will walk straight at the player. " +
                             "Run Setup → 1. Install Packages, then rebuild the scenes.");
#endif
            environment.AddComponent<NavMeshRuntimeBaker>();
        }

        // ───────────────────────── Enemy camp (GDD 3.6) ─────────────────────────

        public static void BuildCamp(Transform environment, CombatDataBuilder.Result data)
        {
            var stone = SceneBuilder.GetOrCreateMaterial("M_FortressStone", new Color(0.36f, 0.33f, 0.36f));
            var roof = SceneBuilder.GetOrCreateMaterial("M_FortressRoof", new Color(0.55f, 0.16f, 0.14f));
            var wood = SceneBuilder.GetOrCreateMaterial("M_Palisade", new Color(0.5f, 0.33f, 0.18f));

            var camp = new GameObject("EnemyCamp").transform;
            camp.SetParent(environment);
            camp.position = CampPosition;
            // Face the player's start (origin): the camp's front is its local +Z.
            var toStart = -CampPosition;
            toStart.y = 0f;
            camp.rotation = Quaternion.LookRotation(toStart.normalized, Vector3.up);

            // Fortress: building with HP bar that shoots back.
            var fortressGo = new GameObject("Fortress");
            fortressGo.transform.SetParent(camp, false);
            var visual = new GameObject("Visual").transform;
            visual.SetParent(fortressGo.transform, false);
            Block(visual, PrimitiveType.Cube, new Vector3(0f, 1.5f, 0f), new Vector3(4f, 3f, 4f), stone, keepCollider: true);
            Block(visual, PrimitiveType.Cylinder, new Vector3(0f, 3.6f, 0f), new Vector3(2f, 0.9f, 2f), stone);
            Block(visual, PrimitiveType.Cube, new Vector3(0f, 4.75f, 0f), new Vector3(2.4f, 0.5f, 2.4f), roof);
            Block(visual, PrimitiveType.Cube, new Vector3(0f, 1.2f, 2.01f), new Vector3(1.2f, 1.8f, 0.05f), roof);
            var muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(fortressGo.transform, false);
            muzzle.localPosition = new Vector3(0f, 4.3f, 1.2f);

            var rubble = new GameObject("Rubble");
            rubble.transform.SetParent(fortressGo.transform, false);
            Block(rubble.transform, PrimitiveType.Cube, new Vector3(-0.8f, 0.3f, 0.5f), new Vector3(1.4f, 0.6f, 1.1f), stone, yaw: 20f);
            Block(rubble.transform, PrimitiveType.Cube, new Vector3(0.9f, 0.25f, -0.4f), new Vector3(1.2f, 0.5f, 1.3f), stone, yaw: -35f);
            Block(rubble.transform, PrimitiveType.Cube, new Vector3(0.1f, 0.2f, 1.2f), new Vector3(0.9f, 0.4f, 0.8f), roof, yaw: 50f);

            var health = fortressGo.AddComponent<HealthComponent>();
            var so = new SerializedObject(health);
            so.FindProperty("_team").enumValueIndex = (int)Team.Enemy;
            so.FindProperty("_category").enumValueIndex = (int)TargetCategory.Structure;
            so.FindProperty("_radius").floatValue = 2.2f;
            so.FindProperty("_aimHeight").floatValue = 2f;
            so.ApplyModifiedPropertiesWithoutUndo();
            fortressGo.AddComponent<BasicAttack>();
            var fortress = fortressGo.AddComponent<EnemyFortress>();
            var bar = fortressGo.AddComponent<WorldHealthBar>();
            bar.Material = data.HealthBarMaterial;
            bar.Height = 5.6f;
            var barSo = new SerializedObject(bar);
            barSo.FindProperty("_hideWhenFull").boolValue = false;
            barSo.FindProperty("_size").vector2Value = new Vector2(3f, 0.25f);
            barSo.ApplyModifiedPropertiesWithoutUndo();

            // Two spawners at the front corners.
            data.EnemyPrefabs.TryGetValue("grunt", out var grunt);
            data.EnemyPrefabs.TryGetValue("archer", out var archer);
            var left = Spawner(camp, "Spawner Left", new Vector3(-4.5f, 0f, 3.5f), new[] { grunt, grunt, archer });
            var right = Spawner(camp, "Spawner Right", new Vector3(4.5f, 0f, 3.5f), new[] { grunt, archer, grunt });
            fortress.EditorInit(data.FortressSkill, muzzle, visual, rubble, new[] { left, right });

            // Breakable palisade in front, with gaps so soldiers can come out.
            for (int i = -1; i <= 1; i++)
                Palisade(camp, new Vector3(i * 3.4f, 0f, 6.5f + (i == 0 ? 0.6f : 0f)), wood, data.HealthBarMaterial);
        }

        private static EnemySpawner Spawner(Transform camp, string name, Vector3 local, GameObject[] prefabs)
        {
            var go = new GameObject(name);
            go.transform.SetParent(camp, false);
            go.transform.localPosition = local;
            var spawner = go.AddComponent<EnemySpawner>();
            spawner.EditorInit(System.Array.FindAll(prefabs, p => p != null), initialCount: 2, maxAlive: 3, interval: 7f,
                spawnRadius: 1.5f, activationRange: 24f);
            return spawner;
        }

        private static void Palisade(Transform camp, Vector3 local, Material wood, Material barMaterial)
        {
            var go = new GameObject("Palisade (breakable)");
            go.transform.SetParent(camp, false);
            go.transform.localPosition = local;

            var visual = new GameObject("Visual").transform;
            visual.SetParent(go.transform, false);
            for (int i = 0; i < 5; i++)
                Block(visual, PrimitiveType.Cylinder, new Vector3(-1.1f + i * 0.55f, 0.7f, 0f), new Vector3(0.28f, 0.7f, 0.28f), wood);
            Block(visual, PrimitiveType.Cube, new Vector3(0f, 0.9f, 0.12f), new Vector3(2.6f, 0.16f, 0.08f), wood);

            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.7f, 0f);
            col.size = new Vector3(2.6f, 1.4f, 0.35f);
            var obstacle = go.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.center = col.center;
            obstacle.size = col.size;
            obstacle.carving = true;
#if RW_AI_NAVIGATION
            // Not baked into the NavMesh: it carves while standing and opens the path once broken.
            var modifier = go.AddComponent<NavMeshModifier>();
            modifier.ignoreFromBuild = true;
#endif

            var health = go.AddComponent<HealthComponent>();
            var so = new SerializedObject(health);
            so.FindProperty("_team").enumValueIndex = (int)Team.Obstacle;
            so.FindProperty("_category").enumValueIndex = (int)TargetCategory.Obstacle;
            so.FindProperty("_radius").floatValue = 1.2f;
            so.FindProperty("_aimHeight").floatValue = 0.7f;
            so.ApplyModifiedPropertiesWithoutUndo();
            var destructible = go.AddComponent<Destructible>();
            CreationSceneBuilder.Wire(destructible, "_visual", visual);
            var bar = go.AddComponent<WorldHealthBar>();
            bar.Material = barMaterial;
            bar.Height = 1.8f;
        }

        private static void Block(Transform parent, PrimitiveType shape, Vector3 pos, Vector3 scale, Material mat,
            bool keepCollider = false, float yaw = 0f)
        {
            var go = GameObject.CreatePrimitive(shape);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = scale;
            if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }
    }
}
