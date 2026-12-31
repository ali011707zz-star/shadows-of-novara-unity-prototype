# 13 — سجل تراخيص الأصول والسياسة القانونية (`Asset License Register`)

---

## 1. السياسة الصارمة للتراخيص في NOVARA CITY

- **المسموح به مباشرةً (مع حفظ نص الترخيص والإسناد):** `CC0 1.0`, `MIT`, `BSD-2/3`, `Apache-2.0`, `SIL OFL 1.1`, `CC BY 4.0` *(يسمح بالاستخدام التجاري والتعديل مع الإسناد)*.
- **المشروط / يحتاج مراجعة قبل الاستخدام:** `CC BY 3.0` (تحقّق من كل ملف صوت/صورة)، `ODbL 1.0` (Share-Alike — **يُعزَل كليًا عن نواة اللعبة!**)، ومستودعات بملف `LICENSE.md` غير مقروء بعد.
- **المحظور كليًا:**
  - أي مستودع **بدون ملف ترخيص (`No License`)** مثل `pekaram/Traffic-Toolkit-DOTS`.
  - أي نموذج **`Non-Commercial (NC)`** أو **`No-Derivatives (ND)`** أو **`Editorial Use Only`** (شائع في CGTrader/Sketchfab للسيارات والشعارات الحقيقية).
  - أي أصول مقرصنة أو مسحوبة من ألعاب تجارية أو نماذج مجهولة المصدر.
  - أي مكتبات مدفوعة/اشتراكية غير مصرّح بشرائها.

---

## 2. جرد الأصول **الموجودة حاليًا** في المشروع (`v0.1.0` — موثّقة من `ATTRIBUTION.md`)

| الفئة | المصدر / المؤلف | الرابط | الترخيص | الاستخدام التجاري | التعديل | إعادة التوزيع داخل APK | شرط الإسناد | حالة الفحص |
|---|---|---|---|---:|---:|---:|---|---|
| 12 مبنى GLB (`tower_*`, `bldg_*`) | **Vinish.dev** | `https://vinish.dev/free-3d-models` | **CC BY 4.0** | نعم | نعم | نعم | ذكر المؤلف والرابط + نوع التعديل | موجودة (`Assets/_Project/Models/Buildings/`) — يحتاج تدقيق مثلثات/مواد |
| 6 مركبات GLB (`hero_roadster`, `sedan-01`, `suv-01`, `taxi-01`, `hatchback-01`, `sports-car-01`) | **Vinish.dev** | `https://vinish.dev/free-3d-models` | **CC BY 4.0** | نعم | نعم | نعم | ذكر المؤلف والرابط | موجودة — **`hero_roadster` يحوي 45 مادة ويحتاج دمج!** |
| 3 أشجار GLB (`date_palm`, `elm_tree`, `oak_tree`) | **Vinish.dev** | `https://vinish.dev/free-3d-models` | **CC BY 4.0** | نعم | نعم | نعم | ذكر المؤلف والرابط | موجودة — أُصلحت `EXT_texture_webp` في `5e5cc92` |
| 5 مشاة GLB (`casual-*`, `business-*`, `runner-woman`) | **Vinish.dev** | `https://vinish.dev/free-3d-models` | **CC BY 4.0** | نعم | نعم | نعم | ذكر المؤلف والرابط | موجودة |
| شخصية اللاعب + 46 حركة (`player_ual1.glb`) | **Quaternius — UAL 1** | `https://quaternius.com` | **CC0 1.0** | نعم | نعم | نعم | غير ملزم (موثّق في `Licenses/`) | موثّق بالكامل |
| 13 عنصر شارع (`fountain`, `bench_*`, `lamp_*`, `traffic_light`, `stop_sign`, `bollard`, `bus_shelter`, `planter_*`, `trash_bin`, `hydrant`) | **Gridfall Street Props** | محفوظ في `ATTRIBUTION.md` *(يُضاف الرابط الرسمي بالمرحلة 1)* | **MIT** | نعم | نعم | نعم | حفظ نص MIT | موجودة — يحتاج إضافة رابط Upstream الدقيق عند المراجعة النهائية |
| 8 مجموعات خامات PBR + `sky_1k.hdr` | **Poly Haven** | `https://polyhaven.com` | **CC0 1.0** | نعم | نعم | نعم | غير ملزم (موثّق في `Licenses/`) | موثّق بالكامل |
| صوتيات محرك/إطارات/خطوات (`boot_*`, `engine_start`, `loop_*`, `tire_squeal`) | **OpenGameArt** | `https://opengameart.org` | **CC0 / CC-BY 3.0** | نعم | نعم | نعم | **تأكيد أسماء المؤلفين الفرديين لملفات CC-BY 3.0 قبل الإطلاق!** | يُراجع في المرحلة 12 |
| خط عربي (`IBMPlexSansArabic-SemiBold.ttf`) | **IBM Plex** | Google Fonts / IBM Plex | **SIL OFL 1.1** | نعم | نعم | نعم | حفظ نص `OFL.txt` | موثّق في `Licenses/` |

---

## 3. سياسة عزل `ODbL 1.0` (`OpenCities` / `OpenStreetMap`)

في مستودع Godot السابق (`shadows_of_novara`) استُخدمت بيانات `places/ae/dubai` من **OpenCities** (`MIT` للكود / **`ODbL 1.0` للبيانات**).
- **المخاطر القانونية لـ`ODbL 1.0`:** يفرض شرط **المشاركة بالمثل (Share-Alike)** على قواعد البيانات المشتقة علنًا + إسنادًا إلزاميًا واضحًا لـ`OpenStreetMap contributors`.
- **قرار NOVARA CITY في Unity:** **المدينة الجديدة أصلية بالكامل ومبنية من تصميمنا الخاص (`CityData`).** **لا تُنسَخ أي ملفات `scene.json` أو خرائط من `OpenCities` أو `OSM` إلى مستودع Unity**؛ وإذا استُخدِمت مستقبلًا كأداة مقارنة خارجية لتقدير النسب العمرانية فقط، فتبقى خارج `Assets/` تمامًا ولا تدخل APK إطلاقًا.

---

## 4. قالب تسجيل أي أصل جديد (يُنسَخ ويُملأ لكل إضافة مستقبلية)

| الحقل | القيمة المطلوبة قبل دخول `Assets/` |
|---|---|
| `Asset Name / File Path` | مسار الملف الدقيق |
| `Upstream Source URL` | رابط صفحة الأصل الأصلية |
| `Author / Organization` | الاسم القانوني أو اسم الحساب |
| `License Identifier` | `CC0 1.0` / `MIT` / `CC BY 4.0` / ... |
| `License Text Archived?` | نعم → `Assets/ThirdParty/Licenses/<name>.txt` |
| `Commercial / Modify / Redistribute` | نعم / نعم / نعم |
| `Editorial / Trademark Risk?` | لا (خلو من شعارات سيارات/ماركات حقيقية) |
| `Technical Sanity (GLB/Texture)` | بلا `WebP` / `progressive JPEG`، عدد المواد `≤ 6`، مقياس `1m`، مثلثات مناسبة لـAndroid |
| `Date Verified & Reviewer` | التاريخ + من تحقق منه |
