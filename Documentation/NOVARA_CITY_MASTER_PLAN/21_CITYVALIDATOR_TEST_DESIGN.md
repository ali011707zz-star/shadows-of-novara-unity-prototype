# 21 — تصميم منظومة التحقق متعددة المستويات (`Novara.CityValidator` + `UnitySceneColliderAudit`)

> **المبدأ الحاكم:** يُمنع خلط **التحقق من البيانات والهندسة** (نقي بدون Unity، يعمل في CI خلال `< 2s`) مع **التحقق من التصادمات الفعلية داخل مشهد Unity**! لذلك تُقسَّم المنظومة إلى **ثلاثة مستويات مستقلّة**.

---

## 1. المستويات الثلاثة للتدقيق

```mermaid
flowchart LR
    L1["Level 1: Data Validation\n(Pure C# / .NET CI)"] --> L2["Level 2: Geometry Validation\n(Pure C# / .NET CI)"]
    L2 --> GEN["City Generation\n(Future Phase)"]
    GEN --> L3["Level 3: UnitySceneColliderAudit\n(Unity EditMode + PlayMode Physics)"]
```

- **`ERROR`** = مانع للانتقال (`Exit Code 1`). **`WARNING`** = يحتاج مراجعة هندسية. **`INFO`** = إحصائية.

---

## 2. `Level 1 — Data Validation` (سلامة القيم والمراجع والحدود)

| المعرّف | القاعدة | الشرط الرياضي / المنطقي | الخطورة |
|---|---|---|---|
| `L1-WORLD-01` | صحة أبعاد العالم والشبكة | `playableSize = 4000`, `chunkSize = 256`, `gridSpan = 4096 ≥ 4000`, صفر `NaN/Infinity` | `ERROR` |
| `L1-DIST-01` | عدم تداخل حدود الأحياء وتغطيتها | مجموع المساحات = `16,000,000 m² (±1 m²)`, تقاطع أي حيين `≤ 0.01 m²` | `ERROR` |
| `L1-WATER-01` | **عدم وضع مبانٍ أو معالم داخل البحر/الأحواض** | أي `Building` أو `Landmark` غير موسوم `isMarineStructure` يقع داخل `WaterBodies` | `ERROR` |
| `L1-ROAD-01` | **مطابقة معادلة `ROW` للمقاطع السبعة** | `abs((Roadway+Median+Shoulders+Parking+Cycle+Sidewalks+Buffers) - declaredROW) ≤ 0.001 m` | `ERROR` |
| `L1-ROAD-02` | سلامة السرعات وعدد المسارات | `laneWidth ∈ [2.75, 4.25]` للمركبات، `speedLimit > 0` | `ERROR` |
| `L1-LM-01` | اتساق نظام `Pivot` للمعالم | وجود `footprintId` و`footprintCentroidXZ` داخل الحي، وتنبيه عند انزياح `> 0.5 m` عن مركز البصمة | `ERROR / WARNING` |
| `L1-CHK-01` | صحة فهرسة الـChunks | `cx, cz ∈ [0,15]`, مالك وحيد `primaryChunkKey` لكل مبنى/معلم، تطابق `schemaVersion` و`SHA-256` | `ERROR` |
| `L1-PARK-01` | سلامة `ParkingAreas` | وجود `accessRoadId` صالح و`stallCount >= 1` ومقاس الموقف `≥ 2.2 × 4.8 m` | `ERROR` |

---

## 3. `Level 2 — Geometry Validation` (سلامة المضلعات والاتصال والتقاطعات)

