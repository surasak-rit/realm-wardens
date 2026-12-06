using System.Collections.Generic;
using RealmWardens.Character;
using RealmWardens.Classes;
using RealmWardens.Core.Character;
using RealmWardens.Core.Stats;
using RealmWardens.Data;
using UnityEditor;
using UnityEngine;

namespace RealmWardens.EditorTools
{
    /// <summary>
    /// Creates the starting character data (GDD 3.1, 3.2) as ScriptableObject assets:
    /// 4 races + passives, 7 classes, placeholder appearance parts, and the CharacterDatabase.
    /// "Build" only creates assets that are missing, so balance tweaks made in the Inspector are kept.
    /// "Reset" overwrites every seed asset with the values below.
    /// </summary>
    public static class CharacterDataBuilder
    {
        public const string DataRoot = ProjectSetup.Root + "/Data";
        public const string DatabasePath = DataRoot + "/CharacterDatabase.asset";
        public const string PlaceholderMaterialPath = ProjectSetup.Root + "/Art/Materials/M_CharacterPart.mat";
        private const string RacesFolder = DataRoot + "/Races";
        private const string PassivesFolder = DataRoot + "/Races/Passives";
        private const string ClassesFolder = DataRoot + "/Classes";
        private const string PartsFolder = DataRoot + "/AppearanceParts";

        [MenuItem("Tools/RealmWardens/Data/Build Character Data (create missing)", priority = 30)]
        public static void BuildMenu() => Build(false);

        [MenuItem("Tools/RealmWardens/Data/Reset Character Data to Defaults", priority = 31)]
        public static void ResetMenu()
        {
            if (!EditorUtility.DisplayDialog("Reset Character Data",
                    "Overwrite every race, class, passive and appearance part with the default values?\nInspector changes to these assets will be lost.",
                    "Reset", "Cancel")) return;
            Build(true);
        }

        [MenuItem("Tools/RealmWardens/Data/Validate Character Data", priority = 32)]
        public static void ValidateMenu()
        {
            var db = AssetDatabase.LoadAssetAtPath<CharacterDatabase>(DatabasePath);
            if (db == null)
            {
                Debug.LogError($"[Data] {DatabasePath} not found. Run 'Build Character Data' first.");
                return;
            }
            var problems = db.Validate();
            if (problems.Count == 0) Debug.Log($"[Data] Character data OK: {db.Races.Count} races, {db.Classes.Count} classes, {db.Parts.Count} parts.", db);
            foreach (var p in problems) Debug.LogError("[Data] " + p, db);
        }

        public static CharacterDatabase Build(bool overwrite)
        {
            ProjectSetup.EnsureFolders();
            foreach (var f in new[] { RacesFolder, PassivesFolder, ClassesFolder, PartsFolder })
                ProjectSetup.CreateFolderRecursive(f);

            var material = GetOrCreatePlaceholderMaterial();
            var races = BuildRaces(overwrite);
            var classes = BuildClasses(overwrite);
            var parts = BuildParts(overwrite);

            var db = AssetDatabase.LoadAssetAtPath<CharacterDatabase>(DatabasePath);
            bool created = db == null;
            if (created)
            {
                db = ScriptableObject.CreateInstance<CharacterDatabase>();
                AssetDatabase.CreateAsset(db, DatabasePath);
            }

            if (created || overwrite)
            {
                db.EditorInit(races, classes, parts, HairPalette, EyePalette, OutfitPalette, material);
            }
            else
            {
                // Keep the user's lists and order; only add seed assets that are missing.
                var so = new SerializedObject(db);
                AppendMissing(so.FindProperty("_races"), races);
                AppendMissing(so.FindProperty("_classes"), classes);
                AppendMissing(so.FindProperty("_parts"), parts);
                var mat = so.FindProperty("_placeholderMaterial");
                if (mat.objectReferenceValue == null) mat.objectReferenceValue = material;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();

            var problems = db.Validate();
            foreach (var p in problems) Debug.LogWarning("[Data] " + p, db);
            Debug.Log($"[Data] Character data ready ({(overwrite ? "reset to defaults" : "missing assets created")}): {DatabasePath}", db);
            return db;
        }

        private static void AppendMissing<T>(SerializedProperty list, List<T> assets) where T : Object
        {
            var existing = new HashSet<Object>();
            for (int i = 0; i < list.arraySize; i++) existing.Add(list.GetArrayElementAtIndex(i).objectReferenceValue);
            foreach (var a in assets)
            {
                if (existing.Contains(a)) continue;
                list.arraySize++;
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = a;
            }
        }

        /// <summary>Loads the asset, or creates it. <paramref name="init"/> runs for new assets, or always when overwriting.</summary>
        private static T Seed<T>(string path, bool overwrite, System.Action<T> init) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            bool created = asset == null;
            if (created)
            {
                asset = ScriptableObject.CreateInstance<T>();
                init(asset);
                AssetDatabase.CreateAsset(asset, path);
            }
            else if (overwrite)
            {
                init(asset);
                EditorUtility.SetDirty(asset);
            }
            return asset;
        }

