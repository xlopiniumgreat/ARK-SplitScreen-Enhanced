"""Read-only ARK client identification. Python 3.8+, standard library only."""
import hashlib
import struct
import sys
import uuid
from pathlib import Path


KNOWN_SHA256 = "9BC401417A776C5244A1B0B3255DC3AF4A9D73E3F5C1BA96228FBE3FB1A43477"
USAGE = "Usage: python check_client.py FILE\nExit: 0 known client, 1 unknown PE, 2 error"


def inspect_pe(data):
    def unpack(fmt, offset):
        return struct.unpack_from("<" + fmt, data, offset)

    pe, = unpack("I", 60)
    if data[:2] != b"MZ" or pe < 64 or data[pe:pe + 4] != b"PE\0\0":
        raise ValueError
    machine, count, timestamp, opt_size = unpack("HHI8xH", pe + 4)
    opt = pe + 24
    magic, = unpack("H", opt)
    directory_start = {0x10B: 96, 0x20B: 112}.get(magic)
    if not directory_start or opt_size < directory_start or not 1 <= count <= 96:
        raise ValueError
    image_size, headers = unpack("II", opt + 56)
    table = opt + opt_size
    if not table + 40 * count <= headers <= min(len(data), image_size):
        raise ValueError
    directory_count, = unpack("I", opt + directory_start - 4)
    if directory_start + directory_count * 8 > opt_size:
        raise ValueError

    # Map only bytes backed by the file, never virtual zero-filled tails.
    ranges = [(0, headers, 0)]
    for i in range(count):
        rva, size, offset = unpack("III", table + 40 * i + 12)
        if size and (offset + size > len(data) or rva >= image_size):
            raise ValueError
        ranges.append((rva, size, offset))

    def locate(rva, size):
        for start, length, offset in ranges:
            if start <= rva and rva + size <= start + length:
                return offset + rva - start
        raise ValueError

    def entries(index, stride):
        if index >= directory_count:
            return
        rva, size = unpack("II", opt + directory_start + 8 * index)
        if not rva or not size:
            return
        if size < stride or size // stride > 65536:
            raise ValueError
        offset = locate(rva, size)
        yield from range(offset, offset + size - stride + 1, stride)

    # IMAGE_DIRECTORY_ENTRY_IMPORT only. A delay import is not a match.
    xinput = False
    for pos in entries(1, 20):
        if data[pos:pos + 20] == bytes(20):
            break
        name_rva, = unpack("I", pos + 12)
        start = locate(name_rva, 1)
        end = data.index(b"\0", start, start + 4096)
        if data[start:end].lower() == b"xinput1_3.dll":
            xinput = True
            break

    # CodeView contains a private PDB path after the GUID and age. Omit it.
    rsds = "absent"
    for pos in entries(6, 28):
        kind, size, rva, offset = unpack("IIII", pos + 12)
        if kind != 2 or size < 24:
            continue
        offset = offset or locate(rva, size)
        if offset + size > len(data):
            raise ValueError
        tag, guid, age = unpack("4s16sI", offset)
        if tag == b"RSDS":
            rsds = f"GUID {uuid.UUID(bytes_le=guid)} Age {age}"
            break

    x64 = machine == 0x8664 and magic == 0x20B
    print(f"PE Machine: 0x{machine:04X} (x64: {'yes' if x64 else 'no'})")
    print(f"TimeDateStamp: 0x{timestamp:08X}")
    print(f"SizeOfImage: 0x{image_size:08X}")
    print(f"XINPUT1_3.dll normal import: {'yes' if xinput else 'no'}")
    print(f"RSDS: {rsds}")


def main(args):
    if args in (["-h"], ["--help"]):
        print(USAGE)
        return 2
    if len(args) != 1:
        print(USAGE, file=sys.stderr)
        return 2
    try:
        data = Path(args[0]).read_bytes()
        digest = hashlib.sha256(data).hexdigest().upper()
        print(f"Bytes: {len(data)}")
        print(f"SHA256: {digest}")
        inspect_pe(data)
    except (OSError, MemoryError, ValueError, struct.error):
        print("Error: unreadable file or invalid PE image.", file=sys.stderr)
        return 2
    if digest == KNOWN_SHA256:
        print("Known client: ARK Steam Win64 358.26 PreAquatica.")
        return 0
    print("Unknown PE. Compatibility is unverified. Do not install this build.")
    return 1


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
