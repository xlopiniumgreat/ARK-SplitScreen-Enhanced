#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <Xinput.h>
#include <array>
#include <cstdio>
#include <cstring>

namespace {
std::array<XINPUT_STATE,4> pads{};
std::array<XINPUT_VIBRATION,4> feedback{};
DWORD last = 0;
DWORD nextKey = 0;
bool enabled = true;
DWORD WINAPI readPad(DWORD s, XINPUT_STATE* out) {
    *out = pads.at(s);
    return 1;
}
DWORD WINAPI vibrate(DWORD s, XINPUT_VIBRATION* value) {
    feedback.at(s) = *value;
    return 2;
}
DWORD WINAPI describe(DWORD s, DWORD, XINPUT_CAPABILITIES*) { last = s; return 3; }
DWORD WINAPI getKey(DWORD s, DWORD, XINPUT_KEYSTROKE* key) {
    last = s;
    if (nextKey == ERROR_EMPTY) return ERROR_EMPTY;
    key->UserIndex = static_cast<BYTE>(s == XUSER_INDEX_ANY ? nextKey : s);
    return ERROR_SUCCESS;
}
DWORD WINAPI audio(DWORD s, GUID*, GUID*) { last = s; return 4; }
DWORD WINAPI battery(DWORD s, BYTE, XINPUT_BATTERY_INFORMATION*) { last = s; return 5; }
void WINAPI enablePads(BOOL value) { enabled = !!value; }
FARPROC RealXInput(const char* name) {
    if (!std::strcmp(name,"XInputGetState")) return reinterpret_cast<FARPROC>(&readPad);
    if (!std::strcmp(name,"XInputSetState")) return reinterpret_cast<FARPROC>(&vibrate);
    if (!std::strcmp(name,"XInputGetCapabilities")) return reinterpret_cast<FARPROC>(&describe);
    if (!std::strcmp(name,"XInputGetKeystroke")) return reinterpret_cast<FARPROC>(&getKey);
    if (!std::strcmp(name,"XInputGetDSoundAudioDeviceGuids")) return reinterpret_cast<FARPROC>(&audio);
    if (!std::strcmp(name,"XInputGetBatteryInformation")) return reinterpret_cast<FARPROC>(&battery);
    if (!std::strcmp(name,"XInputEnable")) return reinterpret_cast<FARPROC>(&enablePads);
    return nullptr;
}
#include "build/forwarding.inc"

int main(int argc, char**) {
    XINPUT_STATE state{};
    XINPUT_VIBRATION motors{};
    XINPUT_KEYSTROKE key{};
    XINPUT_CAPABILITIES caps{};
    if (argc > 1) {
        if (Proxy_XInputSetState(0,&motors) != 2 || Proxy_XInputGetKeystroke(0,0,&key)) return 1;
    }
    if (Proxy_XInputGetState(0,&state) != 1 || Proxy_XInputGetCapabilities(0,0,&caps) != 3) return 2;
    for (bool swap : {false,true}) {
        g_swapGamepads = swap;
        const DWORD order[] = {swap ? 1u : 0u, swap ? 0u : 1u, 2u, 3u};
        for (DWORD i=0; i<4; ++i) {
            const DWORD physical = order[i];
            for (DWORD v=0; v<256; ++v) {
                XINPUT_STATE& real = pads.at(physical);
                real.dwPacketNumber = 1000*(physical+1)+v;
                real.Gamepad.wButtons = static_cast<WORD>(1u << i);
                real.Gamepad.bRightTrigger = static_cast<BYTE>(v);
                real.Gamepad.bLeftTrigger = static_cast<BYTE>(255-v);
                real.Gamepad.sThumbRX = static_cast<SHORT>(static_cast<int>(v)*255-32000);
                real.Gamepad.sThumbLY = static_cast<SHORT>(i+v);
                if (Proxy_XInputGetState(i,&state) != 1 || std::memcmp(&state,&real,sizeof(state))) return 3;
                motors.wLeftMotorSpeed = static_cast<WORD>(2048 * i + v);
                motors.wRightMotorSpeed = static_cast<WORD>(65535 - v - i);
                feedback.fill({});
                if (Proxy_XInputSetState(i,&motors) != 2 ||
                    std::memcmp(&feedback.at(physical),&motors,sizeof(motors))) return 4;
            }
            if (Proxy_XInputGetCapabilities(i,0,&caps) != 3 || last != physical) return 5;
            if (Proxy_XInputGetBatteryInformation(i,0,nullptr) != 5 || last != physical) return 6;
            if (Proxy_XInputGetDSoundAudioDeviceGuids(i,nullptr,nullptr) != 4 || last != physical) return 7;
            nextKey = physical;
            if (Proxy_XInputGetKeystroke(i,0,&key) || last != physical || key.UserIndex != i) return 8;
            if (Proxy_XInputGetKeystroke(XUSER_INDEX_ANY,0,&key) || last != XUSER_INDEX_ANY || key.UserIndex != i) return 9;
            nextKey = ERROR_EMPTY;
            key.UserIndex = 0;
            if (Proxy_XInputGetKeystroke(i,0,&key) != ERROR_EMPTY || key.UserIndex != 0) return 10;
        }
        Proxy_XInputEnable(FALSE);
        if (enabled) return 11;
        Proxy_XInputEnable(TRUE);
        if (!enabled) return 12;
        std::printf("PASS SwapGamepads=%d, %s first, 4 slots, RT/LT 0..255, buttons, sticks, motors, keys, audio, battery, caps, enable.\n",
                    swap, argc>1 ? "feedback" : "read");
    }
    return 0;
}