        // ───────────────────────── Races (GDD 3.1) ─────────────────────────
        // Base stats stay within ±20% of the race average (checked by RaceBalance).

        private static List<RaceDefinition> BuildRaces(bool overwrite)
        {
            var human = Passive(overwrite, "human_prosperity", "Prosperity", "+10% EXP and Gold gained.", PassiveKind.ExpAndGoldBonus, 0.10f);
            var elf = Passive(overwrite, "elf_keen_eye", "Keen Eye", "+15% attack range with ranged weapons.", PassiveKind.RangedRangeBonus, 0.15f);
            var dwarf = Passive(overwrite, "dwarf_demolitionist", "Demolitionist", "+20% explosion and area damage.", PassiveKind.AreaDamageBonus, 0.20f);
            var orc = Passive(overwrite, "orc_bloodlust", "Bloodlust", "Recover a little HP (2% of max) whenever you destroy a target.", PassiveKind.HealOnKill, 0.02f);

            return new List<RaceDefinition>
            {
                Race(overwrite, "human", "Human", "Balanced in every way. Adaptable and resourceful.",
                    new StatBlock(100f, 10f, 5.0f, 1.00f, 10f, 0.05f), human,
                    Colors("#F6D7B0", "#EAC086", "#D1A374", "#A67B5B", "#7D5A44", "#4E3629"), true, Vector3.one,
                    new PrimitivePiece[0]),
                Race(overwrite, "elf", "Elf", "Fast and far-sighted, but frail.",
                    new StatBlock(85f, 9f, 5.6f, 1.10f, 10f, 0.06f), elf,
                    Colors("#FBE6D4", "#F0D5C0", "#E2C9B5", "#CFE3D4", "#D9D3EA"), false, new Vector3(0.95f, 1.06f, 0.95f),
                    new[]
                    {
                        P(PrimitiveType.Capsule, PartAnchor.Head, new Vector3(0.33f, 0.08f, -0.02f), new Vector3(0.05f, 0.14f, 0.05f), PieceTint.Skin, new Vector3(0f, 0f, -55f)),
                        P(PrimitiveType.Capsule, PartAnchor.Head, new Vector3(-0.33f, 0.08f, -0.02f), new Vector3(0.05f, 0.14f, 0.05f), PieceTint.Skin, new Vector3(0f, 0f, 55f)),
                    }),
                Race(overwrite, "dwarf", "Dwarf", "Sturdy and heavily armored, but slow.",
                    new StatBlock(120f, 11.5f, 4.4f, 0.90f, 10f, 0.05f), dwarf,
                    Colors("#F1C9A5", "#E0AC69", "#C68642", "#8D5524"), true, new Vector3(1.12f, 0.86f, 1.12f),
                    new[]
                    {
                        P(PrimitiveType.Sphere, PartAnchor.Head, new Vector3(0f, -0.04f, 0.31f), Vector3.one * 0.1f, PieceTint.Skin),
                    }),
                Race(overwrite, "orc", "Orc", "Hits hard, but thin-skinned armor.",
                    new StatBlock(105f, 8f, 5.0f, 0.95f, 12f, 0.05f), orc,
                    Colors("#8DB255", "#6E9442", "#557A36", "#7A8C5A", "#9C8E5A"), true, new Vector3(1.12f, 1.08f, 1.12f),
                    new[]
                    {
                        P(PrimitiveType.Cube, PartAnchor.Head, new Vector3(0.08f, -0.15f, 0.27f), new Vector3(0.04f, 0.08f, 0.04f), PieceTint.Fixed, fixedColor: Hex("#F2EBD3")),
                        P(PrimitiveType.Cube, PartAnchor.Head, new Vector3(-0.08f, -0.15f, 0.27f), new Vector3(0.04f, 0.08f, 0.04f), PieceTint.Fixed, fixedColor: Hex("#F2EBD3")),
                    }),
            };
        }

