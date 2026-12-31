# 14 — تقرير البحث المفتوح المصدر وتقييم المستودعات (`Open-Source Research`)

> **منهجية النزاهة:** جميع المستودعات أدناه (`15` مستودعًا حقيقيًا!) جرى فحص صفحاتها/ملفات `README` وبياناتها الفعلية عبر البحث والتصفح، **دون أي اختراع أو تخمين لأسعار أو تراخيص أو أرقام إصدارات**. تمّ توثيق كل فجوة أو رابط غير قابل للتحقق بصراحة تامة.

---

## 1. تعريف الفئات الأربع (Adoption Categories)

- **الفئة `A` — اعتماد مباشر (`Adopt Directly`):** ترخيص آمن، متوافق مع Unity 6/URP وAndroid، قيمة عالية وجهد دمج منخفض.
- **الفئة `B` — اعتماد انتقائي/تعديل (`Adopt & Adapt`):** مفيد كمكوّن جزئي يُعدَّل ليخدم معماريتنا وميزانية Android.
- **الفئة `C` — مرجع هندسي/أفكار فقط (`Reference Only`):** لا يُدمج مباشرة (قديم، مخصص للكمبيوتر، ترخيص يحتاج مراجعة، أو غير متوافق مع الهاتف).
- **الفئة `D` — أصول/مرجعيات خارجية مستقلة (`Asset / Data Source`):** نماذج ثلاثية الأبعاد، حركات، أو بيانات اختيارية تخضع لفحص الترخيص والحجم.

## 2. معايير التقييم السبعة (`1–10` لكل معيار، المجموع من `70`)

1. **Q:** الجودة والاكتمال | 2. **U6:** توافق Unity 6.7 / URP | 3. **MB:** ملاءمة Android / Mali-G57 | 4. **LC:** أمان الترخيص | 5. **MT:** الصيانة والنشاط | 6. **IN:** سهولة الدمج (`10` = الأسهل) | 7. **GF:** الملاءمة لمدينة خليجية عالم مفتوح.

---

## 3. جدول التقييم الشامل (`15` مستودعًا مفحوصًا)

