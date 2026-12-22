// ArkSplitscreen 358.26, local game only. UPrimalLocalProfile is already
// per controller. Keep its file per controller too, including the temporary
// file used by the game's own save / rename sequence. P1 retains its old path.
namespace TransferProfiles {
struct Site {
    uint32_t rva;
    uint32_t text;
    uint32_t frame;
    uint8_t expected[7];
};
constexpr Site sites[] = {
    {0x985e6f,0x3e77f40,0xba0,{0x48,0x8d,0x05,0xca,0x20,0x4f,0x03}},
    {0x9865e7,0x3e78008,0xba0,{0x48,0x8d,0x05,0x1a,0x1a,0x4f,0x03}},
    {0x9888fa,0x3e77f88,0x550,{0x48,0x8d,0x05,0x87,0xf6,0x4e,0x03}}
};
// Remember the exact profile while a player disconnects, even if the
// controller has already been detached. No cached UObject is dereferenced.
struct Selection { void* profile; void* owner; uint64_t objectName; };
Selection slots[4]{};
const wchar_t* const stems[] = {L"PlayerLocalData",L"P2_LocalArkData",L"P3_LocalArkData",L"P4_LocalArkData"};
const wchar_t* const paths[] = {L"PlayerLocalData.arkprofile",L"P2_LocalArkData.arkprofile",L"P3_LocalArkData.arkprofile",L"P4_LocalArkData.arkprofile"};
int Slot(void* profile,bool load) {
    using CaveLighting::field;
    using Cast = void*(*)(void*);
    auto owner=field<void*>(profile,0x20);
    auto name=field<uint64_t>(profile,0x18);
    if(!load) for(int i=1;i<4;i++){
        if(slots[i].profile==profile && slots[i].owner==owner && slots[i].objectName==name)return i;
    }
    if(!owner)return 0;
    auto pc=reinterpret_cast<Cast>(g_base+0x1ab2b0)(owner);
    if(!pc)return 0;
    auto player=field<void*>(pc,0x4c0);
    if(!player)return 0;
    auto local=reinterpret_cast<Cast>(g_base+0x164e30)(player);
    if(!local)return 0;
    auto id=field<int32_t>(local,kLocalPlayerControllerIdOffset);
    if(id<0 || id>=4)return 0;
    auto world=reinterpret_cast<Cast>(g_base+0x28612b0)(pc);
    if(!world || field<void*>(world,0x108))return 0;
    if(load)for(auto& old:slots)if(old.profile==profile)old={};
    slots[id]={profile,owner,name};
    return id;
}
const wchar_t* Choose(void* profile, int site){
    const int id=Slot(profile,site==2);
    if(site==2 || (id && site==1))Log("TransferProfiles: %s P%d",site==2?"load":"save",id+1);
    return (site==0?stems:paths)[id];
}
void Install(){
    if(!GetPrivateProfileIntW(L"Settings",L"SeparateTransferProfiles",0,g_iniPath))return;
    // Both functions have a fixed-size stack frame. Each string load is
    // immediately after a function call, with all volatile registers dead.
    constexpr uint8_t saveHead[]={0x88,0x54,0x24,0x10,0x48,0x89,0x4c,0x24,8,0x56,0x57,0x48,0x81,0xec,0x88,0xb,0,0};
    constexpr uint8_t loadHead[]={0x88,0x54,0x24,0x10,0x48,0x89,0x4c,0x24,8,0x56,0x57,0x48,0x81,0xec,0x38,5,0,0};
    if(memcmp(reinterpret_cast<void*>(g_base+0x983ed0),saveHead,sizeof(saveHead)) ||
       memcmp(reinterpret_cast<void*>(g_base+0x987610),loadHead,sizeof(loadHead))){
        Log("TransferProfiles: disabled, unsupported profile functions");return;
    }
    for(size_t i=0;i<3;++i){
        const auto& s=sites[i];
        if(memcmp(reinterpret_cast<void*>(g_base+s.rva),s.expected,7) ||
           wcscmp(reinterpret_cast<const wchar_t*>(g_base+s.text),i?paths[0]:stems[0])){
            Log("TransferProfiles: disabled, unsupported filename reference");return;
        }
    }
    auto code=AllocNearImage(96);
    if(!code){Log("TransferProfiles: allocation failed");return;}
    uint8_t patch[3][7]{};
    for(uint32_t i=0;i<3;++i){
        // Pass 'this' from the caller's stack (+8 for the return address)
        // and the call site's index, then tail-call the filename selector.
        auto entry=code+i*32;
        uint8_t stub[]={0x48,0x8b,0x8c,0x24,0,0,0,0, 0xba,0,0,0,0,
                        0x48,0xb8,0,0,0,0,0,0,0,0, 0xff,0xe0};
        const auto off=sites[i].frame+8;
        const auto chooser=&Choose;
        memcpy(stub+4,&off,4);memcpy(stub+9,&i,4);memcpy(stub+15,&chooser,8);
        memcpy(entry,stub,sizeof(stub));
        auto rel=intptr_t(entry)-intptr_t(g_base+sites[i].rva+5);
        if(rel<INT32_MIN || rel>INT32_MAX){VirtualFree(code,0,MEM_RELEASE);Log("TransferProfiles: out of range");return;}
        patch[i][0]=0xe8;memcpy(patch[i]+1,&rel,4);patch[i][5]=patch[i][6]=0x90;
    }
    DWORD old=0;
    if(!VirtualProtect(code,96,PAGE_EXECUTE_READ,&old)){VirtualFree(code,0,MEM_RELEASE);return;}
    FlushInstructionCache(GetCurrentProcess(),code,96);
    for(int i=0;i<3;++i){
        if(!WriteCode(reinterpret_cast<void*>(g_base+sites[i].rva),patch[i],7)){
            for(int j=0;j<i;++j)WriteCode(reinterpret_cast<void*>(g_base+sites[j].rva),sites[j].expected,7);
            Log("TransferProfiles: install failed");return;
        }
    }
    Log("TransferProfiles: separate local storage enabled");
}
}
