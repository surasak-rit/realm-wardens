using System.Collections.Generic;
using RealmWardens.Bootstrap;
using RealmWardens.Character;
using RealmWardens.Classes;
using RealmWardens.Combat;
using RealmWardens.Core.Combat;
using RealmWardens.Core.Stats;
using RealmWardens.Data;
using RealmWardens.Enemies;
using RealmWardens.Skills;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace RealmWardens.EditorTools
{
    /// <summary>
    /// Creates Phase 3 combat data (GDD 3.2, 3.6) as assets: combat tuning, the 7 class basic attacks
    /// (SkillDefinition + SkillEffect sub-assets) assigned to the classes, the fortress attack, projectile
    /// prefabs, enemy definitions and pooled enemy prefabs.
    /// "Build" only creates what is missing (Inspector balance edits are kept); "Reset" recreates everything.
    /// </summary>
    public static class CombatDataBuilder
    {
        private const string DataRoot = CharacterDataBuilder.DataRoot;
        private const string SkillsFolder = DataRoot + "/Skills";
        private const string EnemiesFolder = DataRoot + "/Enemies";
        private const string CombatFolder = DataRoot + "/Combat";
        private const string ProjectilesFolder = ProjectSetup.Root + "/Prefabs/Projectiles";
        private const string EnemyPrefabsFolder = ProjectSetup.Root + "/Prefabs/Enemies";
        public const string TuningPath = CombatFolder + "/CombatTuning.asset";
        public const string HealthBarMaterialPath = ProjectSetup.Root + "/Art/Materials/M_HealthBar.mat";
        public const string FortressSkillPath = SkillsFolder + "/Enemies/Skill_fortress_bolt.asset";

        /// <summary>Everything the scene builder needs.</summary>
        public sealed class Result
        {
            public CombatTuning Tuning;
            public Material HealthBarMaterial;
            public SkillDefinition FortressSkill;
            public readonly Dictionary<string, GameObject> EnemyPrefabs = new Dictionary<string, GameObject>();
            private readonly Dictionary<string, string> _enemyPrefabPaths = new Dictionary<string, string>();

            internal void AddEnemyPrefab(string id, GameObject prefab)
            {
                EnemyPrefabs[id] = prefab;
                _enemyPrefabPaths[id] = AssetDatabase.GetAssetPath(prefab);
            }

            /// <summary>
            /// Loads every asset again from disk. Call after <c>EditorSceneManager.NewScene(..., Single)</c>:
            /// opening a scene unloads unused assets, so references held from before become destroyed objects
            /// and wiring them saves an empty reference (fileID 0) into the scene.
            /// </summary>
            public Result Reload()
            {
                var fresh = new Result
                {
                    Tuning = AssetDatabase.LoadAssetAtPath<CombatTuning>(TuningPath),
                    HealthBarMaterial = AssetDatabase.LoadAssetAtPath<Material>(HealthBarMaterialPath),
                    FortressSkill = AssetDatabase.LoadAssetAtPath<SkillDefinition>(FortressSkillPath),
                };
                foreach (var kv in _enemyPrefabPaths)
                    fresh.AddEnemyPrefab(kv.Key, AssetDatabase.LoadAssetAtPath<GameObject>(kv.Value));
                return fresh;
            }
        }

        [MenuItem("Tools/RealmWardens/Data/Build Combat Data (create missing)", priority = 33)]
        public static void BuildMenu() => Build(false);

        [MenuItem("Tools/RealmWardens/Data/Reset Combat Data to Defaults", priority = 34)]
        public static void ResetMenu()
        {
            if (!EditorUtility.DisplayDialog("Reset Combat Data",
                    "Recreate every basic attack, enemy, projectile prefab and the combat tuning with default values?\n" +
                    "Inspector changes to these assets will be lost. Rebuild the scenes afterwards.",
                    "Reset", "Cancel")) return;
            Build(true);
        }

        public static Result Build(bool overwrite)
        {
            ProjectSetup.EnsureFolders();
            foreach (var f in new[] { SkillsFolder + "/Enemies", EnemiesFolder, CombatFolder, ProjectilesFolder, EnemyPrefabsFolder })
                ProjectSetup.CreateFolderRecursive(f);

            var db = AssetDatabase.LoadAssetAtPath<CharacterDatabase>(CharacterDataBuilder.DatabasePath);
            if (db == null) db = CharacterDataBuilder.Build(false);

            var result = new Result
            {
                Tuning = GetOrCreateTuning(overwrite),
                HealthBarMaterial = GetOrCreateUnlitMaterial(HealthBarMaterialPath, Color.white),
            };

            var arrow = Projectile("P_Arrow", PrimitiveType.Cube, new Vector3(0.05f, 0.05f, 0.65f), new Color(0.95f, 0.9f, 0.75f), overwrite);
            var bolt = Projectile("P_MagicBolt", PrimitiveType.Sphere, Vector3.one * 0.32f, new Color(0.45f, 0.8f, 1f), overwrite);
            var bullet = Projectile("P_Bullet", PrimitiveType.Sphere, Vector3.one * 0.13f, new Color(1f, 0.85f, 0.35f), overwrite);
            var shot = Projectile("P_FortressShot", PrimitiveType.Sphere, Vector3.one * 0.4f, new Color(0.55f, 0.12f, 0.1f), overwrite);

            BuildClassAttacks(db, overwrite, arrow, bolt, bullet);
            result.FortressSkill = BuildFortressSkill(overwrite, shot);

            var baseController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(AnimatorBuilder.ControllerPath);
            foreach (var def in BuildEnemyDefinitions(overwrite))
                result.AddEnemyPrefab(def.Id, EnemyPrefab(def, db, baseController, result.HealthBarMaterial, overwrite));

            AssetDatabase.SaveAssets();
            Debug.Log("[Data] Combat data ready: basic attacks for every class, fortress attack, " +
                      $"{result.EnemyPrefabs.Count} enemy prefabs ({(overwrite ? "reset to defaults" : "missing assets created")}).");
            return result;
        }

        // ───────────────────────── Tuning ─────────────────────────

        private static CombatTuning GetOrCreateTuning(bool overwrite)
        {
            var tuning = AssetDatabase.LoadAssetAtPath<CombatTuning>(TuningPath);
            if (tuning != null && !overwrite) return tuning;
            if (tuning != null) AssetDatabase.DeleteAsset(TuningPath);
            tuning = ScriptableObject.CreateInstance<CombatTuning>();
            AssetDatabase.CreateAsset(tuning, TuningPath);
            return tuning;
        }

        // ───────────────────────── Class basic attacks (GDD 3.2) ─────────────────────────
        // Damage multipliers apply to the caster's Damage stat (race base × class multiplier).

        private static void BuildClassAttacks(CharacterDatabase db, bool overwrite, GameObject arrow, GameObject bolt, GameObject bullet)
        {
            const float meleeLifesteal = 0.03f;

            // Brawler: very fast 3-hit combo, the third punch hits hard.
            Assign(db, "brawler", overwrite, AttackPattern.Combo(3, 1.8f, 1.2f), meleeLifesteal,
                ClassSkill("brawler", "Brawler", "Combo Punch", "Fast punches; every third hit lands ×1.8.", overwrite,
                    s => new SkillEffect[] { Fx<DamageEffect>(s, "Punch", e => e.EditorInit(1f, DamageFlags.Melee)) }));

            // Swordsman: cleave in a 120° arc in front.
            Assign(db, "swordsman", overwrite, AttackPattern.Single, meleeLifesteal,
                ClassSkill("swordsman", "Swordsman", "Cleave", "Slashes every enemy in a wide arc in front.", overwrite,
                    s => new SkillEffect[]
                    {
                        Fx<AreaDamageEffect>(s, "Cleave", e => e.EditorInit(AreaDamageEffect.Center.Caster, 0f, 120f, 1f, DamageFlags.Melee, 0)),
                    }));

            // Crusher: slow heavy slam around the target that stuns.
            Assign(db, "crusher", overwrite, AttackPattern.Single, meleeLifesteal,
                ClassSkill("crusher", "Crusher", "Ground Slam", "Smashes the ground at the target: area damage and a short stun.", overwrite,
                    s =>
                    {
                        var stun = Fx<ApplyStatusEffect>(s, "Stun", e => e.EditorInit(StatusKind.Stun, 0.6f, 0f, false));
                        return new SkillEffect[]
                        {
                            Fx<AreaDamageEffect>(s, "Slam", e => e.EditorInit(AreaDamageEffect.Center.Point, 1.8f, 360f, 1f, DamageFlags.Melee, 0, stun)),
                        };
                    }));

            // Mage: magic bolt that bursts in a small area.
            Assign(db, "mage", overwrite, AttackPattern.Single, 0f,
                ClassSkill("mage", "Mage", "Arcane Bolt", "A homing bolt that bursts on impact (small area).", overwrite,
                    s =>
                    {
                        var blast = Fx<AreaDamageEffect>(s, "Burst", e => e.EditorInit(AreaDamageEffect.Center.Point, 1.4f, 360f, 1f, DamageFlags.Projectile, 0));
                        return new SkillEffect[]
                        {
                            Fx<ProjectileEffect>(s, "Bolt", e => e.EditorInit(bolt, 14f, true, 0.3f, 1.3f, true, 0f, blast)),
                        };
                    }));

            // Lasher: 90° sweep hitting up to 4 enemies, slowing and pulling them in.
            Assign(db, "lasher", overwrite, AttackPattern.Single, 0f,
                ClassSkill("lasher", "Lasher", "Whip Sweep", "Sweeps up to 4 enemies in front, slowing them and pulling them closer.", overwrite,
                    s =>
                    {
                        var slow = Fx<ApplyStatusEffect>(s, "Slow", e => e.EditorInit(StatusKind.Slow, 1.5f, 0.4f, false));
                        var pull = Fx<DisplaceEffect>(s, "Pull", e => e.EditorInit(-1.2f, 1.2f));
                        return new SkillEffect[]
                        {
                            Fx<AreaDamageEffect>(s, "Sweep", e => e.EditorInit(AreaDamageEffect.Center.Caster, 0f, 90f, 0.8f, DamageFlags.Melee, 4, slow, pull)),
                        };
                    }));

            // Archer: precise single arrow from very far.
            Assign(db, "archer", overwrite, AttackPattern.Single, 0f,
                ClassSkill("archer", "Archer", "Aimed Shot", "A fast homing arrow at one target.", overwrite,
                    s =>
                    {
                        var hit = Fx<DamageEffect>(s, "Hit", e => e.EditorInit(1f, DamageFlags.Projectile));
                        return new SkillEffect[]
                        {
                            Fx<ProjectileEffect>(s, "Arrow", e => e.EditorInit(arrow, 26f, true, 0.25f, 1.2f, false, 0f, hit)),
                        };
                    }));

            // Gunner: bursts of 3 straight shots, then reload.
            Assign(db, "gunner", overwrite, AttackPattern.Burst(3, 0.12f), 0f,
                ClassSkill("gunner", "Gunner", "Burst Fire", "Fires 3 quick shots, then reloads.", overwrite,
                    s =>
                    {
                        var hit = Fx<DamageEffect>(s, "Hit", e => e.EditorInit(0.35f, DamageFlags.Projectile));
                        return new SkillEffect[]
                        {
                            Fx<ProjectileEffect>(s, "Bullet", e => e.EditorInit(bullet, 30f, false, 0.3f, 1.2f, false, 4f, hit)),
                        };
                    }));
        }

        private static void Assign(CharacterDatabase db, string classId, bool overwrite, AttackPattern pattern, float lifesteal, SkillDefinition skill)
        {
            var cls = db.GetClass(classId);
            if (cls == null)
            {
                Debug.LogWarning($"[Data] Class '{classId}' not found; its basic attack was created but not assigned.");
                return;
            }
            if (cls.BasicAttack != null && !overwrite) return;
            cls.EditorSetCombat(skill, pattern, lifesteal);
            EditorUtility.SetDirty(cls);
        }

        private static SkillDefinition BuildFortressSkill(bool overwrite, GameObject shot)
        {
            return Skill(FortressSkillPath, "fortress_bolt", "Fortress Bolt", "Heavy shot that bursts where it lands.", overwrite,
                s =>
                {
                    var blast = Fx<AreaDamageEffect>(s, "Burst", e => e.EditorInit(AreaDamageEffect.Center.Point, 1.2f, 360f, 1f, DamageFlags.Projectile, 0));
                    return new SkillEffect[] { Fx<ProjectileEffect>(s, "Shot", e => e.EditorInit(shot, 12f, true, 0.4f, 1.3f, true, 0f, blast)) };
                });
        }

        private static SkillDefinition ClassSkill(string classId, string className, string name, string description, bool overwrite,
            System.Func<SkillDefinition, SkillEffect[]> effects)
        {
            string folder = $"{SkillsFolder}/{className}";
            ProjectSetup.CreateFolderRecursive(folder);
            return Skill($"{folder}/Skill_basic_{classId}.asset", "basic_" + classId, name, description, overwrite, effects);
        }

        /// <summary>Loads the skill, or (re)creates it with its effects as sub-assets.</summary>
        private static SkillDefinition Skill(string path, string id, string name, string description, bool overwrite,
            System.Func<SkillDefinition, SkillEffect[]> effects)
        {
            var skill = AssetDatabase.LoadAssetAtPath<SkillDefinition>(path);
            if (skill != null && !overwrite) return skill;
            if (skill != null) AssetDatabase.DeleteAsset(path);

            skill = ScriptableObject.CreateInstance<SkillDefinition>();
            AssetDatabase.CreateAsset(skill, path);
            skill.EditorInit(id, name, description, SkillTargeting.Target, 0f, 0f, effects(skill));
            EditorUtility.SetDirty(skill);
            return skill;
        }

        private static T Fx<T>(SkillDefinition owner, string name, System.Action<T> init) where T : SkillEffect
        {
            var fx = ScriptableObject.CreateInstance<T>();
            fx.name = $"{owner.name}_{name}";
            init(fx);
            AssetDatabase.AddObjectToAsset(fx, owner);
            return fx;
        }

        // ───────────────────────── Projectiles ─────────────────────────

        private static GameObject Projectile(string name, PrimitiveType shape, Vector3 scale, Color color, bool overwrite)
        {
            string path = $"{ProjectilesFolder}/{name}.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null && !overwrite) return existing;

            var root = new GameObject(name);
            root.AddComponent<Projectile>();
            root.AddComponent<PooledObject>();
            var visual = GameObject.CreatePrimitive(shape);
            visual.name = "Visual";
            Object.DestroyImmediate(visual.GetComponent<Collider>());
            visual.transform.SetParent(root.transform, false);
            visual.transform.localScale = scale;
            var r = visual.GetComponent<MeshRenderer>();
            r.sharedMaterial = SceneBuilder.GetOrCreateMaterial("M_" + name, color);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        // ───────────────────────── Enemies (GDD 3.6) ─────────────────────────
        // Stats are final values (not race × class). Outfit colors use enemy tones.

        private static List<EnemyDefinition> BuildEnemyDefinitions(bool overwrite)
        {
            return new List<EnemyDefinition>
            {
                Enemy(overwrite, "grunt", "Orc Grunt", "orc", "swordsman",
                    new StatBlock(60f, 5f, 3.2f, 0.8f, 6f, 0f, 0f), 14f, "#8E2A2A", 1f),
                Enemy(overwrite, "archer", "Camp Archer", "human", "archer",
                    new StatBlock(40f, 2f, 3.0f, 0.6f, 5f, 0f, 7f), 16f, "#3B2B2B", 1f),
            };
        }

        private static EnemyDefinition Enemy(bool overwrite, string id, string name, string race, string cls, StatBlock stats,
            float aggro, string outfit, float scale)
        {
            string path = $"{EnemiesFolder}/Enemy_{id}.asset";
            var def = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(path);
            if (def != null && !overwrite) return def;
            bool created = def == null;
            if (created) def = ScriptableObject.CreateInstance<EnemyDefinition>();
            def.EditorInit(id, name, race, cls, stats, aggro, outfit, scale);
            if (created) AssetDatabase.CreateAsset(def, path);
            else EditorUtility.SetDirty(def);
            return def;
        }

        private static GameObject EnemyPrefab(EnemyDefinition def, CharacterDatabase db, RuntimeAnimatorController baseController,
            Material healthBarMaterial, bool overwrite)
        {
            string path = $"{EnemyPrefabsFolder}/Enemy_{def.Id}.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null && !overwrite) return existing;

            var root = new GameObject("Enemy_" + def.Id);
            var agent = root.AddComponent<NavMeshAgent>();
            agent.radius = 0.35f;
            agent.height = 1.5f;
            agent.acceleration = 20f;
            agent.angularSpeed = 0f; // EnemyAI turns the unit itself
            agent.stoppingDistance = 0f;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;

            var health = root.AddComponent<HealthComponent>();
            var so = new SerializedObject(health);
            so.FindProperty("_team").enumValueIndex = (int)Team.Enemy;
            so.FindProperty("_radius").floatValue = 0.4f;
            so.FindProperty("_aimHeight").floatValue = 0.8f;
            so.ApplyModifiedPropertiesWithoutUndo();

            root.AddComponent<BasicAttack>();
            root.AddComponent<EnemyAI>();
            var appearance = root.AddComponent<CharacterAppearance>();
            appearance.PlaceholderMaterial = db.PlaceholderMaterial;
            root.AddComponent<PlaceholderRigAnimator>();
            var unit = root.AddComponent<EnemyUnit>();
            CreationSceneBuilder.Wire(unit, "_definition", def);
            CreationSceneBuilder.Wire(unit, "_database", db);
            if (baseController != null) CreationSceneBuilder.Wire(unit, "_baseController", baseController);

            var bar = root.AddComponent<WorldHealthBar>();
            bar.Material = healthBarMaterial;
            bar.Height = 1.9f * def.Scale;
            root.AddComponent<PooledObject>();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        // ───────────────────────── Materials ─────────────────────────

        public static Material GetOrCreateUnlitMaterial(string path, Color color)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            mat = new Material(shader) { name = System.IO.Path.GetFileNameWithoutExtension(path), enableInstancing = true };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            else mat.color = color;
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }
    }
}
