# 20 — التصميم التفصيلي لنظام `Novara.CityData`

> **حالة التصميم:** وثيقة تصميم هندسي **للمراجعة والاعتماد — لا يوجد أي كود C# مكتوب بعد**.  
> **النطاق:** تغطّي نواة البيانات الموحدة التي سيتغذى منها مستقبلًا المولّد المرئي، الفيزياء، الذكاء الاصطناعي، البث (`Streaming`)، والخريطة المصغّرة.

---

## 1. موقع `Novara.CityData` في بنية المشروع (التكامل مع الموجود)

كشف فحص المستودع وجود `Assets/_Project/Scripts/Simulation/Novara.Simulation.asmdef` مضبوطًا على **`"noEngineReferences": true`** (مع `Vec2`, `Vec3`, `RectXZ` في `GeoTypes.cs` والملف القديم `CityLayoutData.cs`).

**القرار الموصى به (قرار معلّق `P-03`):**
- إنشاء Assembly شقيق نقي: **`Novara.CityCore.asmdef`** (`rootNamespace: "Novara.CityData"` و`Novara.CityValidator`، مع **`noEngineReferences: true`** ومرجع واحد فقط إلى `Novara.Simulation`).
- **الفائدة:**
  1. **قابل للاختبار فورًا بـ`.NET 10`** داخل `Tools/DotNetCheck/` على Linux CI خلال `< 2s` **دون الحاجة إلى Unity Editor أو رخصة!**
  2. **لا يُزعزع** `CityLayoutData.cs` الحالي الخاص بشريحة `150×150 م` (يمكن الاحتفاظ بالقديم حتى تجتاز `500×500 م` جميع بوابات القبول).
  3. **فصل صارم** بين «البيانات الصافية وقواعد التحقق» وبين «Mesh/Collider/URP/GameObject» داخل `Novara.Runtime` و`Novara.Editor`.

---

## 2. مخطط العلاقات الكامل (`Entity Relationship Diagram`)

```mermaid
erDiagram
    CITY_MANIFEST ||--|| WORLD_COORDINATES : defines
    CITY_MANIFEST ||--o{ DISTRICT : partitions
    CITY_MANIFEST ||--o{ LANDMARK : places
    CITY_MANIFEST ||--o{ CITY_CHUNK : indexes
    CITY_MANIFEST ||--o{ INTERSECTION : hosts
    CITY_MANIFEST ||--o{ ROAD_SEGMENT : hosts

    DISTRICT ||--o{ PARCEL : contains
    DISTRICT ||--o{ PUBLIC_SPACE : contains
    INTERSECTION ||--o{ ROAD_SEGMENT : connects
    ROAD_SEGMENT }o--o{ CITY_CHUNK : clipped_into
    PARCEL ||--o| BUILDING : builds
    PARCEL ||--o| PUBLIC_SPACE : designates
    CITY_CHUNK ||--o{ CHUNK_REF : aggregates
```

---

## 3. تصميم الكيانات التسعة المطلوبة (الحقول والأنواع والعقود)

> **قاعدة الدقة:** جميع الإحداثيات **`float`/`double` بالمتر** (`1 unit = 1.0 m`) وتُقرَّب نقاط حدود الـChunks إلى `0.001 m` لمنع فجوات التقريب العشري. **جميع المعرّفات (`id`) فريدة وحتمية (`deterministic snake_case`)** — ممنوع استخدام `GUID` عشوائي أو `GetInstanceID()`.

### 1) `WorldCoordinates`
| الحقل | النوع | الوصف والقيد |
|---|---|---|
| `schemaVersion` | `string` (`SemVer`) | مثال `"1.0.0"` — يمنع تحميل بيانات قديمة بلا ترحيل |
| `unit` | `string` | ثابت `"meters"` |
| `handedness` | `string` | ثابت `"unity_left_handed_y_up"` (`+Z` شمال، `+X` شرق، `+Y` أعلى) |
| `playableMinXZ` / `playableMaxXZ` | `Vec2` | `(-2000, -2000)` و`(+2000, +2000)` → `4000 × 4000 م` |
| `gridOriginXZ` | `Vec2` | `(-2048, -2048)` (هامش أمان `48 م` حول العالم) |
| `chunkSizeMeters` | `float` | `256.0f` |
| `chunkGridCount` | `int` | `16` (`16×16 = 256` Chunk تغطي `4096×4096 م`) |
| `seaLevelY` | `float` | `0.0f` |
| `coastalElevationY` | `float` | `+2.0f` إلى `+2.5f` |
| **الدوال الرياضية الموحّدة** | `Contract` | `WorldToChunk(x, z) = (floor((x - gridOriginX)/256), floor((z - gridOriginZ)/256))`؛ `IsInsidePlayable(x, z)`؛ `ChunkBounds(cx, cz)` |

