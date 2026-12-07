# CLAUDE.md — Realm Wardens (ชื่อชั่วคราว)

## 1. ภาพรวมโปรเจกต์
เกมมือถือ **idle-arcade RPG แบบ 3D** — ผู้เล่นสร้างตัวละคร (เผ่า × คลาส) ตะลุยทำลายป้อมศัตรู สะสม Essence Weapon และสู้บอสสุ่ม

> **รายละเอียดการออกแบบเกมทั้งหมดอยู่ใน `docs/GDD.md`** (สไตล์ภาพ, เผ่า, คลาส, skill tree, อาวุธ, Essence, บอส, economy)
> - อ่าน GDD ส่วนที่เกี่ยวข้องก่อนเริ่มงานทุก phase
> - GDD คือแหล่งความจริงด้าน design; CLAUDE.md คือแหล่งความจริงด้านเทคนิค
> - ถ้า GDD กับโค้ดขัดกัน หรือ GDD ไม่ระบุ → ถามผู้ใช้ ห้ามเดาเอง
> - ห้ามแก้ GDD เอง เว้นแต่ผู้ใช้สั่ง (เมื่อแก้ ให้เพิ่มบรรทัดใน Change Log ของ GDD)

- แพลตฟอร์ม: iOS (หลัก), Android — Portrait
- เป้าหมายประสิทธิภาพ: 60 fps บน iPhone 12 ขึ้นไป, draw calls < 150, tris บนจอ < 150k

## 2. Tech Stack (ห้ามเปลี่ยนโดยไม่ถาม)
- **Unity 6 (6000.x LTS) + URP** (Universal Render Pipeline, Mobile renderer asset)
- C# 9+, .NET Standard 2.1
- Input System (new) สำหรับ virtual joystick
- Cinemachine 3 สำหรับกล้อง
- **Animator แบบ Humanoid rig** (ใช้ animation ร่วมกันทุกเผ่า ผ่าน Avatar retargeting)
  base controller เดียว + **Animator Override Controller ต่อคลาส** (ท่ายืน/วิ่ง/โจมตี/สกิล ตามอาวุธ)
- Animation Rigging package (aim IK ให้มือเล็งเป้า, foot IK)
- DOTween (ถ้าต้องการ tween UI), TextMeshPro
- ScriptableObject สำหรับข้อมูลเกมทั้งหมด (data-driven)
- โมเดลทำใน Blender → export FBX (scale 1, +Y up, apply transforms)
  ตัวละครทุกเผ่าใช้ **skeleton มาตรฐานเดียวกัน** (ชื่อกระดูกแบบ Humanoid/Mixamo-compatible)
- ยังไม่ใส่ IAP, Ads, Analytics จนกว่าจะถึง Phase 7

