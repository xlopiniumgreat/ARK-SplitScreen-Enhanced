// ARK 358.26. The inventory hub takes keyboard focus. FSceneViewport then
// releases every slot that still points to the game viewport. Slate drops
// analog input without a joystick captor and UPrimalUI only restores a slot
// with its own UI. Keep the existing gameplay capture for the other player.
// The original owner, menus, pause, application deactivation and unpaired
// devices continue through the engine's normal release path.
namespace InventoryInput {
constexpr uintptr_t kRelease = 0x022D8C40;
constexpr uintptr_t kHubClass = 0x00C0A910;
constexpr uintptr_t kPauseClass = 0x00FCBDC0;
using SceneFn = void* (*)(void*, void*, void*);
using ClassFn = void* (*)();

bool KeepGameplay(uint8_t* viewport, int32_t id, void* hub, void* pause, SceneFn scene) {
    if (!viewport || !hub || !pause || id < 0 || id >= 2) {
        return false;
    }
    // UGameViewportClient::GameInstance and UGameInstance::LocalPlayers.
    auto instance = *reinterpret_cast<uint8_t**>(viewport + 0x98);
    if (!instance || *reinterpret_cast<int32_t*>(instance + 0x40) != 2) {
        return false;
    }
    auto players = *reinterpret_cast<uint8_t***>(instance + 0x38);
    if (!players || !players[0] || !players[1]) {
        return false;
    }
    uint8_t* controllers[2] = {};
    for (int i = 0; i < 2; ++i) {
        int32_t slot = *reinterpret_cast<int32_t*>(players[i] + kLocalPlayerControllerIdOffset);
        if (slot < 0 || slot >= 2 || controllers[slot]) {
            return false;
        }
        controllers[slot] = *reinterpret_cast<uint8_t**>(players[i] + 0x30);
        if (!controllers[slot]) {
            return false;
        }
    }
    // APlayerController::bLockedInputUI. Guard both ownership directions,
    // including the frame before ValidateInput has set the owner's lock.
    return !controllers[id][0x6A4] && scene(viewport, hub, controllers[1 - id]) &&
           !scene(viewport, hub, controllers[id]) && !scene(viewport, pause, nullptr);
}

void ReleaseAfterFocusLoss(uint8_t* slate, int32_t id) {
    if (g_localPlayerCount == 2 && static_cast<unsigned>(id) < 2 && slate &&
        slate[0x80] && slate[0x81]) {  // bAppIsActive and bSlateWindowActive
        auto engine = *reinterpret_cast<uint8_t**>(g_base + kRvaGEngine);
        auto viewport = engine ? *reinterpret_cast<uint8_t**>(engine + 0x5A8) : nullptr;
        if (KeepGameplay(viewport, id, reinterpret_cast<ClassFn>(g_base + kHubClass)(),
                         reinterpret_cast<ClassFn>(g_base + kPauseClass)(),
                         reinterpret_cast<SceneFn>(g_base + kRvaGetUISceneFromClass))) {
            Log("inventory input: UI on controller %d, retained gameplay capture on controller %d", 1 - id, id);
            return;
        }
    }
    using ReleaseFn = void (*)(void*, int32_t);
    reinterpret_cast<ReleaseFn>(g_base + kRelease)(slate, id);
}

void Install() {
    if (GetPrivateProfileIntW(L"Settings", L"IndependentInventoryInput", 1, g_iniPath) != 1) {
        Log("inventory input: disabled in settings");
        return;
    }
    auto matches = [](uintptr_t rva, std::initializer_list<uint8_t> bytes) {
        return memcmp(reinterpret_cast<const void*>(g_base + rva), bytes.begin(), bytes.size()) == 0;
    };
    // Exact ReleaseJoystickCapture call, loop around it, and layout helpers.
    if (!matches(0x02F1499A, {0xE8,0xF1,0x15,0x20,0xFD,0x8B,0xD7,0x48,0x8B,0xC8,
                              0xE8,0x97,0x42,0x3C,0xFF,0xFF,0xC7,0x83,0xFF,0x08,0x7C,0xA7}) ||
        !matches(kRelease, {0x48,0x89,0x5C,0x24,0x08,0x57,0x48,0x81,0xEC,0x80,0x00,0x00,0x00}) ||
        !matches(0x00FBC782, {0x48,0x8B,0x05,0x2F,0xB9,0x9E,0x03,0x48,0x8B,0x80,0xA8,0x05,0x00,0x00}) ||
        !matches(kHubClass, {0x48,0x8D,0x0D,0x09,0x37,0x96,0x03,0xE9,0x64,0xB9,0xB2,0x00}) ||
        !matches(kPauseClass, {0x48,0x8D,0x0D,0x59,0x22,0x5A,0x03,0xE9,0x04,0xAC,0x76,0x00}) ||
        !matches(kRvaGetUISceneFromClass, {0x4C,0x89,0x44,0x24,0x18,0x48,0x89,0x54,0x24,0x10,
                                           0x48,0x89,0x4C,0x24,0x08,0x48,0x83,0xEC,0x78}) ||
        !matches(0x00FBF317, {0x48,0x8B,0x40,0x30,0x0F,0xB6,0x80,0xA4,0x06,0x00,0x00})) {
        Log("inventory input: unexpected game build, skipped");
        return;
    }
    auto call = reinterpret_cast<uint8_t*>(g_base + 0x02F149A4);
    auto stub = AllocNearImage(kAbsJmpSize);
    if (!stub) {
        Log("inventory input: could not allocate forwarding stub, skipped");
        return;
    }
    const intptr_t distance = reinterpret_cast<intptr_t>(stub) - reinterpret_cast<intptr_t>(call + 5);
    if (distance < INT32_MIN || distance > INT32_MAX) {
        VirtualFree(stub, 0, MEM_RELEASE);
        Log("inventory input: target out of range, skipped");
        return;
    }
    WriteAbsJmp(stub, reinterpret_cast<const void*>(&ReleaseAfterFocusLoss));
    DWORD oldProtect;
    const int32_t rel = static_cast<int32_t>(distance);
    if (!VirtualProtect(stub, kAbsJmpSize, PAGE_EXECUTE_READ, &oldProtect) ||
        !FlushInstructionCache(GetCurrentProcess(), stub, kAbsJmpSize) ||
        !WriteCode(call + 1, &rel, sizeof(rel))) {
        VirtualFree(stub, 0, MEM_RELEASE);
        Log("inventory input: could not install, skipped");
        return;
    }
    Log("inventory input: independent gameplay capture enabled");
}
}  // namespace InventoryInput
