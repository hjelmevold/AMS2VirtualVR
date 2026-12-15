#include <string.h>
#include "sdk/openvr.h"
extern "C" __declspec(dllimport) void *LoadLibraryW(const wchar_t*);
extern "C" __declspec(dllimport) void *GetProcAddress(void*,const char*);
extern "C" int printf(const char*,...);
extern "C" int _fltused=0;
using namespace vr; extern "C" __declspec(dllimport) void Sleep(unsigned long);
int wmain(int argc,wchar_t** argv) {
    if(argc!=2) return 1;
    auto dll=LoadLibraryW(argv[1]);
    if(!dll) return 2;
    auto init=(decltype(&VR_InitInternal2))GetProcAddress(dll,"VR_InitInternal2");
    auto get=(decltype(&VR_GetGenericInterface))GetProcAddress(dll,"VR_GetGenericInterface");
    auto stop=(decltype(&VR_ShutdownInternal))GetProcAddress(dll,"VR_ShutdownInternal");
    if(!init||!get||!stop) return 3;
    EVRInitError error=VRInitError_None;
    init(&error,VRApplication_Background,nullptr);
    if(error) {printf("OpenVR init failed: %d\n",error); return 4;}
    auto system=(IVRSystem*)get(IVRSystem_Version,&error);
    if(!system){printf("System interface error: %d\n",error);stop();return 5;}
    uint32_t w,h;
    system->GetRecommendedRenderTargetSize(&w,&h);
    printf("Render recommendation %u x %u\n",w,h);
    for(int i=0;i<2;++i){
        auto eye=(EVREye)i;
        float l,r,t,b;
        system->GetProjectionRaw(eye,&l,&r,&t,&b);
        auto m=system->GetEyeToHeadTransform(eye);
        printf("Eye %d: L R T B = %.6f %.6f %.6f %.6f; translation = %.6f %.6f %.6f\n",i,l,r,t,b,m.m[0][3],m.m[1][3],m.m[2][3]);
    }
    TrackedDevicePose_t pose{};
    int good=0;
    for(int n=0;n<220;n++) {
        Sleep(25);
        system->GetDeviceToAbsoluteTrackingPose(TrackingUniverseSeated,0,&pose,1);
        if(n>=20 && pose.bPoseIsValid && pose.bDeviceIsConnected && pose.eTrackingResult==TrackingResult_Running_OK) ++good;
    }
    printf("Valid tracking samples: %d/200, final position %.3f %.3f %.3f\n",good,pose.mDeviceToAbsoluteTracking.m[0][3],pose.mDeviceToAbsoluteTracking.m[1][3],pose.mDeviceToAbsoluteTracking.m[2][3]);
    printf("Tracking result %d, rotation diagonal %.4f %.4f %.4f\n",pose.eTrackingResult,pose.mDeviceToAbsoluteTracking.m[0][0],pose.mDeviceToAbsoluteTracking.m[1][1],pose.mDeviceToAbsoluteTracking.m[2][2]);
    printf("Pose valid %d, connected %d\n",pose.bPoseIsValid,pose.bDeviceIsConnected);
    auto comp=(IVRCompositor*)get(IVRCompositor_Version,&error);
    if(comp){
        Compositor_CumulativeStats a{},b{};
        comp->GetCumulativeStats(&a,sizeof(a));
        Sleep(1000);
        comp->GetCumulativeStats(&b,sizeof(b));
        printf("Scene PID %u, last renderer PID %u, stats PID %u, submits %u -> %u, presents %u -> %u\n",
            comp->GetCurrentSceneFocusProcess(),comp->GetLastFrameRenderer(),b.m_nPid,
            a.m_nNumFrameSubmits,b.m_nNumFrameSubmits,a.m_nNumFramePresents,b.m_nNumFramePresents);
    }
    stop();
    return good==200?0:6;
}