## 3. โครงสร้างโฟลเดอร์
```
Assets/_Project/
  Art/ (Characters/<Race>, Weapons/<WeaponType>, Gear, Environment, Materials, Textures, Shaders, VFX,
       Animations/<Class>)
  Prefabs/ (Player, Gear, Enemies, Projectiles, UI, Environment)
  Scenes/ (Boot, CharacterCreation, Hub, Gameplay, Sandbox)
  Scripts/
    Core/        (ไม่อ้าง UnityEngine — noEngineReferences) Events/EventBus, Services/ServiceLocator,
                  Pooling/Pool, Save/(SaveSystem, FileSaveStorage, GameSaveData, Migrations/), Randomness/(SeededRandom, StableHash),
                  Stats/(StatBlock, StatModifier, StatCalculator, RaceBalance), Movement/(JoystickMath, MovementMath),
                  Character/(CharacterProfile, CharacterCatalog, CharacterProfileValidator, CharacterCreationFlow,
                             CharacterNameRules, AppearanceRandomizer, ColorHex, WeaponType, PassiveKind),
                  Combat/(DamageCalculator, Health, StatusEffectSet, AttackPattern, AttackCycle, TargetMath,
                          RacePassiveRules, Team/TeamRules, TargetCategory, DamageInfo, DamageResult, CombatTuningValues)
    Bootstrap/   (GameBootstrap, BootSceneLoader, UnityJsonSerializer, GameObjectPool, PooledObject)
    Character/   (CharacterAppearance, PlaceholderRigAnimator, RaceDefinition, AppearancePartDefinition, PassiveEffect, PrimitivePiece)
                  — CharacterProfile / WeaponType / StatCalculator อยู่ใน Core เพื่อให้ test นอก Unity ได้
    Classes/     (ClassDefinition (+ ComputeStats), BasicAttack, ClassAnimatorBinder)
    Skills/      (SkillDefinition, SkillEffect + Effects/, Projectile, SkillContext, SkillCaster, Cooldowns, StatusEffects,
                  SkillTreeDefinition, SkillNode, SkillAllocation, SkillTreeValidator)
    Creation/    (CharacterCreationController, RaceSelectView, ClassSelectView, CustomizeView, NameView, ConfirmView,
                  PreviewStage, OptionList, OptionCycler, StatBar)
    Player/      (PlayerCharacterLoader, PlayerController, PlayerAnimator, PlayerAnimatorParams, GearSlotManager, BoneSockets)
    Gear/        (GearBase, Targeting, Projectile, GearDefinition, GearInstance)
    Loot/        (LootTable, LootRoller, PityCounter, CraftingRecipe, ForgeService)
    Essence/     (EssenceDefinition, EssenceClassVariant, EssenceMastery, EssenceDropRules,
                  WeaknessRule, EssenceBond, EssenceTransfer, EssenceCodex)
    Enemies/     (EnemyDefinition, EnemyUnit, EnemyFortress, EnemyAI, EnemySpawner, Destructible, NavMeshRuntimeBaker, Sealbreaker)
    Boss/        (BossGenerator, BossGenerationRules, BossAffix, BossController, BossPhase,
                  BossNameTable, BossHealthBarUI)
    Combat/      (IDamageable, ITargetable, ICombatant, HealthComponent, TargetRegistry, CombatEvents, CombatTuning,
                  CombatServices, PrefabPools, DamageNumbers, WorldHealthBar)
    Progression/ (Inventory, MergeSystem, LevelUpSystem, Currency, CharacterLevel)
    World/       (ZoneManager, Portal, LevelModifier)
    UI/          (HUD, FloatingJoystick, SkillButtons, SkillTreeView, Minimap, Popups, Wardrobe, ForgeView,
                  EssenceRevealPopup, CodexView)
    Data/        (CharacterDatabase — registry ของ race/class/part ค้นด้วย id; SO รวมอื่น ๆ)
  Data/ (Races, Classes, Skills/<Class>, SkillTrees, AppearanceParts, Gear, Loot, Recipes, Essences, Enemies, Bosses/Affixes, Zones)
  Settings/ (URP assets, Input actions)
Assets/Editor/   (scene/prefab builder scripts)
Assets/Tests/    (EditMode = logic ล้วน รันได้ทั้ง Unity และ tools/CoreTests, EditModeUnity = ต้องใช้ Unity เช่น JsonUtility, PlayMode)
tools/CoreTests/ (รัน Core + EditMode tests นอก Unity ด้วย dotnet — มี NUnit shim, ไม่ต้องใช้ NuGet)
docs/            (GDD.md, CHANGELOG.md)
```