        private static PassiveEffect Passive(bool overwrite, string id, string name, string desc, PassiveKind kind, float value) =>
            Seed<PassiveEffect>($"{PassivesFolder}/Passive_{id}.asset", overwrite, a => a.EditorInit(id, name, desc, kind, value));

        private static RaceDefinition Race(bool overwrite, string id, string name, string desc, StatBlock stats, PassiveEffect passive,
            Color[] skin, bool facialHair, Vector3 scale, PrimitivePiece[] features) =>
            Seed<RaceDefinition>($"{RacesFolder}/Race_{id}.asset", overwrite,
                a => a.EditorInit(id, name, desc, stats, passive, skin, facialHair, scale, features));

        // ───────────────────────── Classes (GDD 3.2) ─────────────────────────
        // Multiplier order: HP, Armor, Move, AtkSpeed, Damage, Crit, Range(×). Flat range in metres.
        // Melee classes get more HP/Armor to make up for closing in.

        private static List<ClassDefinition> BuildClasses(bool overwrite)
        {
            return new List<ClassDefinition>
            {
                Class(overwrite, "brawler", "Brawler", "Very fast 3-hit punch combos with high critical chance.",
                    WeaponType.Fists, CombatRange.Melee, new StatBlock(1.10f, 1.10f, 1.05f, 1.60f, 0.60f, 2.0f, 1f), 1.2f,
                    new[] { "Combo", "Iron Body", "Chi" }, FistsPieces()),
                Class(overwrite, "swordsman", "Swordsman", "Balanced sword slashes in a wide arc in front.",
                    WeaponType.Sword, CombatRange.Melee, new StatBlock(1.15f, 1.15f, 1.00f, 1.00f, 1.00f, 1.0f, 1f), 1.8f,
                    new[] { "Blade Dance", "Guardian", "Sword Aura" }, SwordPieces()),
                Class(overwrite, "crusher", "Crusher", "Slow, heavy ground slams that stun.",
                    WeaponType.Mace, CombatRange.Melee, new StatBlock(1.25f, 1.25f, 0.95f, 0.60f, 1.70f, 0.8f, 1f), 2.0f,
                    new[] { "Earthshaker", "Bulwark", "Holy Smite" }, MacePieces()),
                Class(overwrite, "mage", "Mage", "Magic bolts with a small area of effect.",
                    WeaponType.Staff, CombatRange.Long, new StatBlock(0.85f, 0.80f, 1.00f, 0.80f, 1.30f, 1.0f, 1f), 7f,
                    new[] { "Fire", "Frost", "Arcane" }, StaffPieces()),
                Class(overwrite, "lasher", "Lasher", "Sweeping whip lashes that hit several targets, pull and slow.",
                    WeaponType.Whip, CombatRange.Mid, new StatBlock(1.00f, 0.95f, 1.00f, 0.90f, 0.90f, 1.0f, 1f), 4f,
                    new[] { "Chain", "Venom", "Beast Tamer" }, WhipPieces()),
                Class(overwrite, "archer", "Archer", "Precise single-target shots from very far away.",
                    WeaponType.Bow, CombatRange.Long, new StatBlock(0.80f, 0.80f, 1.05f, 0.90f, 1.20f, 1.5f, 1f), 10f,
                    new[] { "Sniper", "Multishot", "Trapper" }, BowPieces()),
                Class(overwrite, "gunner", "Gunner", "Fires in bursts, then reloads.",
                    WeaponType.Gun, CombatRange.Long, new StatBlock(0.90f, 0.90f, 1.00f, 1.50f, 0.70f, 1.0f, 1f), 7f,
                    new[] { "Gunslinger", "Demolition", "Engineer" }, GunPieces()),
            };
        }

