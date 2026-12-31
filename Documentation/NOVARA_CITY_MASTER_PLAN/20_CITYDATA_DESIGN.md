# 20 — التصميم التفصيلي الموحّد لنظام `Novara.CityData` (الإصدار المراجع `v1.1`)

> **حالة التصميم:** تصميم هندسي فقط — **لا يوجد كود C# مكتوب بعد**.  
> **النطاق:** مصدر البيانات الوحيد (`Single Source of Truth`) لجميع الأنظمة، مع فصل صارم بين **البيانات الهندسية الثابتة (Baked Static)** و**البيانات الديناميكية وقت التشغيل (Runtime State)**.

---

## 1. موقع `CityData` ونظام الإحداثيات الموحّد

- **التكامل مع المشروع:** يُوصى بإنشاء Assembly نقي **`Novara.CityCore.asmdef`** (`noEngineReferences: true`، مرجعه `Novara.Simulation` — قرار معلّق `P-03`) حتى يُجمَّع ويُختبَر في `.NET 10` داخل `Tools/DotNetCheck/` دون الحاجة إلى Unity Editor.
- **مواصفات نظام الإحداثيات (`Coordinate Conventions`):**
  - **`World Origin (0, 0, 0)`:** قلب الساحة المدنية المركزية عند منسوب سطح البحر `Y = 0.0` (الأرض الفعلية فوق الساحة `Y = +2.50 m`).
  - **المحاور (Unity Left-Handed, Y-Up):** `+X` = شرق، `-X` = غرب (البحر)، `+Z` = شمال، `-Z` = جنوب، `+Y` = ارتفاع.
  - **الوحدات:** `1.00 Unity Unit = 1.00 meter` (دقة التقريب على حدود الـChunks = `0.001 m`).
  - **إحداثيات الـChunks:** `gridOrigin = (-2048, -2048)`, `chunkSize = 256.0 m`, `gridCount = 16` (`cx, cz ∈ [0, 15]`, معادلة: `floor((worldCoord + 2048) / 256)`).
  - **تحويل الجغرافيا إلى Unity (`Geographic-to-Unity Conversion`):** مدينة **NOVARA** أصلية بالكامل وليست مقتبسة من خريطة حقيقية؛ ولأغراض المقارنة الخارجية فقط يُحتفظ بواجهة محوّل نظري (`Local Tangential Equirectangular`: `x = (lon - lon0) * 111320 * cos(lat0)`, `z = (lat - lat0) * 110574`) **خارج نطاق وقت التشغيل تمامًا**.
  - **اتفاقية الدوران (`Rotation Convention`):** دوران حول محور `+Y` باتجاه عقارب الساعة بالدرجات (`0° = +Z شمال`, `90° = +X شرق`, `180° = -Z جنوب`, `270° = -X غرب`)؛ يُخزَّن في البيانات كـ`float rotYDeg` أو `Quat(x, y, z, w)` مسلسَلين بقيم صريحة.

---

## 2. مخطط العلاقات الشامل (Static vs Runtime Separation)

```mermaid
flowchart TD
    subgraph STATIC["ملفات ثابتة مُولّدة مسبقًا (Baked JSON — لا تتغيّر أثناء اللعب)"]
        M["city_manifest.json (World, Districts, WaterBodies, Landmarks, ChunkIndex)"]
        C["chunks/chk_XX_ZZ.json (Roads, Intersections, Roundabouts, Parcels, Buildings, PublicSpaces, Parking, Vegetation)"]
        N["nav/traffic_routes.json & pedestrian_paths.json (ملفات توجيه منفصلة!)"]
    end
    subgraph RUNTIME["حالة وقت التشغيل (Runtime State — الذاكرة فقط أو SaveSystem)"]
        R1["TrafficSpawner / Car positions & Signal phases"]
        R2["Pedestrian agents / Active LOD / Loaded Chunks"]
        R3["Dynamic props / Player vehicle / TimeOfDay"]
    end
    M --> C --> N
    C --> R2
    N --> R1
```

> **لماذا فصلنا `TrafficRoutes` و`PedestrianPaths` عن الهندسة الثابتة؟** لمنع تضخّم ملفات الـChunks (`chk_XX_ZZ.json`) ولإتاحة تحديث قواعد السير أو سرعات الـAI دون إعادة خبز/تقطيع مباني وطرق المدينة!