## 4. Coding Conventions
- **Core services ที่มีแล้ว (Phase 0):** เข้าถึงผ่าน `ServiceLocator.Global.Get<T>()` ใน Awake/Start แล้ว cache ไว้
  - `EventBus` — event เป็น `readonly struct`
  - `SaveSystem<GameSaveData>` — เพิ่ม field ใน `GameSaveData` แล้วต้อง bump `GameSaveData.CurrentVersion`
    (`GameBootstrap.SaveVersion` อ่านค่านี้) + เขียน `ISaveMigration` แล้วเพิ่มใน `GameSaveMigrations.All`
  - `GameBootstrap` สร้างตัวเองอัตโนมัติก่อนโหลด scene แรก → กด Play ได้ทุก scene
  - การสุ่มที่ต้องทำซ้ำได้ใช้ `SeededRandom` + `StableHash` เท่านั้น (ห้าม `System.Random`, `UnityEngine.Random`, `string.GetHashCode`)
- หนึ่ง class ต่อหนึ่งไฟล์, namespace `RealmWardens.<Folder>`
- ใช้ `[SerializeField] private` แทน public field
- โค้ดที่ใช้ package (Input System, Cinemachine, AI Navigation) ต้องครอบด้วย `#if RW_INPUT_SYSTEM` / `#if RW_CINEMACHINE` / `#if RW_AI_NAVIGATION`
  (versionDefines ใน asmdef) เพื่อให้โปรเจกต์ใหม่ที่ยังไม่ติดตั้ง package คอมไพล์ได้และเมนู Setup ยังใช้ได้
- ห้ามใช้ `GameObject.Find`, `FindObjectOfType` ใน runtime loop
- ห้าม `Instantiate`/`Destroy` ระหว่างต่อสู้ → ใช้ `ObjectPool<T>`
- ใช้ interface `IDamageable`, `ITargetable` แยก logic จาก MonoBehaviour
- Balance ทุกค่าอยู่ใน ScriptableObject ห้าม hardcode ตัวเลข
- **Stat calculation แยกเป็น pure C#** (`StatCalculator`: race + class + level + skill nodes + gear + passives) เพื่อ test ได้
- Skill tree logic (เงื่อนไขปลดล็อก, ลง/คืนแต้ม, respec) เป็น pure C# และมี test ครบ
- Loot/Essence logic (ทอย, pity, กันซ้ำ, transfer, merge ที่มี Essence) เป็น pure C# รับ seed และมี test ครบ
- พลัง Essence ต้องสร้างจาก `SkillEffect` เดียวกับระบบสกิล (Awakening = Buff + override controller ชั่วคราว)
- สกิลใหม่ต้องสร้างจากการประกอบ `SkillEffect` ก่อน เขียน effect type ใหม่เฉพาะเมื่อประกอบไม่ได้จริง
- อ้างเผ่า/ชิ้นส่วนด้วย **string id คงที่** ใน save file ไม่ใช้ asset reference ตรง ๆ (กันเซฟพังเมื่อย้ายไฟล์)
- Event ระหว่างระบบผ่าน `EventBus` หรือ C# events
- เขียน EditMode test สำหรับ logic ล้วน (damage calc, stat calc, merge, level up, save/load profile)

## 5. ข้อจำกัดของการทำงานใน Claude Code
- Claude Code **เปิด Unity Editor ไม่ได้** → การตั้งค่า scene/prefab ทั้งหมดทำผ่าน **Editor script** (`Assets/Editor/Builders/*.cs`) ที่มีเมนู `Tools/RealmWardens/Build ...` ให้ผู้ใช้กดครั้งเดียว
- ห้ามแก้ไฟล์ `.unity`, `.prefab`, `.asset` ด้วยมือ (YAML) ยกเว้นจำเป็นจริงและแจ้งก่อน
- ตัวละครชั่วคราว: ใช้ capsule + primitive ประกอบเป็นหัว/ตัว ย้อมสีตามเผ่า หรือใช้ humanoid asset ที่ผู้ใช้นำมาใส่เอง
  ระบบ appearance ต้องทำงานได้ทั้งกับ placeholder และโมเดลจริง (สลับผ่าน `AppearancePartDefinition`)
