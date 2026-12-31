# 08 — المعمارية التقنية لمدينة NOVARA في Unity 6.7 (`Technical Architecture`)

> **تنبيه النطاق:** هذا الملف يصف **التصميم المعماري فقط** — **لا يحتوي على كود C#**. يُعتمد هذا التصميم مرجعًا للمرحلة التنفيذية الأولى بعد موافقتك.

---

## 1. المبدأ الحاكم: `Single Source of Truth — Novara.CityData`

بدل تبعثر الإحداثيات في عدة مولدات مستقلّة (وهو ما سبّب أخطاء الأرصفة والتداخلات سابقًا)، تُبنى المدينة كلها من **نموذج بيانات موحّد واحد (`CityData`)** بصيغة JSON + ScriptableObjects، يُولَّد أو يُعدَّل في **Editor-Time / Offline** ويُستهلك وقت التشغيل فقط لتدفق الـChunks دون عمليات حساب هندسي ثقيلة على هاتف اللاعب.

```mermaid
flowchart TD
    CFG["DistrictConfig & RoadPresets (ScriptableObjects)"] --> JSON["CityData Manifest + Chunk JSONs (Offline / Editor)"]
    JSON --> RG["RoadNetworkGenerator (Splines + Clipper + Marks)"]
    JSON --> PG["ParcelGenerator (Subdivision + Zoning)"]
    JSON --> BG["BuildingGenerator (Modular Kit + Combine + LOD)"]
    JSON --> LG["LandmarkPlacement (9 Hero Prefabs)"]
    JSON --> PP["PropPlacementSystem (Lamps, Palms, Benches)"]
    RG & PG & BG & LG & PP --> CHK["Baked CityChunks (16×16 × 256m Prefabs / Addressables)"]
    CHK --> STR["WorldStreamer (Async Load / Hysteresis / Pooling)"]
    STR --> RUN["Gameplay: Physics, AI Traffic, Peds, Lighting, Minimap"]
```

---

## 2. الأنظمة الفرعية ومسؤوليات الأصناف المقترحة (بدون كود)

