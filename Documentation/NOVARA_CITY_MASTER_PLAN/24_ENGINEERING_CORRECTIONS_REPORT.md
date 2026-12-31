# 24 — تقرير التصحيحات الهندسية الثانية (`Engineering Corrections Report`)

> **النطاق:** جميع التصحيحات نُفّذت **داخل `Documentation/NOVARA_CITY_MASTER_PLAN/` فقط** — لم تُلمس أي ملفات داخل `Assets/`, `Packages/`, `ProjectSettings/`, `Tools/`, `.github/`, أو مستودع Godot!  
> **النسخة الاحتياطية:** محفوظة في Git Commit `164d981` + نسخة محلية مؤقتة قبل التعديل.

---

## 1. جدول المشكلات المكتشفة وأسبابها وحلولها

| # | المشكلة المكتشفة | السبب الجذري | الحل الهندسي المعتمد | الملفات المعدّلة | الحالة |
|---|---|---|---|---|---|
| **C-01** | **`Hero Car` موضوعة داخل مسار القيادة** (`(-21, +97)` بينما الأسفلت `Z[91.5..108.5]`) | وضع إحداثيات تقريبية دون التحقق من المقطع العرضي للطريق | تصميم **جيب توقف جانبي موازٍ (`Parallel Lay-by`)** `X[-38..-18], Z[88.5..91.5]` ونقل السيارة إلى **`(-28.00, 2.50, +90.00)`** (`rotY=+90°`, `10.00 م` جنوب المحور `Z=+100`، خلوص `0.55 م` خارج `Z=91.50`) مع إزاحة الرصيف `Z[84.5..88.5]` بعرض كامل `4.0 م` ومسار مشاة مباشر من `Player Spawn (-43, +16)` | `04`, `07`, `10`, `18`, `20`, `maps/novara_vertical_slice_500m.svg` | ✅ **مُصحّح** |
| **C-02** | **تعارض موضع `Novara Spire`** (`(+40, +290)` مقابل مركز البصمة `(+69, +298)` — انزياح `30.1 م`) | دبوس يدوي في خريطة `4×4 كم` أُضيف قبل تحديد مستطيل البصمة `X[34..104], Z[262..334]` | إنشاء **نظام `Pivot` واضح من 5 مفاهيم** (`Footprint Bounds`, `Footprint Centroid`, `Asset Pivot Offset`, `Building Rotation`, `Placement Pivot`) + معادلة ومثالين، وتوحيد **جميع المعالم التسعة** على مراكز بصماتها (`Spire = (+69, +298)`) | `03`, `05`, `08`, `10`, `18`, `20`, `maps/novara_masterplan_4km.svg`, `maps/novara_vertical_slice_500m.svg` | ✅ **مُصحّح** |
| **C-03** | **عدم تطابق مجموع `ROW` في بعض الطرق** (`Highway = 28 م` والصحيح `29 م`، و`Primary` خلط الأسفلت `17 م` بالجزيرة والدراجات) | لم تُفصَل عناصر `Roadway / Median / Shoulders / Parking / CyclePath / Sidewalks / Buffers` في جدول واحد | اعتماد المعادلة الصارمة دون حساب مزدوج وإنشاء **`12` مقطعًا عرضيًا دقيقًا** تغطي الفئات السبع (`Highway 29m`, `Primary 25m`, `Primary-C 28m`, `Primary-W 32m`, `Secondary 21.5m`, `Secondary-P 18m`, `Local 15.4m`, إلخ) | `04`, `10`, `18`, `20`, `maps/novara_masterplan_4km.svg`, `maps/novara_vertical_slice_500m.svg` | ✅ **مُصحّح** |
| **C-04** | **نقطة `Corniche Loop (-1040, +720)` تقع داخل البحر وحوض المرسى!** | رسم تقريبي لمسار الكورنيش قبل اختباره رياضيًا ضد مضلع الساحل `coastlinePolyline` | تعريف **مضلعات صريحة** (`coastlinePolyline`, `wb_open_sea`, `wb_marina_basin`, `wb_port_basin_north/south`) وتعديل مسار الكورنيش شرق المرسى ليحافظ على هامش يابسة **`+82..+240 م`** (`+49 م` شرق المرسى، `+21.5 م` شرق `Sail Hotel`, `+39 م` شرق `Pearl Pavilion`) | `02`, `20`, `21`, `maps/novara_masterplan_4km.svg`, `tools/validate_masterplan.py` | ✅ **مُصحّح** |
| **C-05** | **نقص كيانات في `CityData` وغموض قرار `Serialization`** | كانت `9` كيانات فقط بدون `Roundabouts`, `BuildingFootprints`, `Waterfront`, `WaterBodies`, `Vegetation`, `ParkingAreas`, `PedestrianPaths`, `TrafficRoutes`، ولم يُحسم Serializer | التوسعة إلى **`17` كيانًا** + فصل البيانات الثابتة عن الديناميكية + مصفوفة مقارنة (`JsonUtility` vs `System.Text.Json` vs `Newtonsoft` vs `Binary`) واختيار **`JsonUtility` في Unity + `System.Text.Json` في CI** بلا حزم خارجية! | `20_CITYDATA_DESIGN.md` | ✅ **مُصحّح** |
| **C-06** | **اختلاط مستويات التحقق في `CityValidator`** | كانت كل الفحوصات مجمّعة في جدول واحد بدون فصل `Unity Physics` | التقسيم إلى **`Level 1 Data`** + **`Level 2 Geometry`** (في CI النقي) + **`Level 3 UnitySceneColliderAudit`** مستقل داخل Unity (`CapsuleCast`, `OverlapBox`, `Raycast`, `EditMode/PlayMode`) | `21_CITYVALIDATOR_TEST_DESIGN.md` | ✅ **مُصحّح** |
| **C-07** | **صرامة غير مرنة في `HLOD` ومخاطر أدوات قياس Unity** | تبسيط واحد موحد للمثلثات، وغياب تحذيرات `FrameTimingManager` على `Mali` و`Energy API` | بناء **`HLOD 0 → 3`** مرن يحافظ على `Novara Spire`، وإضافة **4 تصنيفات صارمة للأداء** + اختباري **`15` و`30` دقيقة** + تحذيرات `FrameTimingManager (TBDR)` و`Energy API (لا يقيس °C)` وبدائل `adb dumpsys` | `09_ANDROID_PERFORMANCE_PLAN.md`, `19_BASELINE_PROJECT_AND_BUILD_REPORT.md` | ✅ **مُصحّح** |
| **C-08** | **خلط توافق المكتبات مع Unity مقابل Android/IL2CPP ونقص بعض الحقول** | لم تُفرَز مشكلات GitHub المفتوحة و`package.json` و`IL2CPP` بشكل صريح | إضافة بطاقات 10 حقول لكل مكتبة مع فصل Unity عن Android/IL2CPP وتمييز الحقول غير المقروءة بوضوح **`NOT VERIFIED`** | `22_EXTERNAL_LIBRARIES_SANDBOX_PLAN.md` | ✅ **مُصحّح** |

