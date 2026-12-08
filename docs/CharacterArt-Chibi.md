# Realm Wardens — Chibi 3D Character Design Spec

> **สำหรับ Claude Code:** เอกสารนี้คือสเปกการออกแบบและสร้างโมเดลตัวละคร chibi 3D ของ Realm Wardens
> อ่านคู่กับ `docs/GDD.md` (หัวข้อ 2, 3.1–3.4, 3.7) และ `CLAUDE.md` (Tech Stack, ข้อจำกัด, Roadmap)
> วางไฟล์นี้ไว้ที่ `docs/CharacterArt.md`
>
> **เป้าหมาย:** ให้ Claude Code ร่างโมเดลทั้งหมดได้ **ใน Unity โดยไม่ต้องเปิด Editor เอง**
> ด้วย Editor script ที่สร้าง mesh แบบ procedural, skeleton, Humanoid Avatar, material และ prefab
> ผู้ใช้แค่กดเมนู `Tools/RealmWardens/Build/Chibi Characters` ครั้งเดียว
>
> โมเดลชุดนี้คือ **"procedural blockout ที่ใช้งานได้จริง"** (เล่นเกมได้ ใส่ animation ได้ สลับชิ้นส่วนได้)
> และออกแบบไว้ให้นำไปเปลี่ยนเป็นโมเดลจาก Blender/ศิลปินภายหลังได้ โดยใช้ skeleton และชื่อเดิม (ดูหัวข้อ 11)

---

## สารบัญ
1. Art Direction
2. สัดส่วน Chibi และขนาดต่อเผ่า
3. Skeleton มาตรฐาน (Humanoid / Mixamo-compatible)
4. Bone Sockets
5. ชุดชิ้นส่วน Modular (Appearance Parts)
6. ดีไซน์ต่อเผ่า (Race Sheets)
7. ชุดเริ่มต้นและอาวุธต่อคลาส (Class Sheets)
8. สี, Shader และ Material
9. งบประมาณ Poly และประสิทธิภาพ
10. สเปกการ implement ใน Unity (สำหรับ Claude Code)
11. การอัปเกรดเป็นโมเดล Blender / ศิลปิน
12. แผนงานแบบ MVP Phase
13. Acceptance Checklist
14. Prompt สำหรับสั่ง Claude Code

---

## 1. Art Direction

| หัวข้อ | กำหนด |
|---|---|
| สไตล์ | 3D low-poly stylized, **chibi กึ่งการ์ตูน** ขอบมน สีสด ให้ความรู้สึกเหมือน "ของเล่นไวนิล" |
| สัดส่วนหัว:ตัว | ประมาณ **1:3** (Human) ช่วงที่ยอมรับได้ 1:2.4 (Dwarf) ถึง 1:3.2 (Elf) |
| มุมกล้อง | perspective ก้ม ~55°, FOV 35–40 ภาพเป็น portrait มือถือ ตัวละครบนจอสูงประมาณ 8–12% ของความสูงจอ |
| หลักการอ่านง่าย | ผู้เล่นต้องแยก **เผ่า** ได้จากรูปทรงหัว/หู/ขนาดตัว และแยก **คลาส** ได้จากอาวุธ + หมวก/เครื่องประดับหัว ภายในเวลาไม่ถึง 1 วินาที |
| สิ่งที่ต้องขยาย | หัว, มือ (มือแบบถุงมือกลม), เท้า, อาวุธ (×1.3–1.5 ของสัดส่วนจริง), ของบนหัว |
| สิ่งที่ต้องลด | คอ (แทบไม่มี), นิ้ว (ไม่มีนิ้วแยก ยกเว้นนิ้วโป้ง), รายละเอียดเล็กบนลำตัว |
| ใบหน้า | ตาโตแบบ chibi (สูง ~28% ของหัว), จมูกเป็นจุดเล็กหรือไม่มี, ปากเล็ก แสดงอารมณ์ผ่านคิ้วและรูปตา |
| แสง/เงา | toon 2-band + rim light เบา ๆ (ดูหัวข้อ 8) ไม่ใช้ normal map |
| ห้าม | ใช้ดีไซน์ ชื่อ หรือ silhouette ที่จำได้ว่าเป็นตัวละครของเกม/การ์ตูนอื่น |

**คีย์เวิร์ดอารมณ์ภาพ:** cheerful, chunky, readable, toy-like, bold silhouette

---

## 2. สัดส่วน Chibi และขนาดต่อเผ่า

หน่วยเป็น **เมตร** ในพื้นที่ Unity (1 unit = 1 m) ตัวละครหันหน้าไป **+Z**, ขวาของตัวละครคือ **+X**, ขึ้นคือ **+Y**
ฝั่ง **Left** ของตัวละครจึงอยู่ที่ **−X**

### 2.1 พารามิเตอร์หลักต่อเผ่า (Build A)

| พารามิเตอร์ | Human | Elf | Dwarf | Orc |
|---|---|---|---|---|
| ความสูงรวม (ไม่รวมผม/หู) `totalH` | 1.05 | 1.12 | 0.92 | 1.12 |
| สัดส่วนหัว:ตัว | 1:3.0 | 1:3.2 | 1:2.4 | 1:3.1 |
| ความสูงสะโพก `hipsY` | 0.36 | 0.42 | 0.25 | 0.38 |
| ความสูงฐานคอ `neckY` | 0.66 | 0.74 | 0.54 | 0.72 |
| รัศมีหัว `headR` | 0.190 | 0.180 | 0.200 | 0.190 |
| ครึ่งความกว้างไหล่ `shoulderHalfW` | 0.120 | 0.110 | 0.150 | 0.170 |
| แขนท่อนบน `upperArmLen` | 0.120 | 0.130 | 0.110 | 0.140 |
| แขนท่อนล่าง `foreArmLen` | 0.100 | 0.110 | 0.090 | 0.120 |
| ขนาดมือ (เส้นผ่านศูนย์กลาง) `handSize` | 0.075 | 0.070 | 0.085 | 0.095 |
| ครึ่งความกว้างสะโพก `hipHalfW` | 0.075 | 0.070 | 0.090 | 0.090 |
| รัศมีแขน `armR` | 0.035 | 0.030 | 0.048 | 0.052 |
| รัศมีขา `legR` | 0.045 | 0.040 | 0.058 | 0.058 |
| ความยาวเท้า `footLen` | 0.11 | 0.11 | 0.14 | 0.13 |
| ความกว้างลำตัว (X) / ความหนา (Z) | 0.20 / 0.15 | 0.18 / 0.13 | 0.28 / 0.20 | 0.30 / 0.20 |

### 2.2 Build B (รูปร่างแบบที่ 2 ตาม GDD "เพศ/รูปร่าง 2 แบบต่อเผ่า")
- **Build A** — โครงเรียว: ใช้ค่าตามตาราง 2.1 มีขนตา, เอวคอดเล็กน้อย (ลำตัวส่วนเอว ×0.9)
- **Build B** — โครงแข็งแรง: `shoulderHalfW ×1.12`, ความกว้าง/หนาลำตัว ×1.10, `armR`/`legR` ×1.10, ไม่มีขนตา, คิ้วหนาขึ้น
- ทั้งสองแบบใช้ **ความสูงและตำแหน่งกระดูกตามแกน Y เท่ากัน** เปลี่ยนแค่ความกว้างและความหนา
  เพื่อให้ animation retarget ได้เหมือนกัน
