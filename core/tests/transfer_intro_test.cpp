// Standalone test. No game files, live process, config files or saves.
#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <cassert>
#include <cstdint>
#include <cstdio>
#include <cstdlib>
#include <cstring>
#include <initializer_list>

namespace {
uintptr_t g_base = 0;
const wchar_t* g_iniPath = L"";
int g_localPlayerCount = 1;
int logs = 0, writes = 0, queries = 0;
void Log(const char*, ...) { ++logs; }
#include "src/CaveLighting.inc"
constexpr size_t kAbsJmpSize = 14;
uint8_t* AllocNearImage(size_t) { return reinterpret_cast<uint8_t*>(g_base + 0x10000); }
void WriteAbsJmp(uint8_t* out, const void* target) { memcpy(out + 6, &target, sizeof(target)); }
bool WriteCode(void* at, const void* bytes, size_t size) {
    assert(reinterpret_cast<uintptr_t>(at) == g_base + 0x0154718b && size == 5);
    ++writes;
    memcpy(at, bytes, size);
    return true;
}
#include "src/TransferIntro.inc"
alignas(16) uint8_t settings[0xce0]{}, world[0x110]{};
bool unlocked = false, haveWorld = true;
bool Seen(int32_t n) { assert(n == 42); ++queries; return unlocked; }
void* GetWorld(const void* s) { assert(s == settings); return haveWorld ? world : nullptr; }
}

int main() {
    using namespace TransferIntro;
    using CaveLighting::field;
    wchar_t path[] = L"Intro";
    field<void*>(settings,0xcc8) = path;
    field<int32_t>(settings,0xcd0) = field<int32_t>(settings,0xcd4) = 6;
    field<int32_t>(settings,0xcd8) = 42;
    for (int i = 0; i < 32; ++i) {
        unlocked = (i & 1) != 0;
        haveWorld = (i & 2) != 0;
        field<void*>(world,0x108) = i & 4 ? settings : nullptr;
        field<int32_t>(settings,0xcd0) = i & 8 ? 6 : 1;
        auto* arg = i & 16 ? settings : nullptr;
        bool skip = haveWorld && !(i & 4) && (i & 8) && arg;
        logs = queries = 0;
        assert(Choose(42, arg, Seen, GetWorld) == (unlocked || skip));
        assert(queries == 1 && logs == int(skip && !unlocked));
    }

    // Synthetic executable layout. Test validation and writing a single
    // local call only. Nothing here executes instructions from this buffer.
    auto* image = static_cast<uint8_t*>(VirtualAlloc(nullptr,kImageSize,MEM_COMMIT | MEM_RESERVE,PAGE_READWRITE));
    assert(image);
    g_base = reinterpret_cast<uintptr_t>(image);
    auto* dos = reinterpret_cast<IMAGE_DOS_HEADER*>(image);
    dos->e_magic = IMAGE_DOS_SIGNATURE;
    dos->e_lfanew = 0x100;
    auto* nt = reinterpret_cast<IMAGE_NT_HEADERS64*>(image + 0x100);
    nt->Signature = IMAGE_NT_SIGNATURE;
    nt->FileHeader.Machine = IMAGE_FILE_MACHINE_AMD64;
    nt->OptionalHeader.Magic = IMAGE_NT_OPTIONAL_HDR64_MAGIC;
    nt->OptionalHeader.SizeOfImage = kImageSize;
    for (const auto& s : signatures) memcpy(image + s.rva, s.bytes.begin(), s.bytes.size());
    Install(1);
    assert(!writes);
    nt->FileHeader.TimeDateStamp = kTimestamp;
    assert(Supported(image));
    for (const auto& s : signatures) {
        image[s.rva] ^= 1;
        Install(1);
        assert(!writes);
        image[s.rva] ^= 1;
    }
    Install(0);
    assert(!writes);
    Install(1);
    int32_t rel;
    memcpy(&rel, image + kCall + 1, 4);
    assert(writes == 1 && image[kCall] == 0xe8 && image + kCall + 5 + rel == image + 0x10000);
    Install(1);
    assert(writes == 1);
    VirtualFree(image,0,MEM_RELEASE);
    puts("PASS 32 transfer intro cases, version and signatures, opt-out, only one SPDownload call.");
}
