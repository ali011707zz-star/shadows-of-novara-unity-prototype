# 19 — تقرير حالة المشروع وخط أساس البناء والأداء (`Baseline Report — Commit 5e5cc92`)

> **قاعدة النزاهة المطلقة:** لا يُسجَّل أي بناء APK أو رقم FPS بوصفه «ناجحًا» أو «محققًا» إلا إذا تم تنفيذه وقياسه فعليًا. تُفصل هنا **النتائج الفعلية المُقاسة** عن **الفحوصات الآلية** عن **الميزانيات المستهدفة**.

---

## 1. حالة المستودع والملفات المطلوبة للبناء (`Commit 5e5cc92`)

| البند | النتيجة الفعلية من الفحص المباشر |
|---|---|
| **الفرع الأساسي** | `main` عند Commit **`5e5cc92`** (`fix(unity): fix grey tree textures, hero car baseline JPEGs & fallback, loop road curbs, HUD text overflow & pivots, driver seat height, clean roofs`) |
| **إصدار Unity المضبوط** | **`6000.7.0f1 (release)`** (مؤكد من `ProjectSettings/ProjectVersion.txt`) |
| **الحزم المثبتة (`Packages/manifest.json`)** | `URP 17.7.0`, `Input System 6.7.0`, `Cinemachine 6.7.0`, `glTFast 6.21.0`, `Splines 2.9.2`, `AI Navigation 2.0.17`, `uGUI 2.7.0`, `Test Framework 1.6.0`, `Performance Testing 6.7.0` |
| **ملف المشهد الرئيسي** | `Assets/_Project/Scenes/NovaraVerticalSlice.unity` (موجود) |
| **ملفات البناء والتحقق** | `Assets/_Project/Editor/NovaraEditorSceneBuilder.cs`, `ProjectValidatorAndBuild.cs` (`BuildAndroidApk`), `.github/workflows/unity_android_build.yml` (موجودة) |
| **إعدادات Android (`ProjectSettings.asset`)** | `productName`: `Shadows of Novara Unity` • `packageId`: `com.novara.shadows.unity` • `bundleVersion`: `0.1.0` • `Scripting Backend`: `IL2CPP (1)` • `Arch`: `ARM64 (2)` • `MinSdk/TargetSdk`: `26 / 35` • `Color Space`: `Linear (1)` • `Graphics APIs`: **`Vulkan (0x15)` + `OpenGL ES 3 (0x0b)`** (`m_Automatic: 0`) • `AlwaysIncludedShaders`: يتضمن `10753` (`Sprites/Default`) و`10770` (`UI/Default`) و`10783` و`7` |
| **ملاحظة التوقيع** | `androidKeystoreName` فارغ (توقيع `Debug` تلقائي مناسب للاختبار — يُضبط Keystore عند الإصدار النهائي فقط) |
| **هيكل الكود الحالي (`asmdef`)** | `Novara.Simulation.asmdef` (`noEngineReferences: true`!)، `Novara.Runtime.asmdef`، `Novara.Editor.asmdef` |
| **حجم الأصول (`Assets/_Project`)** | **`39 MB`** (`40` ملف `.glb` ذاتي الاحتواء، `120` ملف `.meta`) |

### تدقيق عدد الخامات في GLBs الحالية (خطر Draw Calls حقيقي!)
- **المركبات:** `hero_roadster.glb` (**`45` مادة** / `7` Meshes / `18` Textures / `1772 KB`!)، مقابل `sports-car-01.glb` (`7` مواد / `97 KB`)، `hatchback-01` (`9`)، `suv-01` (`9`)، `sedan-01` (`10`)، `taxi-01` (`10`).
- **المباني:** `bldg_courtyard_apt` (`29` مادة)، `bldg_souk_lane` (`24`)، `bldg_office` (`20`)، `bldg_riad_house` (`16`)، `bldg_boulevard_row` (`11`)، `bldg_glass_dome` (`10`)، `bldg_pastel_coast` (`9`)، `bldg_medina_house` (`8`)؛ أما الأبراج فأخف كثيرًا (`tower_crescent_dubai`: `5`، `tower_supertall`: `6`، `tower_twisting`: `6`، `tower_marina_glass`: `7`).