### 2) `Districts` (`DistrictRecord`)
| الحقل | النوع | الوصف والقيد |
|---|---|---|
| `id` | `string` | مثل `"A_Downtown"`, `"B_Residential"`, `"C_Commercial"`, `"D1_Port"`, `"D2_Industrial"`, `"E_Waterfront"`, `"F_OldTown"`, `"BUF_WestOldTown"`, `"EXP_*"` |
| `displayNameAr` / `displayNameEn` | `string` | الاسم العربي والإنجليزي للواجهة والخريطة |
| `kind` | `enum` | `Downtown, Residential, Commercial, Industrial, Port, Waterfront, OldTown, Sea, Buffer, ExpansionReserve` |
| `boundsPolygonXZ` | `List<Vec2>` | مضلّع مغلق (`CCW`) — مستطيل أو منحني للساحل؛ **لا يُفترض أن كل حي مستطيل فقط** |
| `boundingRectXZ` | `RectXZ` | AABB محسوب آليًا لتسريع الاستعلام المكاني |
| `targetElevationY` | `float` | منسوب الأرض المرجعي للحي |
| `heightRangeM` | `Vec2` (`min, max`) | نطاق الارتفاعات المسموحة (`Downtown: 60..220`, `Residential: 7..32` إلخ) |
| `maxFar` / `minOpenSpaceRatio` | `float` | الكثافة القصوى ونسبة الفراغ المفتوح الإلزامية |
| `profileId` | `string` | رابط منطقي إلى `DistrictConfigSO` (باليت، عائلات مباني، كثافة مرور/مشاة) |

### 3) `RoadNetwork` (`RoadSegmentRecord` + `RoadProfileSpec`)
| الحقل | النوع | الوصف والقيد |
|---|---|---|
| `id` | `string` | مثل `"rd_grand_blvd_e1"` |
| `roadClass` | `enum` | `Highway, Primary, Secondary, Local, Service, Pedestrian, Cycle` |
| `fromIntersectionId` / `toIntersectionId` | `string` | مرجعان إلزاميان لعقدتي طرفَي الطريق |
| `centerlineControlPoints` | `List<Vec3>` | نقاط التحكم للـSpline/Polyline (المستقيم ≥ 2 نقطة، المنحنى ≥ 3) |
| `lanesForward` / `lanesBackward` | `int` | `0..3` لكل اتجاه (`Pedestrian`: `0/0`) |
| `laneWidthM` | `float` | مثال `3.50` (`Primary/Highway`), `3.25` (`Secondary`), `3.00` (`Local`) |
| `medianWidthM` | `float` | `0.0..3.0` |
| `shoulderLeftM` / `shoulderRightM` | `float` | `2.0` للـ`Highway`، `0.0` لبقية الفئات |
| `sidewalkLeftM` / `sidewalkRightM` | `float` | `4.0` (`Primary`)، `3.5` (`Secondary`)، `2.5` (`Local`)، `0.0` (`Highway`) |
| `hasCyclePath` / `cycleSide` / `cycleWidthM` | `bool/enum/float` | مسار دراجات `2.5 م` (`North/South/East/West/None`) |
| `curbHeightM` | `float` | `0.15f` قياسي |
| `speedLimitKmh` | `int` | `100 / 70 / 50 / 35 / 20–30 / 5 / 25` |
| `markingsPresetId` | `string` | مثال `"primary_double_yellow_zebra"` |
| `streetLightSpacingM` | `float` | `28 / 22 / 20 / 0` |
| `arcLengthStartM` | `float` | طول القوس العالمي من بداية المحور — **يضمن اتصال UVs عبر حدود `256 م`!** |
| `derivedRightOfWayWidthM` | `float` | محسوب حتميًا = الأسفلت + الجزيرة + الأكتاف + الأرصفة + مسار الدراجات |
| `chunkKeys` | `List<ChunkCoord>` | جميع الـChunks التي يعبرها هذا الطريق (مشتق هندسيًا وليس بالمنتصف فقط!) |