---

## 3. الكيانات السبعة عشر المطلوبة (`17 Domain Entities`)

| # | الكيان | الحقول المفتاحية الأساسية | علاقته / قيده |
|---|---|---|---|
| 1 | **`Districts`** | `id, nameAr, nameEn, kind, boundsPolygonXZ, boundingRectXZ, elevationY, heightRangeM, maxFar, minOpenSpaceRatio, profileId` | مضلّعات غير متداخلة تغطي `16.0000 km²` |
| 2 | **`RoadNetwork`** | `schemaVersion, globalProfiles[] (12 cross-section presets), roadSegmentIds[], intersectionIds[], roundaboutIds[]` | الحاوية العليا لشبكة الطرق |
| 3 | **`RoadSegments`** | `id, roadClass, profileId, fromNodeId, toNodeId, controlPoints[], lanesFwd/Bwd, laneWidth, median, shoulders, parking, cycleWidth/Side, sidewalks, buffers, curbHeight, derivedROW, arcLengthStartM, chunkKeys[]` | تطابق صارم لمعادلة `ROW` في `04` |
| 4 | **`Intersections`** | `id, centerXYZ, type, connectedRoadIds[], outerRadiusM, controlType, crosswalkEdgeIds[], clearanceEnvelopeM` | ترتيب الأذرع `0..360°`، خلوّ من العوائق |
| 5 | **`Roundabouts`** | `id, intersectionId, centerXYZ, outerRadiusM (≥12), innerIslandRadiusM (≥4), ringWidthM (≥7), apronWidthM (1.5), entryRoadIds[]` | نوع متخصص مرتبط بـ`Intersection` |
| 6 | **`Parcels`** | `id, districtId, blockId, polygonXZ, role, frontageRoadId, setbackM, entryPointsXZ[]` | غير متداخلة داخل حدود الحي |
| 7 | **`Buildings`** | `id, parcelId, category (12), footprintId, heightM, podiumHeightM, floors, rotYDeg, modularKitId, variantSeed, collisionMode, collisionBounds[], placementPivotOffsetXYZ, isEnterable` | علاقة `1:1` مع `BuildingFootprints` |
| 8 | **`BuildingFootprints`** | `id, polygonXZ (CCW), centroidXZ, boundingRectXZ, isConcave, isPartyWall, obbToAreaRatio` | مصدر **المركز الهندسي (`Footprint Centroid`)** الموحّد! |
| 9 | **`Landmarks`** | `id, nameAr, nameEn, districtId, parcelId, footprintId, footprintCentroidXZ, groundY, assetPivotOffsetXYZ, rotYDeg, heightM, prefabKey, hlod3SilhouetteKey` | `PlacementPivot = Centroid - RotateY(Offset * Scale, rotY)` |
| 10 | **`PublicSpaces`** | `id, districtId, parcelId, spaceType, polygonXZ, surfaceElevationY, minWalkwayClearanceM (≥2.2), anchorPoints[]` | يضم الساحات والحدائق والأزقة |
| 11 | **`Waterfront`** | `id, coastlinePolylineXZ (22 pts), seawallSetbackM (12.0), promenadePolygonXZ, coastalDistrictIds[], marineStructureIds[]` | يفصل الساحل والشاطئ عن اليابسة القابلة للبناء |
| 12 | **`WaterBodies`** | `id, kind (OpenSea/MarinaBasin/PortBasin/Fountain), polygonXZ, waterSurfaceY (0.0 للبحر), bedDepthM, isPlayable, isNavigableBoat` | يمنع البناء داخل الماء (`isMarineStructure == false`) |
| 13 | **`Vegetation`** | `id, districtId, species (DatePalm/Elm/Oak/Shrub), posXYZ, rotYDeg, scale, instancingGroupId, chunkKey` | مُجمَّعة للـ`GPU Instancing` (لا كائنات ثقيلة فردية!) |
| 14 | **`CityChunks`** | `cx, cz, chunkKey, boundsXZ, primaryDistrictIds[], clippedRoadSlices[], entityRefs[], streamPriority, hlodProxyKeys[0..3], dataHashSha256` | مالك وحيد (`primaryChunkKey`) لكل مبنى/معلم |
| 15 | **`ParkingAreas`** | `id, kind (SurfaceLot/Garage/OnStreetStrip/LayBy), polygonXZ, stallCount, stallSizeXZ (2.5×5.0 or 3.0×12.0), accessRoadId, dropCurbEdges[], anchorSpawnTag` | يضم جيب **`Hero Car Lay-by (-28, 2.50, +90)`** |
| 16 | **`PedestrianPaths`** | `id, chunkKey, nodes[], edges[] (widthM ≥ 2.2, surfaceType, hasCrosswalk, rampSlope)` | **ملف مستقل** (`nav/pedestrian_paths.json`) |
| 17 | **`TrafficRoutes`** | `id, roadSegmentId, laneIndex, direction, waypoints[], speedLimitKmh, nextRouteIds[], stopAtIntersectionId` | **ملف مستقل** (`nav/traffic_routes.json`) |

