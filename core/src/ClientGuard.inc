// Steam Win64 358.26 only. The installer separately pins the complete EXE by SHA-256.
// Run this in the current process before using game addresses or applying INI overrides.
namespace ClientGuard {
bool Readable(uintptr_t base, size_t rva, size_t length) {
    constexpr size_t limit = TransferIntro::kImageSize;
    if (!base || base > UINTPTR_MAX - limit || rva >= limit || !length || length > limit - rva)
        return false;
    const uintptr_t address = base + rva;
    MEMORY_BASIC_INFORMATION region{};
    if (!VirtualQuery(reinterpret_cast<const void*>(address), &region, sizeof(region)) ||
        reinterpret_cast<uintptr_t>(region.AllocationBase) != base || region.State != MEM_COMMIT ||
        (region.Protect & PAGE_GUARD) ||
        !(region.Protect & (PAGE_READONLY | PAGE_READWRITE | PAGE_WRITECOPY |
                             PAGE_EXECUTE_READ | PAGE_EXECUTE_READWRITE | PAGE_EXECUTE_WRITECOPY)))
        return false;
    const size_t offset = address - reinterpret_cast<uintptr_t>(region.BaseAddress);
    return offset < region.RegionSize && length <= region.RegionSize - offset;
}

bool Supported(uintptr_t base) {
    if (!Readable(base, 0, sizeof(IMAGE_DOS_HEADER))) return false;
    const auto* dos = reinterpret_cast<const IMAGE_DOS_HEADER*>(base);
    if (dos->e_magic != IMAGE_DOS_SIGNATURE || dos->e_lfanew < 64 || dos->e_lfanew > 0x1000 ||
        !Readable(base, dos->e_lfanew, sizeof(IMAGE_NT_HEADERS64))) return false;
    const auto* nt = reinterpret_cast<const IMAGE_NT_HEADERS64*>(base + dos->e_lfanew);
    if (nt->Signature != IMAGE_NT_SIGNATURE || nt->FileHeader.Machine != IMAGE_FILE_MACHINE_AMD64 ||
        nt->FileHeader.TimeDateStamp != TransferIntro::kTimestamp ||
        nt->FileHeader.SizeOfOptionalHeader < sizeof(IMAGE_OPTIONAL_HEADER64) ||
        nt->OptionalHeader.Magic != IMAGE_NT_OPTIONAL_HDR64_MAGIC ||
        nt->OptionalHeader.SizeOfImage != TransferIntro::kImageSize) return false;
    const uintptr_t compare = base + kRvaUInt64IdCompare;
    auto matches = [base](size_t rva, const void* expected, size_t count) {
        return Readable(base, rva, count) &&
               !memcmp(reinterpret_cast<const void*>(base + rva), expected, count);
    };
    return matches(kRvaUInt64IdVtable, &compare, sizeof(compare)) &&
           matches(kRvaGetPreferredUniqueNetId, kPrologueGetPreferredUniqueNetId, sizeof(kPrologueGetPreferredUniqueNetId)) &&
           matches(kRvaNotifyPlayerAdded, kPrologueNotifyPlayerAdded, sizeof(kPrologueNotifyPlayerAdded)) &&
           matches(kRvaNotifyPlayerRemoved, kPrologueNotifyPlayerRemoved, sizeof(kPrologueNotifyPlayerRemoved));
}
}
