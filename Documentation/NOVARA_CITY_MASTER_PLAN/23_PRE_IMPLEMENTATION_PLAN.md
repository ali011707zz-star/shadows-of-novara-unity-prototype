# 23 — خطة التنفيذ الأولية القابلة للمراجعة (`Pre-Implementation Plan: CityData + CityValidator`)

> **تنبيه صريح:** هذه **خطة تنفيذ فقط** لن تُنفَّذ إلا بعد مراجعتك واعتمادك. **لا تشمل** توليد مدينة، أو إنشاء مبانٍ أو طرق ثلاثية الأبعاد، أو تعديل مشهد `NovaraVerticalSlice.unity`، أو تثبيت المكتبات الثلاث في المشروع الأساسي!

---

## 1. النطاق الدقيق لأول جولة برمجية (بعد اعتمادك فقط)

تهدف الجولة البرمجية الأولى فقط إلى إنشاء **نواة بيانات نقية واختبارها 100% بـ`.NET 10` وCI**:
- **`Novara.CityData`** (التصميم في [`20_CITYDATA_DESIGN.md`](20_CITYDATA_DESIGN.md)).
- **`Novara.CityValidator`** (التصميم في [`21_CITYVALIDATOR_TEST_DESIGN.md`](21_CITYVALIDATOR_TEST_DESIGN.md)).
- **ملفات بيانات JSON خام** تمثل **بيانات** خريطة `4×4 كم` (الحدود، الأحياء الستة، المحاور الرئيسية، المعالم التسعة) وبيانات الشريحة `500×500 م` — **دون أي `Mesh` أو `Prefab` أو `Scene`!**

---

## 2. خطوات التنفيذ المقترحة (6 خطوات قصيرة ومرتبة)

| # | الخطوة | الملفات المتوقع إنشاؤها (مستقبلًا) | شرط الإنجاز (`Exit Gate`) | الأثر على المشروع الحالي |
|---|---|---|---|---|
| **1** | **حسم القرارات `P-01..P-03` وتثبيت `5e5cc92`** | تحديث [`18_APPROVAL_DECISION_LOG.md`](18_APPROVAL_DECISION_LOG.md) (+ تحديث `19` ببيانات اختبار APK `5e5cc92` عند توفره) | اعتماد `Novara Spire` anchor، `Hero Car`، وموضع `Novara.CityCore.asmdef` | صفر تغييرات على `Assets/` |
| **2** | **إنشاء `Novara.CityCore.asmdef` ونماذج `CityData`** | `Assets/_Project/Scripts/CityCore/` (`noEngineReferences: true`): `WorldCoordinates`, `DistrictRecord`, `RoadNetwork`, `IntersectionRecord`, `ParcelRecord`, `BuildingRecord`, `LandmarkRecord`, `PublicSpaceRecord`, `CityChunkRecord`, `CityManifest`, `CityDataSerializer` | تجميع نظيف في `Novara.UnityCompileCheck` + `dotnet build` (`0 Errors`) | لا يلمس `CityLayoutData.cs` أو أي سكربت قائم! |
| **3** | **إنشاء `Novara.CityValidator` والقواعد الثمانية** | `Assets/_Project/Scripts/CityCore/Validation/`: `DistrictRules`, `WorldRules`, `RoadRules`, `IntersectionRules`, `ParcelRules`, `BuildingRules`, `CollisionRules`, `ChunkRules`, `CityValidatorRunner` | تجميع نظيف (`0 Errors`) + إخراج تقرير `ValidationReport` JSON | مستقل بالكامل |
| **4** | **كتابة الاختبارات العكسية والإيجابية (`Negative/Positive Tests`)** | `Tools/DotNetCheck/Novara.SimTests/` (توسعة بإسهامات اختبارات `CityData/CityValidator` الـ`8`+ العكسية!) | **100% من الحالات المعيبة المحقونة يتم اكتشافها فعلًا** + `37/37` اختبار سابق ما زال أخضر | لا يغيّر سلوك اللعبة |
| **5** | **تصدير بيانات `city_manifest.json` و`9` Chunks للشريحة `500×500 م`** | `Assets/_Project/Data/NovaraCity/city_manifest.json` + `chunks/chk_07..09_07..09.json` *(خام JSON فقط — خارج الـScene!)* | `Novara.CityValidator` يُرجع **`0 ERRORs`** على بيانات `4×4 كم` والشريحة `500×500 م`! | لا يُنشئ أي `GameObject` |
| **6** | **فحص المكتبات الثلاث في `Sandbox` منفصل** *(بالتوازي بعد 1–2)* | مستودع/مجلد منفصل تمامًا (`ProceduralToolkit` ثم `SplineRoadUtils` ثم لاحقًا `Uber-Stylized-Water`) | جدول نتائج حقيقي `PASS/FAIL` في [`22_EXTERNAL_LIBRARIES_SANDBOX_PLAN.md`](22_EXTERNAL_LIBRARIES_SANDBOX_PLAN.md) | **صفر حزم جديدة داخل المشروع الأساسي!** |

---

## 3. ما هو **خارج النطاق تمامًا** في هذه الجولة الأولى
- ❌ توليد طرق ثلاثية الأبعاد أو أسفلت أو أرصفة أو دوار فعلي.
- ❌ توليد مبانٍ أو `Novara Spire` أو `Modular Kit`.
- ❌ تعديل `NovaraVerticalSlice.unity` أو `GameBootstrap.cs` أو `PlayerController.cs`.
- ❌ تفعيل `GPU Resident Drawer` أو `Forward+` أو `Addressables`.
- ❌ إضافة `Water Shader` أو انعكاسات متقدمة أو إضاءة ديناميكية جديدة.

---

## 4. خطة الأمان والتراجع (`Rollback Safety`)
- يُنفَّذ كل العمل على فرع ميزة مستقل (`feat/novara-citycore-data-validator`) متفرّع من `main` — **لا تعديل مباشر على `main`**.
- بما أن `Novara.CityCore` معزول (`noEngineReferences: true`) ولا يغيّر أي ملف من `v0.1.0`، يبقى حذف/إلغاء الفرع كافيًا للرجوع الفوري إلى `5e5cc92` دون أي أثر جانبي.
- تضاف اختبارات `CityValidator` إلى `.github/workflows/unity_android_build.yml` لاحقًا لضمان حماية كل `Push` مستقبلي.