- อย่าตั้งชื่อแบบระบุเพศใน code ใช้ `BodyBuild.A` / `BodyBuild.B` แล้วให้ UI แสดงไอคอนรูปร่าง

### 2.3 กริดสัดส่วน (Human, ขนาดหัว H = 0.35)
```
 1.05 ┬─ HeadTop_End ── ยอดหัว (ผมเพิ่มได้อีก ≤0.08)
      │   ●  หัว 1.0H   ศูนย์กลางหัว y≈0.86, ตาอยู่ y≈0.82
 0.70 ┼─ Head (pivot)
 0.66 ┼─ Neck            ← คอสั้นมาก (0.04)
      │  ▇  ลำตัว 0.86H  (อก → สะโพก)
 0.36 ┼─ Hips
      │  ║  ขา 1.0H      (สั้นและอวบ)
 0.05 ┼─ Foot (ข้อเท้า)
 0.00 ┴─ พื้น
```

---

## 3. Skeleton มาตรฐาน (Humanoid / Mixamo-compatible)

### 3.1 ลำดับชั้นและชื่อกระดูก
ทุกเผ่าใช้ **ลำดับชั้นและชื่อเหมือนกันทุกตัว** ต่างกันแค่ตำแหน่ง (ตามหัวข้อ 2)
ชื่อตาม Mixamo แต่ **ไม่มี prefix `mixamorig:`** (สร้าง HumanDescription เองได้ จึงไม่ต้องใช้ prefix)

```
<CharacterRoot>                (GameObject, Animator อยู่ที่นี่)
├── Rig                        (empty, identity)
│   └── Hips
│       ├── Spine
│       │   └── Spine1
│       │       └── Spine2
│       │           ├── Neck
│       │           │   └── Head
│       │           │       ├── HeadTop_End
│       │           │       ├── FaceRig            (ไม่ใช่ humanoid bone — ใช้กะพริบตา/สลับหน้า)
│       │           │       ├── Socket_Head
│       │           │       └── Socket_Overhead
│       │           ├── LeftShoulder
│       │           │   └── LeftArm
│       │           │       └── LeftForeArm
│       │           │           └── LeftHand
│       │           │               ├── LeftHandThumb1
│       │           │               ├── LeftHand_End
│       │           │               └── Socket_LeftHand
│       │           ├── RightShoulder → RightArm → RightForeArm → RightHand
│       │           │               (RightHandThumb1, RightHand_End, Socket_RightHand)
│       │           ├── Socket_Back
│       │           ├── Socket_ShoulderL
│       │           └── Socket_ShoulderR
│       ├── LeftUpLeg
│       │   └── LeftLeg
│       │       └── LeftFoot
│       │           └── LeftToeBase
│       │               └── LeftToe_End
│       └── RightUpLeg → RightLeg → RightFoot → RightToeBase → RightToe_End
├── Socket_FamiliarOrbit       (ลูกของ root ไม่หมุนตามกระดูก)
└── Meshes                     (SkinnedMeshRenderer ทุกชิ้น หรือชิ้นที่รวมแล้ว 1 ชิ้น)
```

### 3.2 สูตรตำแหน่งกระดูก (T-pose, พิกัดโลกเมื่อ root อยู่ที่ 0,0,0)
ใช้ค่าจากตาราง 2.1 ให้ `L = neckY − hipsY` และ `s = −1` สำหรับฝั่งซ้าย, `s = +1` สำหรับฝั่งขวา

| Bone | ตำแหน่ง (x, y, z) |
|---|---|
| Hips | (0, hipsY, 0) |
| Spine | (0, hipsY + 0.20·L, 0) |
| Spine1 | (0, hipsY + 0.47·L, 0) |
| Spine2 | (0, hipsY + 0.73·L, 0) |
| Neck | (0, neckY, 0) |
| Head | (0, neckY + 0.04, 0) — Dwarf ใช้ +0.02 |
| HeadTop_End | (0, totalH, 0) |
| *Shoulder | (s·0.035, neckY − 0.04, 0) |
| *Arm | (s·shoulderHalfW, neckY − 0.04, 0) |
| *ForeArm | (s·(shoulderHalfW + upperArmLen), neckY − 0.04, 0) |
| *Hand | (s·(shoulderHalfW + upperArmLen + foreArmLen), neckY − 0.04, 0) |
| *HandThumb1 | Hand + (s·0.015, 0, +0.03) |
| *Hand_End | Hand + (s·handSize, 0, 0) |
| *UpLeg | (s·hipHalfW, hipsY − 0.02, 0) |
| *Leg | (s·hipHalfW, 0.05 + 0.48·(hipsY − 0.07), 0.005) — ดันเข่าไปหน้านิดหน่อยให้ IK งอถูกทาง |
| *Foot | (s·hipHalfW, 0.05, 0) |
| *ToeBase | (s·hipHalfW, 0.015, 0.55·footLen) |
| *Toe_End | (s·hipHalfW, 0.015, footLen) |

- **Orc:** skeleton ยังตรงใน T-pose แต่ mesh ลำตัวช่วง Spine2 เอียงไปหน้า 8° และไหล่ยกขึ้นเพื่อให้ดูหลังค่อม
  (ใส่ในรูปทรง mesh ห้ามใส่ใน bone rest pose เพราะจะทำให้ Avatar retarget เพี้ยน)
- ทุก bone ใช้ **rotation = identity** ใน rest pose (ง่ายต่อ procedural skinning และ AvatarBuilder)

### 3.3 Humanoid Mapping (`HumanDescription.human`)
| Unity HumanBodyBones | Bone name |
|---|---|
| Hips, Spine, Chest, UpperChest | Hips, Spine, Spine1, Spine2 |
| Neck, Head | Neck, Head |
| LeftShoulder / LeftUpperArm / LeftLowerArm / LeftHand | LeftShoulder / LeftArm / LeftForeArm / LeftHand |
| LeftUpperLeg / LeftLowerLeg / LeftFoot / LeftToes | LeftUpLeg / LeftLeg / LeftFoot / LeftToeBase |
| LeftThumbProximal | LeftHandThumb1 (ไม่บังคับ ใส่ไว้ให้ท่ากำหมัดดูดีขึ้น) |
| (ฝั่ง Right เหมือนกัน) | |

ตั้งค่า `HumanDescription`: `upperArmTwist 0.5`, `lowerArmTwist 0.5`, `upperLegTwist 0.5`, `lowerLegTwist 0.5`,
`armStretch 0.05`, `legStretch 0.05`, `feetSpacing 0`, `hasTranslationDoF false`