### 4) `Intersections` (`IntersectionRecord`)
| الحقل | النوع | الوصف والقيد |
|---|---|---|
| `id` | `string` | مثل `"int_civic_roundabout"`, `"int_dt_4way"` |
| `centerXYZ` | `Vec3` | الموضع العالمي |
| `type` | `enum` | `DeadEnd, TwoWayCurveJoin, T_Junction, FourWay, MultiLeg, Roundabout, PedestrianCrossing` |
| `connectedRoadIds` | `List<string>` | قائمة الطرق المتصلة مرتّبة زاويًا (`0..360°`) |
| `outerRadiusM` | `float` | `16.0` للدوار القياسي، أو نصف قطر ركن الرصيف (`Fillet`) |
| `innerIslandRadiusM` | `float` | `7.5` للدوار (`0` للتقاطع العادي) |
| `controlType` | `enum` | `None, Yield, StopSign, TrafficLight, RoundaboutPriority` |
| `crosswalkEdgeIds` | `List<string>` | الأذرع التي تحمل معبر مشاة `Zebra` ومنحدر بردورة |
| `clearanceEnvelopeM` | `float` | المنطقة المحرَّمة على الأعمدة/المباني/حواجز الرصيف |

### 5) `Parcels` (`ParcelRecord`)
| الحقل | النوع | الوصف والقيد |
|---|---|---|
| `id` | `string` | مثل `"prc_8_8_dt_t2"` |
| `districtId` | `string` | الحي الذي تقع داخله الأرض |
| `blockId` | `string` | المربع العمراني المحصور بالطرق |
| `footprintPolygonXZ` | `List<Vec2>` | مضلّع بسيط مغلق (غير متقاطع ذاتيًا، قد يكون مقعّرًا `L/U`) |
| `role` | `enum` | `Building, Plaza, Park, ParkingLot, ServiceAlley, GreenBuffer, CoastalPromenade, LandmarkPlot` |
| `frontageRoadId` | `string` | الطريق الرئيسي الذي تطلّ عليه الواجهة/المدخل |
| `setbackMeters` | `float` | ارتداد المبنى عن حد الرصيف (`≥ 0.0`) |
| `entryPointsXZ` | `List<Vec2>` | مواقع الأبواب/مداخل السيارات — تُستخدم لفحص عدم إغلاق المداخل! |

### 6) `Buildings` (`BuildingRecord`)
| الحقل | النوع | الوصف والقيد |
|---|---|---|
| `id` | `string` | مثل `"bldg_dt_t2"` |
| `parcelId` | `string` | الأرض الحاضنة (`1:1` إلزامي) |
| `category` | `enum` | الفئات الـ12 (`Skyscraper, Office, ResidentialTower, Apartment, Villa, ShopRow, Restaurant, Hotel, Warehouse, Industrial, Public, Landmark`) |
| `footprintPolygonXZ` | `List<Vec2>` | بصمة الجدران السفلية الحقيقية (محتواة داخل `Parcel`!) |
| `heightM` / `podiumHeightM` | `float` | الارتفاع الكلي وارتفاع القاعدة الأرضية |
| `floors` | `int` | عدد الطوابق |
| `rotationDegY` | `float` | زاوية التوجيه |
| `modularKitId` / `variantSeed` | `string/int` | معرّف العائلة + بذرة حتمية لمنع التكرار |
| `collisionMode` | `enum` | `SingleBox, CompoundBoxes, ExtrudedConvexParts` *(يُحظر `OBB` شامل للمضلعات المقعرة!)* |
| `collisionBounds` | `List<RectXZ>` | مستطيلات التصادم الفعلية الدقيقة على الأرض (مستخرجة لتعمل خارج Unity في `CityValidator`!) |
| `maxAllowedMaterials` | `int` | ميزانية اختيارية (مثلًا `≤ 6` للوحدات العادية) |
| `isEnterable` | `bool` | `false` افتراضيًا في المرحلة الأولى |

