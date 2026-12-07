# Changelog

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
