#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <cassert>
#include <cstdint>
#include <initializer_list>
#include <cstdio>
#include <cstring>

namespace {
void Log(const char*,...) {}
bool g_halfIndexSitesOk=true;
bool g_verticalHudViews=false;
bool available=true;
void UpdateVerticalHud() {g_verticalHudViews=available;}
int32_t g_screensSwapped=0;
int32_t flags[3]{};
int32_t *g_overlaySwapFlag = flags;
int32_t *g_indexCompareFlags[]={flags+1,flags+2};
bool half=false;
void ApplyHalfIndexSites(bool v) { half=v; }
int layoutCalls=0;
void Layout(void*) {++layoutCalls;}
uintptr_t g_base=reinterpret_cast<uintptr_t>(Layout);
constexpr uintptr_t kRvaLayoutPlayers=0;
#include "build/geometry.inc"
}
int main() {
    alignas(16) uint8_t viewport[0x200]{};
    ViewRect solo[]={{1,1,0,0}};
    TwoViews origH={{{1,.5f,0,0},{1,.5f,0,.5f}}};
    TwoViews origV={{{.5f,1,0,0},{.5f,1,.5f,0}}};
    auto h=origH,v=origV;
    ViewArray<ViewRect> types[]={{solo,1,1},{h.player,2,2},{v.player,2,2}};
    auto& table=*reinterpret_cast<ViewArray<ViewArray<ViewRect>>*>(viewport+0x70);
    table={types,3,3};
    for (int k=0;k<100;++k) {
        EnterSideBySide(viewport);
        assert(layoutCalls==k+1 && g_screensSwapped && half && flags[0] && flags[1] && flags[2]);
        for (auto r:{&h,&v}) {
            assert(r->player[0].x==.5f && r->player[1].x==0.f);
            for(const auto& rect:r->player) assert(rect.w==.5f && rect.h==1.f && rect.y==0.f);
        }
        assert(solo[0].w==1 && solo[0].h==1);
        if (k%2==0) SwapSplitscreenOrigins(viewport);
        if (g_screensSwapped) SwapSplitscreenOrigins(viewport);
        LeaveSideBySide(viewport);
        assert(!g_screensSwapped && !half && !flags[0] && !flags[1] && !flags[2]);
        assert(!memcmp(&origH,&h,sizeof(h)) && !memcmp(&origV,&v,sizeof(v)));
    }
    available=false;
    EnterSideBySide(viewport);
    assert(!g_savedViews.viewport && !g_screensSwapped && !memcmp(&origH,&h,sizeof(h)));
    table.count=2;
    EnterSideBySide(viewport);
    assert(!g_savedViews.viewport && !g_screensSwapped);
    puts("PASS 100 joins, P1 right P2 left, swap, leave and restore, invalid layout rejected.");
}
