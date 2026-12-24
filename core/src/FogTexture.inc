// Steam Win64 358.26. UFogOfWar::UpdateTexture checks UTexture2D and
// Resource, but its captured TRefCountPtr can still be empty while InitRHI
// is queued. A null snapshot cannot become valid later in the render task.
namespace FogTexture {
constexpr uintptr_t kSite = 0x0023b20c, kGet = 0x0023e1b0, kFlush = 0x025dd0b0;
constexpr uintptr_t kThreaded = 0x049a72b4, kGameThreadId = 0x0498ae5c;
constexpr uintptr_t kTestThread = 0x0023b231, kQueue = 0x0023b241, kRelease = 0x0023b3a5;
using Getter = void** (*)(void*, void**);
using Flush = void (*)();
enum Route : int { Empty = -1, OriginalThreadTest = 0, Queue = 1 };
volatile LONG recovered = 0, skipped = 0;
bool waiting = false;  // only accessed by the actual game thread

void* Resource(void* fog) {
    void* texture = CaveLighting::field<void*>(fog, 0x38);
    return texture ? CaveLighting::field<void*>(texture, 0x58) : nullptr;
}

Route Acquire(void* fog, void** out, Getter get, Flush flush,
              const volatile uint8_t* threaded, DWORD gameThread) {
    *out = nullptr;
    if (void* res = Resource(fog)) get(res, out);
    if (!*out && *threaded && GetCurrentThreadId() == gameThread && !waiting) {
        waiting = true;
        // Drain already queued initialization once. Re-read the owner because
        // the engine can service other work while waiting. The old ref is null.
        flush();
        waiting = false;
        if (void* fresh = Resource(fog)) get(fresh, out);
        if (*out && InterlockedIncrement(&recovered) <= 16)
            Log("FogTexture: empty map texture ready after render sync");
    }
    if (!*out) {
        if (InterlockedIncrement(&skipped) <= 8)
            Log("FogTexture: map texture still empty, omitted one invalid upload");
        return Empty;
    }
    return *threaded ? Queue : OriginalThreadTest;
}

int ReadMapTexture(void* fog, void** out) {
    return Acquire(fog, out, reinterpret_cast<Getter>(g_base + kGet),
                   reinterpret_cast<Flush>(g_base + kFlush),
                   reinterpret_cast<const volatile uint8_t*>(g_base + kThreaded),
                   *reinterpret_cast<const volatile DWORD*>(g_base + kGameThreadId));
}

constexpr uint8_t original[] = {
    0x48,0x8b,0x84,0x24,0xd0,0,0,0, 0x48,0x8b,0x40,0x38,
    0x48,0x8d,0x54,0x24,0x40, 0x48,0x8b,0x48,0x58, 0xe8,0x8a,0x2f,0,0,
    0x0f,0xb6,0x05,0x87,0xc0,0x76,0x04, 0x85,0xc0,0x75,0x10
};
struct Signature { uintptr_t rva; std::initializer_list<uint8_t> bytes; };
const Signature checks[] = {
    {0x23b1d0,{0x48,0x89,0x4c,0x24,8,0x57,0x48,0x81,0xec,0xc0,0,0,0}},
    {0x23b1fc,{0x48,0x8b,0x40,0x38,0x48,0x83,0x78,0x58,0,0x75,5,0xe9,0xa3,1,0,0}},
    {kTestThread,{0xe8,0x8a,0x8b,0xe8,1,0x0f,0xb6,0xc0,0x85,0xc0,0x0f,0x85,0xd5,0,0,0}},
    {kQueue,{0x48,0x8b,0x84,0x24,0xd0,0,0,0}},
    {kRelease,{0x48,0x8d,0x4c,0x24,0x40,0xe8,0x81,0xf2,0xf5,0xff,0x48,0x81,0xc4,0xc0,0,0,0,0x5f,0xc3}},
    {kGet,{0x40,0x53,0x48,0x83,0xec,0x20,0x48,0x8b,0xda,0x48,0x8d,0x91,0x70,1,0,0}},
    {kFlush,{0x40,0x53,0x57,0x48,0x83,0xec,0x48,0x80,0x3d,0xf6,0xa1,0x3c,2,0}},
    {kFlush+0x23,{0x3b,5,0x83,0xdd,0x3a,2}},
};
bool Supported(const uint8_t* image) {
    const auto* dos = reinterpret_cast<const IMAGE_DOS_HEADER*>(image);
    if (dos->e_magic != IMAGE_DOS_SIGNATURE || dos->e_lfanew < 64 || dos->e_lfanew > 0x1000) return false;
    const auto* nt = reinterpret_cast<const IMAGE_NT_HEADERS64*>(image + dos->e_lfanew);
    if (nt->Signature != IMAGE_NT_SIGNATURE || nt->FileHeader.Machine != IMAGE_FILE_MACHINE_AMD64 ||
        nt->FileHeader.TimeDateStamp != 0x685609db || nt->OptionalHeader.Magic != IMAGE_NT_OPTIONAL_HDR64_MAGIC ||
        nt->OptionalHeader.SizeOfImage != 0x04dab000 || memcmp(image + kSite, original, sizeof(original))) return false;
    for (const auto& c : checks)
        if (memcmp(image + c.rva, c.bytes.begin(), c.bytes.size())) return false;
    return true;
}
void Install(UINT setting = GetPrivateProfileIntW(L"Settings", L"FixFogTexture", 1, g_iniPath)) {
    if (setting != 1) { Log("FogTexture: disabled in settings"); return; }
    if (!Supported(reinterpret_cast<const uint8_t*>(g_base))) {
        Log("FogTexture: unsupported build or signature mismatch, disabled");
        return;
    }
    // Keep UE's stack frame, reference storage and both scheduling paths.
    // An empty ref takes the normal local destructor before any task exists.
    uint8_t code[] = {
        0x48,0x8b,0x8c,0x24,0xd0,0,0,0, // rcx = fog
        0x48,0x8d,0x54,0x24,0x40,       // rdx = &localRef
        0x48,0xb8,0,0,0,0,0,0,0,0,0xff,0xd0, // call ReadMapTexture
        0x85,0xc0,0x0f,0x88,0x78,1,0,0, // js release
        0x75,0x12,0x90,0x90               // jnz queue, else original thread test
    };
    static_assert(sizeof(code) == sizeof(original) && kSite + sizeof(code) == kTestThread);
    static_assert(kSite + 33 + 0x178 == kRelease && kSite + 35 + 0x12 == kQueue);
    const auto fn = &ReadMapTexture;
    memcpy(code + 15, &fn, sizeof(fn));
    if (!WriteCode(reinterpret_cast<void*>(g_base + kSite), code, sizeof(code))) {
        Log("FogTexture: installation failed");
        return;
    }
    Log("FogTexture: map texture readiness check enabled");
}
}