        private static ClassDefinition Class(bool overwrite, string id, string name, string desc, WeaponType weapon, CombatRange range,
            StatBlock multiplier, float attackRange, string[] branches, PrimitivePiece[] weaponPieces) =>
            Seed<ClassDefinition>($"{ClassesFolder}/Class_{id}.asset", overwrite,
                a => a.EditorInit(id, name, desc, weapon, range, multiplier,
                    new StatBlock(0f, 0f, 0f, 0f, 0f, 0f, attackRange), branches, weaponPieces));

        private static readonly Color Steel = new Color(0.78f, 0.81f, 0.86f);
        private static readonly Color DarkSteel = new Color(0.45f, 0.47f, 0.52f);
        private static readonly Color Wood = new Color(0.48f, 0.32f, 0.19f);
        private static readonly Color Gold = new Color(0.79f, 0.64f, 0.15f);

        private static PrimitivePiece[] FistsPieces() => new[]
        {
            P(PrimitiveType.Sphere, PartAnchor.HandRight, Vector3.zero, Vector3.one * 0.2f, PieceTint.Fixed, fixedColor: DarkSteel),
            P(PrimitiveType.Sphere, PartAnchor.HandLeft, Vector3.zero, Vector3.one * 0.2f, PieceTint.Fixed, fixedColor: DarkSteel),
            P(PrimitiveType.Cube, PartAnchor.HandRight, new Vector3(0f, -0.04f, 0.08f), new Vector3(0.16f, 0.05f, 0.05f), PieceTint.Fixed, fixedColor: Steel),
            P(PrimitiveType.Cube, PartAnchor.HandLeft, new Vector3(0f, -0.04f, 0.08f), new Vector3(0.16f, 0.05f, 0.05f), PieceTint.Fixed, fixedColor: Steel),
        };

        private static PrimitivePiece[] SwordPieces() => new[]
        {
            P(PrimitiveType.Cube, PartAnchor.HandRight, new Vector3(0f, 0f, 0.42f), new Vector3(0.06f, 0.02f, 0.62f), PieceTint.Fixed, fixedColor: Steel),
            P(PrimitiveType.Cube, PartAnchor.HandRight, new Vector3(0f, 0f, 0.09f), new Vector3(0.24f, 0.04f, 0.05f), PieceTint.Fixed, fixedColor: Gold),
            P(PrimitiveType.Cube, PartAnchor.HandRight, new Vector3(0f, 0f, -0.01f), new Vector3(0.045f, 0.045f, 0.15f), PieceTint.Fixed, fixedColor: Wood),
        };