- ทุกครั้งที่จบงาน ให้สรุป: ไฟล์ที่เพิ่ม/แก้, ขั้นตอนที่ผู้ใช้ต้องทำใน Editor, วิธีทดสอบ
- ใช้ `.gitignore` ของ Unity มาตรฐาน + Git LFS สำหรับ `*.fbx, *.png, *.psd, *.wav, *.blend`

## 6. Roadmap (ทำทีละ Phase ห้ามข้าม)
### Phase 0 — Setup  ✅ โค้ดเสร็จแล้ว (2026-12-06) — รอตรวจใน Unity Editor
- โครงโฟลเดอร์, `.gitignore`, `.gitattributes` (LFS), Assembly Definitions
- URP Mobile settings, Input Actions, Core (EventBus, ObjectPool, ServiceLocator, SaveSystem เบื้องต้น)
- ✅ เสร็จเมื่อ: เปิดโปรเจกต์ไม่มี error, test ผ่าน

### Phase 1 — Character Data & Creation  _(อ้างอิง GDD 3.1, 3.2)_  ✅ โค้ดเสร็จแล้ว (2026-12-06) — รอตรวจใน Unity Editor
- `RaceDefinition`, `ClassDefinition` (7 คลาส, stat + WeaponType), `AppearancePartDefinition`, `CharacterProfile`, `StatCalculator`
- ฉาก CharacterCreation: เลือกเผ่า 4 เผ่า → เลือกคลาส 7 คลาส (placeholder อาวุธ) → ปรับสี/ชิ้นส่วน → ตั้งชื่อ, preview หมุนได้
- Save/Load profile; ถ้ายังไม่มี profile → Boot ไปหน้าสร้างตัวละคร, ถ้ามีแล้ว → เข้าเกมเลย
- ✅ เสร็จเมื่อ: สร้างตัวละคร ปิดเกม เปิดใหม่แล้วหน้าตา เผ่า และคลาสยังอยู่ครบ

### Phase 2 — Movement, Animation & Camera  _(อ้างอิง GDD 2, 3.3)_  ✅ โค้ดเสร็จแล้ว (2026-12-06) — รอตรวจใน Unity Editor (Animator ยังไม่มี clip จริง)
- Floating joystick + PlayerController (CharacterController)
- Humanoid Animator: Idle/Run/Hit/Death + upper-body attack layer + Override Controller ต่อคลาส
- Cinemachine follow camera มุม 55°
- Sandbox scene สร้างด้วย editor script (พื้น, ต้นไม้ primitive, กำแพง)
- ✅ เสร็จเมื่อ: ตัวละครที่สร้างไว้โผล่ในฉาก เดินได้ลื่น 60fps กล้องตามนุ่ม

### Phase 3 — Combat Core  _(อ้างอิง GDD 3.2–3.4, 3.6)_  ✅ โค้ดเสร็จแล้ว (2026-12-07) — รอตรวจใน Unity Editor
- HealthComponent, IDamageable, targeting + projectile pool, ระบบ `SkillDefinition`/`SkillEffect` + StatusEffects
- การโจมตีปกติของ **ครบ 7 คลาส** (ทำ Swordsman, Archer, Mage ก่อนเพื่อทดสอบ ประชิด/ไกล/เวท แล้วค่อยเพิ่มอีก 4)
- อาวุธแสดงบน bone socket, Destructible wall, Enemy unit + Enemy fortress ยิงกลับ
- Race passive ทำงานจริงในการต่อสู้
- HP bar world-space, damage numbers
- ✅ เสร็จเมื่อ: ทำลายค่ายศัตรูได้, ผู้เล่นตายได้, แต่ละคลาสเล่นแล้วรู้สึกต่างกันชัดเจน

### Phase 4 — Progression  _(อ้างอิง GDD 3.2, 3.4, 3.9)_
- **Skill Tree:** `SkillTreeDefinition` ครบ 7 คลาส (เริ่มที่ ~8 node ต่อคลาส แล้วขยายเป็น ~24), หน้า UI skill tree,
  ลง/คืนแต้ม, respec, ช่องสกิล 3+1 และปุ่ม AUTO
