"""Refresh the isolated test inputs directly from the translation unit used for the DLL."""
from pathlib import Path


def main():
    root = Path(__file__).resolve().parents[1]
    src = (root / "src" / "dllmain.cpp").read_text(encoding="utf-8")
    (root / "build").mkdir(exist_ok=True)
    for name, first, after in (
        ("geometry", "void SwapSplitscreenOrigins(void* viewportClient) {", "bool SwapScreens(void* controller) {"),
        ("forwarding", "bool g_swapGamepads = false;", "BOOL WINAPI DllMain(HINSTANCE instance, DWORD reason, LPVOID) {"),
    ):
        if src.count(first) != 1 or src.count(after) != 1:
            raise SystemExit(f"Update extraction markers for {name} before running tests.")
        start = src.index(first)
        stop = src.index(after, start)
        (root / "build" / (name + ".inc")).write_text(src[start:stop], encoding="utf-8")


if __name__ == "__main__":
    main()