| المجموعة | الصنف / النظام المقترح | المسؤولية الدقيقة | علاقته بالأنظمة الأخرى |
|---|---|---|---|
| **CityData** | `CityManifestAsset` | خريطة العالم الكبرى: حدود `±2000 م`، فهرس `16×16` Chunk، جدول الأحياء، المعالم التسعة | يُقرأ عند التشغيل فقط لتحديد الـChunks المجاورة |
| | `CityChunkData` | قائمة الطرق المقصوصة، الـParcels، المباني، الأثاث، والـAnchors داخل مربع `256×256 م` | مُولَّد مسبقًا (Baked JSON/Asset) |
| | `DistrictConfigSO` | قواعد كل حي: الكثافة، نطاق الارتفاعات، الباليت، كثافة المرور والمشاة، عائلات المباني | يغذّي المولدات دون Hard-coding |
| **Generation (Editor)** | `RoadNetworkGenerator` | تحويل `RoadNode/Edge` إلى `Mesh` متصل للأسفلت + البردورة + الرصيف + الدهانات + `Collider` + `Sidewalk/Traffic Graph` | يستفيد من `com.unity.splines` و`ClipperLib` (`ProceduralToolkit`) |
| | `ParcelGenerator` | استقطاع المساحات داخل البلوكات المحصورة بالطرق وتعيين وظيفة كل بقعة (مبنى/ساحة/موقف/حديقة) | يضمن قواعد منع الفراغات الميتة (`06`) |
| | `BuildingGenerator` | تجميع وحدات الـModular Kit حسب `DistrictConfigSO` وإنتاج `Mesh` مدمج + `LOD0/1/2` + `Compound Colliders` | ينفّذ `05` و`07` دون مكعبات فارغة |
| | `PropPlacementSystem` | توزيع النخيل وأعمدة الإنارة والمقاعد والإشارات والحواجز بدقّة من حافة الرصيف (Poisson/Spacing) | يحترم عرض الممر `≥ 2.2 م` |
| | `LandmarkPlacement` | تثبيت المعالم التسعة بدقة عالمية وضبط قواعدها الأرضية ومناطق التصادم المحيطة | مستقل عن التوليد العشوائي |
| **World Runtime** | `WorldStreamer` | تحميل وتفريغ الـChunks حول اللاعب باتجاه الحركة (`Hysteresis` لمنع التذبذب) وتأخير الإنشاء عبر إطارات | يستند إلى **Addressables** عند الانتقال لـ`4×4 كم` |
| | `LODManager` / `HLODSystem` | إدارة تدرّج التفاصيل (`LOD0/1/2`) وإظهار قشرة الأفق المنخفضة (`HLOD Proxy`) للـChunks البعيدة | يحافظ على مظهر الأفق مع `Draw Calls` محدودة |
| | `OcclusionController` | إعداد `Static Occlusion Culling` للـChunks الكثيفة (`Downtown`, `Old Town`) أو تعطيله بالمناطق المفتوحة | يُبنى في Unity Editor ويُقاس قبل الاعتماد |
| **Rendering & Life** | `LightingManager` | دورة النهار/الغروب/الليل + تفعيل `StreetLightPool` (`2/4/6` أضواء قريبة) + سقف `Emission` | مرتبط بـ`QualitySettingsManager` |
| | `WaterPresetController` | تبديل خامة البحر بين `Performance` (موجة UV بسيطة) و`Quality` (انعكاس/رغوة أعمق) | يتحكم بـ`Uber-Stylized-Water` إن اعتُمد |
| | `TrafficManager` / `PedestrianManager` | قيادة `AI` على `RoadGraph` و`SidewalkGraph` مع Object Pooling وتوقّف عند الإشارات | نفس فكرة التجميع المتدرّج (Staggering) |
| **Diagnostics** | `CityValidator` (Editor/DotNet) | التحقق من عدم وجود مبنى خارج الحدود، أو تداخل Footprint مع طريق، أو فجوة Chunk، أو GLB بخامات مكسورة | يعمل **آليًا في CI** قبل أي APK! |
| | `PerformanceMonitor` | قياس FPS، Frame Time، DC، Batches، Tris، RAM، Lights عبر `ProfilerRecorder` | موجود بالفعل ويُوسَّع بإحصاء Chunks وColliders |

---

## 3. قيود Unity 6.7 LTS وURP الحاسمة على Android

| التقنية | الوضع في Unity `6000.7` | القرار المعماري لـ**NOVARA CITY** |
|---|---|---|
| **URP `Forward` vs `Forward+`** | `Forward` يدعم Vulkan وOpenGL ES 3.x معًا؛ **`GPU Resident Drawer` يتطلّب `Forward+` أو `Deferred+` و`Compute Shaders` ولا يعمل على OpenGL ES!** | **البدء بـURP `Forward` + `SRP Batcher` كمسار آمن متوافق مع Vulkan وGLES3.** اختبار `Forward+` / `GPU Resident Drawer` فقط كتجربة منفصلة لاحقة على Vulkan مع قياس حقيقي على `Mali-G57 MC2`. |
| **Static Batching vs Instancing** | `Static Batching` يرفع استهلاك الذاكرة إن ضاعف آلاف الـMeshes؛ و**يجب تعطيله** للقطع التي تعمل بـ`GPU Resident Drawer` | `GPU Instancing` للمتكررات (نخيل، حاويات، أعمدة، مقاعد، فلل)، و`Mesh Combining` داخل كل Chunk للمباني الثابتة/الأرصفة. |
| **Texture Compression** | `ASTC` (`6×6` للألون العادية، `4×4` للـUI والخطوط والـNormal المهمة) مع `ETC2` كبديل | **ASTC** أساسي لـARM64 الحديثة (`Helio G99`) لتقليص حجم الذاكرة والـAPK. |
| **Addressables (`com.unity.addressables`)** | يدعم التحميل غير المتزامن للـChunks + `Play Asset Delivery` (`com.unity.addressables.android`). **تحذير مهم في `6000.7.1f1`:** عيب معروف (`UUM-167223`) قد يتسبّب فيه خيار `Optimize Mesh Data` بتجريد بيانات الـMesh عند بناء Addressables! | نؤجّل Addressables للمرحلة بعد نجاح `500×500 م`؛ وعند تفعيله نتحقّق من إصدار `6.7` الرسمي ونفحص خيار `Optimize Mesh Data` ونبني اختبارًا يثبت سلامة الرؤوس. |
| **Light Baking & Reflection Probes** | `Baked GI` ممتاز للعناصر الثابتة ولكنه يضخّم الحجم في `4×4 كم` | `Vertical Slice`: اختبار `Baked Ambient / Light Probes` + `Reflection Probe` واحد لكل حي؛ `4×4 كم`: `Box-projected Probe` لكل منطقة + `Procedural/Gradient Ambient` مدروس. |
| **glTFast / Android Shader Stripping** | **درس حقيقي من مشروعنا (`b3e060b`):** `glTFast ShaderGraph` و`UI/Default` جُرّدا في بناء Android مما سبّب UI وردية وGLBs مخفية! | **قاعدة دائمة:** كل مادة مستوردة من GLB تُحوَّل وقت الإعداد إلى **ملف `.mat` محفوظ على `URP/Lit`**، وتُضاف `UI/Default` و`URP/Lit` في `AlwaysIncludedShaders`. كما يُحظر `progressive JPEG` و`EXT_texture_webp` في GLBs. |
| **إعدادات محظورة على الهاتف** | `HDRP`, `Ray Tracing`, `Volumetric Fog`, `Planar Reflections` الكاملة, `Real-Time GI` الثقيل | **محظورة كليًا** في وضع `Performance` و`Balanced`. |