---

## 2. فحص بيئة البناء الفعلية (Antigravity Linux VM)

| الأداة / المكوّن | الحالة على الـVM | المسار / الإصدار |
|---|---|---|
| `.NET SDK` | ✅ متوفر | `10.0.115` (`/usr/lib/dotnet/dotnet`) |
| `Java / javac` | ✅ متوفر | `/usr/bin/java`, `/usr/bin/javac` |
| `Android SDK` | ✅ متوفر | `/opt/android-sdk` (`build-tools 33.0.2/34.0.0/35.0.0`, `platforms android-34/35/36`, `adb`, `sdkmanager`) |
| `Gradle` | ✅ متوفر | `/usr/share/gradle/bin/gradle` |
| **`Unity Editor (6000.7.0f1)`** | **❌ غير مثبت** | غير موجود |
| **`Unity Hub / Unity CLI`** | **❌ غير مثبت** | غير موجود |
| **`Unity License (.ulf / ID)`** | **❌ غير متوفر** | غير متوفر |

### الفحوصات الآلية التي نُفذت **فعليًا** الآن على `5e5cc92` (بدون Unity)
1. **`Novara.SimTests`** (`dotnet run --configuration Release`): **`37 PASSED / 0 FAILED`**.
2. **`Novara.UnityCompileCheck`** (`dotnet build`): **`Build succeeded — 0 Error(s)`** (`11` تحذيرًا متوقعًا `CS0649` لحقول Inspector المسلسَلة).
3. **فحص `manifest.json` + GLBs + `.meta` + `GraphicsSettings.asset`:** **`OK: 40 GLBs, 120 metas, manifest.json, GraphicsSettings.asset validated`** (صفر `EXT_texture_webp`، صفر `URI` خارجية، صفر `DefaultImporter` مزيفة على أصول ثنائية).

---

## 3. تقرير بناء Android APK لـCommit `5e5cc92`

- **الحالة الحالية لبناء APK لـ`5e5cc92`:** **`⛔ تعذّر التنفيذ مباشرة داخل بيئة Antigravity` (NOT BUILT).**
- **السبب الحقيقي:** لا يتوفر **Unity Editor `6000.7.0f1`** ولا **Unity CLI** ولا **ترخيص Unity** داخل هذه البيئة السحابية (وكذلك لم تُضبط أسرار `UNITY_LICENSE` أو `UNITY_EMAIL/UNITY_PASSWORD` داخل GitHub Actions وقت إنشاء سير العمل `.github/workflows/unity_android_build.yml`).
- **ما يلزم لإنتاج APK الفعلي لـ`5e5cc92` (لا يتطلب تغيير أي ملف مشروع!):**
  - **المسار 1 (الطريقة التي استُخدمت سابقًا):** تشغيل بناء جديد في **Unity Build Automation** مربوطًا بـ`main` (`5e5cc92`) مع استدعاء `Novara.EditorTools.ProjectValidatorAndBuild.BuildAndroidApk` (`IL2CPP ARM64`) ثم تثبيت الـAPK الناتج على الهاتف.
  - **المسار 2 (GitHub Actions GameCI):** إضافة `UNITY_LICENSE` (أو `UNITY_EMAIL` + `UNITY_PASSWORD`) في **GitHub → Settings → Secrets and variables → Actions** ثم تشغيل `unity_android_build.yml` يدويًا عبر `workflow_dispatch`.
- **قاعدة:** يُمنع استخدام افتراض أن `5e5cc92` يعمل أو أسرع من `96d0890` قبل صدور الـAPK واختباره فعليًا!

---

## 4. تقرير الأداء (الفصل الصارم بين الفعلي والمُتوقَّع)

### أ) النتائج **الفعلية المُقاسة** سابقًا (Commit **`96d0890`** — وليست `5e5cc92`!)