### 3.4 ข้อควรระวังเรื่องการ retarget ไปตัว chibi
animation จาก Mixamo หรือจาก asset store ออกแบบมาสำหรับสัดส่วนคนจริง เมื่อนำมาใช้กับตัว chibi จะเจอปัญหาดังนี้
- **มือทะลุหัว/ลำตัว:** แก้ด้วย Avatar Muscle `Arm Down-Up` range กว้างขึ้น +10° และ `Arm Front-Back` −5°
  หรือใช้ Animation Rigging `MultiRotationConstraint` บวก offset ให้ upper arm กางออก 8–12°
- **เท้าลอย/จม:** เปิด Foot IK ใน Animator state และตั้ง `feetSpacing`
- **อาวุธทะลุหัว (ท่าฟันจากเหนือหัว):** ใช้ Animator Override Controller ต่อคลาส (ตาม CLAUDE.md) ปรับท่าเฉพาะคลาส
- ถ้าท่า retarget ไม่ผ่าน ให้ใช้ **procedural placeholder animation** ที่ Claude Code สร้างเองเป็น AnimationClip
  (เช่น idle bob, run cycle แบบ 4 keyframe) ใน Editor script ได้ ดูหัวข้อ 10.6

---

## 4. Bone Sockets

Socket เป็น child transform ที่ไม่อยู่ใน Avatar ใช้ attach อาวุธ/อุปกรณ์ตาม GDD 3.3

| Socket | Parent | Local position | Local rotation (T-pose) | ใช้กับ |
|---|---|---|---|---|
| `Socket_RightHand` | RightHand | (+0.6·handSize, 0, 0) | `LookRotation(fwd: world Up, up: world Forward)` แปลงเป็น local | อาวุธหลัก |
| `Socket_LeftHand` | LeftHand | (−0.6·handSize, 0, 0) | เหมือนฝั่งขวา | มือรอง, ธนู, โล่ |
| `Socket_Back` | Spine2 | (0, 0, −(ความหนาลำตัว/2 + 0.02)) | identity | Back Turret, ฝักดาบ, กระบอกธนู |
| `Socket_ShoulderL` / `R` | Spine2 | (∓shoulderHalfW, +0.03, 0) | identity | ป้อมไหล่, เกราะไหล่ |
| `Socket_Head` | Head | (0, headR·1.7, 0) | identity | หมวก/มงกุฎ |
| `Socket_Overhead` | Head | (0, headR·2.6, 0) | identity | HP bar, ไอคอน affix, ชื่อ |
| `Socket_FamiliarOrbit` | Root | (0, hipsY + 0.3, 0) | identity | Familiar ลอยรอบตัว |

**มาตรฐาน pivot ของอาวุธ:** pivot อยู่ที่ **กลางด้ามจับ** แกน **+Y ชี้ไปทางปลายอาวุธ** (ใบดาบ, หัวค้อน, ปลายไม้เท้า, ปากกระบอกปืน)
และ +Z ชี้ไปทาง "ด้านคม/ด้านหน้า" เมื่ออาวุธอยู่ในมือท่า idle (แขนลง) ใบดาบจะชี้ไปข้างหน้า
เก็บ `gripPositionOffset` / `gripRotationOffset` ไว้ใน `GearDefinition` เพื่อจูนรายชิ้นได้โดยไม่ต้องแก้ socket

---

## 5. ชุดชิ้นส่วน Modular (Appearance Parts)

ทุกชิ้นเป็น mesh ที่ skin กับ skeleton เดียวกัน สลับผ่าน `AppearancePartDefinition` (GDD 3.1)

| Slot (`AppearanceSlot`) | จำนวนแบบ | หมายเหตุ |
|---|---|---|
| `Body` | 1 ต่อเผ่า × Build | มือ คอ เท้าเปล่า (ส่วนผิว) + ชุดชั้นในเรียบ ๆ |
| `Head` | 4 ทรงหน้า ต่อเผ่า | Round, Soft-Square, Oval, Heart (ปรับจาก ellipsoid ด้วยพารามิเตอร์) |
| `Ears` | 1 ต่อเผ่า | Human กลมเล็ก / Elf ยาวแหลม / Dwarf กลมใหญ่ / Orc แหลมสั้น |
| `Eyes` | 4 แบบ | Bright, Calm, Fierce, Sleepy (รูปทรงตา + ไฮไลต์) |
| `Brows` | 4 แบบ (คู่กับ Eyes) | หนาบางตาม Build |
| `Mouth` | 3 แบบ | Smile, Neutral, Grin (Orc: Grin มีเขี้ยวในชิ้น `Tusks`) |
| `Hair` | 6 แบบ + Bald | ดูตาราง 5.1 |
| `FacialHair` | 4 แบบ + None | ใช้ได้กับ Human, Dwarf, Orc เท่านั้น (GDD) |
| `Tusks` | 2 แบบ + None | เฉพาะ Orc |
| `OutfitTop` / `OutfitBottom` / `Boots` / `Gloves` | ตามคลาส (หัวข้อ 7) | ชุดเริ่มต้นของคลาส, ย้อมสี Primary/Secondary |
| `Headgear` | ตามคลาส | ถ้าใส่ จะซ่อนชิ้นผมที่ติด flag `HideUnderHeadgear` |

### 5.1 ทรงผม (สร้างจาก blob รวมกัน: ellipsoid + capsule + cone)
| id | ชื่อ | รูปทรง | ใส่ Headgear ได้ |
|---|---|---|---|
| `hair_short_messy` | Short Messy | หมวกผมครอบ + 5 กระจุกแหลมด้านบน | ได้ (ซ่อนกระจุก) |
| `hair_spiky` | Spiky | หมวกผม + 7 cone ชี้ขึ้นและไปหลัง | ได้ (ซ่อน cone) |
| `hair_bob` | Bob | ทรงชามคลุมถึงกราม + หน้าม้าตรง | ได้ |
| `hair_ponytail` | Ponytail | หมวกผม + capsule ยาวด้านหลัง (skin กับ Head, ปลายหางม้าเพิ่มกระดูก `Hair_Tail` ได้ภายหลัง) | ได้ |
| `hair_topknot` | Topknot | ผมเรียบ + มวยกลมบนหัว | ได้ (ซ่อนมวย) |
| `hair_long_braid` | Long Braid | หมวกผม + เปีย 3 ปล้องที่ด้านหลัง | ได้ |
| `hair_none` | Bald | ไม่มี mesh | ได้ |

- ผมทุกแบบมีความหนาจากหนังหัว **0.015–0.03** และ inflate หมวกผมจาก headR ×1.06
- **ข้อห้ามด้าน readability:** ผมต้องไม่บังตาจากกล้องมุม 55° (หน้าม้าต้องสูงกว่าเส้นคิ้ว)

### 5.2 หนวด/เครา
| id | รูปทรง | ใช้บ่อยกับ |
|---|---|---|
| `beard_short` | กรอบเคราสั้นตามกราม | Human |
| `beard_long` | เคราทรงหยดน้ำยาวถึงอก | Dwarf (ค่าเริ่มต้น) |
| `beard_braided` | เครายาว + เปีย 2 เส้น + ห่วงโลหะ (region Metal) | Dwarf |
| `beard_mutton` | จอนหนาเชื่อมหนวด | Orc, Human |

