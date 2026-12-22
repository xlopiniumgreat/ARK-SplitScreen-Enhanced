#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <cstdint>
#include <cstdio>
#include <cstdlib>
#include <cassert>
#include <cstring>

namespace {
int g_localPlayerCount = 2;
uintptr_t g_base = 0;
const wchar_t* g_iniPath = L"";
void Log(const char*,...) {}
#include "src/CaveLighting.inc"
}
int main() {
    using namespace CaveLighting;
    alignas(16) uint8_t composition[0x28]{}, world[0x110]{}, level[0xe0]{}, script[0x20]{}, cls[0x48]{};
    field<void*>(composition,0x20)=world;
    field<void*>(world,0xf8)=level;
    field<void*>(level,0xd8)=script;
    field<void*>(script,0x10)=cls;
    map.cls=cls; map.script=script;
    daylight=false;
    bias=2.0f;
    for(int ext=0;ext<2;ext++)
    for(int flag=0;flag<4;flag++)for(int scenario=0;scenario<4;scenario++)for(int control=0;control<4;control++){
        map.extinction=ext!=0;
        daylight=ext!=0;
        alignas(16) uint8_t views[2][0xd10]{}, expected[2][0xd10]{};
        uint8_t* v[]={views[0],views[1]};
        enabled=control!=1;
        g_localPlayerCount=control==2 ? 1:2;
        field<void*>(world,0x108)=control==3 ? level : nullptr;
        for(int i=0;i<2;++i){
            const bool cave=(scenario&(1<<i))!=0;
            views[i][0xb50]=static_cast<unsigned char>(0xa0|((flag>>i)&1));
            field<float>(views[i],0xb54)=cave ? (i?1.7f:1.75f) : (i?1.f:3.f);
            field<float>(views[i],0x9d0)=-0.25f;
            memcpy(expected[i],views[i],sizeof(views[i]));
            if(!control){
                expected[i][0xb50]=0xa0;
                if(cave && !ext) field<float>(expected[i],0x9d0)=1.75f;
            }
        }
        Update(composition,v);
        assert(!memcmp(expected,views,sizeof(views)));
        if(!control) {assert(map.lastMask==(ext?0:scenario)); assert(map.lastIBL==flag);}
    }
    Reset();
    assert(!map.script && !map.cls && !map.extinction);
    puts("PASS 128 Island and Extinction reflection and exposure cases, including solo, opt-out and network.");
}
