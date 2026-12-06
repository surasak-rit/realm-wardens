# Changelog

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
