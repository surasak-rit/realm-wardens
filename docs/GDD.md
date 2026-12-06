# Game Design Document — Realm Wardens (ชื่อชั่วคราว)

> เอกสารนี้คือ **แหล่งความจริงด้านการออกแบบเกม** (อะไร/ทำไม)
> ส่วนวิธีสร้าง (stack, โครงโค้ด, roadmap) อยู่ใน `CLAUDE.md`
> ตัวเลขทั้งหมดเป็นค่าตั้งต้นสำหรับ balance ใส่ไว้ใน ScriptableObject และปรับได้

## 0. Vision & Pillars
**One-liner:** สร้างนักรบในแบบของคุณ ตะลุยทำลายป้อมปราการศัตรู และตามล่าอาวุธสถิตวิญญาณที่มีพลังไม่ซ้ำใคร

**Design Pillars**
1. **ตัวละครของฉัน** — เผ่า × คลาส × skill tree × Essence ทำให้แต่ละคนเล่นไม่เหมือนกัน
2. **เล่นง่าย มือเดียว** — joystick เดียว โจมตีอัตโนมัติ มีปุ่ม AUTO สกิล เล่นสั้น ๆ ได้
3. **ความตื่นเต้นของการได้ของ** — ดรอปหายาก การเปิดเผย Essence และบอสสุ่มที่ไม่ซ้ำ
4. **ยุติธรรม** — หาของสำคัญได้ครบโดยไม่ต้องจ่ายเงิน มี pity และแสดงอัตราดรอป

**กลุ่มเป้าหมาย:** ผู้เล่นมือถือ 16–35 ปี ชอบ RPG สะสมของ / idle-arcade, เซสชันละ 3–10 นาที
**แพลตฟอร์ม:** iOS (หลัก), Android — Portrait
**อ้างอิง:** Tower Fortress: Castle RPG (กล้องและภาพ), เกมแนว survivor-like (การโจมตีอัตโนมัติ)

## 0.1 Core Loop
```
สร้างตัวละคร → ออกสำรวจโซน → ทำลายค่าย/ศัตรู → เก็บ EXP, วัสดุ, อาวุธ
      ↑                                              ↓
 ปรับ build ← ลงแต้มสกิล / merge / Forge ← เลเวลอัป, ลุ้น Essence
      ↓
 ท้าบอสสุ่มท้ายโซน → ปลดล็อกโซนใหม่ (biome ใหม่, modifier ใหม่)
```
- **Session loop (3–10 นาที):** เคลียร์ 1 location หรือ 1 บอส
- **Meta loop:** สะสม Essence ครบ Codex, ดัน Mastery ถึง Awakening, ลอง build เผ่า×คลาสใหม่

## 1. ภาพรวมเกม
เกมมือถือแนว **idle-arcade RPG แบบ 3D** ได้แรงบันดาลใจจากเกมแนว Tower Fortress: Castle RPG
แต่ตัวละครหลักเป็น **นักรบ (humanoid) ที่ผู้เล่นสร้างเองตอนเริ่มเกม** โดยเลือก **เผ่าพันธุ์ คลาส (อาชีพ) และรูปลักษณ์**
คลาสมี 7 แบบตามอาวุธ (มือเปล่า ดาบ กระบอง ไม้เท้า แส้ ธนู ปืน) แต่ละคลาสมี **ต้นไม้ทักษะ (skill tree) ของตัวเอง**
ผู้เล่นบังคับตัวละครด้วย virtual joystick ตัวละครโจมตีปกติอัตโนมัติด้วยอาวุธประจำคลาส และใช้สกิลที่ปลดล็อกจาก skill tree
พร้อม **ช่องอุปกรณ์เสริม (gear slots)** ที่ทำงานอัตโนมัติ ผู้เล่นตะลุยทำลายค่ายและป้อมปราการศัตรู เก็บของ แล้ว merge/อัปเกรดให้แกร่งขึ้น

- แพลตฟอร์ม: iOS (หลัก), Android
- เป้าหมายประสิทธิภาพ: 60 fps บน iPhone 12 ขึ้นไป, draw calls < 150, tris บนจอ < 150k
- Orientation: Portrait

