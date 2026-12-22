// Steam Windows 358.26. Called on the game thread after CalcSceneView, before the
// renderer copies the two views. The PP settings below are rebuilt each frame.
namespace CaveLighting {
bool enabled = true, daylight = true;
float bias = 2.f;
void ReadSettings() {
    enabled = GetPrivateProfileIntW(L"Settings", L"FixCaveReflections", 1, g_iniPath) != 0;
    daylight = GetPrivateProfileIntW(L"Settings", L"PreserveOutsideDaylight", 1, g_iniPath) != 0;
    wchar_t text[32] = {};
    GetPrivateProfileStringW(L"Settings", L"CaveExposureBias", L"2.0", text, 32, g_iniPath);
    float requested = static_cast<float>(_wtof(text));
    if (requested >= 0.f && requested <= 3.f) bias = requested;
}
template<class T> T& field(void* obj, size_t offset) {
    return *reinterpret_cast<T*>(static_cast<unsigned char*>(obj) + offset);
}
uint64_t Name(const wchar_t* text) {
    uint64_t name = 0;
    using Find = void* (*)(uint64_t*, const wchar_t*, int32_t, bool);
    reinterpret_cast<Find>(g_base + 0x0215CDF0)(&name, text, 0, true); // FNAME_Find
    return name;
}
uint8_t* ObjectAt(void* owner, int offset) {
    return owner && offset > 0 ? field<uint8_t*>(owner, offset) : nullptr;
}
int Property(void* cls, const wchar_t* text) {
    const auto name = Name(text);
    using Find = void* (*)(void*, uint64_t);
    auto prop = name ? reinterpret_cast<Find>(g_base + 0x021FB8D0)(cls, name) : nullptr;
    if (!prop || field<int>(prop, 0x34) != 8) return 0;
    const int off = field<int>(prop, 0x4c);
    return off >= 0x460 && off <= field<int>(cls, 0x40)-8 && off%8 == 0 ? off : 0;
}
// Only remember property offsets. Never dereference a cached level, actor or view.
struct MapInfo {
    void* cls{};
    void* script{};
    int sun{}, sky{}, lastMask = -1, lastIBL = -1;
    bool sunRestored{}, skyRestored{}, extinction{};
};
MapInfo map;
void Reset() { map = {}; }
bool IsClass(void* actor, uint64_t name, int minSize) {
    auto* c = ObjectAt(actor, 0x10);
    return name && c && field<uint64_t>(c, 0x18) == name && field<int>(c, 0x40) >= minSize &&
           !(field<unsigned>(actor, 0x210)&4);
}
void SetVisible(uint8_t* comp, bool visible) {
    using Show = void (*)(void*, bool, bool);
    if (comp && ((comp[0x110]&0x40) != 0) != visible)
        reinterpret_cast<Show>(g_base + 0x02B113B0)(comp, visible, false);
}
// TheIsland's LevelScript toggles one sun and sky for the entire world on
// entering or leaving a cave. Keep daylight on while one player is outside.
// If they join the other underground the map can miss the second Enter event.
// Undo only changes that we made. An ordinary Leave handles both going outside.
void ShareDaylight(uint8_t* script, int mask) {
    if (!mask) { map.sunRestored = map.skyRestored = false; return; }
    static const auto lightName = Name(L"DirectionalLight");
    static const auto skyName = Name(L"TrueSkySequenceActor");
    auto* light = ObjectAt(script, map.sun);
    auto* sky = ObjectAt(script, map.sky);
    auto* sun = IsClass(light, lightName, 0x470) ? ObjectAt(light, 0x250) : nullptr;
    if (sun && sun != ObjectAt(light, 0x468)) sun = nullptr;
    if (!IsClass(sky, skyName, 0x4c9)) sky = nullptr;
    if (mask == 3) {
        if (map.sunRestored) SetVisible(sun, false);
        if (sky && map.skyRestored) sky[0x4c8] = 0;
        map.sunRestored = map.skyRestored = false;
    } else {
        if (sun && !(sun[0x110]&0x40)) {
            SetVisible(sun, true);
            map.sunRestored = true;
        }
        if (sky && !sky[0x4c8]) {
            sky[0x4c8] = 1;
            map.skyRestored = true;
        }
    }
    if (mask != map.lastMask)
        Log("CaveLighting: sun=%d sky=%d", sun ? ((sun[0x110]&0x40)!=0) : -1, sky ? int(sky[0x4c8]) : -1);
}
bool InCave(void* view) {
    // AdditionalMaterialSetSkyLightMultiplier. The Island uses 1.7 for
    // normal cave volumes, 1.75 for the volcanic cave. Snow uses 3.0.
    const float multiplier = field<float>(view, 0xb54);
    return (multiplier > 1.698f && multiplier < 1.702f) || (multiplier > 1.748f && multiplier < 1.752f);
}
void Update(void* composition, uint8_t** views) {
    if (!enabled || g_localPlayerCount != 2) return;
    auto* world = ObjectAt(composition, 0x20);
    if (!world || ObjectAt(world, 0x108)) return; // Local game only
    auto* script = ObjectAt(ObjectAt(world, 0xf8), 0xd8);
    auto* cls = ObjectAt(script, 0x10);
    if (!cls) return;
    if (map.cls != cls || map.script != script) {
        const auto key = field<uint64_t>(cls, 0x18);
        const bool ext = key && key == Name(L"Extinction_C");
        if (!key || (!ext && key != Name(L"TheIsland_C"))) return;
        Reset();
        map.cls = cls;
        map.script = script;
        map.extinction = ext;
        if (ext) {
            Log("CaveLighting: Extinction, per-camera reflections only");
        } else {
            map.sun = Property(cls, L"DirectionalLight_ExecuteUbergraph_TheIsland_RefProperty");
            map.sky = Property(cls, L"TrueSkySequenceActor_0_ExecuteUbergraph_TheIsland_RefProperty");
            Log("CaveLighting: TheIsland, sun=%x sky=%x", map.sun, map.sky);
        }
    }
    int ibl = 0, mask = 0;
    for (int i = 0; i < 2; ++i) {
        auto* v = views[i];
        // FSceneView::FinalPostProcessSettings + 0x328. The IBL-driven SSR
        // pass clears the shared SceneColor surface. Regular SSR uses a private
        // target. Clear only this bit for this frame, retaining all other flags.
        if (v[0xb50]&1) {
            ibl |= 1<<i;
            v[0xb50] &= 0xfe;
        }
        if (!map.extinction && InCave(v)) {
            mask |= 1<<i;
            field<float>(v, 0x9d0) += bias; // AutoExposureBias, per camera
        }
    }
    if (!map.extinction && daylight) ShareDaylight(script, mask);
    if (mask != map.lastMask || ibl != map.lastIBL) {
        Log("CaveLighting: cave P1=%d P2=%d; IBL-driven SSR replaced P1=%d P2=%d",
            mask&1, mask>>1, ibl&1, ibl>>1);
        map.lastMask = mask;
        map.lastIBL = ibl;
    }
}
}
