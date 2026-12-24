// Isolated tests. No game process, controller or save files required.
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
int writes = 0;
void Log(const char*, ...) {}
#include "src/CaveLighting.inc"
bool WriteCode(void* at, const void* bytes, size_t size) {
    assert(reinterpret_cast<uintptr_t>(at) == g_base + 0x23b20c && size == 37);
    ++writes;
    memcpy(at, bytes, size);
    return true;
}
#include "src/FogTexture.inc"
using namespace FogTexture;
alignas(16) uint8_t fog[0x40]{}, texture[0x60]{};
void* oldRef = nullptr;
void* newRef = nullptr;
uint8_t threaded = 1;
int flushes = 0, reads = 0;
bool nested = false, change = false;
void** Read(void* res, void** out) {
    assert(!*out);
    ++reads;
    *out = *static_cast<void**>(res);
    return out;
}
void Drain() {
    assert(waiting);
    ++flushes;
    if (nested) {
        void* inner = nullptr;
        assert(Acquire(fog, &inner, Read, Drain, &threaded, GetCurrentThreadId()) == Empty);
        assert(!inner);
    }
    if (change) CaveLighting::field<void*>(texture, 0x58) = &newRef;
}
}

int main() {
    using namespace FogTexture;
    const DWORD owner = GetCurrentThreadId();
    void* out = nullptr;
    CaveLighting::field<void*>(fog, 0x38) = texture;
    CaveLighting::field<void*>(texture, 0x58) = &oldRef;
    oldRef = fog;
    assert(Acquire(fog, &out, Read, Drain, &threaded, owner) == Queue);
    assert(out == fog && reads == 1 && flushes == 0);
    threaded = 0;
    assert(Acquire(fog, &out, Read, Drain, &threaded, owner) == OriginalThreadTest);
    oldRef = nullptr;
    assert(Acquire(fog, &out, Read, Drain, &threaded, owner) == Empty);
    threaded = 1;
    assert(Acquire(fog, &out, Read, Drain, &threaded, owner+1) == Empty);
    assert(flushes == 0 && !out && skipped == 2);
    assert(Acquire(fog, &out, Read, Drain, &threaded, owner) == Empty);
    assert(flushes == 1 && !out && !waiting && skipped == 3);
    nested = change = true;
    newRef = texture;
    for (int i=0; i<128; ++i) {
        CaveLighting::field<void*>(texture, 0x58) = &oldRef;
        assert(Acquire(fog, &out, Read, Drain, &threaded, owner) == Queue);
        assert(out == texture && !waiting && flushes == 2+i);
        assert(Acquire(fog, &out, Read, Drain, &threaded, owner) == Queue);
        assert(out == texture && !waiting && flushes == 2+i);
    }
    assert(recovered == 128 && skipped == 131);
    constexpr DWORD size = 0x04dab000;
    auto* image = static_cast<uint8_t*>(VirtualAlloc(nullptr,size,MEM_COMMIT | MEM_RESERVE,PAGE_READWRITE));
    assert(image);
    g_base = reinterpret_cast<uintptr_t>(image);
    auto* dos = reinterpret_cast<IMAGE_DOS_HEADER*>(image);
    dos->e_magic = IMAGE_DOS_SIGNATURE;
    dos->e_lfanew = 0x100;
    auto* nt = reinterpret_cast<IMAGE_NT_HEADERS64*>(image + 0x100);
    nt->Signature = IMAGE_NT_SIGNATURE;
    nt->FileHeader.Machine = IMAGE_FILE_MACHINE_AMD64;
    nt->OptionalHeader.Magic = IMAGE_NT_OPTIONAL_HDR64_MAGIC;
    nt->OptionalHeader.SizeOfImage = size;
    for (const auto& s : checks) memcpy(image + s.rva, s.bytes.begin(), s.bytes.size());
    memcpy(image+kSite,original,sizeof(original));
    Install(1);
    assert(!writes);
    nt->FileHeader.TimeDateStamp = 0x685609db;
    assert(Supported(image));
    for (const auto& s : checks) {
        image[s.rva] ^= 1;
        Install(1);
        assert(!writes);
        image[s.rva] ^= 1;
    }
    for (size_t i=0; i<sizeof(original); ++i) {
        image[kSite+i] ^= 1;
        Install(1);
        assert(!writes);
        image[kSite+i] ^= 1;
    }
    Install(0);
    assert(!writes);
    Install(1);
    Install(1);
    assert(writes == 1);
    decltype(&ReadMapTexture) fn;
    memcpy(&fn,image+kSite+15,sizeof(fn));
    assert(fn == &ReadMapTexture);
    int32_t rel;
    memcpy(&rel,image+kSite+29,4);
    assert(kSite+33+rel == kRelease && kSite+35+image[kSite+34] == kQueue);
    VirtualFree(image,0,MEM_RELEASE);
    puts("PASS FogTexture: ready, empty, sync, reentry, worker, 128 resource swaps, signatures and opt-out.");
}
