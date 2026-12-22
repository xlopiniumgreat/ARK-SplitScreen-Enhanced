// Use the very same constants and preflight as the DLL. Test data is non-executable.
#include "src/dllmain.cpp"
#include <cassert>
#pragma comment(lib, "user32.lib")

int main() {
    using namespace ClientGuard;
    constexpr DWORD size = TransferIntro::kImageSize;
    auto* bytes = static_cast<uint8_t*>(VirtualAlloc(nullptr, size, MEM_RESERVE, PAGE_READWRITE));
    assert(bytes);
    auto base = reinterpret_cast<uintptr_t>(bytes);
    assert(!Supported(0) && !Supported(UINTPTR_MAX) && !Supported(base));
    auto commit = [bytes](size_t off) {
        assert(VirtualAlloc(bytes + off, 64, MEM_COMMIT, PAGE_READWRITE));
    };
    commit(0);
    assert(!Readable(base, size, 1) && !Readable(base, size - 1, 2));
    assert(!Readable(base, 0, SIZE_MAX) && !Readable(base, 0, 0));
    auto* dos = reinterpret_cast<IMAGE_DOS_HEADER*>(bytes);
    dos->e_magic = IMAGE_DOS_SIGNATURE;
    dos->e_lfanew = -1;
    assert(!Supported(base));
    dos->e_lfanew = 0xff0;
    assert(!Supported(base));  // NT header crosses into an uncommitted page
    dos->e_lfanew = 0x100;
    auto* nt = reinterpret_cast<IMAGE_NT_HEADERS64*>(bytes + dos->e_lfanew);
    nt->Signature = IMAGE_NT_SIGNATURE;
    nt->FileHeader.Machine = IMAGE_FILE_MACHINE_AMD64;
    nt->FileHeader.SizeOfOptionalHeader = sizeof(IMAGE_OPTIONAL_HEADER64);
    nt->FileHeader.TimeDateStamp = TransferIntro::kTimestamp;
    nt->OptionalHeader.Magic = IMAGE_NT_OPTIONAL_HDR64_MAGIC;
    nt->OptionalHeader.SizeOfImage = size;
    assert(!Supported(base));  // PE metadata alone cannot enable the mod
    const uintptr_t compare = base + kRvaUInt64IdCompare;
    commit(kRvaUInt64IdVtable);
    memcpy(bytes + kRvaUInt64IdVtable, &compare, sizeof(compare));
    commit(kRvaGetPreferredUniqueNetId);
    memcpy(bytes + kRvaGetPreferredUniqueNetId, kPrologueGetPreferredUniqueNetId, sizeof(kPrologueGetPreferredUniqueNetId));
    commit(kRvaNotifyPlayerAdded);
    memcpy(bytes + kRvaNotifyPlayerAdded, kPrologueNotifyPlayerAdded, sizeof(kPrologueNotifyPlayerAdded));
    commit(kRvaNotifyPlayerRemoved);
    memcpy(bytes + kRvaNotifyPlayerRemoved, kPrologueNotifyPlayerRemoved, sizeof(kPrologueNotifyPlayerRemoved));
    assert(Supported(base));
    auto reject = [base](auto& field) {
        field ^= 1;
        assert(!Supported(base));
        field ^= 1;
    };
    reject(dos->e_magic);
    reject(nt->Signature);
    reject(nt->FileHeader.Machine);
    reject(nt->FileHeader.TimeDateStamp);
    reject(nt->OptionalHeader.Magic);
    reject(nt->OptionalHeader.SizeOfImage);
    reject(bytes[kRvaUInt64IdVtable]);
    reject(bytes[kRvaGetPreferredUniqueNetId]);
    reject(bytes[kRvaNotifyPlayerAdded]);
    reject(bytes[kRvaNotifyPlayerRemoved]);
    assert(Supported(base));
    DWORD old;
    assert(VirtualProtect(bytes + kRvaUInt64IdVtable, 8, PAGE_NOACCESS, &old));
    assert(!Supported(base));
    assert(VirtualFree(bytes, 0, MEM_RELEASE));
    assert(DllMain(GetModuleHandleW(nullptr), DLL_PROCESS_ATTACH, nullptr));
    assert(!g_base && !g_swapGamepads && GamepadSlot(0) == 0 && GamepadSlot(1) == 1);
    puts("PASS client profile, invalid and inaccessible inputs, mismatched signatures and non-game pass-through.");
}