| المعرّف | القاعدة | الشرط الرياضي / الهندسي | الخطورة |
|---|---|---|---|
| `L2-POLY-01` | سلامة مضلعات المباني والأراضي والساحات | `vertices ≥ 3`, توجيه `CCW`, مساحة `> 0`, **صفر تقاطع ذاتي (`Self-Intersection`)** | `ERROR` |
| `L2-ROAD-01` | **انعدام الفجوات (`Road Gaps`)** | مسافة نهاية كل `RoadSegment` عن مركز `Intersection` المرتبط `≤ outerRadius + 0.05 m` | `ERROR` |
| `L2-ROAD-02` | **ترابط شبكة الطرق (`Connectivity`)** | `BFS/DFS` على طرق السيارات (`Highway..Service`): مكوّن متصل واحد (`1 connected component`) | `ERROR` |
| `L2-ROAD-03` | منع انتهاء الطرق في البحر | كل طرف طريق قرب `coastline` يتصل بعقدة/دوار/ساحة أو موسوم `isPlannedMarinePier` | `ERROR` |
| `L2-INT-01` | سلامة التقاطعات والدوارات | مسافة بين تقاطعين `≥ r1+r2+4 m`، زاوية ذراعين `≥ 25°`، حلقة الدوار `≥ 7.0 m` | `ERROR` |
| `L2-BLDG-01` | **عدم تداخل المباني مع الطرق/الأرصفة/المباني** | `area(building ∩ roadCorridor) == 0` بهامش `≥ 0.25 m`، واحتواء المبنى داخل `Parcel`، وصفر تداخل مبنيين (عدا `isPartyWall`) | `ERROR` |
| `L2-SW-01` | صحة حدود الأرصفة والممرات | عرض كل `PedestrianPath` وممر ساحة `≥ 2.20 m`، وخلوّ `Parking Lay-by` من أسفلت المسارات المتحركة | `ERROR` |
| `L2-COLL-01` | اتساق بيانات التصادم المسبقة | حظر `SingleBox` للمباني المقعرة (`OBB/area > 1.25`)، وصفر تداخل `Props` مع الأسفلت (`≥ 0.45 m`) أو المداخل (`r = 1.8 m`) | `ERROR` |
| `L2-CHK-02` | تطابق نقاط قصّ الطرق على حدود `256 م` | وجود الشريحة في **كلا** الـChunks المتجاورين بتطابق رأسَي الحدود `≤ 0.001 m` | `ERROR` |

### اختبارات العكسية المطلوبة (`Negative Unit Tests`)
تحقن الاختبارات أخطاءً متعمّدة وتثبت اكتشافها (وليس مجرد إرجاع `PASS`!): (1) حي متداخل، (2) مبنى في البحر، (3) خلل في جمع `ROW`, (4) مضلع `Bowtie` متقاطع ذاتيًا، (5) فجوة طريق `0.5 م`، (6) `Hero Car` موضوعة داخل مسار القيادة، (7) `L-Shape` مع `SingleBox`، (8) طريق يعبر `X=256` غير مقصوص!

---

## 4. `Level 3 — Scene Validation: UnitySceneColliderAudit` (نظام مستقل داخل Unity!)

يعمل **حصريًا بعد توليد مشاهد Unity المستقبلية** (بأمر Editor `EditMode` + اختبار مشي/قيادة `PlayMode`):

| الفحص | التقنية (`Unity Physics Queries`) | شرط النجاح |
|---|---|---|
| **1. فحص `Colliders` الفعلية** | جرد كل `Collider` (غير `Trigger`) في المشهد والتأكد من عدم وجود `Scale` سالب أو `MeshCollider` مقعر ديناميكي | `0` أخطاء تكوين |
| **2. Collider أكبر من المجسم المرئي** | مقارنة `collider.bounds` مقابل `renderer.bounds` للمباني والأعمدة (`±0.25 m` سماحية للمظلات فوق `3.5 م`!) | `0` انتهاكات في طبقة `0–3.5 م` |
| **3. اكتشاف الحواجز الخفية في الممرات** | إطلاق `Physics.CapsuleCast` (بنفس مقاس اللاعب: `r = 0.35 m`, `h = 1.80 m`) على طول كل `PedestrianPath` وأزقة الممرات | **`100%` من الممرات قابلة للعبور بلا اعتراض!** |
| **4. اختبار مداخل المباني والسيارة** | `Physics.CheckSphere(entryPoint, 1.2 m)` أمام كل باب، وفحص **`Hero Car Lay-by (-28, 2.50, +90)`** (`OverlapBox` خالٍ إلا من السيارة نفسها!) | صفر عوائق غير متوقعة |
| **5. فحص التداخل بين عناصر الطريق** | `Raycast` عمودي منتظم كل `2 م` على سطح الأسفلت والأرصفة للتحقق من عدم وجود هبوط/قفز `> 0.03 m` عند مفاصل `Chunks` أو تداخل `Curb` داخل الأسفلت | اتصال مستمر سلس |
| **6. اختبار `PlayMode` عملي** | تحريك وكيل لاعب آلي بين `Spawn → Hero Car → Civic Plaza → Souq Alley`، وتوجيه سيارة آليًا عبر الدوار والتقاطع | `0` حالات تعلّق أو سقوط خارج العالم |
