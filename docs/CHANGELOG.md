# Changelog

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