---

## 6. ดีไซน์ต่อเผ่า (Race Sheets)

### 6.1 Human — "The Balanced Warden"
- **Silhouette:** มาตรฐาน หัวกลม ไหล่พอดี ใช้เป็น reference ของทุกเผ่า
- **ใบหน้า:** หูกลมเล็ก ตาโตกลม แก้มอิ่มเล็กน้อย
- **สีผิว (ช่วงให้เลือก):** `#FBE3D0` `#F2C9A5` `#E0A97E` `#C68A5E` `#9C6644` `#6E4630`
- **ท่าทาง/อารมณ์ idle:** มั่นใจ ยืดอก มือข้างหนึ่งเท้าเอวได้
- **จุดจำ:** ไม่มีลักษณะพิเศษ จึงจำผ่านสีผมและชุดเป็นหลัก

### 6.2 Elf — "The Swift Ranger"
- **Silhouette:** สูงเรียวที่สุด ขายาว ลำตัวบาง **หูยาวแหลม** ทำมุมขึ้น 20° จากแนวนอน ไปหลัง 15°
  ความยาวหู 0.16 (เกินขอบหัว ทำให้ silhouette จากมุมบนจำได้ทันที)
- **ใบหน้า:** หน้า Oval/Heart ตาเรียวยาวกว่าเผ่าอื่นเล็กน้อย (ตา ×1.1 กว้าง, ×0.9 สูง)
- **สีผิว:** `#FFF0E6` `#F3D9C4` `#D9B99B` `#B9A3C9` (ม่วงอ่อนสำหรับ elf สายเวท) `#9FB7A0` (เขียวอ่อนสำหรับ elf ป่า)
- **ท่าทาง idle:** ทรงตัวเบา น้ำหนักลงขาข้างเดียว
- **ห้าม:** หนวดเครา (GDD)

### 6.3 Dwarf — "The Iron Stout"
- **Silhouette:** เตี้ยที่สุด **กว้างที่สุด** ทรงสี่เหลี่ยมคางหมูกลับหัว ไหล่ใหญ่ ขาสั้นมาก เท้าใหญ่
  **เครายาวเป็นจุดจำหลัก** ค่าเริ่มต้นคือ `beard_long`
- **ใบหน้า:** จมูกกลมใหญ่ (sphere r=0.035 แยกชิ้นใน Head) คิ้วหนา ตาเล็กกว่าเผ่าอื่น (×0.85)
- **สีผิว:** `#F6D5BE` `#E8B897` `#CC9471` `#A8714F` `#7B4E35`
- **ท่าทาง idle:** ยืนกางขา โยกตัวช้า ๆ
- **ข้อควรระวัง:** แขนสั้น ท่าถืออาวุธสองมือต้องตรวจว่าไม่ทะลุพุง

### 6.4 Orc — "The Raging Brute"
- **Silhouette:** ตัวโตที่สุดด้านบน **ไหล่กว้างมาก ลำตัวรูปสามเหลี่ยมคว่ำ** หลังค่อมนิดหน่อย มือใหญ่
  ขากรรไกรล่างยื่น (jaw block ใต้ head ellipsoid) + **เขี้ยวล่าง 2 ซี่** ชี้ขึ้น
- **ใบหน้า:** หูแหลมสั้นกางออกข้าง คิ้วเป็นสัน ตาดุ (ค่าเริ่มต้น Eyes = Fierce)
- **สีผิว:** `#9CC46B` `#7FA857` `#6B8F4E` `#8E9F6A` `#A3876A` (เทาน้ำตาล) `#7C8C99` (เทาฟ้า)
- **ท่าทาง idle:** หายใจแรง ไหล่ขึ้นลง
- **จุดจำ:** ผิวเขียว + เขี้ยว + ไหล่ (แยกจาก Human ได้แม้ใส่ชุดเดียวกัน)

### 6.5 ตารางเปรียบเทียบ silhouette (มองจากกล้องเกม)
```
   Elf         Human        Orc          Dwarf
  <●>           ●          ▲●▲           ●
   |           /█\        /███\        ▐███▌
   █            █          ███          ███
   ║            ║          ║ ║          ▀ ▀
   ║            ║          ║ ║
 สูงเรียว+หู     มาตรฐาน     ไหล่ใหญ่+เขี้ยว   เตี้ยกว้าง+เครา
```

---

## 7. ชุดเริ่มต้นและอาวุธต่อคลาส (Class Sheets)

แต่ละคลาสมี **ชุดเริ่มต้น 1 ชุด** (OutfitTop/Bottom/Boots/Gloves + Headgear ไม่บังคับ) และ **อาวุธเริ่มต้น**
ชุดย้อมด้วย Primary/Secondary color ของผู้เล่น ส่วนโลหะ/หนังใช้สีคงที่ของ region

| คลาส | จุดจำบนหัว (ไม่บังคับ) | ชุดเริ่มต้น | อาวุธเริ่มต้น (ขนาดจริงในเกม) | ท่า idle ถืออาวุธ |
|---|---|---|---|---|
| **Brawler** | ผ้าคาดหัวมีหางผ้าปลิว 2 เส้น | เสื้อกั๊กแขนกุด, กางเกงหลวม, ผ้าพันเอว, ผ้าพันมือ | **Iron Knuckles** สนับมือกลมใหญ่ครอบมือทั้งสองข้าง (ขนาด handSize ×1.35) | ยกกำปั้นระดับอก |
| **Swordsman** | ผ้าพันคอยาวสีหลัก | เสื้อตัวยาวถึงเข่า, เกราะไหล่ข้างซ้าย, เข็มขัด | **Iron Sword** ใบยาว 0.42, กว้าง 0.07, ด้าม 0.10, กระบังมือ 0.12 | ถือดาบเอียงลงข้างลำตัว |
| **Crusher** | หมวกเหล็กครึ่งใบมีเขาสั้น | เกราะอกหนา, กระโปรงเกราะ, รองเท้าบูทใหญ่ | **Oak Maul** ด้าม 0.38, หัวค้อนทรงกระบอก 0.16×0.11 | พาดค้อนบนไหล่ขวา |
| **Mage** | หมวกแหลมปีกกว้าง ปลายงอ | เสื้อคลุมยาวถึงพื้น (ซ่อนขา, skin กับ UpLeg/Leg แบบ weight ผสม), ผ้าคาดเอวมีหนังสือห้อย | **Oak Staff** ยาว 0.70 ปลายมีคริสตัล octahedron 0.08 (region Emissive) | ปักไม้เท้าข้างตัว |
| **Lasher** | ฮู้ดคลุมหัวมีหูแมวแหลม (ผ้า) | เสื้อหนังรัดรูป, ซองใส่ของหลายซองที่เข็มขัด, ผ้าคลุมไหล่สั้น | **Leather Whip** ด้าม 0.14 + แส้ม้วน (mesh ม้วน torus ห้อยที่เอว) — ตอนโจมตีใช้ LineRenderer/chain runtime | ม้วนแส้ไว้ในมือ |
| **Archer** | หมวกขนนก (เบเรต์ + ขนนก 1 เส้น) | เสื้อคลุมมีฮู้ดพับหลัง, ปลอกแขน, รองเท้าหุ้มข้อ | **Short Bow** สูง 0.55 โค้ง 2 ช่วง ถือมือซ้าย + **Quiver** ที่ Socket_Back | ถือคันธนูลงข้างลำตัว |
| **Gunner** | แว่นตากันลมบนหน้าผาก | เสื้อโค้ทยาวมีปก, สายกระสุนคาดอก, ถุงมือหนา | **Flintlock** ปืนสั้นอ้วน ลำกล้อง 0.22 ปากบาน (blunderbuss) | ถือปืนชี้ฟ้าข้างไหล่ |