        private static PrimitivePiece[] MacePieces() => new[]
        {
            P(PrimitiveType.Cylinder, PartAnchor.HandRight, new Vector3(0f, 0f, 0.2f), new Vector3(0.05f, 0.3f, 0.05f), PieceTint.Fixed, new Vector3(90f, 0f, 0f), Wood),
            P(PrimitiveType.Sphere, PartAnchor.HandRight, new Vector3(0f, 0f, 0.52f), Vector3.one * 0.27f, PieceTint.Fixed, fixedColor: DarkSteel),
            P(PrimitiveType.Cube, PartAnchor.HandRight, new Vector3(0f, 0f, 0.52f), Vector3.one * 0.2f, PieceTint.Fixed, new Vector3(45f, 45f, 0f), Steel),
        };

        private static PrimitivePiece[] StaffPieces() => new[]
        {
            P(PrimitiveType.Cylinder, PartAnchor.HandRight, new Vector3(0f, 0f, 0.25f), new Vector3(0.045f, 0.62f, 0.045f), PieceTint.Fixed, new Vector3(90f, 0f, 0f), Wood),
            P(PrimitiveType.Sphere, PartAnchor.HandRight, new Vector3(0f, 0f, 0.92f), Vector3.one * 0.17f, PieceTint.Fixed, fixedColor: new Color(0.5f, 0.83f, 1f)),
        };

        private static PrimitivePiece[] WhipPieces()
        {
            var leather = new Color(0.35f, 0.23f, 0.13f);
            return new[]
            {
                P(PrimitiveType.Cylinder, PartAnchor.HandRight, new Vector3(0f, 0f, 0.08f), new Vector3(0.045f, 0.1f, 0.045f), PieceTint.Fixed, new Vector3(90f, 0f, 0f), Wood),
                P(PrimitiveType.Capsule, PartAnchor.HandRight, new Vector3(0f, -0.1f, 0.2f), new Vector3(0.03f, 0.08f, 0.03f), PieceTint.Fixed, new Vector3(-30f, 0f, 0f), leather),
                P(PrimitiveType.Capsule, PartAnchor.HandRight, new Vector3(0f, -0.24f, 0.26f), new Vector3(0.03f, 0.08f, 0.03f), PieceTint.Fixed, new Vector3(-15f, 0f, 0f), leather),
                P(PrimitiveType.Capsule, PartAnchor.HandRight, new Vector3(0f, -0.39f, 0.29f), new Vector3(0.03f, 0.08f, 0.03f), PieceTint.Fixed, fixedColor: leather),
                P(PrimitiveType.Capsule, PartAnchor.HandRight, new Vector3(0f, -0.54f, 0.29f), new Vector3(0.025f, 0.08f, 0.025f), PieceTint.Fixed, fixedColor: leather),
            };
        }

        private static PrimitivePiece[] BowPieces() => new[]
        {
            P(PrimitiveType.Cube, PartAnchor.HandLeft, new Vector3(0f, 0.24f, 0.07f), new Vector3(0.04f, 0.4f, 0.04f), PieceTint.Fixed, new Vector3(-15f, 0f, 0f), Wood),
            P(PrimitiveType.Cube, PartAnchor.HandLeft, new Vector3(0f, -0.24f, 0.07f), new Vector3(0.04f, 0.4f, 0.04f), PieceTint.Fixed, new Vector3(15f, 0f, 0f), Wood),
            P(PrimitiveType.Cube, PartAnchor.HandLeft, new Vector3(0f, 0f, 0.02f), new Vector3(0.06f, 0.12f, 0.06f), PieceTint.Fixed, fixedColor: Gold),
            P(PrimitiveType.Cube, PartAnchor.HandLeft, new Vector3(0f, 0f, -0.02f), new Vector3(0.01f, 0.86f, 0.01f), PieceTint.Fixed, fixedColor: Color.white),
        };