## 2. สไตล์ภาพ (Visual Target)
- **3D low-poly stylized** สีสด ขอบมน สัดส่วนตัวละครแบบ **chibi กึ่งการ์ตูน** (หัวใหญ่ ~1:3) ให้อ่านง่ายจากมุมสูง
- กล้อง **perspective** มุมก้ม ~55°, FOV ~35–40, ติดตามผู้เล่นแบบ smooth damping, ไม่หมุนตาม
- Shader: URP Simple Lit หรือ custom toon 2-band + rim light เบา ๆ
- Texture: gradient atlas / hand-painted ขนาดเล็ก (256–512) ใช้ร่วมกันหลายโมเดล
- สีผิว ผม ชุด เปลี่ยนด้วย **MaterialPropertyBlock / color tint** ไม่สร้าง material ใหม่ต่อตัว
- แสง: Directional light 1 ดวง + soft shadow (shadow distance สั้น ~30m), ambient สว่าง
- พื้น: plane สีเขียวมี noise เบา ๆ, ถนนเป็น decal หรือ vertex color
- Post-processing: ไม่ใช้ หรือใช้แค่ color grading เบา ๆ
- UI: ปุ่มการ์ตูนมีขอบ, ตัวเลขดาเมจลอย, HP bar สีเขียวบนหัวตัวละคร

## 3. Gameplay Systems

### 3.1 Character Creation (ก่อนเริ่มเกมครั้งแรก)
ลำดับหน้าจอ: **เลือกเผ่า → เลือกคลาส → ปรับรูปลักษณ์ → ตั้งชื่อ → ยืนยัน**
- ฉากสร้างตัวละครเป็น 3D preview หมุนดูได้ (ลากนิ้ว), มี idle/emote animation ของแต่ละเผ่า
- หน้าเลือกคลาส: ตัวละครถืออาวุธของคลาสนั้นทันที เล่นท่าโจมตีตัวอย่าง แสดงกราฟ stat และสาขาของ skill tree แบบย่อ
- เผ่าและคลาสจับคู่ได้อิสระทุกแบบ (4 × 7 = 28 แบบ)
- เปลี่ยนเผ่า/คลาสภายหลังได้ด้วยไอเทมพิเศษเท่านั้น (Phase 7) ส่วนรูปลักษณ์แก้ได้ฟรีใน Wardrobe

**เผ่าพันธุ์ (ScriptableObject `RaceDefinition`)** — เริ่มต้น 4 เผ่า ออกแบบให้เพิ่มได้ง่าย
| เผ่า | จุดเด่น (base stats) | Passive ประจำเผ่า |
|---|---|---|
| Human | สมดุลทุกด้าน | +10% EXP / Gold ที่ได้รับ |
| Elf | เร็ว, ระยะโจมตีไกล, HP ต่ำ | +15% Range ของอาวุธระยะไกล |
| Dwarf | HP/Armor สูง, ช้า | ดาเมจระเบิด/AoE +20% |
| Orc | ดาเมจสูง, Armor ต่ำ | ฟื้น HP เล็กน้อยเมื่อทำลายเป้าหมาย |

- `RaceDefinition` เก็บ: ชื่อ, คำอธิบาย, base stats, passive (อ้างถึง `PassiveEffect` SO), body mesh, ขอบเขตสีผิวที่เลือกได้, scale ตัวละคร, voice/SFX set
- ค่า stat ต่างกันไม่เกิน ±20% เพื่อไม่ให้มีเผ่าที่ "ต้องเลือก"

**การปรับรูปลักษณ์ (Modular Character)**
- เพศ/รูปร่าง: 2 แบบต่อเผ่า
- ใบหน้า: 4 แบบ, ทรงผม: 6 แบบ (+ไม่มีผม), หนวด/เครา (Dwarf, Human, Orc)
- สี: ผิว (ตามช่วงของเผ่า), ผม, ตา, สีหลักของชุด
- ระบบ: ชิ้นส่วน SkinnedMeshRenderer ใช้ skeleton เดียวกัน สลับ mesh ได้ (`CharacterAppearance` + `AppearancePartDefinition`)
- บันทึกเป็น `CharacterProfile` (race id, class id, part ids, color hex, ชื่อ, skill allocation) ลง save file

