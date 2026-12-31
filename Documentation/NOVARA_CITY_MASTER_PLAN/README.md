# المخطط الرئيسي الشامل لمدينة NOVARA CITY — Unity 6.7 LTS

> **الحالة:** اكتملت **المراجعة الهندسية الثانية والتصحيحات النهائية (`24–27`)** — **مُتحقّق منها رياضيًا وبانتظار اعتمادك النهائي قبل كتابة أي كود `CityData` / `CityValidator`.**  
> **المسار:** `Documentation/NOVARA_CITY_MASTER_PLAN/` (خارج مجلد `Assets/` فلا يؤثر على حجم الـAPK إطلاقًا).

---

## ترتيب القراءة الموصى به

1. **المدخل السريع:** [`00_MASTER_PLAN_OVERVIEW.md`](00_MASTER_PLAN_OVERVIEW.md) → [`01_CITY_IDENTITY.md`](01_CITY_IDENTITY.md)
2. **التصميم العمراني والخرائط:** [`02_WORLD_MASTERPLAN.md`](02_WORLD_MASTERPLAN.md) → [`03_DISTRICT_DESIGN.md`](03_DISTRICT_DESIGN.md) → [`04_ROAD_NETWORK.md`](04_ROAD_NETWORK.md)
3. **العمارة والفراغات واللعب:** [`05_ARCHITECTURE_SYSTEM.md`](05_ARCHITECTURE_SYSTEM.md) → [`06_PUBLIC_SPACES.md`](06_PUBLIC_SPACES.md) → [`07_GAMEPLAY_SPACES.md`](07_GAMEPLAY_SPACES.md) → [`17_VISUAL_REFERENCE_GUIDE.md`](17_VISUAL_REFERENCE_GUIDE.md)
4. **الهندسة والأداء والنموذج الأولي:** [`08_CITY_TECHNICAL_ARCHITECTURE.md`](08_CITY_TECHNICAL_ARCHITECTURE.md) → [`09_ANDROID_PERFORMANCE_PLAN.md`](09_ANDROID_PERFORMANCE_PLAN.md) → [`10_VERTICAL_SLICE_500M.md`](10_VERTICAL_SLICE_500M.md)
5. **البحث والتكديس والتراخيص:** [`14_OPEN_SOURCE_RESEARCH.md`](14_OPEN_SOURCE_RESEARCH.md) → [`15_RECOMMENDED_TECH_STACK.md`](15_RECOMMENDED_TECH_STACK.md) → [`16_ASSET_CANDIDATES.md`](16_ASSET_CANDIDATES.md) → [`13_ASSET_LICENSE_REGISTER.md`](13_ASSET_LICENSE_REGISTER.md)
6. **خارطة التنفيذ والمخاطر:** [`11_PRODUCTION_ROADMAP.md`](11_PRODUCTION_ROADMAP.md) → [`12_RISKS_AND_DECISIONS.md`](12_RISKS_AND_DECISIONS.md)
7. **وثائق التحقق ما قبل التنفيذ (A–C):** [`18_APPROVAL_DECISION_LOG.md`](18_APPROVAL_DECISION_LOG.md) → [`19_BASELINE_PROJECT_AND_BUILD_REPORT.md`](19_BASELINE_PROJECT_AND_BUILD_REPORT.md) → [`20_CITYDATA_DESIGN.md`](20_CITYDATA_DESIGN.md) → [`21_CITYVALIDATOR_TEST_DESIGN.md`](21_CITYVALIDATOR_TEST_DESIGN.md) → [`22_EXTERNAL_LIBRARIES_SANDBOX_PLAN.md`](22_EXTERNAL_LIBRARIES_SANDBOX_PLAN.md) → [`23_PRE_IMPLEMENTATION_PLAN.md`](23_PRE_IMPLEMENTATION_PLAN.md)
8. **التصحيحات الهندسية والاعتماد النهائي:** [`24_ENGINEERING_CORRECTIONS_REPORT.md`](24_ENGINEERING_CORRECTIONS_REPORT.md) → [`25_FINAL_GEOMETRY_VALIDATION.md`](25_FINAL_GEOMETRY_VALIDATION.md) → [`26_FINAL_TECHNICAL_DECISIONS.md`](26_FINAL_TECHNICAL_DECISIONS.md) → [`27_PRE_IMPLEMENTATION_ACCEPTANCE.md`](27_PRE_IMPLEMENTATION_ACCEPTANCE.md)

---

## فهرس الوثائق الكامل (29 وثيقة + خريطتان SVG + أداة تحقق Python)

