// Steam 358.26. Only UUI_Spawn::ClickedButton's SPDownload branch. Reuse
// the normal already-seen path to OnMoviePlaybackFinished_SPDownload.
// The game still owns the download, explorer note and character creation.
namespace TransferIntro {
constexpr uintptr_t kCall = 0x0154718b;
constexpr uintptr_t kSeen = 0x007f12f0;
constexpr uintptr_t kGetWorld = 0x028612b0;
constexpr DWORD kImageSize = 0x04dab000;
constexpr DWORD kTimestamp = 0x685609db;
using SeenFn = bool (*)(int32_t);
using GetWorldFn = void* (*)(const void*);

bool Choose(int32_t note, void* settings, SeenFn seen, GetWorldFn getWorld) {
    using CaveLighting::field;
    if (seen(note)) return true;
    if (!settings || field<int32_t>(settings, 0xcd8) != note) return false;
    // Same standalone test as UWorld::GetNetMode in this build. A listen
    // server also has a NetDriver. Avoid changing such a host's decision.
    void* world = getWorld(settings);
    if (!world || field<void*>(world, 0x108)) return false;
    // AWorldSettings::IntroMoviePath. No movie means no override needed.
    int32_t count = field<int32_t>(settings, 0xcd0);
    if (!field<void*>(settings, 0xcc8) || count <= 1 || count > field<int32_t>(settings, 0xcd4)) return false;
    Log("SkipTransferIntro: skipped local SPDownload intro (note %d)", note);
    return true;
}

bool CheckNote(int32_t note, void* settings) {
    return Choose(note, settings, reinterpret_cast<SeenFn>(g_base + kSeen),
                  reinterpret_cast<GetWorldFn>(g_base + kGetWorld));
}

struct Signature { uintptr_t rva; std::initializer_list<uint8_t> bytes; };
const Signature signatures[] = {
    {kSeen, {0x89,0x4c,0x24,0x08,0x48,0x83,0xec,0x38,0x33,0xc9}},
    {kGetWorld, {0x8b,0x41,0x08,0xc1,0xe8,0x04,0xa8,0x01,0x75,0x15,0x48,0x8b,0x41,0x20}},
    {0x01546eea, {0xe8,0x71,0x38,0x45,0xff}}, // GetArkTributePlayerData
    {0x01547040, {0xe8,0xfb,0x37,0x72,0x01,0x85,0xc0,0x75,0x46}}, // GetNetMode
    {0x0154708f, {0xc6,0x44,0x24,0x4d,0x00}}, // Movie started = false
    {kCall-14, {0x48,0x8b,0x84,0x24,0xd8,0x01,0,0,0x8b,0x88,0xd8,0x0c,0,0}}, // RAX=settings, ECX=note
    {kCall, {0xe8,0x60,0xa1,0x2a,0xff,0x0f,0xb6,0xc0,0x85,0xc0,0x0f,0x85,0x88,0x02,0,0}},
    {0x0154740d, {0xe8,0x4e,0x3f,0x11,0x00,0x88,0x44,0x24,0x4d}}, // PlayMovie
    {0x01547423, {0x0f,0xb6,0x44,0x24,0x4d,0x85,0xc0,0x75,0x38}},
    {0x0154745f, {0xe8,0xcc,0x32,0x01,0x00}}, // OnMoviePlaybackFinished_SPDownload
};

bool Supported(const uint8_t* image) {
    const auto* dos = reinterpret_cast<const IMAGE_DOS_HEADER*>(image);
    if (dos->e_magic != IMAGE_DOS_SIGNATURE || dos->e_lfanew < 64 || dos->e_lfanew > 0x1000) return false;
    const auto* nt = reinterpret_cast<const IMAGE_NT_HEADERS64*>(image + dos->e_lfanew);
    if (nt->Signature != IMAGE_NT_SIGNATURE || nt->FileHeader.Machine != IMAGE_FILE_MACHINE_AMD64 ||
        nt->FileHeader.TimeDateStamp != kTimestamp || nt->OptionalHeader.Magic != IMAGE_NT_OPTIONAL_HDR64_MAGIC ||
        nt->OptionalHeader.SizeOfImage != kImageSize) return false;
    for (const auto& s : signatures)
        if (memcmp(image + s.rva, s.bytes.begin(), s.bytes.size())) return false;
    return true;
}

void Install(UINT setting = GetPrivateProfileIntW(L"Settings", L"SkipTransferIntro", 1, g_iniPath)) {
    if (setting != 1) {
        Log("SkipTransferIntro: disabled in settings");
        return;
    }
    if (!Supported(reinterpret_cast<const uint8_t*>(g_base))) {
        Log("SkipTransferIntro: unsupported build or SPDownload signature, disabled");
        return;
    }
    // One existing call. Forward ECX unchanged and pass the live settings
    // pointer from RAX in RDX. Tail jump keeps the original stack and ABI.
    constexpr size_t length = 3 + kAbsJmpSize;
    uint8_t* stub = AllocNearImage(length);
    if (!stub) { Log("SkipTransferIntro: allocation failed"); return; }
    stub[0] = 0x48; stub[1] = 0x8b; stub[2] = 0xd0;
    WriteAbsJmp(stub + 3, reinterpret_cast<const void*>(&CheckNote));
    const intptr_t distance = reinterpret_cast<intptr_t>(stub) - static_cast<intptr_t>(g_base + kCall + 5);
    DWORD old = 0;
    if (distance < INT32_MIN || distance > INT32_MAX ||
        !VirtualProtect(stub, length, PAGE_EXECUTE_READ, &old) ||
        !FlushInstructionCache(GetCurrentProcess(), stub, length)) {
        VirtualFree(stub, 0, MEM_RELEASE);
        Log("SkipTransferIntro: forwarding failed");
        return;
    }
    uint8_t call[5] = {0xe8};
    const auto relative = static_cast<int32_t>(distance);
    memcpy(call + 1, &relative, sizeof(relative));
    if (!WriteCode(reinterpret_cast<void*>(g_base + kCall), call, sizeof(call))) {
        VirtualFree(stub, 0, MEM_RELEASE);
        Log("SkipTransferIntro: installation failed");
        return;
    }
    Log("SkipTransferIntro: enabled for local SPDownload only");
}
}