### 3.2 Classes & Skill Trees
**คลาส (ScriptableObject `ClassDefinition`)** — 7 คลาส ผูกกับประเภทอาวุธ (`WeaponType`)
| คลาส | อาวุธ | ระยะ | สไตล์การโจมตีปกติ | สาขา skill tree (3 สาย) |
|---|---|---|---|---|
| Brawler | มือเปล่า/สนับมือ | ประชิด | ต่อยเร็วมาก คอมโบ 3 จังหวะ คริติคอลสูง | Combo / Iron Body / Chi |
| Swordsman | ดาบ | ประชิด | ฟันเป็นวงโค้งหน้า (cleave) สมดุล | Blade Dance / Guardian / Sword Aura |
| Crusher | กระบอง/ค้อน | ประชิด | ช้า หนัก กระแทกพื้น stun | Earthshaker / Bulwark / Holy Smite |
| Mage | ไม้เท้า | ไกล | ยิงลูกเวท มี AoE เล็ก | Fire / Frost / Arcane |
| Lasher | แส้ | กลาง | ฟาดกวาดหลายเป้า ดึง/ทำให้ช้า | Chain / Venom / Beast Tamer |
| Archer | ธนู | ไกลมาก | ยิงเป้าเดียว แม่นยำ | Sniper / Multishot / Trapper |
| Gunner | ปืน | กลาง–ไกล | ยิงชุด แล้วรีโหลด | Gunslinger / Demolition / Engineer (วางป้อม) |

- `ClassDefinition` เก็บ: ชื่อ, คำอธิบาย, `WeaponType`, stat modifier, basic attack (`SkillDefinition`), `SkillTreeDefinition`, Animator Override Controller, อาวุธเริ่มต้น
- คลาสประชิดได้ HP/Armor สูงกว่าและมี lifesteal/dash เล็กน้อย เพื่อชดเชยการต้องเข้าใกล้ศัตรู
- การโจมตีปกติทำงานอัตโนมัติเมื่อมีเป้าในระยะของคลาส (ประชิดจะ auto-face เป้าที่ใกล้สุด)

**Skill Tree (ScriptableObject `SkillTreeDefinition` + `SkillNode`)**
- แต่ละคลาสมี 3 สาขา สาขาละ ~8 node (รวม ~24 node ต่อคลาส) ประเภท node:
  - **Stat** — เพิ่มค่าพลัง (+% damage, +attack speed ฯลฯ)
  - **Active** — ปลดล็อกสกิลใหม่
  - **Upgrade** — แก้สกิลที่มีอยู่ (เพิ่มจำนวนเป้า, ระยะ, เพิ่มสถานะ burn/slow/stun)
  - **Capstone** — node สุดท้ายของสาขา เป็น ultimate หรือ passive ที่เปลี่ยนวิธีเล่น
- node มีเงื่อนไข: node ก่อนหน้า + แต้มที่ลงในสาขาขั้นต่ำ
- ได้ **1 skill point ต่อเลเวล** (+ โบนัสจากเควส/บอส)
- **Respec:** ฟรีจนถึงเลเวล 10 หลังจากนั้นใช้ Gold
- **ช่องสกิล:** active 3 ช่อง + ultimate 1 ช่อง แสดงเป็นปุ่มด้านขวาล่าง
  มีปุ่ม **AUTO** ให้ร่ายสกิลอัตโนมัติเมื่อ cooldown พร้อม (รักษาความเป็นเกม idle)
- **ระบบสกิลเป็นแบบประกอบ (composable):** `SkillDefinition` = targeting + list ของ `SkillEffect`
  (Damage, AreaDamage, Projectile, Dash, Buff, Debuff/Status, Summon, Heal, PlaceTurret)
  สร้างสกิลใหม่ได้ด้วยการประกอบ effect ใน ScriptableObject ไม่ต้องเขียนคลาสใหม่ต่อสกิล

### 3.3 Player Character
- เคลื่อนที่ด้วย floating virtual joystick (ฝั่งล่างซ้ายของจอ), หมุนตัวไปตามทิศทางเดิน
- Animation: Idle, Run, Hit, Death, Victory + upper-body layer สำหรับท่าโจมตี (คลาสระยะไกลเดินไปยิงไปได้;
  คลาสประชิดใช้ท่าโจมตีเต็มตัวและช้าลงขณะโจมตี) — ท่าทั้งหมดมาจาก override controller ของคลาส