---

## 4. هيكل المجلدات المقترح في المشروع

يحافظ على المجلدات الحالية داخل `Assets/_Project/` ويضيف التنظيم اللازم للمدينة دون تدمير أي شيء موجود:

```text
shadows_of_novara_unity_prototype/
├── Documentation/
│   └── NOVARA_CITY_MASTER_PLAN/        ← هذا المخطط (خارج Assets/ فلا يزيد حجم APK)
├── Tools/
│   └── DotNetCheck/                    ← اختبارات منطق المدينة/التحقق في CI بدون Unity
└── Assets/
    ├── ThirdParty/
    │   ├── Licenses/                   ← نصوص التراخيص الأصلية (MIT, CC0, CC-BY, OFL)
    │   └── Packages/                   ← أي مكتبات مصدرية مدمجة (إن لم تُركَّب عبر UPM)
    └── _Project/
        ├── Art/                        ← Skyboxes, Textures, Atlases, Fonts
        ├── Audio/                      ← SFX وموسيقى المحيط
        ├── Data/                       ← (جديد مستقبلًا) CityManifest, ChunkJSON, DistrictConfigs
        ├── Editor/                     ← (جديد مستقبلًا) مولدات المدينة + CityValidator + BuildScript
        ├── Materials/
        │   ├── Generated/              ← مواد URP/Lit المحفوظة من GLB
        │   └── Shared/                 ← (جديد مستقبلًا) Atlas ومواد مشتركة للطرق والمباني
        ├── Models/                     ← Buildings, Vehicles, Trees, Props, Characters
        ├── Prefabs/
        │   ├── City/                   ← (جديد مستقبلًا) ModularKit, Landmarks, BakedChunks
        │   ├── Props/
        │   └── Gameplay/
        ├── Scenes/                     ← VerticalSlice_500m, World_4km, Bootstrap
        ├── Scripts/
        │   ├── Core/
        │   ├── City/                   ← (جديد مستقبلًا) CityData, WorldStreamer, LOD, HLOD
        │   ├── Roads/                  ← (جديد مستقبلًا) RoadData, SplineMeshes, Graph
        │   ├── Buildings/              ← (جديد مستقبلًا) ModularAssembly, Collision
        │   ├── Props/                  ← (جديد مستقبلًا) InstancedProps, LightPool
        │   ├── Lighting/               ← LightingManager, TimeOfDay, WaterPreset
        │   ├── Gameplay/               ← Player, Vehicle, Camera
        │   ├── AI/                     ← TrafficManager, PedestrianManager
        │   ├── UI/                     ← MobileHUD (Arabic RTL), Minimap
        │   └── Diagnostics/            ← PerformanceMonitor, DebugOverlay
        ├── Settings/                   ← URP_Performance, URP_Balanced, URP_Quality
        └── Tests/                      ← EditMode & PlayMode tests
```