---

## 2. مراجعة `.github/workflows/unity_android_build.yml` *(دون تعديل الملف التزامًا بالقاعدة 1.5!)*

**الحالة الحالية في الملف (قراءة فقط):**
- `on.push.branches`: **`[ main, feat/*, fix/* ]`** — **لا يشمل `docs/**`!**
- يتكون الملف حاليًا من وظيفتين فقط: `dotnet-verify` (C# + GLB + manifest) و`unity-android-build` (EditMode + APK عند وجود الأسرار).

**الفصل الموصى به (5 مراحل مستقلّة — يُنفَّذ لاحقًا عند موافقتك على تعديل `.github/`):**
1. **`docs-validate` (`branches: [ docs/**, main ]`, `paths: Documentation/**`):** يشغّل `python3 Documentation/NOVARA_CITY_MASTER_PLAN/tools/validate_masterplan.py` فقط (`< 2s`، **صفر بناء Android!**).
2. **`csharp-static-checks` (`paths: Assets/**, Tools/**`):** يشغّل `Novara.SimTests` + `UnityCompileCheck` + فحص GLB/metas.
3. **`unity-editor-tests` (`needs: csharp-static-checks`, يتطلب أسرار Unity):** EditMode / PlayMode + `UnitySceneColliderAudit`.
4. **`android-build` (`workflow_dispatch` أو `release/*`, يتطلب أسرار Unity):** بناء `IL2CPP ARM64` فقط عند الطلب الصريح.
5. **`device-performance-tests` (يدوي على جهاز حقيقي / Farm):** لا يُعتبر نجاح CI دليلًا على FPS الهاتف!

> **سبب عدم تعديل `.github/workflows/unity_android_build.yml` الآن:** تمنع القواعد `1.5` و`15.12` و`16` أي تعديل خارج مجلد `Documentation/NOVARA_CITY_MASTER_PLAN/`.

---

## 3. ما بقي دون حسم ويحتاج تحققًا خارجيًا أو قرارًا (`NOT VERIFIED / PENDING`)
1. **`5e5cc92` APK Build & Phone Profiling (`FPS/RAM/Thermal 15–30m`):** **`NOT VERIFIED`** — لا يوجد Unity Editor/ترخيص داخل بيئة Antigravity.
2. **المكتبات الثلاث (`ProceduralToolkit`, `SplineRoadUtils`, `Uber-Stylized-Water`):** **`NOT VERIFIED`** لملفات `package.json`, `Open Issues`, واختبار `IL2CPP + Android` في Sandbox منفصل.
3. **`Asset Pivot Offset` الفعلي لكل معلم (`GLB/FBX`):** **`TBD`** — يُقاس وقت استيراد المجسمات البطولية النهائية.
4. **قرار تعديل `.github/workflows/unity_android_build.yml` (`P-07`)** و**موضع `Novara.CityCore.asmdef` (`P-03`)** وتأكيد اعتماد التصحيحات **`P-01` و`P-02`**.
5. **الملاحظة المتبقية في `02_WORLD_MASTERPLAN.md`:** `Corniche Palm Park (X[-990..-680], Z[-320..40])` يعبرها طريق الكورنيش الجديد، لذا تُعامل عمليًا كحديقة مقسمة (شاطئية غرب الطريق + خضراء شرق الطريق).