| الحقل | القيمة الفعلية المسجّلة |
|---|---|
| **النسخة (Commit / APK)** | **`96d0890`** (`ShadowsOfNovaraUnity`، `274.6 MB` — شريحة `150×150 م` القديمة) |
| **الجهاز** | **Tecno Camon 20 Pro 4G** (`MediaTek Helio G99` / `ARM Mali-G57 MC2`, شاشة `2400×1080`) |
| **إعدادات الرسوميات** | وضع **`Performance`** (`Render Scale 0.72`, `Shadow Distance 36m / 1 Cascade / 512`, `Bloom Off`, `Max Point Lights 2`, `URP Forward + SRP Batcher`) |
| **مدة الاختبار** | **`40.5` ثانية** (تسجيل شاشة `Screen_Recording_20261230_190305.mp4`، `18` إطارًا مفحوصًا) |
| **FPS الفعلي** | **`30 FPS` مقفل** معظم الوقت؛ هبوط عابر واحد إلى **`27 FPS`** عند دخول السيارة |
| **Frame Time الكلي** | **`33.5 – 33.6 ms`** (والهبوط العابر **`36.6 ms`**) |
| **CPU Frame Time** | **`⚠️ غير مُقاس`** — لأن `PerformanceMonitor.cs` الحالي لا يستخدم `FrameTimingManager`! |
| **GPU Frame Time** | **`⚠️ غير مُقاس`** — للسبب نفسه أعلاه (يُقترح إضافته في المرحلة القادمة أو استخدام Unity Profiler) |
| **Draw Calls (`DC`)** | **`109 – 649`** |
| **Batches** | `0` (عداد Static Batching القديم — **SRP Batcher** فعّال) |
| **Triangles (`Tris`)** | **`44.4k – 215.6k`** |
| **RAM** | **`⚠️ غير مُثبَّت بدقة من إطارات التسجيل المقروءة`** (يجب تدوينه مباشرة من قراءة `MemoryMb` في اختبار `5e5cc92`!) |
| **ملاحظات نوعية** | سبب الهبوط اللحظي وارتفاع `DC` نحو `649` مرجّح ارتباطه بـ`hero_roadster.glb` (`45` مادة!) |

### ب) حالة **`5e5cc92`** (أحدث Commit)
- **البناء والاختبار على Android:** **`لم يُنفَّذ بعد (PENDING BUILD & DEVICE TEST)`**.
- **سبب التعذر الحالي:** انظر القسم 3 أعلاه + عدم توفر الهاتف الفعلي لدى بيئة Antigravity.

### ج) التوقعات / الميزانية المستهدفة (**ليست نتائج محققة!**)
- الهدف لوضع **`Performance`** (`URP Forward + SRP Batcher`): **`30 FPS` (`≤ 33.3 ms`)**، `DC ≤ 250–350`، `Tris ≤ 200k–280k`، `RAM ≤ 750 MB–1.0 GB` خلال اختبار متواصل **`15 دقيقة`** بدون خنق حراري.
- **لا يُعَدّ `30 FPS` متحققًا لشريحة `500×500 م` أو `5e5cc92` إلا بعد تسجيل فيديو/بيانات `PerformanceMonitor` فعلية من الهاتف!**

---

## 5. توصية فنية صغيرة قبل اختبار `5e5cc92` (دون تعديل الآن)
عندما تبدأ دورة التطوير التالية بعد اعتمادك: نوصي بإبراز **`RAM MB`** بوضوح داخل `PerformanceMonitor.cs` واستخدام **`FrameTimingManager` في جلسة تشخيص منفصلة فقط** (لأنه يخفض الأداء أثناء التسجيل وقد يُبلّغ `GPU Time > Frame Time` على معالجات TBDR مثل `Mali-G57 MC2` — انظر التفاصيل والطرق الحرارية البديلة في [`09_ANDROID_PERFORMANCE_PLAN.md`](09_ANDROID_PERFORMANCE_PLAN.md)).