        private static PrimitivePiece[] GunPieces() => new[]
        {
            P(PrimitiveType.Cube, PartAnchor.HandRight, new Vector3(0f, -0.14f, 0.04f), new Vector3(0.08f, 0.28f, 0.1f), PieceTint.Fixed, fixedColor: DarkSteel),
            P(PrimitiveType.Cylinder, PartAnchor.HandRight, new Vector3(0f, -0.33f, 0.04f), new Vector3(0.045f, 0.06f, 0.045f), PieceTint.Fixed, fixedColor: new Color(0.15f, 0.15f, 0.17f)),
            P(PrimitiveType.Cube, PartAnchor.HandRight, new Vector3(0f, -0.02f, -0.05f), new Vector3(0.06f, 0.06f, 0.12f), PieceTint.Fixed, fixedColor: Wood),
        };

        // ───────────────────────── Appearance parts (GDD 3.1) ─────────────────────────
        // Placeholder chibi built from primitives. Head radius 0.31 at the Head anchor; face looks along +Z.

        private static List<AppearancePartDefinition> BuildParts(bool overwrite)
        {
            var list = new List<AppearancePartDefinition>
            {
                Part(overwrite, "body_slim", "Slim", AppearanceSlot.Body, BodyPieces(0.46f, 0.36f, 0.11f, 0.17f, 0.15f, 0.12f)),
                Part(overwrite, "body_broad", "Broad", AppearanceSlot.Body, BodyPieces(0.58f, 0.44f, 0.14f, 0.2f, 0.17f, 0.15f)),

                Part(overwrite, "face_round", "Round Eyes", AppearanceSlot.Face, Face(Eyes(0.09f, 0.09f, 0.02f))),
                Part(overwrite, "face_calm", "Calm", AppearanceSlot.Face, Face(Eyes(0.1f, 0.035f, 0.01f))),
                Part(overwrite, "face_bright", "Bright", AppearanceSlot.Face, Face(Eyes(0.12f, 0.12f, 0.03f),
                    P(PrimitiveType.Sphere, PartAnchor.Head, new Vector3(0.08f, 0.07f, 0.31f), Vector3.one * 0.035f, PieceTint.Fixed, fixedColor: Color.white),
                    P(PrimitiveType.Sphere, PartAnchor.Head, new Vector3(-0.14f, 0.07f, 0.29f), Vector3.one * 0.035f, PieceTint.Fixed, fixedColor: Color.white))),
                Part(overwrite, "face_fierce", "Fierce", AppearanceSlot.Face, Face(Eyes(0.08f, 0.07f, 0.02f),
                    P(PrimitiveType.Cube, PartAnchor.Head, new Vector3(0.1f, 0.1f, 0.28f), new Vector3(0.13f, 0.03f, 0.04f), PieceTint.Hair, new Vector3(0f, 0f, 15f)),
                    P(PrimitiveType.Cube, PartAnchor.Head, new Vector3(-0.1f, 0.1f, 0.28f), new Vector3(0.13f, 0.03f, 0.04f), PieceTint.Hair, new Vector3(0f, 0f, -15f)))),

                Part(overwrite, "hair_short", "Short", AppearanceSlot.Hair, Hair()),
                Part(overwrite, "hair_spiky", "Spiky", AppearanceSlot.Hair, Hair(
                    P(PrimitiveType.Cube, PartAnchor.Head, new Vector3(0f, 0.33f, 0f), Vector3.one * 0.15f, PieceTint.Hair, new Vector3(45f, 45f, 0f)),
                    P(PrimitiveType.Cube, PartAnchor.Head, new Vector3(0.13f, 0.29f, -0.06f), Vector3.one * 0.13f, PieceTint.Hair, new Vector3(45f, 20f, 30f)),
                    P(PrimitiveType.Cube, PartAnchor.Head, new Vector3(-0.13f, 0.29f, -0.06f), Vector3.one * 0.13f, PieceTint.Hair, new Vector3(45f, -20f, -30f)))),
                Part(overwrite, "hair_long", "Long", AppearanceSlot.Hair, Hair(
                    P(PrimitiveType.Cube, PartAnchor.Head, new Vector3(0f, -0.15f, -0.2f), new Vector3(0.56f, 0.55f, 0.18f), PieceTint.Hair))),
                Part(overwrite, "hair_ponytail", "Ponytail", AppearanceSlot.Hair, Hair(
                    P(PrimitiveType.Capsule, PartAnchor.Head, new Vector3(0f, -0.05f, -0.38f), new Vector3(0.13f, 0.2f, 0.13f), PieceTint.Hair, new Vector3(-30f, 0f, 0f)))),
                Part(overwrite, "hair_mohawk", "Mohawk", AppearanceSlot.Hair, new[]
                {
                    P(PrimitiveType.Cube, PartAnchor.Head, new Vector3(0f, 0.28f, -0.03f), new Vector3(0.1f, 0.16f, 0.6f), PieceTint.Hair),
                }),
                Part(overwrite, "hair_bun", "Bun", AppearanceSlot.Hair, Hair(
                    P(PrimitiveType.Sphere, PartAnchor.Head, new Vector3(0f, 0.36f, -0.08f), Vector3.one * 0.24f, PieceTint.Hair))),

                Part(overwrite, "facialhair_full", "Full Beard", AppearanceSlot.FacialHair, new[]
                {
                    P(PrimitiveType.Sphere, PartAnchor.Head, new Vector3(0f, -0.2f, 0.12f), new Vector3(0.46f, 0.32f, 0.34f), PieceTint.Hair),
                }),
                Part(overwrite, "facialhair_goatee", "Goatee", AppearanceSlot.FacialHair, new[]
                {
                    P(PrimitiveType.Capsule, PartAnchor.Head, new Vector3(0f, -0.27f, 0.24f), new Vector3(0.09f, 0.07f, 0.09f), PieceTint.Hair),
                }),
                Part(overwrite, "facialhair_mustache", "Mustache", AppearanceSlot.FacialHair, new[]
                {
                    P(PrimitiveType.Cube, PartAnchor.Head, new Vector3(0f, -0.08f, 0.29f), new Vector3(0.24f, 0.05f, 0.06f), PieceTint.Hair),
                }),
            };
            return list;
        }