- Stats = base ของเผ่า × modifier ของคลาส + เลเวล + skill tree + อุปกรณ์: HP, Armor, Move Speed, Attack Speed, Damage, Crit
- **ช่องอุปกรณ์:** อาวุธหลัก (ต้องตรง `WeaponType` ของคลาส), มือรอง, หลัง/ไหล่, familiar 2 ช่อง, เกราะ
  เริ่มเปิด 2 ช่อง (อาวุธหลัก + เกราะ) ปลดล็อกเพิ่มตามเลเวล
- อุปกรณ์ที่ติดตั้งแสดงบนตัวละครจริง (attach กับ bone socket เช่น RightHand, LeftHand, Back, ShoulderL)

### 3.4 Gear (ScriptableObject `GearDefinition`)
| ประเภท | Slot | ตัวอย่าง / พฤติกรรม |
|---|---|---|
| Weapon | อาวุธหลัก | ของแต่ละ `WeaponType` เช่น Iron Sword, Oak Staff, Flintlock — เปลี่ยน stat และ effect ของการโจมตีปกติ |
| Off-hand | มือรอง | Shield (ดาบ/กระบอง), Tome (ไม้เท้า), Quiver (ธนู), Ammo Belt (ปืน) — จำกัดตามคลาส |
| Back Turret | หลัง/ไหล่ | Mini Ballista ป้อมเล็กบนหลัง หมุนเล็งอิสระ (ทุกคลาส) |
| Familiar | Familiar | Arcane Orb ลอยรอบตัว ยิงลำแสง / chain (ทุกคลาส) |
| Armor | เกราะ | เพิ่ม Armor / HP regen |

- อุปกรณ์ที่โจมตีเองหาเป้าในระยะ (sphere overlap + layer mask) → หมุน/เล็ง → ยิง projectile (object pool)
- Stats: Damage, Attack/Fire Rate, Range, Projectile Speed, AoE Radius
- **Level up:** ใช้อุปกรณ์ซ้ำ (duplicate) เป็นวัตถุดิบ → ค่าเพิ่ม (popup "LEVEL UP Damage 63 > 72")
- **Evolve:** ครบเลเวลที่กำหนด → ได้ ability ใหม่ และหน้าตาอุปกรณ์เปลี่ยน
- อุปกรณ์บางชิ้นมี **race/class synergy** (เช่น Elf + Archer, Dwarf + Crusher ได้โบนัส) อ่านค่าจาก `PassiveEffect`
- **ระบบ Item Instance:** อุปกรณ์ที่ผู้เล่นถือเป็น `GearInstance` (instance id, definition id, level, rolled stats, essence id, mastery)
  ไม่ใช่แค่อ้าง `GearDefinition` เพราะอาวุธชนิดเดียวกันแต่ละชิ้นอาจต่างกัน

