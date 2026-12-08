# Changelog

## 2026-12-08 — แก้ compile error ใน Unity 6: `GetInstanceID()` ถูก obsolete
- `FaceRigController` ใช้ seed จาก `StableHash(name)` + ตัวนับ static แทน `GetInstanceID()` (แต่ละหน้ายังกะพริบไม่พร้อมกัน)

## 2026-12-08 — ตัวละคร Chibi 3D: MVP Phase C1 (Rig & Kit) ตาม `docs/CharacterArt-Chibi.md`
**Core (pure C#, test นอก Unity ได้) — `Core/Chibi/`**
- `ChibiBodySpec` ค่าตาราง 2.1 ครบ 4 เผ่า + Build B (`WithBuild`, ความสูงกระดูกเท่าเดิม), `ChibiSkeleton` สูตรหัวข้อ 3.2
  (+ FaceRig ที่ระดับตา, socket หัวข้อ 4), ชื่อกระดูก Mixamo ไม่มี prefix (`ChibiBones`)
- MeshKit: `RingMesh` (lattice ร่วม) → `Primitives` Lathe/Ellipsoid/Cap (ขอบหยัก)/Capsule (เรียว)/Cone/Disc,
  `MeshData.Append` (transform + deform + normal เรียบต่อชิ้น + AO ปลอมใน uv1 + region ใน alpha),
  `SkinBinding` Rigid / Chain (blend 2 กระดูกแบบ smoothstep รอบข้อต่อ), `EllipsoidSurface` แปะตา/ปาก/คิ้วบนหัว
- Recipe: `ChibiBodyRecipe` (792 tris), `ChibiHeadRecipe` หัว+หู+จมูก+ปาก+คิ้ว+ตา 3 ชั้น ผูก FaceRig (640),
  `ChibiHairRecipe.ShortMessy` `hair_short_messy` (324) — รวม 1,756 tris (งบ 3,000)
- `RegionPalette` + `RegionColorBaker` (bake สีผู้เล่นลง vertex color ตาม region, alpha เก็บ region id)
- Test ใหม่: `ChibiSkeletonTests`, `ChibiMeshKitTests` (winding ชี้ออก, normal ไม่ NaN), `ChibiRecipeTests`
  (งบ tris ทุกเผ่า×Build, weight ≤ 2 กระดูกรวม 1, หัวสูง ±3% ของ totalH, ตาผูก FaceRig), `RegionColorBakerTests`

**Runtime**
- `Character/RaceBodySpec` (SO), `ChibiRig` (ชิ้น SMR, socket, anchor อาวุธเดิม, bake สีลง mesh copy ต่อตัว — ไม่ใช้ MPB),
  `FaceRigController` กะพริบตาทุก 3–5 วิ (SeededRandom, ไม่ alloc)
- `CharacterAppearance`: ถ้า rig มี `ChibiRig` → ข้าม primitive ของเผ่า/ชิ้นส่วน, ไม่คูณ race scale ซ้ำ,
  มือใช้ anchor ที่ตรงกับเฟรมอาวุธ placeholder เดิม, ย้อมสีผ่าน `ChibiRig.ApplyColors`
- Shader `RealmWardens/ChibiToon` (URP, SRP Batcher): toon 2 band + `_ShadowTint`, rim เฉพาะด้านสว่าง, เงา main light,
  ShadowCaster/DepthOnly, region 9 emissive ×2, `_HitFlash`, AO จาก uv1, fog

**Editor — `Tools/RealmWardens/Build/Chibi Characters/`**
- `Build All`: สร้าง `Data/RaceBodySpecs/*`, `Art/Materials/ChibiToon.mat`, mesh `.asset` (ไม่มี FBX) ที่
  `Art/Characters/Human/Meshes`, Avatar Humanoid `Human_A_Avatar.asset`, prefab `Prefabs/Characters/Chibi_Human_A.prefab`
  — รันซ้ำได้ เขียนทับ asset เดิม GUID ไม่เปลี่ยน; จบด้วย Validate อัตโนมัติ
- คลิป placeholder `Art/Animations/Chibi/Chibi_Idle/Run/Hit/Death/Victory/Attack` สร้างจากท่าที่กำหนดเป็นมุมกระดูก
  แล้วแปลงเป็น muscle ด้วย `HumanPoseHandler` (retarget ทุกเผ่าได้) → ใส่ใน `AOC_ChibiDefault` และช่องที่ยังว่างของ AOC ทุกคลาส
  (คลิปจริงที่ใส่ไว้แล้วจะไม่ถูกทับ)
- `Validate` ตรวจ avatar.isHuman, tris ≤ 3,000, shader, skinning 2 กระดูก, ความสูง, socket, คลิป
- `Use Chibi Human In Game` / `Revert Human To Placeholder Rig` (เปิด/ปิดใช้ในเกม — ค่าเริ่มต้นเกมยังเหมือนเดิม)

**ต่างจากเอกสาร (ตั้งใจ)**
- MeshKit/recipe/baker อยู่ใน `Core/Chibi` แทน `Editor/CharacterGen` เพื่อให้ test ด้วย `tools/CoreTests` ได้ (CLAUDE.md §7)
- normal เรียบต่อ primitive (ไม่มีขอบคมใน C1) แทน smoothing ตามมุม 50°; ยังไม่รวม mesh เป็นชิ้นเดียว (`CharacterMeshCombiner` → C2)
- นิ้วโป้งไม่ map ใน Avatar (กระดูกเดียว), ขนตา/outline/`ChibiToon_Flash` ยังไม่ทำ
- GDD ข้อ 2 ยังเขียนว่า MaterialPropertyBlock — chibi ใช้ bake vertex color ตามเอกสาร 8.2 (รอผู้ใช้อนุมัติก่อนแก้ GDD)

**ตรวจแล้ว**
- CoreTests 133 ผ่าน; runtime คอมไพล์กับ UnityEngine 2021.3 DLL ไม่มี warning ใหม่;
  editor builder คอมไพล์กับ UnityEditor 2021.1 reference ผ่าน (ยังไม่ได้รันใน Unity จริง)
- render ด้วย Python จาก mesh/weight จริง: ท่า idle/run/ฟัน/ชนะ/ตาย หมุนถูกทิศ

## 2026-12-07 — ปรับ UI ให้สมดุล ตัวหนังสือ/คอมโพเนนต์ไม่ใหญ่จนล้นจอ
**สาเหตุ**
- Canvas ใช้ `matchWidthOrHeight = 0` (ยึดความกว้างอย่างเดียว) → จอกว้าง/Game view แนวนอนหรือ Free Aspect
  ความสูง canvas เหลือน้อย ทุกอย่างดูใหญ่และล้นแผง
- บางส่วนเกินขนาดเองแม้จอแนวตั้ง: แถบ stat 2 คอลัมน์ (964 > 951 px), หน้า Customize สูงรวม ~772 > 768 px

**แก้**
- `UI/SafeAreaFrame` (ใหม่): ให้ UI อยู่ใน `Screen.safeArea` (รอยบาก/home bar) และถ้าจอกว้างกว่า 3:4
  จะจัดเป็นคอลัมน์กลางจอ; คำนวณใหม่เฉพาะเมื่อขนาดจอเปลี่ยน ไม่ alloc
- `CreationSceneBuilder.CreateCanvas` ใช้ร่วมกันทั้งหน้าสร้างตัวละครและ HUD ของ Sandbox:
  1080×1920 + `ScreenMatchMode.Expand` (พื้นที่อ้างอิงทั้งหมดอยู่ในจอเสมอ) + `SafeAreaFrame`
- ตัวหนังสือทั้งหมดเปิด TMP Auto Size (ย่อได้ถึง 65%) + `Ellipsis` แทนการล้นกรอบ; ปุ่มมี margin
- ลดขนาดตัวหนังสือ (หัวข้อ 64→54, ปุ่ม 36→32, คำอธิบาย 36/30→30/26, stat 28→24 ฯลฯ)
  และปรับขนาดช่อง/แถวให้พอดีแผง (ปุ่มเผ่า/คลาส 220 กว้าง, แถบ stat 450, แถว Customize 58, swatch 52)
- `DamageNumbers._fontSize` ค่าเริ่มต้น 4 → 3.2

**ตรวจแล้ว**
- runtime scripts คอมไพล์กับ UnityEngine reference DLL ผ่าน ไม่มี warning ใหม่; CoreTests 111 ผ่าน
- Editor builder คอมไพล์นอก Unity ไม่ได้ (ไม่มี UnityEditor/TMP DLL) — ต้องกด Build Scenes ใน Unity ตรวจ

## 2026-12-07 — อาวุธระยะไกลยิงทะลุสิ่งกีดขวางไม่ได้ + ท่าโจมตีใหม่ทั้งตัว
**ยิงทะลุไม่ได้ (ทั้งผู้เล่นและศัตรู)**
- `Core/Combat/LineOfSightRules` + `SightHit` (pure): ตัดสินว่า collider ที่ขวางทางยิง บัง / ไม่บัง / โดนแทน
  - ไม่มี HP (กำแพง ต้นไม้ พื้น) → บังเสมอ; ตัวคนยิง, เป้าเอง, ของที่ตาย/พังแล้ว, ทหาร (Unit) → มองทะลุ
  - อาคาร/สิ่งกีดขวางที่เป็นศัตรู → กระสุนโดนชิ้นนั้นแทน; ที่ไม่ใช่ศัตรู (เช่น รั้วไม้ สำหรับศัตรู) → บัง
- `Combat/LineOfSight`: `Physics.RaycastNonAlloc` บัฟเฟอร์เดียว, `QueryTriggerInteraction.Ignore`, ไม่ alloc
- `SkillDefinition.NeedsLineOfSight` (สกิลที่มี `ProjectileEffect`) → `BasicAttack` เลือกเฉพาะเป้าที่มองเห็นจาก `MuzzlePosition`
  (`TargetRegistry.FindBest` overload รับตัวกรอง — เรียกตัวกรองเฉพาะเป้าที่จะชนะ จึง raycast น้อย)
  ถ้ารั้วไม้บังศัตรูอยู่ รั้วจะกลายเป็นเป้าแทน; ประชิดไม่เปลี่ยน
- `Projectile`: raycast ช่วงที่บินในแต่ละเฟรม ชนกำแพง → หยุด (ลูกระเบิด `ExplodeAtEnd` ระเบิดตรงจุดชน), ชนอาคาร/รั้วศัตรู → โดนชิ้นนั้น
- `EnemyAI`: อยู่ในระยะแต่ `BasicAttack` ยังไม่มีเป้า (ถูกบัง) → เดินตาม NavMesh ต่อจนอ้อมไปเห็น

**ท่าโจมตี (placeholder rig) — ขยับทั้งตัว**
- `Core/Character/AttackTimeline` (pure): ง้าง → ฟาด (snap, ease-out) → ค้าง → คืนท่า; จุดปะทะอยู่ต้น timeline เพราะดาเมจเกิดตอน cast
- `Core/Character/AttackMove` + `AttackMoveRules` (pure): ดาบสลับหน้ามือ/หลังมือ, หมัด จิ้มขวา-จิ้มซ้าย-อัปเปอร์คัต (ตาม `AttackShot.ComboIndex`),
  กระบองกระโดดทุบ, แส้กวาดกว้าง, ธนู/ปืน/คทา ค้างท่าเล็งระหว่างสู้
- `Character/RigPose` + `PlaceholderAttackMoves`: keyframe ทั้งตัว (บิดลำตัว, พุ่งตัว, เอน, squash, ท่ายืนขา, หันหัวมองเป้า)
  - ธนู: ยืนตะแคง ปล่อยสายแล้วเอื้อมมือไปขึ้นลูกใหม่; ปืน: ดีดทุกนัดในชุด; คทา: ยกขึ้นแล้วแทงไปข้างหน้า
- `PlaceholderRigAnimator`: `PlayAttack(weapon, comboIndex)`, `PlayFollowUpShot(weapon)` (API เดิม `PlayAttack(weapon)` ยังใช้ได้),
  ค่าปรับได้ใน Inspector: `_readyHoldTime`, `_recoilDegrees`, `_chainResetTime`, `_attackBodyWhileRunning` ฯลฯ
- `PlayerAnimator.PlayAttack(speed, comboIndex)` + `PlayFollowUpShot()`; `PlayerCombat` / `EnemyUnit` ไม่ทิ้งนัดที่ `!StartsAttack` แล้ว
  (Humanoid Animator ไม่ re-trigger นัดต่อเนื่อง เพื่อไม่ตัดคลิป)

**Test**: `LineOfSightRulesTests`, `AttackMotionTests` — CoreTests 111 ผ่าน

**ตรวจแล้ว**
- คอมไพล์ runtime scripts ทั้งหมดด้วย UnityEngine reference DLL (2021.3) ผ่าน ไม่มี error; ชุด warning เหมือนก่อนแก้ทุกบรรทัด
  (มีแต่ CS0649 ของ `[SerializeField]` ที่ Unity ไม่แสดง) — ยังไม่ได้เปิดใน Unity Editor จริง

## 2026-12-07 — แก้ฉากที่สร้างแล้วอ้าง asset หาย (`_database` / `_tuning` เป็นค่าว่าง)
**สาเหตุ**
- ตัวสร้างฉากโหลด asset ก่อนเรียก `EditorSceneManager.NewScene(..., Single)` ซึ่งจะ unload asset ที่ไม่มีใครใช้
  ตัวแปรที่ถือไว้จึงกลายเป็น object ที่ถูกทำลาย แล้วถูกบันทึกลงฉากเป็น `{fileID: 0}`
  - CharacterCreation: `CharacterCreationController._database` ว่าง → ปุ่มในหน้าสร้างตัวละครใช้ไม่ได้
  - Sandbox: `CombatServices._tuning` ว่าง (ค่าคริ/armor ของระบบต่อสู้)

**แก้**
- `CreationSceneBuilder.Build` โหลด CharacterDatabase หลังสร้างฉากใหม่
- `CombatDataBuilder.Result.Reload()` โหลด asset ทุกตัวใหม่จาก path; `SceneBuilder` เรียกหลัง `NewScene`
- `Diagnose Setup` ตรวจ `CombatServices._tuning` ในฉาก Sandbox เพิ่ม

**ตรวจแล้ว**
- คอมไพล์ assembly Editor ด้วย response file ของ Unity ผ่าน ไม่มี warning; ยังไม่ได้กด Build Scenes ใน Unity

## 2026-12-07 — Phase 3: Combat Core (โค้ดเสร็จ รอตรวจใน Unity Editor)
**ตัดสินใจกับผู้ใช้ (GDD ไม่ได้ระบุ)**
- Armor ลดดาเมจแบบเปอร์เซ็นต์: `ดาเมจ × 100 / (100 + Armor)` ไม่มีวันเหลือ 0 (ขั้นต่ำ 1)
- Passive ของ Elf (+15% ระยะ) ใช้กับคลาสระยะกลางและไกล (Lasher, Mage, Archer, Gunner)
- ผู้เล่นตาย → เกิดใหม่ที่จุดเริ่มหลัง 3 วินาที HP เต็ม ศัตรูและค่ายคงความเสียหายไว้
- ติดตั้ง package `com.unity.ai.navigation` (เพิ่มในเมนู Install Packages) โค้ดที่ใช้ครอบด้วย `#if RW_AI_NAVIGATION`

**เพิ่ม — Core/Combat (pure C#, test นอก Unity ได้)**
- `Team`/`TeamRules`, `TargetCategory` (ลำดับเป้า: ทหาร → อาคาร → สิ่งกีดขวาง), `DamageFlags`, `DamageInfo`, `DamageResult`
- `DamageCalculator` (ดาเมจ × ตัวคูณ → คริ → armor, lifesteal), `CombatTuningValues` (คริ ×1.5, ค่าคงที่ armor 100)
- `Health`, `StatusEffectSet` (Slow / Stun / Burn / Poison; ใส่ซ้ำได้ระยะนานกว่าและแรงกว่า; DoT ทุก 0.5 วิ)
- `AttackPattern` + `AttackCycle` (โจมตีอัตโนมัติตาม AttackSpeed, คอมโบ, ยิงชุดแล้วรีโหลด)
- `TargetMath` (ระยะถึงขอบตัว, กรวย, ลำดับเป้า, ดึง/ผลัก), `RacePassiveRules` (ทั้ง 4 เผ่า)

**เพิ่ม — Unity**
- `RealmWardens.Combat`: `HealthComponent`, `IDamageable`, `ITargetable`, `ICombatant`, `TargetRegistry`
  (หาเป้าจากลิสต์ ไม่ใช้ physics layer), event `DamageDealtEvent`/`UnitKilledEvent`/`FortressDestroyedEvent`/`PlayerDiedEvent`/`PlayerRespawnedEvent`,
  `CombatTuning` (SO), `CombatServices`, `PrefabPools`, `DamageNumbers` (TMP วนใช้ซ้ำ), `WorldHealthBar` (quad 2 ชิ้นหันเข้ากล้อง)
- `RealmWardens.Skills`: `SkillDefinition` = targeting + list ของ `SkillEffect` (sub-asset):
  `DamageEffect`, `AreaDamageEffect` (วงกลม/กรวย), `ProjectileEffect` + `Projectile` (pool), `ApplyStatusEffect`, `HealEffect`, `DisplaceEffect`
- `ClassDefinition`: `BasicAttack`, `AttackPattern`, `Lifesteal`; component `BasicAttack` (ใช้ร่วมกันทั้งผู้เล่น ศัตรู ป้อม)
- `PlayerCombat` (stat → HP/armor, passive เผ่า, lifesteal, คลาสประชิดเดินช้าลงตอนฟัน, ท่า hit/ตาย/ชนะ), `PlayerRespawn`;
  `PlayerCharacterLoader` เรียก `PlayerCombat.Setup` (ไม่ได้แก้ `PlayerController` / `PlayerAnimator`)
- `RealmWardens.Enemies`: `EnemyDefinition` (เผ่า + คลาส + stat), `EnemyUnit` (humanoid + อาวุธ + การโจมตีของคลาสเหมือนผู้เล่น
  สร้างหน้าตาครั้งเดียวตอน prewarm pool), `EnemyAI` (NavMeshAgent หรือเดินตรงถ้าไม่มี NavMesh), `EnemySpawner`, `EnemyFortress`
  (ยิงกลับ ส่งทหาร ถล่มเมื่อ HP หมด), `Destructible`, `NavMeshRuntimeBaker` (bake ตอนเริ่มฉาก)
- การโจมตีปกติครบ 7 คลาส (เป็น data ทั้งหมด): Brawler คอมโบ 3 จังหวะ (ครั้งที่ 3 ×1.8) / Swordsman ฟันกรวย 120° /
  Crusher ทุบพื้นเป็นวง + stun 0.6 วิ / Mage ลูกเวทติดตามแตกเป็นวง / Lasher กวาดกรวย 90° สูงสุด 4 เป้า ช้าลง 40% และดึงเข้า /
  Archer ลูกธนูเป้าเดียว / Gunner ยิงชุด 3 นัดแล้วรีโหลด; คลาสประชิดได้ lifesteal 3%
- Editor: `CombatDataBuilder` (เมนู `Data → Build Combat Data` / `Reset Combat Data to Defaults`), `CombatSceneBuilder`
  (Sandbox: ค่ายศัตรูที่ (14, 0, 34) มีป้อม + spawner 2 จุด + รั้วไม้ทำลายได้ 3 ช่วง, NavMeshSurface, CombatServices, ระบบต่อสู้ของผู้เล่น)
- `GameObjectPool.Prewarm(int)`; `Diagnose Setup` ตรวจว่าทุกคลาสมีการโจมตีปกติและมี CombatTuning

**ยังไม่ได้ทำในเฟสนี้**
- Sealbreaker (ต้องมี Essence — Phase 5), effect Dash/Buff/Summon/PlaceTurret และ SkillCaster/cooldown (Phase 4 พร้อม skill tree)
- โบนัส EXP/Gold ของ Human มีสูตรแล้ว (`RacePassiveRules.RewardMultiplier`) แต่ยังไม่มี EXP/Gold ให้คูณ (Phase 4)

**ตรวจแล้ว**
- คอมไพล์ทุก assembly แยกตาม asmdef ด้วย reference/define ของ Unity 6000.6.12f1 ผ่าน ไม่มี warning ทั้งกรณีมีและไม่มี AI Navigation 2.0.17
- `tools/CoreTests` 98 passed (+23 test ใหม่) — เครื่องนี้มีแต่ .NET 10 จึงรันผ่านสำเนา csproj ที่เปลี่ยนเป็น net10.0

**ยังไม่ได้ตรวจ**
- ยังไม่ได้เปิดใน Unity Editor: การ bake NavMesh, ความรู้สึกของแต่ละคลาส, balance, GC alloc ใน Profiler

## 2026-12-07 — ปรับท่าเดิน/วิ่งของตัวละคร placeholder ให้มีชีวิตขึ้น
**แก้**
- `PlaceholderRigAnimator` เขียนใหม่ (API เดิมทั้งหมด):
  - ก้าวเท้า: ขาแกว่งกว้างขึ้น (48°) และยกเท้าข้างที่กำลังก้าวไปข้างหน้า
  - แขนแกว่งสวนขา (50°) และกางออกด้านข้างตอนวิ่ง เพื่อให้มองเห็นจากกล้องมุมสูง 55°
  - ตัวเด้งขึ้นลงตามจังหวะก้าว ยุบตัวเล็กน้อยทุกครั้งที่เท้าแตะพื้น เอนไปข้างหน้าตามความเร็ว
    เอนเพิ่มตอนเร่ง เอนหลังตอนเบรก และเอนเข้าโค้งตอนเลี้ยว ลำตัวบิดตามก้าว
  - ยืนนิ่ง: หายใจ (ลำตัวขยาย) แขนแกว่งเบา ๆ หัวเอียง/พยักช้า ๆ
  - เปลี่ยนจากยืนเป็นวิ่งแบบค่อย ๆ ไล่ ไม่กระตุก, จังหวะก้าวเร็วขึ้นตามความเร็ว
- เปลี่ยนชื่อ field ที่ serialize ไว้ ฉากที่สร้างก่อนหน้านี้จึงได้ค่าใหม่ทันทีโดยไม่ต้องสร้างฉากใหม่

**ตรวจแล้ว**
- คอมไพล์ assembly Character ด้วย response file ของ Unity ผ่าน ไม่มี warning

**ยังไม่ได้ตรวจ**
- ยังไม่ได้ดูใน Play Mode จริง

## 2026-12-07 — แก้: material เป็นสีม่วง (ไม่มี URP Pipeline Asset)
**สาเหตุ**
- โปรเจกต์ไม่มี URP asset จริง (QualitySettings ชี้ไปยัง GUID ที่ไม่มีไฟล์, Graphics → Default Render Pipeline ว่าง)
  Unity จึงใช้ Built-in renderer และ material ที่ใช้ shader URP เลยกลายเป็นสี magenta

**แก้**
- `ProjectSetup.ConfigureUrpMobile` — ถ้าหา URP asset ที่ชื่อมีคำว่า "mobile" ไม่เจอ จะสร้าง
  `Assets/_Project/Settings/Mobile_RPAsset.asset` + `Mobile_Renderer.asset` ให้เอง (ขั้นตอนเดียวกับเมนู Create ของ URP)
  แล้วตั้งเป็น Graphics → Default Render Pipeline และใส่ใน quality level "Mobile" กับทุก level ที่ asset ว่างหรือชี้ไปยังไฟล์ที่ถูกลบ
- เมนูใหม่ `Tools/RealmWardens/Setup/Fix Pink Materials (Create + Assign URP Asset)` (ขั้นตอน 2 ก็เรียกส่วนนี้เหมือนกัน)
- `Diagnose Setup` ตรวจว่ามี render pipeline ตั้งไว้หรือยัง

**ตรวจแล้ว**
- คอมไพล์ assembly Editor ด้วย response file ของ Unity 6000.6.12f1 ผ่าน ไม่มี warning
- `tools/CoreTests` รันไม่ได้บนเครื่องนี้ (dotnet restore หา ref pack net8.0 ไม่เจอ) — การแก้ครั้งนี้อยู่ใน Editor อย่างเดียว ไม่กระทบ Core

**ยังไม่ได้ตรวจ**
- ยังไม่ได้กดเมนูใน Unity Editor จริง

## 2026-12-07 — แก้: หน้าสร้างตัวละครกดปุ่มไม่ได้ (`CharacterDatabase is not assigned`)
**แก้**
- `CharacterDatabaseLocator` — ถ้าฉากไม่ได้ผูก `CharacterDatabase` ไว้ ใน Editor จะโหลดจาก `Assets/_Project/Data/CharacterDatabase.asset`
  ให้เองพร้อม warning (build จริงไม่ fallback) ใช้ทั้ง `CharacterCreationController` และ `PlayerCharacterLoader`
- หน้าสร้างตัวละครแสดงข้อความ error บนจอแทนการปิดตัวเงียบ ๆ (เดิมหน้าตาปกติแต่ปุ่มไม่ทำงาน)
- `CharacterDatabase.DefaultAssetPath` เป็น path เดียวที่ builder และ runtime ใช้ร่วมกัน

**เพิ่ม**
- เมนู `Tools/RealmWardens/Diagnose Setup` — ตรวจ database (มีอยู่ / script reference เสีย / Validate), ฉากครบและอยู่ใน Build Settings,
  component ที่ script หาย และการผูก `_database` ในฉาก CharacterCreation กับ Sandbox พร้อมบอกเมนูที่ใช้แก้
- README: หัวข้อแก้ปัญหา และคำแนะนำเรื่องไฟล์ `.meta`

**ตรวจแล้ว**
- คอมไพล์ผ่าน (reference DLL + stub) ทั้งกรณีมีและไม่มี Input System / Cinemachine; `tools/CoreTests` 75 passed

**ยังไม่ได้ตรวจ**
- ยังไม่ทราบสาเหตุต้นทางที่แน่ชัดบนเครื่องผู้ใช้ — รอผลจาก Diagnose Setup

## 2026-12-06 — Phase 2: Movement, Animation & Camera
**เพิ่ม**
- Core `Movement/` (test ได้นอก Unity): `JoystickMath` (dead zone + rescale, origin ตามนิ้วเมื่อเกินขอบ, ตำแหน่ง knob),
  `MovementMath` (stick → ทิศในโลกตาม yaw กล้อง, เร่ง/หยุดแบบจำกัดอัตรา, หันตามทิศเดินทางสั้นสุด)
- `PlayerController` — `CharacterController` + Input System action `Gameplay/Move` (WASD / joystick), ความเร็วจาก stat MoveSpeed (race × class),
  แรงโน้มถ่วง, ไม่ดันเข้ากำแพงค้าง, `SetLocked` ตอนตาย
- `FloatingJoystick` (UI) — joystick แบบลอยฝั่งล่างซ้าย เขียนค่าเข้า `<Gamepad>/leftStick` ผ่าน `OnScreenControl`
- Animator ว่าง (`Tools/RealmWardens/Animation/Build Base Animator + Class Overrides`):
  `AC_PlayerBase` — Base layer: Locomotion (blend Idle↔Run ตาม Speed), Hit, Death (bool), Victory;
  UpperBody layer (AvatarMask ท่อนบน): Attack × AttackSpeed; clip ทั้งหมดเป็น `Placeholder_*` ว่าง;
  `AOC_<class>` 7 ไฟล์ใน `Art/Animations/<Class>/` ผูกกับ `ClassDefinition` อัตโนมัติ (สร้างใหม่แล้ว clip ที่ใส่ไว้ไม่หาย)
- `PlayerAnimator` — rig Humanoid ใช้ Animator + override ของคลาส (`ClassAnimatorBinder`); rig placeholder ใช้ `PlaceholderRigAnimator`
  (ท่าเดินขา/แขนแกว่ง, idle, โจมตีตามอาวุธ, Hit, Death, Victory) — ทดสอบได้จากเมนูคลิกขวา component: Test/Attack, Hit, Victory, Toggle Death
- กล้อง Cinemachine 3: `CinemachineCamera` + `CinemachineFollow` (WorldSpace, damping 0.35) มุม 55°, FOV 38, ไม่หมุน
- Sandbox: Player มี CharacterController/PlayerController/PlayerAnimator, CameraTarget, HUD + EventSystem (Input System UI module)
- placeholder rig เพิ่ม anchor สะโพก (`PartAnchor.LegRight/LegLeft`) ให้ขาแกว่งได้; `PreviewStage` ใช้ `PlaceholderRigAnimator` ร่วมกัน
- asmdef ใหม่ `RealmWardens.UI`; `RW_INPUT_SYSTEM` / `RW_CINEMACHINE` (versionDefines) ทำให้คอมไพล์ได้แม้ยังไม่ติดตั้ง package
- Tests: +7 (`MovementMathTests`)

**ต้องทำหลังอัปเดต**
- ชิ้นส่วนร่างกายที่สร้างใน Phase 1 ยังติดขากับ Root (ขาไม่แกว่ง) → กด `Tools/RealmWardens/Data/Reset Character Data to Defaults`

**ตรวจแล้ว**
- `tools/CoreTests`: 75 passed, 0 failed
- คอมไพล์ผ่าน (reference DLL + stub) ทั้งกรณีมีและไม่มี Input System / Cinemachine; API ของ Cinemachine 3.1.8 และ Input System 1.19 ตรวจกับ source จริง

**ยังไม่ได้ตรวจ**
- ยังไม่ได้เปิดใน Unity 6: ความลื่นของการเดิน, 60 fps, ความรู้สึกของกล้อง/joystick บนเครื่องจริง
- Animator ยังไม่มี clip จริง (โมเดล Humanoid จะยืน T-pose จนกว่าจะใส่ clip ใน `AOC_<class>`)

## 2026-12-06 — Phase 1: Character Data & Creation
**เพิ่ม**
- Core (ไม่อ้าง Unity, test ได้ด้วย dotnet):
  - `Stats/` — `StatBlock`, `StatModifier` (Flat / PercentAdd / Multiply), `StatCalculator`
    (`(race × classMul + classFlat + ΣFlat) × (1 + Σ%) × Π×`, clamp ≥ 0, crit ≤ 1), `RaceBalance` (ตรวจ ±20% ตาม GDD 3.1)
  - `Character/` — `CharacterProfile` (id + สี hex ล้วน ไม่มี asset reference), `CharacterCatalog`,
    `CharacterProfileValidator` (Validate + RepairAppearance), `CharacterCreationFlow` (state machine 5 ขั้น),
    `CharacterNameRules` (2–16 ตัว รองรับสระ/วรรณยุกต์ไทย), `AppearanceRandomizer` (ใช้ `SeededRandom`), `ColorHex`, `WeaponType`, `CombatRange`, `PassiveKind`
  - Save v2: `GameSaveData.profile` + `GameSaveData.CurrentVersion = 2` + migration `V1ToV2AddCharacterProfile` (`GameSaveMigrations.All`)
- Unity:
  - ScriptableObjects: `RaceDefinition`, `PassiveEffect`, `AppearancePartDefinition`, `ClassDefinition` (+ `ComputeStats`), `CharacterDatabase`
  - `CharacterAppearance` — ประกอบตัวละครจาก profile: rig placeholder (primitive, chibi) หรือ Humanoid rig prefab ของเผ่า,
    ชิ้นส่วน SkinnedMesh re-bind กระดูกตามชื่อ, ย้อมสีด้วย `MaterialPropertyBlock` + material เดียว, อาวุธติด anchor มือ
  - ฉาก CharacterCreation: เลือกเผ่า → คลาส (กราฟ stat + สาขา skill tree + ท่าโจมตีตัวอย่าง) → รูปลักษณ์ (ชิ้นส่วน/สี/สุ่ม) → ชื่อ → ยืนยัน, ลากหมุน preview
  - `BootSceneLoader` — ไม่มีตัวละคร → CharacterCreation, มีแล้ว → Sandbox
  - `PlayerCharacterLoader` ใน Sandbox — สร้างตัวละครจาก save (ซ่อมชิ้นส่วนที่หายไปแล้วเซฟใหม่)
- Editor:
  - `Tools/RealmWardens/Data/Build Character Data (create missing)` — สร้าง 4 เผ่า + passive, 7 คลาส + อาวุธ placeholder,
    ชิ้นส่วน (ร่าง 2, หน้า 4, ผม 6 + ไม่มีผม, หนวด/เครา 3), palette สี, `CharacterDatabase`, `M_CharacterPart`
  - `Tools/RealmWardens/Data/Reset Character Data to Defaults`, `Validate Character Data`
  - `Tools/RealmWardens/Setup/4. Build Character Creation Scene`; ข้อ 3 สร้างทั้ง 3 ฉากและตั้ง Build Settings (Boot → CharacterCreation → Sandbox)
- Tests: +34 EditMode (stat, profile, validator, flow, ชื่อ, สี, migration) และ `Tests/EditModeUnity` 3 รายการ (JsonUtility round-trip, migration จาก JSON v1, CharacterDatabase)

**แก้**
- `tools/CoreTests/CoreTests.csproj` หายจาก repo เพราะ `.gitignore` ตัด `*.csproj` → สร้างใหม่และยกเว้นไฟล์นี้ใน `.gitignore`

**ตรวจแล้ว**
- `tools/CoreTests`: 68 passed, 0 failed (C# 9, warnings-as-errors)
- โค้ด Unity ทั้งหมด (runtime + Editor + EditModeUnity tests) คอมไพล์ผ่านกับ UnityEngine/UnityEditor reference DLL (2021.1)
  + stub ของ UGUI/TMP/URP — ตรวจได้แค่ระดับ C# ยังไม่ใช่ Unity 6 จริง

**ยังไม่ได้ตรวจ**
- ยังไม่ได้เปิดใน Unity 6 Editor: หน้าตา UI, layout บนจอจริง, การหมุน preview, ท่าโจมตีตัวอย่าง
- ค่าตัวเลข stat ของเผ่า/คลาส และค่า Orc passive (2% HP) เป็นค่าตั้งต้นที่ตั้งเอง — GDD ไม่ได้ระบุ รอยืนยัน

## 2026-12-06 — Phase 0: Setup
**เพิ่ม**
- โครงโฟลเดอร์ `Assets/_Project`, `.gitignore` (Unity), `.gitattributes` (Git LFS สำหรับโมเดล/ภาพ/เสียง)
- Assembly Definitions: `RealmWardens.Core` (ไม่อ้าง Unity), `RealmWardens.Bootstrap`, `RealmWardens.Editor`, `RealmWardens.Tests.EditMode`
- Core: `EventBus`, `ServiceLocator`, `Pool<T>`, `SaveSystem<T>` (versioned + migration + backup + atomic write),
  `FileSaveStorage`, `InMemorySaveStorage`, `GameSaveData`, `SeededRandom` (xoshiro128**), `StableHash`
- Bootstrap: `GameBootstrap` (สร้างอัตโนมัติก่อนโหลด scene แรก, 60 fps, ลงทะเบียน services, save ตอนพัก/ปิดแอป),
  `BootSceneLoader`, `UnityJsonSerializer`, `GameObjectPool` + `PooledObject`
- Input Actions: `Settings/Input/RealmWardensInput.inputactions` — Move, Skill1–3, Ultimate, ToggleAuto, Pause
  (ปุ่มจอสัมผัส/On-Screen Stick จะผูกกับ `<Gamepad>/leftStick` ใน Phase 2)
- เมนู Editor `Tools/RealmWardens/Setup/…` — ติดตั้ง packages, ตั้งค่า Player + URP Mobile, สร้าง Boot + Sandbox scene
- เมนู `Tools/RealmWardens/Save/…` — เปิดโฟลเดอร์ save, ลบ save
- EditMode tests 34 รายการ + `tools/CoreTests` รัน tests ด้วย dotnet นอก Unity

**ตรวจแล้ว**
- `tools/CoreTests`: 34 passed, 0 failed (C# 9, warnings-as-errors)

**ยังไม่ได้ตรวจ**
- โค้ดที่อ้าง Unity (Bootstrap, Editor) ยังไม่ได้คอมไพล์ใน Unity Editor จริง