        private static AppearancePartDefinition Part(bool overwrite, string id, string name, AppearanceSlot slot, PrimitivePiece[] pieces) =>
            Seed<AppearancePartDefinition>($"{PartsFolder}/Part_{id}.asset", overwrite,
                a => a.EditorInit(id, name, slot, new string[0], pieces));

        private const float HipX = 0.12f; // must match CharacterAppearance placeholder rig
        private const float HipY = 0.34f;

        private static PrimitivePiece[] BodyPieces(float torsoWidth, float torsoDepth, float legX, float legSize, float handSize, float armSize) => new[]
        {
            P(PrimitiveType.Sphere, PartAnchor.Head, Vector3.zero, Vector3.one * 0.62f, PieceTint.Skin),
            P(PrimitiveType.Capsule, PartAnchor.Torso, Vector3.zero, new Vector3(torsoWidth, 0.3f, torsoDepth), PieceTint.Outfit),
            P(PrimitiveType.Cube, PartAnchor.Torso, new Vector3(0f, -0.12f, 0f), new Vector3(torsoWidth + 0.02f, 0.07f, torsoDepth + 0.02f), PieceTint.OutfitDark),
            // Legs hang from the hip anchors (y 0.34, x ±0.12) so the run cycle can swing them.
            P(PrimitiveType.Capsule, PartAnchor.LegRight, new Vector3(legX - HipX, legSize - HipY, 0f), Vector3.one * legSize, PieceTint.OutfitDark),
            P(PrimitiveType.Capsule, PartAnchor.LegLeft, new Vector3(HipX - legX, legSize - HipY, 0f), Vector3.one * legSize, PieceTint.OutfitDark),
            P(PrimitiveType.Capsule, PartAnchor.ArmRight, new Vector3(0f, -0.16f, 0.03f), new Vector3(armSize, 0.15f, armSize), PieceTint.Outfit),
            P(PrimitiveType.Capsule, PartAnchor.ArmLeft, new Vector3(0f, -0.16f, 0.03f), new Vector3(armSize, 0.15f, armSize), PieceTint.Outfit),
            P(PrimitiveType.Sphere, PartAnchor.HandRight, Vector3.zero, Vector3.one * handSize, PieceTint.Skin),
            P(PrimitiveType.Sphere, PartAnchor.HandLeft, Vector3.zero, Vector3.one * handSize, PieceTint.Skin),
        };

