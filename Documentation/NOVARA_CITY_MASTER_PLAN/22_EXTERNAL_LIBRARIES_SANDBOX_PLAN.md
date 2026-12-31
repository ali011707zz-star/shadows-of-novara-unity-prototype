# 22 — خطة اختبار واعتماد المكتبات الخارجية في `Sandbox` منفصل

> **سياسة صارمة:** **لم تُثبَّت** أي واحدة من المكتبات الثلاث في المشروع الأساسي (`Packages/manifest.json` لم يُعدَّل إطلاقًا!). تبقى جميعها **مرشحات تجريبية** حتى تجتاز اختبارات العزل أدناه.

---

## 1. ترتيب الأولوية الإلزامي
**أولوية رقم 1 (شرط أساسي لصحة المدينة):** الطرق والتقاطعات وتقطيع `Chunks` (`ProceduralToolkit` + `Unity-SplineRoadUtils`).  
**أولوية رقم 2 (تُؤجَّل بعد ثبات الطرق والـ`500×500 م`):** الماء (`Uber-Stylized-Water`).

---

## 2. جدول اعتماد المكتبات المرشّحة (الحالة الراهنة)

| # | المكتبة / المستودع | الترخيص | الأولوية | الحالة في المشروع الأساسي | الحالة في الـSandbox | شروط الاعتماد (Go / No-Go) | البديل عند الرفض (`Fallback`) |
|---|---|---|---|---|---|---|---|
| **1** | **`Syomus/ProceduralToolkit`** (`https://github.com/Syomus/ProceduralToolkit`) | **MIT** | **P1 — الأعلى** | **⛔ غير مثبتة** | لم تُختبر بعد | (1) تجميع نظيف في Unity `6000.7.0f1` بلا تعارضات `asmdef`، (2) استخراج **`ClipperLib` / `LibTessDotNet` فقط** بلا عينات بلا UV، (3) اختبار قص مضلعات ومقاطع طرق عند حدود `256 م` بـ`0 GC/frame` وقت التشغيل، (4) نجاح بناء Android `IL2CPP ARM64` مع `Managed Stripping`! | كود `Sutherland-Hodgman` + `Ear-Clip` مصغر داخل `Novara.CityCore` |
| **2** | **`elrod/Unity-SplineRoadUtils`** (`https://github.com/elrod/Unity-SplineRoadUtils`) | **MIT** | **P1 — الأعلى** | **⛔ غير مثبتة** | لم تُختبر بعد | (1) توافق فعلي مع **`com.unity.splines 2.9.2`** و**`URP 17.7.0`**، (2) جودة الـUV والـNormals عند المنحنيات الحادة (`r = 16 m` في الدوار!)، (3) إمكانية توليد **أرصفة وبردورات `0.15 م` منفصلة بلا Z-Fighting**، (4) تقييم **هل توسعته أسهل وأنظف من تطوير `RoadMeshDataBuilder.cs` الموجود لدينا بالفعل؟** | تطوير `RoadMeshDataBuilder.cs` الموجود في المشروع مباشرةً مع `com.unity.splines 2.9.2`! |
| **3** | **`MatrixRex/Uber-Stylized-Water`** (`https://github.com/MatrixRex/Uber-Stylized-Water`) | **MIT** | **P2 — لاحقة (بعد الطرق)** | **⛔ غير مثبتة** | لم تُختبر بعد | (1) توافق **`URP 17.7.0 Render Graph`** و**`URP Forward`** (`Vulkan` + `GLES3`)، (2) **عدم اشتراط `Depth Texture` أو `Opaque Texture`** في وضع `Performance`، (3) زمن `GPU` مقبول على **Mali-G57 MC2** (دون هبوط دون `30 FPS`)، (4) عدم وجود تحذيرات `Shader Stripping` في بناء Android | **`Shader` ماء URP Forward بسيط جدًا** (تدرّج لون + موجة UV + رغوة حافة مرسومة) |

---

## 3. هيكلة مشروع الـ`Sandbox` المنفصل (المواصفات)

- **مستودع/مجلد مستقل تمامًا:** مثلًا `novara-unity-lib-sandbox` (منفصل كليًا عن `shadows-of-novara-unity-prototype`!).
- **نفس الإعدادات الحاكمة:** Unity `6000.7.0f1`، `URP 17.7.0`، **`URP Forward + SRP Batcher`**، `com.unity.splines 2.9.2`، `IL2CPP ARM64`، `Vulkan + OpenGL ES 3`.
- **مشاهد اختبار مصغّرة (ثلاث تجارب فقط):**
  1. **`Sandbox_01_Clipping` (`ProceduralToolkit`):** قص 3 طرق (مستقيم + منحني + عريض `25 م`) عند حدّ `X = 256.0 m` والتحقق من تطابق رؤوس الحد `≤ 0.001 m` واختبار مضلع مبنى مقعّر `L-Shape` + التحقق من حفظ ملف `LICENSE.txt` (`MIT`).
  2. **`Sandbox_02_Roads` (`Unity-SplineRoadUtils` مقابل `RoadMeshDataBuilder`):** شارع منحني + تقاطع رباعي + دوار `r = 16 m`، قياس المثلثات، الـUVs، انزلاق السيارة (`WheelCollider`)، وعدم وجود Z-Fighting.
  3. **`Sandbox_03_Water` (`Uber-Stylized-Water` — يُنفَّذ لاحقًا فقط!):** سطح بحر `1000×1000 م` عند `Y=0` على الهاتف المرجعي `Tecno Camon 20 Pro 4G` بوضعي `No-Depth Performance` مقابل `Full`.

---

## 4. قائمة فحص الكود والترخيص والتبعيات لكل مكتبة داخل الـSandbox

لكل مكتبة قبل إصدار قرار **اعتماد (`APPROVE`)** أو **رفض (`REJECT`)**:
- [ ] **الترخيص:** قراءة نص `LICENSE` كاملًا، عدم وجود تبعيات داخلية ذات رخصة `GPL/NC/غير معروفة`.
- [ ] **التبعيات:** جرد جميع الحزم التي يطلبها `package.json` — رفض أي مكتبة تجرّ حزمًا ثقيلة أو `HDRP` أو `ShaderGraph` غير متوافق مع `GLES3`.
- [ ] **نظافة الكود:** عدم وجود `FindObjectOfType` في `Update()`، عدم وجود `GC Alloc` متكرر، عدم وجود `#if UNITY_EDITOR` مفقود يكسر بناء Android.
- [ ] **حجم الـAPK:** قياس زيادة حجم الـAPK والذاكرة لكل مكتبة.
- [ ] **التوافق مع `URP Forward + SRP Batcher`:** إثبات عدم كسرها لمسار Vulkan وOpenGL ES 3 Fallback.
- [ ] **قراءة سجل البناء (`IL2CPP`):** صفر أخطاء `AOT / Stripping`.

---

## 5. ملاحظة صريحة لبيئة التطوير الحالية
اختبار **`Sandbox_02_Roads` و`Sandbox_03_Water` بـUnity Shader/Editor/Mali-G57** يتطلب بناء Android فعليًا عبر Unity Build Automation / GameCI (أو Unity Editor)، بينما **فحص الكود والترخيص والتبعيات واختبارات `ClipperLib` النقية** يمكن تنفيذها أولًا هنا على Linux (`git` + `.NET`) فور اعتمادك.
