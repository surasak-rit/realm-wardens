# Realm Wardens

เกมมือถือ idle-arcade RPG 3D (Unity 6 + URP)

- การออกแบบเกม: [`docs/GDD.md`](docs/GDD.md)
- คู่มือเทคนิค / กติกาสำหรับ Claude Code: [`CLAUDE.md`](CLAUDE.md)
- ประวัติการเปลี่ยนแปลง: [`docs/CHANGELOG.md`](docs/CHANGELOG.md)

## เริ่มต้น (ครั้งแรก)
1. Unity Hub → New Project → template **Universal 3D** (Unity 6 LTS) → ตั้งชื่อ `RealmWardens`
2. ปิด Unity แล้วคัดลอกไฟล์ทั้งหมดในชุดนี้ไปทับที่ root ของโปรเจกต์ (โฟลเดอร์ `Assets/` จะรวมกัน)
3. เปิดโปรเจกต์ → รอคอมไพล์ → เมนู **Tools → RealmWardens → Setup → Run All**
   - ถ้า Unity ถามให้เปิด Input System backend ใหม่ ให้ตอบ **Yes** (editor จะรีสตาร์ต)
4. **Window → TextMeshPro → Import TMP Essential Resources** (ถ้ายังไม่เคย) แล้วกด
   **Tools → RealmWardens → Setup → 3. Build Scenes** อีกครั้ง (สร้างฉาก CharacterCreation + ใช้ Input System UI module)
5. เปิด `Assets/_Project/Scenes/Boot.unity` แล้วกด Play → สร้างตัวละคร → เข้า Sandbox
   - เดินด้วย WASD หรือลากเมาส์/นิ้วที่ครึ่งล่างซ้ายของจอ (joystick ลอย) กล้องตามมุม 55°
   - หยุด Play แล้วกด Play ใหม่ → ต้องเข้า Sandbox ทันทีพร้อมตัวละครเดิม
   - สร้างใหม่: **Tools → RealmWardens → Save → Delete Save**
6. Window → General → Test Runner → EditMode → Run All (ต้องผ่าน 78 รายการ)

## รัน tests นอก Unity
```
cd tools/CoreTests
dotnet run
```

## ใส่ animation จริง (เมื่อมี Humanoid model + clip เช่นจาก Mixamo)
1. ตั้ง Rig ของ FBX เป็น **Humanoid**, ทำ prefab ที่มี Animator แล้วใส่ใน `Rig Prefab` ของ `RaceDefinition`
2. เปิด `Art/Animations/<Class>/AOC_<class>.overrideController` แล้วลาก clip ลงช่อง `Placeholder_Idle/Run/Hit/Death/Victory/Attack`

## แก้ปัญหา
- **เมนู `Tools → RealmWardens → Diagnose Setup`** ตรวจ database, ฉาก, Build Settings และการผูก reference แล้วบอกวิธีแก้ใน Console
- `CharacterDatabase is not assigned` / กดปุ่มหน้าสร้างตัวละครไม่ได้ → `Data → Build Character Data` แล้ว `Setup → 3. Build Scenes`
  (ถ้า Diagnose บอกว่า script reference เสีย ใช้ `Data → Reset Character Data to Defaults` แทน Build)
- สาเหตุที่พบบ่อย: repo นี้ยังไม่มีไฟล์ `.meta` ถ้าคัดลอกโฟลเดอร์ `Scripts` ใหม่ทับ (หรือลบแล้ววางใหม่) Unity จะสร้าง GUID ใหม่
  ทำให้ asset/ฉากที่สร้างไว้ก่อนหน้าหา script ไม่เจอ — แนะนำให้เปิดโฟลเดอร์ที่ clone repo นี้เป็นโปรเจกต์ Unity โดยตรง
  แล้ว commit ไฟล์ `.meta` ที่ Unity สร้างขึ้น