        private static PrimitivePiece[] Eyes(float width, float height, float y) => new[]
        {
            P(PrimitiveType.Sphere, PartAnchor.Head, new Vector3(0.11f, y, 0.27f), new Vector3(width, height, 0.06f), PieceTint.Eyes),
            P(PrimitiveType.Sphere, PartAnchor.Head, new Vector3(-0.11f, y, 0.27f), new Vector3(width, height, 0.06f), PieceTint.Eyes),
        };

        private static PrimitivePiece[] Face(PrimitivePiece[] eyes, params PrimitivePiece[] extra)
        {
            var mouth = P(PrimitiveType.Cube, PartAnchor.Head, new Vector3(0f, -0.11f, 0.285f), new Vector3(0.08f, 0.02f, 0.02f),
                PieceTint.Fixed, fixedColor: new Color(0.35f, 0.15f, 0.15f));
            var list = new List<PrimitivePiece>(eyes) { mouth };
            list.AddRange(extra);
            return list.ToArray();
        }

        /// <summary>Hair cap covering the top/back of the head, plus extra pieces.</summary>
        private static PrimitivePiece[] Hair(params PrimitivePiece[] extra)
        {
            var list = new List<PrimitivePiece>
            {
                P(PrimitiveType.Sphere, PartAnchor.Head, new Vector3(0f, 0.1f, -0.07f), new Vector3(0.66f, 0.56f, 0.66f), PieceTint.Hair),
            };
            list.AddRange(extra);
            return list.ToArray();
        }

        // ───────────────────────── Palettes ─────────────────────────

        private static readonly Color[] HairPalette = Colors("#2B2B2B", "#5A3825", "#8B5A2B", "#C68E3F", "#E6C36A", "#D9D9D9", "#B0302A", "#3E6FB0");
        private static readonly Color[] EyePalette = Colors("#3B2A1E", "#4A7BB7", "#3F8F4E", "#8A6A2F", "#8E44AD", "#C0392B");
        private static readonly Color[] OutfitPalette = Colors("#C0392B", "#2E86C1", "#27AE60", "#8E44AD", "#E67E22", "#34495E", "#F1C40F", "#ECF0F1");

        // ───────────────────────── Helpers ─────────────────────────

        private static PrimitivePiece P(PrimitiveType shape, PartAnchor anchor, Vector3 pos, Vector3 scale, PieceTint tint,
            Vector3 rotation = default, Color fixedColor = default) =>
            new PrimitivePiece(shape, anchor, pos, scale, tint, rotation, fixedColor);

        private static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;

        private static Color[] Colors(params string[] hex)
        {
            var result = new Color[hex.Length];
            for (int i = 0; i < hex.Length; i++) result[i] = Hex(hex[i]);
            return result;
        }

        private static Material GetOrCreatePlaceholderMaterial()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(PlaceholderMaterialPath);
            if (mat != null) return mat;
            var shader = Shader.Find("Universal Render Pipeline/Simple Lit");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            mat = new Material(shader) { name = "M_CharacterPart", enableInstancing = true };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.2f);
            AssetDatabase.CreateAsset(mat, PlaceholderMaterialPath);
            return mat;
        }
    }
}