- Editor tool `Tools/RealmWardens/Validate Skill Trees` ตรวจ node กำพร้า, วงวน, แต้มไม่พอถึง capstone
- Gear slots + inventory bar ด้านล่าง (การ์ดพร้อมตัวเลขเลเวล)
- Merge/Level up/Evolve, เลเวลตัวละคร, Gold/Gems, Save/Load ครบ (JSON + `Application.persistentDataPath`)
- Wardrobe: แก้รูปลักษณ์หลังสร้างตัวละคร
- ✅ เสร็จเมื่อ: อัปเลเวลแล้วลงแต้มสกิลได้ สกิลใหม่ใช้ได้ในการต่อสู้ และทุกอย่าง save ข้ามการปิดเกมได้

### Phase 5 — Forge & Essence Weapons  _(อ้างอิง GDD 3.4, 3.5)_
- `GearInstance` + migrate save, `LootTable`, `LootRoller`, `CraftingRecipe`, ForgeView ใน Hub
- `EssenceDefinition` เริ่ม 6 ตัว (Elemental 3, Beast 2, Anomaly 1), Mastery 1–5, Essence Skill ช่องที่ 5, Awakening
- Bond / Transfer / merge-safe, WeaknessRule + ศัตรู Sealbreaker, Pity + กันซ้ำ + Shard, Codex
- Essence reveal popup + VFX ดรอป
- Editor tool `Tools/RealmWardens/Simulate Drops` จำลองทอย 100,000 ครั้ง แสดงอัตราจริงเทียบค่าที่ตั้ง
- ✅ เสร็จเมื่อ: ได้ Essence Weapon จากทั้งดรอปและ Forge, พลังทำงานครบ 3 ระดับ, จุดอ่อนทำงาน,
  test ยืนยัน pity การันตีที่ครั้งที่ 150 และไม่มีการได้ Essence ซ้ำก่อนสะสมครบ

### Phase 6 — World & Content  _(อ้างอิง GDD 3.7, 3.8)_
- Zone/Location, minimap, level modifier banner, Hub village (ทางเลือก)
- BossGenerator (รวมบอสถือ Essence) + affix 5 แบบ + ระบบเฟส + HP bar บอส, Portal, Quest ง่าย ๆ, idle timer
- Editor tool `Tools/RealmWardens/Preview Boss (seed)` สุ่มบอสดูในฉากได้ทันที
- ✅ เสร็จเมื่อ: เล่นจาก Location 1 ถึงบอสได้ครบ loop, seed เดิมได้บอสเดิม,
  สุ่ม 1,000 seed แล้วไม่มีบอสตัวไหนเกิน power budget (EditMode test)

### Phase 7 — Polish & Monetization  _(อ้างอิง GDD 4)_
- VFX (muzzle, hit, explosion, สกิลแต่ละคลาส), SFX แยกเสียงตามเผ่าและอาวุธ, haptics
- Daily Boss (seed จากวันที่), Shop, ชุด/สกินขาย (cosmetic), ไอเทมเปลี่ยนเผ่า/คลาส, Battle Pass skeleton, IAP (Unity IAP), Ads (rewarded)
- ระบบกล่องสุ่มต้อง **แสดงอัตราดรอป** (ตามกติกา App Store)
- Build iOS + profiling

## 7. Definition of Done (ทุกงาน)
- คอมไพล์ผ่าน ไม่มี warning ใหม่
- มี test สำหรับ logic ใหม่ (ถ้าเป็น logic ล้วน)
- `cd tools/CoreTests && dotnet run` ผ่านทุก test (logic ที่ไม่อ้าง Unity ต้องอยู่ใน Core เพื่อให้ test ที่นี่ได้)
- ไม่มี GC alloc ใน Update loop ของ combat (ตรวจด้วย Profiler)
- อัปเดต `docs/CHANGELOG.md`