| # | المستودع / الرابط | الترخيص | الحالة / التوافق | المزايا الرئيسية | القيود / المخاطر | Q | U6 | MB | LC | MT | IN | GF | **المجموع (/70)** | الفئة |
|---|---|---|---|---|---|---:|---:|---:|---:|---:|---:|---:|---:|:---:|
| 1 | **[Syomus/ProceduralToolkit](https://github.com/Syomus/ProceduralToolkit)** | **MIT** | `0.2.4-preview` (نوفمبر 2026، 734 commit، 2.9k★)، **يتطلب Unity 6.6+**، مُختبر على Android | `ClipperLib`, `LibTessDotNet`, `StraightSkeletonGenerator`, `MeshDraft`, `CompoundMeshDraft`, `FastNoiseLib`, واجهات `IFacadePlanner`/`IRoofPlanner` | عينات المباني الجاهزة بلا `UV maps` — نستخدم **نواة الهندسة/التقطيع فقط** مع وحداتنا ذات الـUV! | 9 | 9 | 9 | 10 | 8 | 8 | 8 | **`61`** | **`A`** |
| 2 | **[MatrixRex/Uber-Stylized-Water](https://github.com/MatrixRex/Uber-Stylized-Water)** | **MIT** | `v1.1.6` (أكتوبر 2026، 578★)، **Unity 6 (`6000.0.30+`)**، URP Forward/Forward+ | UV عالمي متصل بلا فواصل، رغوة شاطئ، مظهر مائي خليجـي جذاب | ميزات العمق والانكسار ثقيلة على `Mali-G57` — **يجب إنشاء Preset مخفّف لـ`Performance`!** | 8 | 9 | 6 | 10 | 8 | 8 | 9 | **`58`** | **`B`** *(A مع Preset)* |
| 3 | **[elrod/Unity-SplineRoadUtils](https://github.com/elrod/Unity-SplineRoadUtils)** | **MIT** | Unity `6000.0+`, UPM (8 commits, 35★, منذ سنة)، يستخدم `com.unity.splines` الرسمي | Meshes متعددة المنحنيات، تقاطعات، عرض متغير لكل مقطع | ينقصه الدوارات والدهانات والأرصفة والبردورات وتقطيع Chunks — نأخذه **كأساس يُوسَّع** | 6 | 9 | 8 | 10 | 5 | 8 | 7 | **`53`** | **`B`** |
| 4 | **[santiandrade/Unity-CityGenerator](https://github.com/santiandrade/Unity-CityGenerator)** | **MIT** | `v3.11.2` (ديسمبر 2026، 128 commit، 24★)، **Unity 6000.0+**، `InputSystem/glTFast/uGUI` | `TrafficManager` بتوزيع حمل ونطاق فيزياء، `PedestrianManager` بتصحيح أرض تلقائي، `Custom Places`, `TryGetDistrictAt`, `Minimap` | شبكة موحدة `22 م` حتى `20×20` مربع فقط، بلا منحنيات/دوارات/ساحل/Streaming، ازدحام عند كثرة السيارات؛ المؤلف يحذّر بضرورة خبز الإضاءة وLOD | 7 | 9 | 6 | 10 | 9 | 7 | 5 | **`53`** | **`C`** *(مرجع ممتاز للمرور/المشاة!)* |
| 5 | **[FritzsHero/RoadArchitect](https://github.com/FritzsHero/RoadArchitect)** | **MIT** | `v4.0.0` (أكتوبر 2026، 501 commit، 371★) | تقاطعات ديناميكية، مسارات التفاف، إشارات، جسور، حواجز `K-rails` | **يستهدف Unity 2020.3 ومواد Built-in!** يحتاج ترقية URP/6.7 وتقليص Colliders للموبايل | 8 | 4 | 5 | 10 | 8 | 4 | 7 | **`46`** | **`C`** |
| 6 | **[microsoft/Microsoft-Rocketbox](https://github.com/microsoft/Microsoft-Rocketbox)** | **MIT** | مؤرشف read-only (أكتوبر 2026، 683★)، 115 شخصية + `lowpoly/ultralowpoly` LODs + 417 حركة | تنوّع بشري ضخم بمستويات LOD جاهزة للهاتف + `FixRocketboxMaxImport.cs` | يحتاج تحويل/تنظيف؛ **تنبيه قانوني:** يجب التحقق من مسألة ترخيص الحركات المذكورة في `Issue #24` قبل شحن الحركات! | 8 | 7 | 8 | 7 | 4 | 6 | 8 | **`48`** | **`D`** |
| 7 | **[william-wei-zhu/opencities](https://github.com/william-wei-zhu/opencities)** | **MIT** كود / **`ODbL 1.0`** بيانات | 6,455 commit، 77 مساهمًا، 201★ | يحوي `places/ae/dubai` (`place.json`, `scene.json`) كمرجع نسب عمرانية | **Share-Alike `ODbL 1.0`!** ممنوع تضمين العارض `mountCity` أو خلط بياناته داخل `Assets/` | 8 | 2 | 4 | 5 | 9 | 3 | 8 | **`39`** | **`C/D`** *(معزول كليًا)* |
| 8 | **[bearworks/URPOcean](https://github.com/bearworks/URPOcean)** | **MIT** | 162 commit، 193★، آخر تحديث قبل ~3 سنوات (Unity 2022.3 / URP 14 / GLES 3.0) | مصمم للموبايل (`GLES 3.0`) أولًا | قد يحتاج تعديلًا لـ**URP 17 Render Graph** في Unity 6.7 | 7 | 5 | 8 | 10 | 3 | 5 | 7 | **`45`** | **`C`** *(احتياطي لـUber-Water)* |
| 9 | **[Alan-Baylis/Unity-Road-Generator](https://github.com/Alan-Baylis/Unity-Road-Generator)** | **MIT** | 4★، منذ 9 سنوات | أفكار `Catmull-Rom` و`MIConvexHull` ونقاط توجيه AI | قديم جدًا بلا صيانة | 4 | 3 | 5 | 10 | 1 | 4 | 4 | **`31`** | **`C`** |
| 10 | **[Kink3d/SimpleTraffic](https://github.com/Kink3d/SimpleTraffic)** | **MIT** | 272★، منذ 7 سنوات (Unity 2017.2+) | أفكار مسارات `NavMesh` ومنطق تقاطعات ونقاط مشاة | قديم جدًا ولا يُدمج كما هو | 5 | 3 | 6 | 10 | 1 | 4 | 5 | **`34`** | **`C`** |
| 11 | **[LeandroDornela/floor-plan-generator](https://github.com/LeandroDornela/floor-plan-generator)** | **MIT** | 5★، 75 commit، منذ 11 شهرًا | أفكار توليد مخططات داخلية (للغرف/المحلات مستقبلًا) | خارج نطاق المرحلة الخارجية الأولى | 5 | 6 | 6 | 10 | 6 | 4 | 4 | **`41`** | **`C`** *(مستقبلي)* |
| 12 | **[MooPuu/Axis-Building-Generator](https://github.com/MooPuu/Axis-Building-Generator)** | **MIT** | `v1.0.0` (ديسمبر 2026، 2 commits، 0★)، **تطبيق .NET 9 WPF+WebView2 للويندوز فقط!** | 12 Footprint، 12 طرازًا، ارتدادات، 4 LODs، تصدير `.glb` | ليس إضافة Unity، حديث جدًا (0★)، يحتاج PC Windows لتشغيله وتدقيقًا أمنيًا/برمجيًا | 6 | 3 | 5 | 9 | 5 | 3 | 7 | **`38`** | **`C`** |
| 13 | **[rwth-irt/osm2unity](https://github.com/rwth-irt/osm2unity)** | **غير مؤكد!** *(ملف `LICENSE.md` موجود لكن تعذّر جلبه)* | 7★، منذ 7 أشهر، أكاديمي `RWTH-2026-04918` | يحلّل `.osm` (دراجات/أرصفة/معابر/إشارات) + Python `generate_osm.py` | **تحقّق يدويًا من نص `LICENSE.md` قبل أي نسخ!** + بيانات OSM تخضع لـODbL | 7 | 6 | 6 | **?** | 6 | 5 | 6 | **`36+`** | **`C`** *(مشروط)* |
| 14 | **[Prographers/Precomputed-Culling](https://github.com/Prographers/Precomputed-Culling)** | **MIT للتوثيق فقط!** | `v1.2.0` (21★)، **مرتبط بصفحة Asset Store `221372`** | يوثّق منهجية `Precomputed Culling` مع Unity 6 & Render Graph | **سعر ورخصة الإضافة الفعلية على Asset Store غير متحقق منهما — لا يُصنَّف مجانيًا!** | 7 | 8 | 7 | **?** | 7 | 4 | 6 | **`39+`** | **`C`** *(توثيق فقط)* |
| 15 | **[pekaram/Traffic-Toolkit-DOTS](https://github.com/pekaram/Traffic-Toolkit-DOTS)** | **❌ لا يوجد ترخيص!** | 24★، 73 commit، منذ سنة | نموذج `DOTS` لحركة مرور عالية العدد | **ممنوع الدمج قانونيًا لغياب الترخيص!** + `DOTS` يضيف تعقيدًا غير مبرّر لـ3–12 سيارة | 6 | 6 | 7 | **0** | 5 | 3 | 5 | **`32`** | **مرفوض** |

---

## 4. فجوات البحث المُوثَّقة بصراحة تامة

1. **`Gemerten/OSM-City-Builder`:** لم تُرجع نتائج البحث على GitHub أي مستودع مطابق لهذا الاسم — **لم نُدّعِ فحصه أو تقييمه**.
2. **سطر مبتور في نص الطلب الأصلي (`https` ثم `Mobile Mesh Optimization`):** تعذّر معرفة الرابط المقصود لعدم اكتماله في الطلب؛ عالجنا موضوع `Mobile Mesh Optimization` عمليًا عبر `ProceduralToolkit`, `LOD`, `GPU Instancing`, `Mesh Combining`, وتوثيق `Unity 6.7 URP` الرسمي.
3. **تعذّر جلب صفحتين خارجيتين عبر أداة التصفح:** `rwth-irt/osm2unity/LICENSE.md` و`unity.com/blog/unity-6-7-lts-is-now-available`؛ تم توثيق ميزات Unity 6.7 من نتائج التوثيق الرسمي (`docs.unity.com/en-us/engine/6000.7/` وملاحظات إصدار `6000.7.0f1` و`6000.7.1f1`)، وعُلّق `osm2unity` على التحقق اليدوي من الرخصة.
4. **صفحة سعر `Precomputed-Culling` (`Asset Store 221372`):** غير متاحة عبر البحث؛ لذا صُنِّف كـ**مرجع توثيق فقط** وليس إضافة مجانية.

---

## 5. مقارنة الحلول البديلة وتوصيات التكامل

- **الطرق (`Road Network`):** `RoadArchitect` قوي لكنه Built-in قديم و`Unity-CityGenerator` مقيّد بمربعات `22 م`. **القرار:** الجمع بين **`com.unity.splines` الرسمي** + **أفكار `Unity-SplineRoadUtils` (MIT)** + **`ClipperLib` من `ProceduralToolkit` (MIT)** لبناء مولّد `RoadNetworkGenerator` نظيف خاص بـ`NOVARA` يدعم المنحنيات والدوارات والأرصفة والدهانات وتقطيع `256 م`.
- **المباني (`Modular Buildings`):** لا مستودع جاهز ينتج عمارة خليجية شبه واقعية للهاتف بلا مشاكل ترخيص أو UV. **القرار:** استخدام **`ProceduralToolkit`** لنواة الهندسة/التقطيع فقط مع وحدات `Modular Kit` وأصول `Vinish.dev` الموثّقة.
- **الماء (`Waterfront`):** **`Uber-Stylized-Water` (MIT, Unity 6)** يتفوّق على `URPOcean` (الأقدم على URP 14) لكنه يحتاج Preset مخفّفًا لـ`Performance` يُوقف Depth/Refraction على `Mali-G57 MC2`.
- **المرور والمشاة (`Life`):** نستلهم أنماط **التوزيع المتدرّج (Staggering)** وتصحيح ارتفاع المشاة من **`Unity-CityGenerator`** دون سحب إطار مدينته المحدود.

---

## 6. إعادة تقييم المخطط الأساسي في ضوء نتائج البحث

| الجانب | قبل البحث | التحسين المطبّق بناءً على الأدلة |
|---|---|---|
| **محرك الرسم** | افتراض استخدام ميزات Unity 6 الحديثة تلقائيًا | اكتشفنا من توثيق `6000.7` أن **`GPU Resident Drawer` لا يعمل على OpenGL ES**! فثبّتنا **`URP Forward + SRP Batcher`** كمسار افتراضي آمن |
| **Addressables** | تخطيط مباشر له من البداية | أرجأناه للمرحلة `11` ووثّقنا عيب **`UUM-167223` (`Optimize Mesh Data`)** في `6000.7.1f1` |
| **الطرق والتقطيع** | خوارزمية مخصصة من الصفر | استخدام **`ClipperLib` الجاهزة داخل `ProceduralToolkit` (MIT)** يوفر جهدًا ضخمًا ويقلل أخطاء التقطيع عند حدود `256 م` |
| **قياس الطاقة** | FPS/RAM فقط | إضافة **Unity 6.7 Energy Usage Reporting API** لبروتوكول القياس الحراري (`09`) |