**กฎการออกแบบอาวุธ:**
- ทุกอาวุธมี **ส่วนที่อ่านง่าย 1 จุด** (ใบดาบสว่าง, หัวค้อนใหญ่, คริสตัลเรืองแสง) เพื่อให้มองเห็นจากกล้องมุมสูง
- ขอบมน: bevel 1 segment ทุกขอบ หรือใช้ rounded-box แทน box
- tris ต่อชิ้น **≤ 400** (ธนูและแส้ ≤ 300)
- ระดับอาวุธ (Evolve, GDD 3.4) เปลี่ยนรูปทรงผ่าน `GearDefinition.evolvedMesh` — ทำ placeholder ด้วยการเพิ่มชิ้นประดับ + เปลี่ยน region สี

**อุปกรณ์มือรอง/หลัง (สร้างในรอบเดียวกัน):**
| ชิ้น | รูปทรง | Socket |
|---|---|---|
| Round Shield | จานกลม r=0.13 หนา 0.03 + ปุ่มกลาง | Socket_LeftHand |
| Tome | กล่องมนเล็ก 0.09×0.11×0.03 | Socket_LeftHand (ลอยเหนือมือ 0.05) |
| Quiver | capsule 0.22 + ลูกธนู 3 ดอกโผล่ | Socket_Back |
| Ammo Belt | torus แบนรอบเอว + กระบอกเล็ก 6 อัน | Spine (skin) |
| Mini Ballista | ฐานกลม + คันธนูแนวนอน + ลำกล้องไม้ | Socket_Back (หมุนอิสระ ไม่ skin) |
| Arcane Orb | icosphere r=0.05 (Emissive) + วงแหวน | Socket_FamiliarOrbit |

---

## 8. สี, Shader และ Material

### 8.1 วิธีระบายสี: Vertex Color + Region ID (ไม่ใช้ texture ใน MVP)
- `vertex.color.rgb` = สีพื้นฐานของจุด (ชิ้นที่ย้อมสีได้เป็น **สีขาว/เทาอ่อน** เพื่อคูณกับ tint)
- `vertex.color.a` = **Region ID** เข้ารหัสเป็น `id / 15`
- `uv0` = (0,0) ทุกจุด สำรองไว้สำหรับเปลี่ยนเป็น gradient atlas ภายหลัง
- `uv1` = ตัวแปร AO ปลอม (0–1) คำนวณจากความสูงในชิ้น (ด้านล่างมืดลง 15%) ช่วยให้ดูมีมิติโดยไม่ต้องใช้ texture

| Region ID | ชื่อ | แหล่งสี |
|---|---|---|
| 0 | Fixed | ใช้ vertex rgb ตรง ๆ (ตาดำ, ไฮไลต์ตา, ปาก) |
| 1 | Skin | `skinColor` |
| 2 | Hair | `hairColor` (ใช้กับเครา/คิ้วด้วย) |
| 3 | Eye | `eyeColor` (ม่านตา) |
| 4 | Primary | `primaryColor` (ชุดหลัก) |
| 5 | Secondary | `secondaryColor` (ขอบชุด, ผ้าพัน) — ค่าเริ่มต้น = primary มืดลง 35% |
| 6 | Metal | คงที่ `#B8C2CC` (ศัตรู `#4A4F57`) |
| 7 | Leather | คงที่ `#8A5A3B` |
| 8 | Wood | คงที่ `#A9743F` |
| 9 | Emissive | `emissiveColor` × 2.0 (คริสตัล, Essence aura) |
| 10 | Cloth Neutral | คงที่ `#EDE6D6` |

### 8.2 การย้อมสี: bake ลง vertex color (แนะนำ) แทน MaterialPropertyBlock
GDD ข้อ 2 ระบุให้ใช้ MaterialPropertyBlock แต่ **renderer ที่ใช้ MPB จะไม่เข้า SRP Batcher** ซึ่งกระทบเป้า draw call < 150
ข้อเสนอสำหรับ MVP: **เมื่อรูปลักษณ์เปลี่ยน** ให้ `CharacterMeshCombiner` รวมทุกชิ้นเป็น SkinnedMeshRenderer **1 ชิ้น**
และ bake tint ลง vertex color ตาม Region ID (ทำบน CPU ครั้งเดียว) ผลคือ
- ตัวละคร 1 ตัว = **1 draw call** (+1 ถ้าเปิด outline) ทุกตัวใช้ material เดียวกัน เข้า SRP Batcher ได้
- ศัตรู/บอสที่สุ่มสี ก็ bake ตอน spawn (ใช้ pool + cache mesh ตาม hash ของ profile)
- ⚠️ ต้องอัปเดต GDD ข้อ 2 ให้ตรงกัน (ถามผู้ใช้ก่อนแก้ GDD ตามกติกา CLAUDE.md)

### 8.3 Shader `RealmWardens/ChibiToon` (URP, HLSL, SRP Batcher compatible)
- **Lighting:** Lambert → toon 2-band (`step` นุ่มด้วย `smoothstep` กว้าง 0.05) ด้านมืด = สี × `_ShadowTint` (`#7A86B8` ที่ 0.55)
- **Rim light:** `pow(1 − NdotV, 4) × 0.25` สีขาวอุ่น เฉพาะด้านที่รับแสง
- **Main light shadow:** รับเงา (`_MAIN_LIGHT_SHADOWS`), ทอดเงาได้ (ShadowCaster pass)
- **Emissive:** region 9 ไม่รับแสง ×2.0 (รองรับ bloom ถ้าเปิดภายหลัง)
- **Hit flash:** `_HitFlash` (0–1) ผสมเป็นสีขาว — ⚠️ ห้ามตั้งผ่าน MPB ต่อเฟรม ให้ใช้ material instance ชั่วคราว 0.1 วินาที หรือใช้ global + stencil
  (MVP: ใช้วิธี swap ไปใช้ material `ChibiToon_Flash` ชั่วคราว)
- **Outline (ไม่บังคับ):** inverted hull เป็น material ที่ 2 (`ChibiToon_Outline`) ดันตาม normal 0.008 สี `#2B2235`
  เปิดเฉพาะผู้เล่นและบอส (ศัตรูทั่วไปปิดเพื่อประหยัด draw call)
