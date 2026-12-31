# 15 — التكديس التقني الموصى به (`Recommended Tech Stack`)

يحدّد هذا الملف **ما نستخدمه جاهزًا** مقابل **ما نبنيه بأنفسنا** لتعظيم الجودة وتقليل الجهد والمخاطر على **Unity 6.7 LTS + Android**.

---

## 1. جدول القرار النهائي (البناء مقابل إعادة الاستخدام)

| النظام المستهدف | الأداة / المكتبة المختارة | البناء أم إعادة الاستخدام؟ | لماذا اخترناها؟ | التكامل مع `CityData` | الخطة البديلة (`Fallback`) | التبعيات والمخاطر |
|---|---|---|---|---|---|---|
| **المحرك والأنابيب** | **Unity `6000.7.0f1` LTS + `URP 17.7.0` (`Forward` + `SRP Batcher`)** | موجود بالفعل | ثبات طويل الأمد، يدعم Vulkan وOpenGL ES 3.x، متوفر في Build Automation | الأساس لكل الأنظمة | اختبار `6000.7.1f1` لاحقًا مع مراقبة `UUM-167223` | `Forward+` / `GPU Resident Drawer` مؤجّل للتجربة فقط |
| **نواة الهندسة وتقطيع `Chunks`** | **`Syomus/ProceduralToolkit`** (`MIT`, `6.6+`) | **إعادة استخدام (`Cat A`)** | يوفر `ClipperLib`, `LibTessDotNet`, `StraightSkeleton`, `MeshDraft` مجربة ومختبرة على Android | يقصّ الطرق والـParcels عند حدود `256 م` ويثلّث المضلعات المقعرة | كتابة تقطيع مستطيلات `Sutherland-Hodgman` مبسّط محليًا | إبقاء استيراد المكتبة جزئيًا لتجنّب عيناتها التي بلا UVs |
| **منحنيات الطرق الأساسية** | **`com.unity.splines 2.9.2`** + أفكار **`Unity-SplineRoadUtils`** (`MIT`) | **دمج هجين (`Cat B`)** | حزمة Unity رسمية مستقرة مع منطق بناء `Road Mesh` نظيف | يقرأ `controlPoints` من `roadEdges` ويولّد شبكة الطريق والأرصفة والدهانات | مولّد `Catmull-Rom` داخلي صغير | لا يحتوي `SplineRoadUtils` على دوارات أو دهانات — نكتبها نحن |
| **المعمارية وتجميع المباني** | **مولّد `BuildingGenerator` مخصص + `Modular Kit` + أصول `Vinish.dev`** | **بناء مخصص + أصول (`Cat D`)** | لا توجد مكتبة مفتوحة المصدر تنتج عمارة خليجية شبه واقعية بـUV و`LOD` للهاتف | يقرأ `parcels` و`DistrictConfigSO` ويجمع الوحدات بـ`Mesh Combining` | استبدال أجزاء بـ`Kenney` فقط للخلفية البعيدة (`HLOD`) | تدقيق عدد مواد GLB وصيغ الصور إلزامي |
| **البحر والكورنيش** | **`MatrixRex/Uber-Stylized-Water`** (`MIT`, Unity 6) | **إعادة استخدام معدّلة (`Cat B`)** | حديث، متوافق مع URP Forward وUnity 6، مظهر ساحلي ممتاز | يُربط بـ`WaterPresetController` (سطح الماء عند `Y = 0.0`) | **`Shader` ماء بسيط جدًا** (موجة UV + تدرّج لون) أو `bearworks/URPOcean` بعد فحص Render Graph | تعطيل Depth/Refraction في `Performance` لحماية `Mali-G57` |
| **الملاحة والمشاة والمرور** | **`com.unity.ai.navigation 2.0.17`** + منطق مخصص مستلهم من `Unity-CityGenerator` | **رسمي + بناء خفيف** | تحكّم تام بحركة السيارات (`3–12`) وتوزيع الحمل (`Staggering`) وتجنّب ترخيص `Traffic-Toolkit-DOTS` المفقود | يتغذّى مباشرةً من نفس `RoadGraph` و`SidewalkGraph` | حركة `Waypoint` خطية بسيطة للاختبار الأولي | حظر تام لـ`DOTS` غير الضروري هنا |
| **النماذج ثلاثية الأبعاد (GLB)** | **`com.unity.cloud.gltfast 6.21.0`** *(موجود)* + **أداة تحويل مواد إلى `URP/Lit .mat`** | موجود بالفعل + قاعدة تحويل | موثوق لكنه عانى من تجريد ShaderGraph على Android سابقًا | تحويل وقت الاستيراد قبل وضع النماذج في `Prefabs` | تصدير `FBX` نظيف إن أمكن عند استخدام Blender لاحقًا | **ممنوع `WebP` و`progressive JPEG` في GLBs!** |
| **تدفق العالم الكبير (`4×4 كم`)** | **`com.unity.addressables`** *(يُضاف في المرحلة 11 فقط!)* | **مؤجّل حتى نجاح `500×500 م`** | يدعم `Async Load` و`Play Asset Delivery` لـAndroid | يرتبط بـ`CityManifestAsset` ومفاتيح الـ`256` Chunk | `Resources` / `Scene Additive` لشريحة `500×500 م` | تحقّق من إصدار `6.7` ومن عيب `UUM-167223` (`Optimize Mesh Data`) |
| **التحقق الآلي والقياس** | **`Tools/DotNetCheck`** + **`PerformanceMonitor`** (`ProfilerRecorder`) + **Unity 6.7 Energy API** | موجود + توسعة | يعمل بدون Unity Editor على Linux CI ويقيس هاتف اللاعب بدقة | يفحص `CityData` وGLBs قبل البناء | سجل `adb logcat` عند الحاجة | القياس الحقيقي **على الهاتف فقط** |
| **الشخصية والكاميرا والتحكم** | **`Input System 6.7.0` + `Cinemachine 6.7.0` + `uGUI 2.7.0` + `Quaternius UAL 1`** | موجود بالفعل | كلها مثبتة ومجربة فعليًا في الهاتف (`96d0890`) | `Spawn/Anchor` من `CityData` | لا حاجة لبديل | معالجة `Overflow` لنصوص `IBM Plex Sans Arabic` |

---

## 2. ما قررنا **عدم** إضافته إلى التكديس التقني

- **`DOTS / ECS / Entities`:** تعقيد غير مبرّر لمدينة بـ `3–12` سيارة نشطة ومخاطر توافقية مع `glTFast/uGUI`.
- **`HDRP` أو `Ray Tracing` أو `Volumetric Fog` أو `Real-Time GI`:** خارج قدرات `Helio G99 / Mali-G57 MC2`.
- **`OpenCities Viewer (mountCity)`:** متصفح Three.js ليس مناسبًا داخل Unity + عزل `ODbL 1.0`.
- **`Unity-CityGenerator` كإطار مدينة رئيسي:** يصلح مرجعًا للأفكار فقط، لا يناسب الطرق المنحنية والساحل والـChunks.
- **`pekaram/Traffic-Toolkit-DOTS`:** لا يوجد ملف ترخيص!
- **أي حزم Asset Store مدفوعة** (بما فيها `Precomputed-Culling` غير المتحقّق من سعره).