---

## 4. حسم قرار الـ`Serialization` في Unity 6.7 LTS + `IL2CPP` + Android

| الخيار | المزايا | العيوب / المخاطر على `Unity 6.7 + IL2CPP` | القرار |
|---|---|---|---|
| **`UnityEngine.JsonUtility`** | مدمج مجاني (صفر تبعيات!)، سريع جدًا بـC++ الأصلي، آمن `IL2CPP` بنسبة 100% | لا يدعم `Dictionary` ولا `Read-only Properties { get; }` ولا قوائم الجذر (`top-level arrays`) ولا التعددية الشكلية؛ يحتاج `UnityEngine` | **✅ معتمد لوقت التشغيل داخل Unity** *(بعد تغليف الجذر في كائن `CityManifestDto`)* |
| **`System.Text.Json`** | سريع وحديث في `.NET 10` (CI) | **غير مضمَّن افتراضيًا في بيئة `.NET Standard 2.1` داخل Unity 6.7 Mono/IL2CPP** دون استيراد DLLs خارجية ومشاكل Reflection AOT! | **✅ معتمد في `Tools/DotNetCheck` CI فقط** (مع ضبط `IncludeFields = true` لقراءة نفس الـDTO تمامًا!) |
| **`Newtonsoft.Json`** (`com.unity.nuget.newtonsoft-json`) | يدعم `Dictionary` والخصائص و`Enums` النصية بمرونة | إضافة حزمة خارجية + أبطأ وأعلى `GC Alloc` من `JsonUtility` + يحتاج حذر `link.xml` مع `Managed Stripping` | احتياطي (`Fallback`) فقط إذا احتجنا لاحقًا `Dictionary` مرن |
| **`Binary` (`BinaryWriter`/Flat)** | أصغر حجم وأسرع قراءة في `4×4 كم` | صعب المراجعة البشرية في Git Diff وتحتاج مولّد Schema | **مؤجّل إلى المرحلة 11** *(Cache ثنائي مُولَّد من JSON إذا تجاوز التحليل `15 ms` في Profiling!)* |

### كيف تتعامل الـDTOs مع الأنواع الخاصة (صفر مكتبات خارجية!)
- **`Vector2` / `Vector3` / `Quaternion`:** تُخزَّن داخل **`Novara.CityData`** كحقول عامة صريحة `[Serializable]` (`Vec2Dto { x, y }`, `Vec3Dto { x, y, z }`, `QuatDto { x, y, z, w }`)، ثم يُضاف محوّل رفيع جدًا في `Novara.Runtime` يحوّلها إلى `UnityEngine.Vector2/3/Quaternion`.
- **`Polygon`:** `public Vec2Dto[] vertices;` (بصيغة مصفوفة مسطّحة سهلة القراءة في `JsonUtility` و`System.Text.Json`).
- **`Enums`:** تُسلسَل كـ**`int` صريح بثوابت موثّقة** (أو `string` متطابق في نسخة التحرير البشرية عبر محوّل `Enum.TryParse`) لضمان توافق `JsonUtility` + `IL2CPP`.
- **`Nested objects`:** كل الكائنات غير دورية (`DAG` — استخدام `id` نصي للمراجع بدل المراجع الدائرية!).
- **`Read-only properties`:** **الـDTO يحتوي حقولًا عامة فقط (بلا `{ get; }`)**، ثم يُبنى منه `Domain Model` غير قابل للتغيير (`Read-only`) بعد القراءة داخل الذاكرة!