| # | الملف | الملخص |
|---|---|---|
| `00` | [`00_MASTER_PLAN_OVERVIEW.md`](00_MASTER_PLAN_OVERVIEW.md) | النظرة العامة التنفيذية، الحقائق المرجعية، نطاق التخطيط |
| `01` | [`01_CITY_IDENTITY.md`](01_CITY_IDENTITY.md) | الهوية الخليجية الساحلية المستقلة، التوجه الفني، اختيار الغرب للبحر |
| `02` | [`02_WORLD_MASTERPLAN.md`](02_WORLD_MASTERPLAN.md) | عالم `4×4 كم` (`16.0000 km²`) + مضلعات الساحل والمياه + تصحيح طريق الكورنيش |
| `03` | [`03_DISTRICT_DESIGN.md`](03_DISTRICT_DESIGN.md) | بطاقات التخطيط (12 حقلًا لكل حي): الأحياء الستة (`Spire = +69, +298`) |
| `04` | [`04_ROAD_NETWORK.md`](04_ROAD_NETWORK.md) | `12` مقطعًا عرضيًا دقيقًا للفئات السبع تحقق معادلة `ROW` دون حساب مزدوج |
| `05` | [`05_ARCHITECTURE_SYSTEM.md`](05_ARCHITECTURE_SYSTEM.md) | `Modular Kit` + نظام `Pivot` من 5 مفاهيم + المعالم التسعة (`Footprint Centroid`) |
| `06` | [`06_PUBLIC_SPACES.md`](06_PUBLIC_SPACES.md) | الأثاث الحضري، النخيل، قواعد منع الفراغات الميتة، توزيع الفراغات لكل حي |
| `07` | [`07_GAMEPLAY_SPACES.md`](07_GAMEPLAY_SPACES.md) | الاستكشاف مشيًا وبالسيارة + جيب **`Hero Car Lay-by (-28, 2.50, +90)`** الآمن |
| `08` | [`08_CITY_TECHNICAL_ARCHITECTURE.md`](08_CITY_TECHNICAL_ARCHITECTURE.md) | معمارية Unity `6000.7` (بلا كود C#)، `CityData`، هيكل المجلدات، مصفوفة سير العمل |
| `09` | [`09_ANDROID_PERFORMANCE_PLAN.md`](09_ANDROID_PERFORMANCE_PLAN.md) | 4 تصنيفات صارمة + **`HLOD 0–3`** + تحذيرات `FrameTimingManager / Energy API` + `15/30m` |
| `10` | [`10_VERTICAL_SLICE_500M.md`](10_VERTICAL_SLICE_500M.md) | نموذج `500×500 م` المحدّث (`Primary-C 28m`, `Hero Car Lay-by`, `Spire +69,+298`) |
| `11` | [`11_PRODUCTION_ROADMAP.md`](11_PRODUCTION_ROADMAP.md) | 12 مرحلة إنتاج متسلسلة بمعايير نجاح وموانع انتقال |
| `12` | [`12_RISKS_AND_DECISIONS.md`](12_RISKS_AND_DECISIONS.md) | سجل المخاطر (`R-01..R-09`) والافتراضات والقرارات |
| `13` | [`13_ASSET_LICENSE_REGISTER.md`](13_ASSET_LICENSE_REGISTER.md) | جرد أصول `v0.1.0`، سياسة `ODbL 1.0`، وقالب تسجيل أي أصل مستقبلي |
| `14` | [`14_OPEN_SOURCE_RESEARCH.md`](14_OPEN_SOURCE_RESEARCH.md) | تقييم `15` مستودعًا حقيقيًا (7 معايير /70، فئات `A/B/C/D`) وتوثيق الفجوات بصراحة |
| `15` | [`15_RECOMMENDED_TECH_STACK.md`](15_RECOMMENDED_TECH_STACK.md) | التكديس التقني الموصى به (البناء مقابل إعادة الاستخدام) |
| `16` | [`16_ASSET_CANDIDATES.md`](16_ASSET_CANDIDATES.md) | المصادر المجانية المسموحة تجاريًا مع روابطها وملاحظات `CGTrader/Sketchfab` |
| `17` | [`17_VISUAL_REFERENCE_GUIDE.md`](17_VISUAL_REFERENCE_GUIDE.md) | المراجع الخليجية، الألوان `HEX`، الخامات، الإضاءة `12/18:30/22:30` |
| `18` | [`18_APPROVAL_DECISION_LOG.md`](18_APPROVAL_DECISION_LOG.md) | سجل القرارات المعتمدة والمعلّقة وسجل التغييرات (`Change Log`) |
| `19` | [`19_BASELINE_PROJECT_AND_BUILD_REPORT.md`](19_BASELINE_PROJECT_AND_BUILD_REPORT.md) | حالة المشروع `5e5cc92`، `6000.7.0f1`، تقرير APK، وتقرير الأداء الصادق |
| `20` | [`20_CITYDATA_DESIGN.md`](20_CITYDATA_DESIGN.md) | التصميم الموحد لـ`Novara.CityData` (`17` كيانًا + فصل الثابت/الديناميكي + حسم `Serialization`) |
| `21` | [`21_CITYVALIDATOR_TEST_DESIGN.md`](21_CITYVALIDATOR_TEST_DESIGN.md) | تحقق 3 مستويات (`Data`, `Geometry`, و`UnitySceneColliderAudit` المستقل!) |
| `22` | [`22_EXTERNAL_LIBRARIES_SANDBOX_PLAN.md`](22_EXTERNAL_LIBRARIES_SANDBOX_PLAN.md) | تدقيق المكتبات الثلاث بـ10 حقول وفصل Unity عن Android/IL2CPP |
| `23` | [`23_PRE_IMPLEMENTATION_PLAN.md`](23_PRE_IMPLEMENTATION_PLAN.md) | خطة التنفيذ الأولية المعزولة لنواة `CityData` و`CityValidator` فقط |
| **`24`** | [`24_ENGINEERING_CORRECTIONS_REPORT.md`](24_ENGINEERING_CORRECTIONS_REPORT.md) | **تقرير التصحيحات الهندسية `C-01..C-08` ومراجعة CI `.github/workflows/`** |
| **`25`** | [`25_FINAL_GEOMETRY_VALIDATION.md`](25_FINAL_GEOMETRY_VALIDATION.md) | **نتائج التحقق الهندسي للخرائط والطرق والمعالم والساحل** |
| **`26`** | [`26_FINAL_TECHNICAL_DECISIONS.md`](26_FINAL_TECHNICAL_DECISIONS.md) | **ملخص القرارات التقنية النهائية والتبعيات والقيود** |
| **`27`** | [`27_PRE_IMPLEMENTATION_ACCEPTANCE.md`](27_PRE_IMPLEMENTATION_ACCEPTANCE.md) | **قائمة قبول معايير النجاح الإثني عشر (`PASS / PARTIAL`)** |
| `tools` | [`tools/validate_masterplan.py`](tools/validate_masterplan.py) | أداة التحقق المستقلة (Python stdlib) للروابط وXML والهندسة والخرائط SVG |
| `maps` | [`maps/novara_masterplan_4km.svg`](maps/novara_masterplan_4km.svg) | خريطة العالم `4×4 كم` الهندسية المصححة |
| `maps` | [`maps/novara_vertical_slice_500m.svg`](maps/novara_vertical_slice_500m.svg) | خريطة الشريحة العمودية `500×500 م` المصححة |

---

## الخرائط الهندسية

### خريطة العالم الكبرى (`4×4 كم`)
![Novara City 4x4 km Masterplan](maps/novara_masterplan_4km.svg)

### خريطة الشريحة العمودية (`500×500 م` — المرحلة 1)
![Novara City 500x500m Vertical Slice](maps/novara_vertical_slice_500m.svg)

---

# READY FOR APPROVAL — جاهز للاعتماد قبل التنفيذ

### 1. ملخص ما أُنجز
اكتمل المخطط الرئيسي الشامل لمدينة **NOVARA CITY** مع حزمة **التحقق ما قبل التنفيذ (A + B + C)** في `25` وثيقة Markdown مترابطة وخريطتين هندسيتين `SVG` مُتحقَّق منهما رياضيًا (`16.0000 km²` بصفر تداخل، وأخطاء إحداثيات `SVG ↔ Unity` ≤ `0.31 م`)، مدعومًا ببحث موثّق لـ`15` مستودع GitHub، وتدقيق حالة المشروع `5e5cc92` وبيئة `6000.7.0f1`، وتصميم تفصيلي لـ`Novara.CityData` و`Novara.CityValidator`، وخطة الـ`Sandbox` للمكتبات الثلاث.

### 2. روابط سريعة لكل الوثائق
استخدم جدول الفهرس أعلاه — جميع الروابط النسبية فُحِصت آليًا (`0` روابط مكسورة).

### 3. خريطة المدينة الرئيسية (`4×4 كم`)
- ملف الخريطة: [`maps/novara_masterplan_4km.svg`](maps/novara_masterplan_4km.svg)
- المرجع النصي وASCII وMermaid: [`02_WORLD_MASTERPLAN.md`](02_WORLD_MASTERPLAN.md)

### 4. خريطة النموذج العمودي (`500×500 م`)
- ملف الخريطة: [`maps/novara_vertical_slice_500m.svg`](maps/novara_vertical_slice_500m.svg)
- المرجع التفصيلي وبوابات القبول: [`10_VERTICAL_SLICE_500M.md`](10_VERTICAL_SLICE_500M.md)

### 5. أهم القرارات المعتمدة والمعلّقة
التفاصيل الكاملة في [`18_APPROVAL_DECISION_LOG.md`](18_APPROVAL_DECISION_LOG.md):
- **معتمد (`D-01..D-09`):** `4×4 كم` (`16×16 × 256 م`)، البحر غربًا، الأحياء الستة، `URP Forward + SRP Batcher`، عدم اشتراط `Water Shader`/الانعكاسات/الإضاءة الديناميكية، `30 FPS` هدف غير مُدَّعى قبل القياس، منع تثبيت المكتبات الثلاث حاليًا، رفع المخطط لفرع مستقل، وعزل `ODbL 1.0`.
- **معلّق (`P-01..P-07`):** توحيد ارتكاز `Novara Spire` على مركز المستطيل `(+69, +298)` بدل `(+40, +290)`، تأكيد `Hero Car (-21, +97)`، اعتماد `Novara.CityCore.asmdef`، إعادة اختبار APK `5e5cc92`، ونتائج Sandbox المكتبات الثلاث.

### 6. الافتراضات الواجب مراجعتها
- استكشاف خارجي فقط في المرحلة الأولى (بلا دخول داخلي للمباني).
- أرض شبه مسطحة (`+2.0..+4.5 م`) في `Phase 1` بلا جسور أو أنفاق معقدة.
- **Tecno Camon 20 Pro 4G** هو خط القياس الأول (`30 FPS` مستهدف في `Performance`).
- استمرار بناء APK عبر **Unity Build Automation** أو **GameCI** بعد ضبط أسرار الترخيص.
- الحفاظ على أمان التراخيص التجارية الكاملة (`CC0 / MIT / CC BY 4.0 / OFL 1.1`).

### 7. أبرز المخاطر الحالية
- **غياب Unity Editor / PC محلي وترخيص Unity (`R-01`)** داخل بيئة Antigravity لبناء APK `5e5cc92` ومعاينة الإضاءة مباشرةً.
- **قفزات Draw Calls (`R-02`)** من الأصول متعددة الخامات (`hero_roadster.glb`: `45` مادة، `bldg_courtyard_apt`: `29`، `bldg_souk_lane`: `24`، `bldg_office`: `20`).
- **نقص `CPU/GPU Frame Time` في `PerformanceMonitor.cs` الحالي** (يحتاج إضافة `FrameTimingManager` لاحقًا).
- **ثقل `Water Shader` و`Bloom` (`R-03`)** على `Mali-G57 MC2`.
- **فجوات بحث معلنة بصراحة:** `Gemerten/OSM-City-Builder` غير موجود بنتائج البحث؛ ترخيص `rwth-irt/osm2unity` يحتاج فحص `LICENSE.md` يدويًا؛ سعر `Precomputed-Culling` على Asset Store غير متحقق منه؛ `pekaram/Traffic-Toolkit-DOTS` بلا ترخيص (مرفوض!).

### 8. ما الذي **لم** يُنفّذ بعد (للوضوح التام)
- لم يُكتب أي كود C# جديد، ولم تُعدَّل أي ملفات داخل `Assets/`, `Packages/`, `ProjectSettings/`, أو `Tools/`.
- لم تُثبَّت المكتبات الثلاث (`ProceduralToolkit`, `Unity-SplineRoadUtils`, `Uber-Stylized-Water`) أو `Addressables`.
- لم تُبنَ شريحة `500×500 م` أو أي مبانٍ أو طرق أو مشاهد جديدة.
- لم يُبنَ أو يُختبَر APK الخاص بـ`5e5cc92` بعد (السبب الموثّق في [`19_BASELINE_PROJECT_AND_BUILD_REPORT.md`](19_BASELINE_PROJECT_AND_BUILD_REPORT.md)).
- لم يُلمس مستودع Godot (`shadows_of_novara`).

### 9. القرار المطلوب منك قبل بدء كتابة `Novara.CityData` و`Novara.CityValidator`
راجع الملفات `18`–`23` وأكّد:
1. هل تعتمد حسم **`P-01`** (`Novara Spire` عند `(+69, +298)`), **`P-02`** (`Hero Car` عند `(-21, +97)`), و**`P-03`** (إنشاء `Novara.CityCore.asmdef` مستقلًا بـ`noEngineReferences: true`)؟
2. هل تعتمد خطة **`CityData` (`20`)** و**`CityValidator` (`21`)** وخطة التنفيذ الأولية (**`23`**)؟
3. هل تعتمد بدء الجولة التالية (كتابة نواة `CityData` + `CityValidator` فقط + اختبار `ProceduralToolkit` و`SplineRoadUtils` في Sandbox منفصل) بالتوازي مع إعادة بناء APK `5e5cc92` في Unity Build Automation من طرفك؟
