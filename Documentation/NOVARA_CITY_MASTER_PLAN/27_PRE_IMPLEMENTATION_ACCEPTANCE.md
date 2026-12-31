# 27 — قائمة قبول ما قبل التنفيذ (`Pre-Implementation Acceptance Checklist`)

> تُراجَع هذه البنود الإثنا عشر **بشفافية مطلقة** قبل السماح بكتابة كود `Novara.CityData` / `Novara.CityValidator` أو بناء أي جزء من المدينة.

| # | معيار النجاح المطلوب | الحالة | الدليل / ملاحظة الصدق |
|---|---|---|---|
| **1** | **تطابق أبعاد الطرق مع المقاطع العرضية** | ✅ **`PASS`** | `12 / 12` مقطعًا تحقق `ROW` بالضبط في `04` و`tools/validate_masterplan.py` |
| **2** | **موضع السيارة `Hero Car` خارج مسار القيادة** | ✅ **`PASS`** | نُقلت إلى `(-28.00, 2.50, +90.00)` داخل جيب `Lay-by` (`0.55 م` خارج `Z=91.50`، `10.0 م` جنوب المحور) |
| **3** | **وضوح نظام `Pivot` لكل المعالم** | ✅ **`PASS` (بانتظار قياس المجسمات النهائية)** | النظام من 5 مفاهيم + أمثلة في `05` و`Novara Spire = (+69, +298)`؛ `Asset Pivot Offset` الفعلي **`TBD`** عند الاستيراد |
| **4** | **تمثيل حدود الأرض والماء هندسيًا** | ✅ **`PASS`** | مضلعات `coastlinePolyline`, `open_sea`, `marina`, `port_n/s` + تصحيح الكورنيش في `02` و`validate_masterplan.py` |
| **5** | **تطابق خرائط SVG مع وثائق المدينة** | ✅ **`PASS`** | معكوس SVG↔Unity: خطأ المعالم `≤ 0.31 م`، `Hero Car/Roundabout/Spawn/Chunks` `≤ 0.2 م` |
| **6** | **قابلية تطبيق `CityData` بلا تناقضات أنواع/إحداثيات** | ✅ **`PASS` (كتصميم)** | `17` كيانًا، فصل الثابت/الديناميكي، حسم `JsonUtility` + `System.Text.Json` CI؛ **لم يُكتب الكود بعد!** |
| **7** | **تقسيم `CityValidator` لمستويات واضحة** | ✅ **`PASS` (كتصميم)** | `Level 1 Data` + `Level 2 Geometry` + `Level 3 Scene` مع `8` اختبارات عكسية مخططة |
| **8** | **تحديد تدقيق `Colliders` الفعلية كاختبار مشاهد مستقل** | ✅ **`PASS` (كتصميم)** | `UnitySceneColliderAudit` (`CapsuleCast`, `OverlapBox`, `Raycast`, `EditMode/PlayMode`) في `21` |
| **9** | **قابلية تطبيق خطة `HLOD` على Android** | ✅ **`PASS` (كتصميم)** | `HLOD 0 → 3` مرن يحفظ `Novara Spire` — **فعاليته الفعلية على الهاتف `NOT VERIFIED` حتى يُبنى المشهد!** |
| **10** | **توثيق قياسات الأداء بلا خلط الأهداف بالنتائج** | ✅ **`PASS` (`5e5cc92` غير مُختبَر)** | فصل صريح بين `[TARGET]`, `[ESTIMATED BUDGET]`, `[MEASURED RESULT]` (`96d0890`), `[VERIFIED RESULT]` (`0` بعد!) + تحذيرات `FrameTimingManager/Energy API` |
| **11** | **توثيق التبعيات والتراخيص للمكتبات الخارجية** | ⚠️ **`PARTIAL — NOT VERIFIED`** | التراخيص (`MIT`) والقرارات والبدائل موثقة في `22`؛ لكن **`package.json` و`Open Issues` واختبارات `IL2CPP/Android` = `NOT VERIFIED`** لحجب جلب GitHub raw/issues وعدم توفر Sandbox Unity بعد! |
| **12** | **لا توجد تغييرات خارج مجلد الوثائق** | ✅ **`PASS`** | فحص `git diff --stat 164d981..HEAD` و`git status` يؤكدان صفر تعديلات على `Assets/`, `Packages/`, `ProjectSettings/`, `Tools/`, `.github/` أو مستودع Godot! |

---

## بوابة القرار النهائي (STOP — بانتظار موافقة المستخدم)
المخطط الهندسي والوثائقي **جاهز للمراجعة النهائية**. **لا تبدأ البرمجة** إلا بعد اعتمادك الصريح على:
1. التصحيحات الهندسية **`C-01..C-08`** في [`24_ENGINEERING_CORRECTIONS_REPORT.md`](24_ENGINEERING_CORRECTIONS_REPORT.md).
2. القرارات المعلّقة **`P-01..P-03`** و**`P-07`** (تحديث CI منفصلًا لاحقًا) في [`18_APPROVAL_DECISION_LOG.md`](18_APPROVAL_DECISION_LOG.md).
3. الإذن ببدء **المرحلة البرمجية الأولى المعزولة** (`Novara.CityCore` + `Novara.CityValidator` + `CityData JSON` فقط — بلا مشاهد أو مبانٍ أو طرق 3D!).