- **Keywords:** `_OUTLINE_ON`, `_ENEMY_TINT` (บอส/ศัตรูคูณโทนแดง-ดำ 20%)

### 8.4 พาเลตสำหรับ UI เลือกสี
- **ผม (12):** `#2B2118` `#5A3825` `#8B5A2B` `#C68642` `#E8C36A` `#F4E7C5` `#B03A2E` `#E26D3D` `#3A5BA0` `#5FA8D3` `#7E57C2` `#EDEDED`
- **ตา (8):** `#3B2A1A` `#6B4E2E` `#2E6E3E` `#2F5DA8` `#7A3FA0` `#B8860B` `#B22222` `#4FB3BF`
- **ชุด (12):** `#C0392B` `#E67E22` `#F1C40F` `#27AE60` `#16A085` `#2980B9` `#2C3E99` `#8E44AD` `#D35490` `#7F5539` `#5D6D7E` `#ECF0F1`
- **โทนศัตรู (บอสสุ่ม):** Primary สุ่มจาก `#8E1E1E` `#5B1A1A` `#2A2A2E` `#3D1F3F`, Metal = เข้ม

---

## 9. งบประมาณ Poly และประสิทธิภาพ

| รายการ | งบ tris | หมายเหตุ |
|---|---|---|
| Body (รวมมือ/เท้า) | ≤ 900 | ลำตัว rounded-box 3 segment, แขน/ขา capsule 8 ด้าน |
| Head + Ears + Face | ≤ 700 | head ellipsoid 16×12, ตา/คิ้ว/ปาก ≤ 150 รวม |
| Hair / FacialHair | ≤ 500 / ≤ 250 | |
| Outfit (ทุกชิ้นรวม) + Headgear | ≤ 700 + ≤ 250 | |
| **ตัวละครผู้เล่นทั้งตัว (ไม่รวมอาวุธ)** | **≤ 3,000** | |
| อาวุธ | ≤ 400 | |
| ศัตรูทั่วไป | ≤ 1,500 | ใช้ LOD ของชิ้นส่วน (ลด segment ลงครึ่ง) |
| บอส | ≤ 3,500 | ใช้ mesh ผู้เล่น scale ×2–2.5 |

- **กระดูกต่อ vertex:** ไม่เกิน 2 (ตั้ง `Quality → Skin Weights = 2 Bones` สำหรับ mobile)
- **จำนวนบนจอ:** ผู้เล่น 1 + ศัตรู ~30 + บอส 1 → ประมาณ 50k tris ต่ำกว่าเป้า 150k ชัดเจน
- **Skinned mesh:** เปิด GPU Skinning, ตั้ง `updateWhenOffscreen = false`, คำนวณ bounds เผื่อท่าโจมตี (×1.3)
- **ศัตรูจำนวนมาก (Phase 6):** พิจารณา baked animation texture (VAT) ภายหลัง ไม่ทำใน MVP นี้

---

## 10. สเปกการ implement ใน Unity (สำหรับ Claude Code)

### 10.1 ไฟล์และโฟลเดอร์
```
Assets/
  Editor/
    Builders/
      ChibiCharacterBuilder.cs        เมนู Tools/RealmWardens/Build/Chibi Characters (Build All / Build Selected Race / Validate)
    CharacterGen/                     (asmdef: RealmWardens.Editor.CharacterGen, Editor only)
      MeshKit/
        MeshBuilder.cs                ตัวสะสม vertices/normals/colors/boneWeights + Append(primitive, transform, region, boneBinding)
        PrimitiveRoundedBox.cs        superellipsoid/rounded box (size, radius, segments)
        PrimitiveEllipsoid.cs         UV sphere ปรับ radii (x,y,z) + ตัดครึ่งได้ (สำหรับหมวกผม)
        PrimitiveCapsule.cs           ปรับรัศมีสองปลายได้ (tapered capsule)
        PrimitiveCone.cs              cone มนปลาย (หู เขี้ยว ผมแหลม เขา)
        PrimitiveTorus.cs             (เข็มขัด, วงแหวน, แส้ม้วน)
        PrimitiveLathe.cs             หมุนเส้นโปรไฟล์รอบแกน (หมวกแม่มด, ไม้เท้า, ลำกล้อง)
      Skinning/
        BoneBinding.cs                Rigid(bone) | Segment(boneA, boneB, blendStart, blendEnd)
        AutoWeights.cs                คำนวณ weight 2 กระดูกจากการ project vertex ลงบน segment
      Rig/
        ChibiSkeletonFactory.cs       สร้าง hierarchy ตามหัวข้อ 3 จาก RaceBodySpec
        ChibiAvatarFactory.cs         AvatarBuilder.BuildHumanAvatar + HumanDescription (หัวข้อ 3.3)
      Recipes/
        BodyRecipe.cs, HeadRecipe.cs, HairRecipes.cs, FacialHairRecipes.cs,
        OutfitRecipes.cs, WeaponRecipes.cs, GearRecipes.cs
      ChibiCharacterGenerator.cs      orchestration: race × build → meshes, avatar, prefab, AppearancePartDefinition assets
      ChibiValidation.cs              ตรวจตามหัวข้อ 13
  _Project/
    Scripts/Character/
      RaceBodySpec.cs                 ScriptableObject: ค่าตาราง 2.1 + Build B multipliers (อ้างจาก RaceDefinition)
      AppearanceSlot.cs               enum ตามหัวข้อ 5
      CharacterMeshCombiner.cs        runtime: รวม part meshes + bake tint (หัวข้อ 8.2)
      RegionColorBaker.cs             pure C# (เขียน EditMode test ได้)
      FaceRigController.cs            กะพริบตา (scale FaceRig แกน Y) ทุก 3–5 วินาที แบบสุ่มด้วย SeededRandom
    Art/
      Shaders/ChibiToon.shader, ChibiToon_Outline.shader
      Materials/ChibiToon.mat, ChibiToon_Outline.mat, ChibiToon_Flash.mat
      Characters/<Race>/Meshes/*.asset, <Race>_<Build>_Avatar.asset
      Weapons/<WeaponType>/*.asset
    Prefabs/Characters/Chibi_<Race>_<Build>.prefab
    Data/RaceBodySpecs/*.asset, Data/AppearanceParts/<Slot>/*.asset
  Tests/EditMode/
    RegionColorBakerTests.cs, ChibiSkeletonSpecTests.cs, PrimitiveMeshTests.cs
```

