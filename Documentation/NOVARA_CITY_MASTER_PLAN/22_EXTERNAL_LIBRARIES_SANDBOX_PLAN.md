# 22 — سجل وتدقيق المكتبات الخارجية وخطة الـ`Sandbox` المنفصل

> **سياسة صارمة:** **لم تُثبَّت** أي واحدة من المكتبات الثلاث داخل المشروع الأساسي. تبقى جميعها **مرشحات تجريبية فقط**، **ولم يجتز أي منها اختبار Sandbox فعليًا بعد!**  
> **ملاحظة نزاهة:** تعذّر جلب ملفات `package.json` وصفحات `issues` المباشرة من GitHub عبر أداة التصفح في هذه الجلسة؛ لذا سُجّلت التفاصيل غير المقروءة مباشرةً بعبارة **`NOT VERIFIED`** للتحقق منها محليًا داخل الـSandbox قبل أي قرار اعتماد نهائي.

---

## 1. ترتيب الأولوية الإلزامي
1. **الطرق والتقاطعات وتقطيع `Chunks` أولًا (`P1`):** `ProceduralToolkit` و`Unity-SplineRoadUtils`.
2. **الماء لاحقًا (`P2`):** `Uber-Stylized-Water` (فقط بعد إثبات صحة الطرق).

---

## 2. بطاقات التدقيق الكاملة للمكتبات الثلاث

| الحقل | **1. `Syomus/ProceduralToolkit`** | **2. `elrod/Unity-SplineRoadUtils`** | **3. `MatrixRex/Uber-Stylized-Water`** |
|---|---|---|---|
| **المصدر الرسمي** | `https://github.com/Syomus/ProceduralToolkit` | `https://github.com/elrod/Unity-SplineRoadUtils` | `https://github.com/MatrixRex/Uber-Stylized-Water` |
| **الترخيص** | **MIT** *(مؤكد من فحص سابق للـREADME)* | **MIT** *(مؤكد من فحص سابق للـREADME)* | **MIT** *(مؤكد من فحص سابق للـREADME)* |
| **إصدار Unity المعلن** | يتطلب **`Unity 6.6+`** (`0.2.4-preview`) | **`Unity 6000.0+`** | **`Unity 6 (6000.0.30+)`** (`v1.1.6`) |
| **التبعيات (`package.json`)** | **`NOT VERIFIED`** *(يجب فحص `package.json` محليًا — يضم `ClipperLib`, `LibTessDotNet` داخليًا)* | يعتمد على `com.unity.splines` *(باقي الحقول `NOT VERIFIED`)* | **`NOT VERIFIED`** *(يجب فحص اعتماد `ShaderGraph` / `URP` محليًا)* |
| **توافق `URP 17.7.0` (`6.7`)** | **محتمل لنواة الهندسة النقية** (بلا اعتماد Shaders) — **غير مُختبر في `6.7`** | **يحتاج اختبار** (`URP 17` و`com.unity.splines 2.9.2`) | **يُختبر على `URP 17 Render Graph` و`Forward`** — **غير مُختبر في `6.7`** |
| **توافق `IL2CPP` (Android ARM64)** | **`NOT VERIFIED`** *(اختبار `Managed Stripping` مطلوب)* | **`NOT VERIFIED`** | **`NOT VERIFIED`** *(خطر `Shader Stripping` على Android)* |
| **توافق Android (`Mali-G57 MC2`)** | غير مفرّق عن Unity! *(يجب اختباره مستقلًا، خصوصًا الذاكرة والـ`GC`)* | غير مفرّق عن Unity! *(قياس الـ`Tris/UV/Colliders` على الهاتف)* | **مخاطرة عالية:** `Depth/Refraction` ثقيل على `Mali-G57` — **يجب اختبار Preset بلا Depth!** |
| **المشكلات المفتوحة (`Open Issues`)** | **`NOT VERIFIED`** *(تعذّر جلب صفحة GitHub Issues)* | **`NOT VERIFIED`** *(تعذّر جلب صفحة GitHub Issues)* | **`NOT VERIFIED`** *(تعذّر جلب صفحة GitHub Issues)* |
| **طريقة الاختبار المطلوبة (`Sandbox`)** | `Sandbox_01_Clipping`: استخراج `ClipperLib/LibTessDotNet` فقط، قصّ 3 طرق على حدّ `256 م`، مثلثة مبنى `L-Shape`، بناء `IL2CPP` | `Sandbox_02_Roads`: شارع منحني + تقاطع + دوار `r=16 م` **ومقارنته مباشرةً بتطوير `RoadMeshDataBuilder.cs` الموجود لدينا!** | `Sandbox_03_Water`: سطح `1000×1000 م` على **Tecno Camon 20 Pro 4G** بوضع `No-Depth Performance` وقياس GPU/FPS |
| **القرار الحالي المبدئي (قبل الـSandbox)** | **`ADAPT` (مرشح تجريبي — لا تثبيت بعد!)** | **`ADAPT` أو `REFERENCE` (مرشح تجريبي — قارنه بالمولد الحالي!)** | **`ADAPT` (مرشح تجريبي P2 — مؤجّل لبعد الطرق!)** |
| **البديل عند الرفض (`REJECT Fallback`)** | `Sutherland-Hodgman` + `Ear-Clip` مصغر داخل `Novara.CityCore` | توسيع `RoadMeshDataBuilder.cs` مع `com.unity.splines 2.9.2` مباشرةً | `Shader` ماء `URP Forward` بسيط (موجة UV + تدرّج لون + رغوة مرسومة) |

---

## 3. تذكير صارم
- **توافق المكتبة مع Unity Editor ≠ توافقها مع Android `IL2CPP + Mali-G57`!** لا يُعتمد أي `ADOPT/ADAPT` قبل استيفاء فحوصات **IL2CPP + Android Build + Device Profiling** داخل مشروع `Sandbox` منفصل تمامًا عن `shadows-of-novara-unity-prototype`.
- **لم تُختبر أي مكتبة من الثلاث بعد** — كل القيم غير المؤكدة معروضة بوضوح كـ**`NOT VERIFIED`**.