**การได้อาวุธ**
- **ดรอป:** จากศัตรู ค่าย และบอส ผ่าน `LootTable`
- **สร้าง (Forge):** ที่ช่างตีเหล็กใน Hub ใช้วัสดุ + Gold ตามสูตร `CraftingRecipe` เลือกประเภทอาวุธได้ (ตรงคลาสหรือไม่ก็ได้)
- การดรอปและการสร้างทั้งหมดผ่าน `LootRoller` ตัวเดียว (pure C#, รับ seed) ใช้ทั้งการทอยค่า stat และโอกาสเกิดอาวุธพิเศษ

### 3.5 Essence Weapons — อาวุธสถิตวิญญาณ (อาวุธพิเศษ)
อาวุธที่ดรอปหรือสร้างขึ้นมีโอกาสเล็กน้อยเป็น **Essence Weapon** คืออาวุธที่มีวิญญาณโบราณ (Essence) สถิตอยู่
แต่ละ Essence มี **พลังเฉพาะตัวที่ไม่ซ้ำกับใคร** พร้อม **จุดอ่อน** เสมอ เป็นของหายากที่ผู้เล่นตามสะสม
(แรงบันดาลใจด้านกลไกจากผลไม้ปีศาจ แต่ชื่อ ภาพ และพลังทั้งหมดต้องเป็นของเกมเอง ห้ามใช้ชื่อหรือดีไซน์จาก One Piece)

**ประเภท Essence (ScriptableObject `EssenceDefinition`)**
| ประเภท | แนวคิด | ตัวอย่าง |
|---|---|---|
| **Elemental** | ร่างกายกลายเป็นธาตุ — ภูมิคุ้มกันดาเมจกายภาพบางส่วน + สกิลธาตุ | Ember (ไฟ), Glacier (น้ำแข็ง), Tempest (สายฟ้า), Dune (ทราย) |
| **Beast** | แปลงร่างเป็นร่างผสมสัตว์ชั่วคราว — stat เพิ่มมาก + ท่าโจมตีเปลี่ยน | Dire Wolf, Phoenix (ฟื้นคืนชีพ 1 ครั้ง/การต่อสู้), Wyrm |
| **Anomaly** | กฎพิเศษที่บิดกลไกเกม | Gravity (ดูดศัตรู/ของ), Mirror (สะท้อน projectile), Echo (ร่างแยก), Chrono (ทำให้ทุกอย่างรอบตัวช้า), Magnet |

**พลังตามระดับ Mastery (1–5)** — Mastery เพิ่มจากการใช้อาวุธต่อสู้ (EXP จากการฆ่า) และจาก Essence Shard
- Lv1: **Passive** ประจำ Essence (เช่น Ember: โจมตีปกติติดไฟ)
- Lv3: **Essence Skill** — ได้ช่องสกิลพิเศษช่องที่ 5 (นอกเหนือจาก skill tree)
- Lv5: **Awakening** — ultimate แปลงร่าง/เปลี่ยนสภาพชั่วคราว พร้อม VFX เต็มรูปแบบ
- พลังปรับตามคลาสที่ใช้ได้ (เช่น Ember กับ Archer = ลูกธนูไฟระเบิด, กับ Brawler = หมัดเพลิงคอมโบ)
  ผ่าน `EssenceClassVariant` (ถ้าไม่ได้กำหนด ใช้ค่า default)

**จุดอ่อน (Weakness)** — ทุก Essence ต้องมีอย่างน้อย 1 ข้อ
- จุดอ่อนร่วม: ศัตรูประเภท **Sealbreaker** ทำดาเมจ ×1.5 ใส่ผู้ถือ Essence และสกัดการแปลงร่างได้
- จุดอ่อนเฉพาะ: เชื่อมกับ level modifier ของโซน เช่น Ember อ่อนลงในโซน "Rain", Tempest เสียหายเพิ่มในโซน "Flooded"
- ใช้ `WeaknessRule` ใน `EssenceDefinition` (เงื่อนไข + ผล)

**กฎการผูกพัน (Bond)**
- ติดตั้ง Essence Weapon ได้ **ครั้งละ 1 ชิ้น** เท่านั้น
- เปลี่ยน Essence ที่ผูกไว้ได้ แต่มี cooldown / ค่า Gold
- **ย้าย Essence** ไปอาวุธอีกชิ้นได้ด้วยพิธี Transfer ที่ Forge (อาวุธเดิมกลายเป็นอาวุธธรรมดา)
  ใช้ย้ายไปอาวุธที่ตรงคลาสหรืออาวุธเลเวลสูงกว่า
- Essence ไม่ถูกทำลายเมื่อ merge — ถ้าใช้ Essence Weapon เป็นวัตถุดิบ ระบบต้องถามยืนยันและย้าย Essence ไปชิ้นผลลัพธ์

**โอกาสเกิด (ค่าตั้งต้นใน `EssenceDropRules` ปรับได้)**
| แหล่ง | โอกาส |
|---|---|
| ศัตรู/ค่ายทั่วไป | 0.3% ต่อการดรอปอาวุธ |
| Forge ปกติ | 1% |
| Forge + ไอเทม **Essence Catalyst** | 5% |
| บอส | 5% (เพิ่มตามโซน สูงสุด 15%) |
- **Pity:** ทอยครบ 150 ครั้งโดยไม่ได้ → ครั้งถัดไปการันตี (นับรวมทุกแหล่ง, เก็บใน save)
- **ไม่ซ้ำ:** ไม่สุ่มได้ Essence ที่มีอยู่แล้ว จนกว่าจะสะสมครบทุกตัวในประเภทนั้น — หลังจากนั้นตัวซ้ำแปลงเป็น **Essence Shard** (ใช้อัป Mastery)
- อาวุธที่ได้เป็น `WeaponType` ของคลาสผู้เล่นเสมอ เมื่อดรอปจากศัตรู (กันได้ของที่ใช้ไม่ได้)
- **Weight ตามความหายาก:** Anomaly หายากที่สุด, Beast ปานกลาง, Elemental พบบ่อยที่สุด

**การแสดงผล**
- ตอนดรอป: แสงลำแสงเฉพาะสีขึ้นฟ้า + สโลว์โมชันสั้น ๆ + haptic + ป๊อปอัปเปิดเผยชื่อ Essence
- ตัวอาวุธมีออร่า/อนุภาคตาม Essence และชื่อพิเศษ เช่น "Emberfang — ดาบสถิตวิญญาณเพลิง"
- **Essence Codex:** หน้าสมุดสะสม แสดง Essence ทั้งหมดเป็นเงาดำจนกว่าจะค้นพบ (สร้างแรงจูงใจสะสม)

**ข้อกำหนด monetization (แนะนำ)**
- ห้ามขาย Essence ตรง ๆ ด้วยเงินจริง — ขายได้แค่ Catalyst/วัสดุ ซึ่งต้อง **แสดงอัตรา** ตามกติกา App Store
- Essence ควรหาได้ครบทุกตัวโดยไม่ต้องจ่ายเงิน (pity รับประกัน)

### 3.6 Enemies
- **Enemy Camp / Fortress:** ค่ายและป้อมปราการศัตรูที่ยิงกลับ มี HP bar
- **Enemy Units:** ทหารศัตรูเดินเข้ามาหา (NavMesh) — ใช้ humanoid rig เดียวกับผู้เล่นเพื่อแชร์ animation
- **Sealbreaker:** ศัตรูพิเศษ (หายาก) ที่ทำดาเมจแรงใส่ผู้ถือ Essence และสกัดการแปลงร่าง
- **Obstacles:** กำแพง ประตูไม้ ที่ทำลายได้
- **Boss:** ตัวละครแบบสุ่ม (ดู 3.7)

### 3.7 Random Boss (ScriptableObject `BossGenerationRules`)
บอสทุกตัวสร้างแบบสุ่มด้วยระบบเดียวกับการสร้างตัวละครของผู้เล่น (เผ่า + คลาส + รูปลักษณ์ + สกิล + อุปกรณ์)
- **สุ่มแบบมี seed:** `seed = hash(zoneId, bossIndex, ...)` บอสด่านเดิมจึงหน้าตาเดิมทุกครั้งที่เข้า
  และ test ได้ (ใส่ seed เดิมต้องได้ผลเดิม) ใช้ `SeededRandom` ของโปรเจกต์ (ผลเหมือนกันทุกแพลตฟอร์ม) ห้ามใช้ `System.Random` หรือ `UnityEngine.Random`
- **สิ่งที่สุ่ม:**
  - เผ่า: สุ่มจาก `RaceDefinition` ทั้งหมด (โซนกำหนด weight ได้ เช่น โซนภูเขาเจอ Dwarf บ่อย)
  - คลาส: สุ่มจาก 7 คลาส → ได้อาวุธ ท่าทาง และการโจมตีปกติของคลาสนั้น
  - สกิล: สุ่มสาขาหลัก 1 สาขาจาก skill tree ของคลาส แล้วจัดสรรแต้มตามระดับโซน (ใช้ระบบ skill tree เดียวกับผู้เล่น)
  - รูปลักษณ์: ชิ้นส่วนและสีจากพูลเดียวกับผู้เล่น + สีชุดโทนศัตรู (แดง/ดำ)
  - ชื่อและฉายา: ประกอบจากตารางคำตามเผ่า เช่น "Grukk the Ironjaw"
  - อุปกรณ์: 2–4 ชิ้นจาก `GearDefinition` ตามระดับโซน (บอสใช้อุปกรณ์แบบเดียวกับผู้เล่น)
  - **Essence Weapon:** มีโอกาสถือ (โซนท้าย ๆ สูงขึ้น) บอสใช้พลัง Essence ได้ตาม Mastery ที่สุ่มให้
    และต้องโดนจุดอ่อนของ Essence นั้นด้วย (ผู้เล่นใช้ประโยชน์ได้) — แสดงไอคอน Essence ที่ HP bar บอส
  - **Affix 1–3 อัน** จากพูล `BossAffix` เช่น Enraged (ดาเมจ↑ เมื่อ HP < 30%), Summoner (เรียกลูกน้อง), Shielded (โล่ตามรอบ), Swift (เร็ว↑), Vampiric (ดูดเลือด)
- **ความโดดเด่นทางภาพ:** scale ตัว x2–2.5, ออร่า/outline สีตาม affix, HP bar ใหญ่ด้านบนจอพร้อมชื่อและไอคอน affix
- **เฟส:** แบ่งตาม HP (100/60/30%) แต่ละเฟสเปิดใช้สกิล อุปกรณ์ หรือ affix เพิ่ม (เฟสสุดท้ายใช้ ultimate ของคลาส)
- **AI บอส:** คลาสประชิดไล่ประชิดผู้เล่น คลาสระยะไกลรักษาระยะ (kiting) — ร่ายสกิลเมื่อ cooldown พร้อม และมี telegraph (วงเตือนบนพื้น) ก่อนสกิลแรง
- **ความยาก:** stat = base ของเผ่า × modifier คลาส × ตัวคูณโซน × ตัวคูณจำนวน affix
  `BossGenerationRules` คุมขอบเขตไม่ให้สุ่มได้บอสที่เกินเกณฑ์ (power budget) — ถ้าเกินให้ลด affix
- **รางวัล:** การันตีอุปกรณ์ 1 ชิ้นจากที่บอสใช้ (ผู้เล่นเห็นก่อนสู้ว่าจะได้อะไร) + skill point โบนัส
  ถ้าบอสถือ Essence Weapon → โอกาสได้ Essence นั้น 30% (ไม่ได้ → ได้ Essence Shard)
  ถ้าอาวุธบอสไม่ตรงคลาสผู้เล่น ให้แปลงเป็นอาวุธประเภทเดียวกับคลาสผู้เล่นที่ระดับเท่ากัน
- **ทางเลือก (Phase 7):** บอสรายวันที่ใช้ seed จากวันที่ ทุกคนเจอบอสตัวเดียวกัน

### 3.8 World
- โลกแบบ open map แบ่งเป็น **Location / Zone** (Zone ละ biome)
- มี minimap วงกลมมุมขวาบน
- ด่านมี modifier เช่น "Enemy damage ↑" / "Weakness" แสดงตอนเข้าโซน
- Portal ข้าม biome
- (ทางเลือก) หมู่บ้านเริ่มต้นเป็น hub: ร้านค้า, Wardrobe, ช่างตีเหล็ก (upgrade)

### 3.9 Progression & Economy
- เลเวลตัวละคร (EXP จากการทำลายเป้าหมาย) → เพิ่ม base stats, ได้ skill point 1 แต้ม, ปลดล็อก gear slot
- สกุลเงิน: Gold (soft), Gems (hard)
- วัสดุ Forge (ดรอปตาม biome), Essence Catalyst, Essence Shard
- Timer แบบ idle (เช่น 12h 54m) สำหรับรางวัลสะสม
- Quest ง่าย ๆ (ทำลาย X, ไปถึง Location Y)

## 4. Monetization (หลักการ)
- Free-to-play + IAP + rewarded ads (ไม่มีโฆษณาบังคับระหว่างต่อสู้)
- ขายได้: cosmetic (ชุด/สกิน), Battle Pass, Gems, Essence Catalyst, ไอเทมเปลี่ยนเผ่า/คลาส
- ห้ามขาย Essence ตรง ๆ; ทุกอย่างที่สุ่มต้องแสดงอัตราดรอปในเกม (กติกา App Store)
- ไม่มีอะไรที่จำเป็นต่อการจบเนื้อหาหลักที่ต้องจ่ายเงินเท่านั้น

## 5. Open Questions (ยังไม่ตัดสินใจ)
- ชื่อเกมจริงและโลก/เนื้อเรื่อง (ธีม fantasy ทั่วไป หรือผสมกำลังภายใน)
- มีระบบ PvP / guild หรือไม่
- จำนวนโซนตอน launch และความยาวเนื้อหา
- Daily Boss ใช้ seed ร่วมกันทุกคน — ต้องมี server หรือไม่

## 6. Change Log
- 2026-12-03 — แยก GDD ออกจาก CLAUDE.md
- 2026-12-06 — 3.7: เปลี่ยนตัวสุ่มบอสเป็น `SeededRandom` (System.Random ให้ผลต่างกันบางแพลตฟอร์ม)