---

## 5. نموذج بيانات المدينة الموحّد (`CityData` Schema — مفاهيمي)

```json
{
  "schemaVersion": "1.0.0",
  "world": { "sizeMeters": 4000, "chunkSizeMeters": 256, "gridCount": 16, "originOffset": -2048 },
  "districts": [{ "id": "A_Downtown", "bounds": [-600, 200, 100, 1200], "configRef": "District_Downtown" }],
  "landmarks": [{ "id": "lm_novara_spire", "footprintCentroid": [69.0, 298.0], "groundY": 2.5, "assetPivotOffset": [0, 0, 0], "rotY": 0, "height": 260, "prefabKey": "Landmark_NovaraSpire" }],
  "chunks": [
    {
      "cx": 8, "cz": 8,
      "roadSegmentRefs": ["rd_grand_blvd_e1#clip_8_8"],
      "parcels": [{ "id": "p_8_8_01", "role": "building", "polygon": [[38,130],[102,130],[102,220],[38,220]], "bldgFamily": "Skyscraper_Stepped", "height": 110, "seed": 4419 }],
      "props": [{ "type": "date_palm", "pos": [12.0, 2.65, 114.0], "scale": 1.05, "rotY": 42 }],
      "anchors": [{ "tag": "Spawn_Player", "pos": [-43.0, 2.65, 16.0] }]
    }
  ]
}
```

---

## 6. سير العمل الواقعي (بما أن التطوير الحالي يتم **بدون PC محلي**)

التزمنا بالشفافية الكاملة حول ما يعمل في كل بيئة:

| المهمة | **Antigravity (Linux VM)** | **GitHub Actions / CI** | **Unity Build Automation** | **Unity Editor (سحابي/PC لاحقًا)** | **الهاتف الحقيقي (Tecno)** |
|---|:---:|:---:|:---:|:---:|:---:|
| كتابة التخطيط والمخططات والبيانات `CityData` واختبارها | ✅ كامل | ✅ آلي | — | ✅ | — |
| كتابة كود C# وفحص الصياغة والمنطق بـ`DotNetCheck` | ✅ كامل | ✅ آلي (`0 Errors`) | — | ✅ | — |
| معالجة ودمج GLB وإصلاح الصور (`JPEG/WebP`) | ✅ كامل | ✅ ممكن | — | ✅ | — |
| توليد المشاهد، خبز `Light/Occlusion`، معاينة بصرية فورية | ❌ غير متاح (لا يوجد Editor) | محدود (Batch headless) | ⚠️ بناء فقط بلا معاينة حية | ✅ **مثالي** | — |
| تجميع APK (`ARM64`, `IL2CPP`) | ❌ لا توجد رخصة/محرر Unity | ❌ بدون رخصة/CLI | ✅ **فعّال ومستخدم حاليًا!** | ✅ | — |
| قياس `FPS / Draw Calls / RAM / الحرارة / اللمس / الإضاءة` | ❌ مستحيل | ❌ مستحيل | ❌ مستحيل | محاكاة فقط | ✅ **المرجع الوحيد الصادق!** |

> **التوصية التشغيلية:** يمكننا بناء 80–90% من الهندسة والبيانات والمولدات والفحوصات الآلية عبر **Antigravity + GitHub + Unity Build Automation** ثم الاختبار الفعلي على هاتفك، مع **توضيح** أن ضبط المعاينة البصرية الدقيقة لخبز الإضاءة و`Occlusion` وتعديل خامات `Shader` يستفيد بشدة من **Unity Editor** لاحقًا (على PC أو عبر جلسة محرر سحابية إن توفّرت).