### 10.2 ขั้นตอนการสร้าง (ต่อ 1 เผ่า × 1 Build)
1. อ่าน `RaceBodySpec` → คำนวณตำแหน่งกระดูก (สูตรหัวข้อ 3.2) เป็น `BonePose[]` (pure C#, test ได้)
2. `ChibiSkeletonFactory` สร้าง GameObject hierarchy ชั่วคราว + sockets
3. แต่ละ recipe เรียก `MeshBuilder.Append(...)` ด้วย primitive + transform + region + `BoneBinding`
   - ตัวอย่าง Body: ลำตัว = rounded-box ผูก `Segment(Hips, Spine2)`, แขนท่อนบน = tapered capsule ผูก `Segment(LeftArm, LeftForeArm, blend 0.8–1.0)`, มือ = ellipsoid ผูก `Rigid(LeftHand)`
4. สร้าง `Mesh` ต่อชิ้น: ตั้ง `bindposes = bone.worldToLocalMatrix × root.localToWorldMatrix`,
   ใส่ `boneWeights` (≤2), `RecalculateNormals()` แบบ smoothing ตาม angle 50° (เขียน helper แยก vertex ที่มุมคม), `RecalculateBounds()`
5. บันทึก mesh เป็น `.asset` (`AssetDatabase.CreateAsset`) — **ห้ามสร้าง FBX ใน MVP**
6. `ChibiAvatarFactory` สร้าง Avatar → ตรวจ `avatar.isValid && avatar.isHuman` → บันทึก `.asset`
7. ประกอบ prefab: Animator (Avatar + base controller ที่มีอยู่/placeholder), SkinnedMeshRenderer ต่อ slot (ค่าเริ่มต้น),
   `CharacterAppearance`, `CharacterMeshCombiner`, `FaceRigController` → `PrefabUtility.SaveAsPrefabAsset`
8. สร้าง/อัปเดต `AppearancePartDefinition` asset ต่อชิ้น (id ตามหัวข้อ 5, slot, race ที่ใช้ได้, mesh, flag `HideUnderHeadgear`)
9. รัน `ChibiValidation` แล้ว log สรุป (tris ต่อชิ้น, bone count, ผล avatar)

ทุกขั้นตอนต้อง **idempotent**: รันซ้ำแล้วเขียนทับ asset เดิมโดยไม่เปลี่ยน GUID (โหลด asset เดิมแล้ว `mesh.Clear()` + เติมใหม่)

### 10.3 กฎ skinning แบบ chibi
- ชิ้นแข็ง (หัว ผม หู มือ เท้า อาวุธติดตัว) = **Rigid 100%** กับกระดูกเดียว
- ข้อต่อ (ไหล่ ศอก สะโพก เข่า เอว) = Segment blend ช่วงสั้น **15–20%** ของความยาวท่อน เพื่อให้งอแบบ "ของเล่น" ไม่ยืดเป็นยาง
- เสื้อคลุมยาว (Mage/Archer) = weight ผสม Hips 60% + UpLeg 40% ที่ชายเสื้อ เพื่อไม่ให้ขาทะลุเวลาวิ่ง
- ผมหางม้า/เปีย: MVP ใช้ Rigid กับ Head (ใส่กระดูกฟิสิกส์ทีหลังได้)

### 10.4 ใบหน้า
- ตาเป็น mesh แยก 3 ชั้นต่อข้าง: ขาว (Fixed `#FFFFFF`) → ม่านตา (region Eye) → รูม่านตา + ไฮไลต์ 2 จุด (Fixed)
  วางบนผิวหน้าโดย project ลง ellipsoid แล้วดันออก 0.002 ต่อชั้น (กัน z-fighting)
- ตำแหน่งตา: ห่างกันครึ่งหนึ่ง 0.32·headR จากกึ่งกลาง, สูง y = ศูนย์กลางหัว − 0.18·headR
- ทั้งหมดผูก `Rigid(FaceRig)` → กะพริบตา = scale FaceRig แกน Y ไปที่ 0.1 เป็นเวลา 0.08 วินาที (FaceRig มีเฉพาะตา; คิ้วและปากผูกกับ Head)
- รูปตาแต่ละแบบ (Bright/Calm/Fierce/Sleepy) = ellipse 2D ที่ตัดด้วยเส้นเปลือกตาบน/ล่างต่างกัน (สร้างเป็น polygon แบน 16 จุด)

### 10.5 อาวุธและอุปกรณ์
- สร้างเป็น `MeshFilter + MeshRenderer` (ไม่ skin) ใช้ material ChibiToon เดียวกัน, pivot ตามหัวข้อ 4
- prefab: `Prefabs/Gear/Weapon_<WeaponType>_Starter.prefab` และผูกเข้า `GearDefinition` ที่มีอยู่ถ้ามีแล้ว (ถ้ายังไม่มีระบบ Gear ให้ทำแค่ prefab + TODO)
- ฉาก preview: `Tools/RealmWardens/Build/Chibi Lineup Scene` วางทุกเผ่า × Build × คลาสเรียงเป็นกริด กล้องมุม 55° เหมือนเกม
  พร้อมกล้องหน้าตรงอีกตัว ใช้ตรวจ silhouette

### 10.6 Placeholder animation (ถ้ายังไม่มี clip จริง)
สร้าง AnimationClip ด้วย `AnimationUtility.SetEditorCurve` บน **Humanoid muscle curves** (เพื่อให้ใช้ได้ทุกเผ่า):
| Clip | คำอธิบาย |
|---|---|
| `Chibi_Idle` | bob ขึ้นลง 0.015 ทุก 1.2 วินาที, แขนแกว่ง ±3° |
| `Chibi_Run` | 4 คีย์ต่อรอบ 0.5 วินาที, ขาแกว่ง ±35°, แขน ±40°, ลำตัวเอียงหน้า 8°, เด้ง 0.03 |
| `Chibi_Hit` | สะดุ้งถอย 0.15 วินาที |
| `Chibi_Death` | ล้มหงาย + scale ลงเล็กน้อย 0.6 วินาที |
| `Chibi_Victory` | กระโดด 0.1 + ชูแขนขวา |
| `Chibi_Attack_<Class>` | ท่าโจมตีพื้นฐาน 1 ท่าต่อคลาส (สำหรับ upper-body layer) |
ถ้าผู้ใช้ใส่ clip จาก Mixamo/asset store ภายหลัง ให้แทนใน Override Controller ได้เลย

### 10.7 สิ่งที่ห้ามทำ (ตามกติกา repo)
- ห้ามแก้ `.prefab`, `.asset`, `.unity` ด้วยมือ — สร้างผ่าน Editor script เท่านั้น
- ห้ามเปลี่ยน tech stack (เช่นเพิ่ม package ใหม่) โดยไม่ถาม — **FBX Exporter (`com.unity.formats.fbx`)** ในหัวข้อ 11 ต้องถามก่อน
- ห้ามใช้ `System.Random` / `UnityEngine.Random` ในการสุ่มรูปลักษณ์ ให้ใช้ `SeededRandom`
- จบงานทุกครั้ง: สรุปไฟล์ที่เพิ่ม/แก้, เมนูที่ผู้ใช้ต้องกด, วิธีตรวจ

---

## 11. การอัปเกรดเป็นโมเดล Blender / ศิลปิน

โมเดล procedural ใช้ได้จริงจนถึง soft launch แต่ถ้าต้องการคุณภาพระดับ Tower Fortress ให้เปลี่ยนเป็นโมเดลจาก Blender ภายหลัง:
1. **Export ต้นแบบ:** เพิ่มเมนู `Export Chibi Blockouts to FBX` (ใช้ FBX Exporter package — ต้องถามผู้ใช้ก่อนติดตั้ง)
   ได้ไฟล์ `<Race>_<Build>_Blockout.fbx` ที่มี skeleton + mesh ทุก slot ให้ศิลปินใช้เป็นขนาดอ้างอิง
2. **กติกาสำหรับโมเดลที่มาแทน:** ชื่อกระดูกและลำดับชั้นตามหัวข้อ 3 ทุกตัว, ตำแหน่งข้อต่อคลาดได้ไม่เกิน ±10%, Rest pose = T-pose,
   export: scale 1, +Y up, apply transforms (ตาม CLAUDE.md), แยก mesh ตาม slot, ตั้งชื่อ mesh `<slot>_<partId>`
3. **ระบายสี:** คงระบบ Region ID ไว้ — ศิลปินลง vertex color alpha ตามตารางหัวข้อ 8.1 หรือเปลี่ยนเป็น gradient atlas (uv0) แล้วให้ shader อ่าน region จาก mask
4. **สลับเข้าเกม:** ชี้ `AppearancePartDefinition.mesh` ไปที่ mesh ใหม่ โค้ดเกมไม่ต้องเปลี่ยน
5. **ทางเลือก:** Claude Code เขียน Blender Python (`bpy`) สร้าง blockout แบบเดียวกันแบบ headless (`blender -b -P gen_chibi.py`) ได้
   เหมาะเมื่อต้องการ modifier เช่น Subdivision/Bevel/Remesh ที่ทำใน Unity ยาก

---

## 12. แผนงานแบบ MVP Phase (แต่ละ phase ไม่เกิน 2 เดือน)

ทำหลัง Phase 0 ของ repo และวางคู่ขนานกับ Phase 1–3 ของ Roadmap ใน `CLAUDE.md`

| MVP Phase | ระยะเวลา | ขอบเขต | เสร็จเมื่อ |
|---|---|---|---|
| **C1 — Rig & Kit** | 2–3 สัปดาห์ | MeshKit 6 primitive, skinning, skeleton factory, Avatar factory, ChibiToon shader, **Human Build A** 1 ตัว (Body + Head + ตา + ผม 1 แบบ), placeholder Idle/Run | prefab Human เดินในฉาก Sandbox ด้วย Animator Humanoid, `avatar.isHuman = true`, tris ≤ 3,000, test ผ่าน |
| **C2 — Races & Appearance** | 3–5 สัปดาห์ | 4 เผ่า × 2 Build, Head 4 ทรง, Eyes/Brows/Mouth, ผม 6 แบบ, เครา 4 แบบ, เขี้ยว, `CharacterMeshCombiner` + bake สี, พาเลต, เชื่อม `AppearancePartDefinition` กับหน้าสร้างตัวละคร (Phase 1 ของ repo) | หน้าสร้างตัวละครสลับทุกชิ้นและสีได้ preview หมุนได้, ตัวละคร 1 ตัว = 1–2 draw call |
| **C3 — Classes & Weapons** | 3–4 สัปดาห์ | ชุดเริ่มต้น 7 คลาส, Headgear + flag ซ่อนผม, อาวุธ 7 แบบ + มือรอง/หลัง 6 ชิ้น, sockets, ท่าโจมตี placeholder ต่อคลาส, Lineup scene | ทุกคลาสถืออาวุธถูกมือและทิศ ในท่า Idle/Run/Attack ทั้ง 4 เผ่า ไม่ทะลุหัว |
| **C4 — Enemy/Boss & Polish** | 2–4 สัปดาห์ | โทนศัตรู, outline สำหรับผู้เล่น/บอส, hit flash, LOD ศัตรู, cache mesh ตาม profile hash, Export FBX blockout (ถ้าผู้ใช้อนุมัติ package) | บอสสุ่มจาก seed เดิมได้หน้าตาเดิม, ฉาก 30 ศัตรู + บอสได้ 60fps บน iPhone 12 |

---

## 13. Acceptance Checklist

`ChibiValidation` ต้องตรวจทุกข้อและรายงานใน Console:
- [ ] ทุก prefab มีกระดูกครบตามหัวข้อ 3.1 ชื่อถูกต้อง และ rest rotation = identity
- [ ] `avatar.isValid && avatar.isHuman` ทุกเผ่า × Build
- [ ] ความสูงรวม (bounds ของ Body + Head) อยู่ใน ±3% ของ `totalH`
- [ ] tris ต่อชิ้นไม่เกินงบ (หัวข้อ 9), ทั้งตัวไม่เกิน 3,000
- [ ] boneWeights ≤ 2 ต่อ vertex และผลรวม = 1
- [ ] ทุก vertex มี region id ที่อยู่ในตาราง 8.1
- [ ] sockets ครบ 7 จุด
- [ ] ผมทุกแบบที่มี flag `HideUnderHeadgear` ซ่อนได้ถูกต้องเมื่อใส่ Headgear
- [ ] Elf ไม่มีตัวเลือก FacialHair, เฉพาะ Orc มี Tusks
- [ ] EditMode tests: `RegionColorBaker`, สูตรตำแหน่งกระดูก, primitive (จำนวน vertex/tris ตาม segment, normals ไม่เป็น NaN)

**ตรวจด้วยตา (ผู้ใช้):** เปิด Lineup scene แล้วดูจากกล้องมุม 55° ว่าแยกเผ่าและคลาสได้ทันที ตาไม่ถูกผมบัง อาวุธหันถูกทิศ

---

## 14. Prompt สำหรับสั่ง Claude Code

คัดลอกไปใช้ทีละ phase:

```text
อ่าน docs/CharacterArt.md, docs/GDD.md (หัวข้อ 2, 3.1–3.4) และ CLAUDE.md ให้ครบก่อน
แล้วทำ MVP Phase C1 — Rig & Kit ตามหัวข้อ 10 และ 12 ของ CharacterArt.md

ข้อกำหนด:
- สร้างทุกอย่างผ่าน Editor script ที่เมนู Tools/RealmWardens/Build/Chibi Characters ห้ามแก้ YAML ด้วยมือ
- mesh เป็น .asset (ยังไม่ใช้ FBX), Humanoid Avatar สร้างด้วย AvatarBuilder ตามหัวข้อ 3.3
- ระบายสีด้วย vertex color + Region ID ตามหัวข้อ 8.1 และเขียน shader RealmWardens/ChibiToon ตาม 8.3
- เขียน EditMode tests ตามหัวข้อ 13 ข้อสุดท้าย
- ให้ builder รันซ้ำได้โดยไม่เปลี่ยน GUID ของ asset
- ถ้าต้องเพิ่ม package หรือแก้ GDD ให้ถามก่อน

จบงานให้สรุป: ไฟล์ที่เพิ่ม/แก้, เมนูที่ต้องกดใน Editor ตามลำดับ, วิธีตรวจผล และผล validation ที่คาดหวัง
```

สำหรับ phase ถัดไป เปลี่ยนบรรทัดแรกเป็น `ทำ MVP Phase C2 — Races & Appearance` (หรือ C3, C4) และให้อ่าน CHANGELOG ของ phase ก่อนหน้าด้วย
