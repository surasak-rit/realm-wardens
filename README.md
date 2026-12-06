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
4. เปิด `Assets/_Project/Scenes/Sandbox.unity` แล้วกด Play
5. Window → General → Test Runner → EditMode → Run All (ต้องผ่าน 34 รายการ)

## รัน tests นอก Unity
```
cd tools/CoreTests
dotnet run
```