### 7) `Landmarks` (`LandmarkRecord`)
| الحقل | النوع | الوصف والقيد |
|---|---|---|
| `id` | `string` | مثل `"lm_novara_spire"` |
| `displayNameAr` / `displayNameEn` | `string` | اسم المعلم |
| `districtId` / `parcelId` | `string` | الحي والبقعة الحاضنة |
| `anchorXYZ` | `Vec3` | **المركز الهندسي الموحّد للمعلم** *(انظر القرار المعلّق `P-01` حول `Novara Spire`: `(+40,+290)` مقابل `(+69,+298)`!)* |
| `footprintPolygonXZ` | `List<Vec2>` | البصمة الحقيقية |
| `heightM` | `float` | الارتفاع (مثال `260.0` لـ`Novara Spire`) |
| `prefabKey` | `string` | المفتاح المنطقي للـHero Asset (غير مرتبط بمسار قرص ثابت) |
| `isVisibleInHlod` | `bool` | `true` لجميع المعالم التسعة لحفظ الأفق |

### 8) `PublicSpaces` (`PublicSpaceRecord`)
| الحقل | النوع | الوصف والقيد |
|---|---|---|
| `id` | `string` | مثل `"ps_civic_fountain_plaza"` |
| `districtId` / `parcelId` | `string` | مرجع الحي والبقعة |
| `spaceType` | `enum` | `Plaza, Park, PocketPark, ParkingLot, ArcadeTerrace, CoastalPromenade, GreenBuffer, SouqAlley` |
| `polygonXZ` | `List<Vec2>` | الحدود |
| `surfaceElevationY` | `float` | `+0.15` فوق سطح الطريق المجاور (مستوٍ مع الرصيف!) |
| `minWalkwayClearanceM` | `float` | **`≥ 2.2 м`** (إلزامي لحماية مسار اللاعب والكاميرا!) |
| `anchorPoints` | `List<AnchorRecord>` | `Spawn_Player`, `Spawn_HeroVehicle`, `Fountain_Center`, `BusStop`, إلخ |
| `propSlots` | `List<PropSlotRecord>` | مواضع النخيل والمقاعد والإنارة والأحواض (`type, pos, rotY, scale`) |

### 9) `CityChunks` (`CityChunkRecord`)
| الحقل | النوع | الوصف والقيد |
|---|---|---|
| `cx` / `cz` | `int` | `0..15` |
| `chunkKey` | `string` | `"chk_08_08"` |
| `boundsXZ` | `RectXZ` | `256 × 256 م` بدقة |
| `districtIds` | `List<string>` | الأحياء التي تمسّ هذا الـChunk |
| `clippedRoadSlices` | `List<RoadSliceRef>` | مرجع الطريق + معامل القص `[tStart, tEnd]` أو `clipPolygon` + نقاط الحدود المشتركة |
| `intersectionIds` / `parcelIds` / `buildingIds` / `landmarkIds` / `publicSpaceIds` | `List<string>` | مراجع العناصر المنتمية للـChunk (تجنّب تكرار الكائن كاملًا إلا إذا عَبر الحدود) |
| `streamPriority` | `enum` | `HeroCore, Primary, Secondary, DistantSea, ExpansionEmpty` |
| `hlodProxyKey` | `string` | مفتاح مجسم الأفق البعيد |
| `estimatedMemoryKb` / `dataHashSha256` | `int/string` | للتحقق من النزاهة والتفريغ ومنع التكرار |

---

## 4. استراتيجية التسلسل (Serialization) والإصدارات
- **صيغة الملفات:** JSON `UTF-8` منسّق حتميًا (`invariant culture`, `3` منازل عشرية للإحداثيات، ترتيب قوائم ثابت بـ`id`).
- **التقسيم إلى ملفات:**
  - `city_manifest.json`: البيانات الكلية (`WorldCoordinates`, `Districts`, `Landmarks`, جدول `256` chunk indices).
  - `chunks/chk_XX_ZZ.json`: بيانات كل Chunk مستقلة لتسهيل البث والتعديل الجزئي دون تحميل `4×4 كم` دفعة واحدة!
- **ترحيل الإصدارات:** حقل `schemaVersion` في رأس كل ملف؛ أي اختلاف في الرقم الرئيسي (`Major`) يوقف التحميل برسالة واضحة بدل استيراد صامت خاطئ.
- **ملاحظة عزل `UnityEngine`:** لا يعتمد `Novara.CityData` على `ScriptableObject` مباشرةً في طبقة القراءة الخام؛ يمكن لاحقًا إضافة `CityDataAssetAdapter` رفيع في `Novara.Editor` لتوليد `ScriptableObjects` أو `Prefabs` منه.
