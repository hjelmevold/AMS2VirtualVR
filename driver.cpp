#include <string.h>
#include "LookPose.h"
#include "tools/driver-lite.h"
using namespace vr;
static constexpr char section[]="driver_ams2virtualvr";
static constexpr char serial[]="AMS2VirtualVR-Desktop";
// The companion window is drawn by AMS2 itself. The compositor only
// needs a virtual scanout clock, not a second desktop stereo window.
extern "C" {
__declspec(dllimport) int QueryPerformanceCounter(long long*);
__declspec(dllimport) int QueryPerformanceFrequency(long long*);
__declspec(dllimport) void Sleep(unsigned long);
}
struct Scanout final : IVRVirtualDisplay {
    long long epoch=0;
    double period=0;
    bool start(double hz) {
        long long freq;
        if(!QueryPerformanceFrequency(&freq)||!QueryPerformanceCounter(&epoch))return false;
        period=double(freq)/hz;
        return true;
    }
    double frames() const {
        long long now;
        QueryPerformanceCounter(&now);
        return (now-epoch)/period;
    }
    void Present(const PresentInfo_t*,uint32_t) override {}
    void WaitForPresent() override {
        const long long next=(long long)frames()+1;
        while(frames()<next) Sleep(1);
    }
    bool GetTimeSinceLastVsync(float *elapsed,uint64_t *count) override {
        double n=frames();
        *count=(long long)n;
        *elapsed=float((n-(long long)n)/frequency);
        return true;
    }
    float frequency=60;
};
struct Panel final : IVRDisplayComponent {
    float x=1,y=1;
    uint32_t size=1920;
    void GetWindowBounds(int32_t *a,int32_t *b,uint32_t *w,uint32_t *h) override {
        *a=*b=0; *w=640; *h=320;
    }
    bool IsDisplayOnDesktop() override {return false;}
    bool IsDisplayRealDisplay() override {return false;}
    void GetRecommendedRenderTargetSize(uint32_t *w,uint32_t *h) override {*w=*h=size;}
    void GetEyeOutputViewport(EVREye eye,uint32_t *a,uint32_t *b,uint32_t *w,uint32_t *h) override {
        *a=eye==Eye_Left?0:320; *b=0; *w=*h=320;
    }
    void GetProjectionRaw(EVREye,float *l,float *r,float *t,float *b) override {
        *l=-x; *r=x; *t=-y; *b=y;
    }
    DistortionCoordinates_t ComputeDistortion(EVREye,float u,float v) override {
        return {{u,v},{u,v},{u,v}};
    }
    bool ComputeInverseDistortion(HmdVector2_t *out,EVREye,uint32_t,float u,float v) override {
        *out={{u,v}}; return true;
    }
};
struct Headset final : ITrackedDeviceServerDriver {
    LookPose look;
    Panel panel;
    Scanout clock;
    uint32_t device=k_unTrackedDeviceIndexInvalid;
    bool aligned=false;
    EVRInitError Activate(uint32_t id) override {
        auto props=VRProperties();
        auto h=props->TrackedDeviceToPropertyContainer(id);
        props->SetStringProperty(h,Prop_ModelNumber_String,"AMS2VirtualVR Monitor");
        props->SetStringProperty(h,Prop_SerialNumber_String,serial);
        props->SetBoolProperty(h,Prop_HasDisplayComponent_Bool,true);
        props->SetBoolProperty(h,Prop_IsOnDesktop_Bool,false);
        props->SetBoolProperty(h,Prop_ContainsProximitySensor_Bool,false);
        props->SetFloatProperty(h,Prop_DisplayFrequency_Float,clock.frequency);
        props->SetFloatProperty(h,Prop_SecondsFromVsyncToPhotons_Float,1.f/clock.frequency);
        props->SetFloatProperty(h,Prop_UserIpdMeters_Float,0.064f);
        props->SetBoolProperty(h,Prop_ReportsTimeSinceVSync_Bool,true);
        props->SetBoolProperty(h,Prop_HasVirtualDisplayComponent_Bool,true);
        props->SetStringProperty(h,Prop_ManufacturerName_String,"AMS2VirtualVR");
        props->SetInt32Property(h,Prop_ExpectedTrackingReferenceCount_Int32,0);
        props->SetFloatProperty(h,Prop_UserHeadToEyeDepthMeters_Float,0.f);
        props->SetUint64Property(h,Prop_CurrentUniverseId_Uint64,62173);
        aligned=false; device=id;
        VRDriverLog()->Log("AMS2VirtualVR fixed pose active");
        return VRInitError_None;
    }
    void Deactivate() override {device=k_unTrackedDeviceIndexInvalid;}
    void EnterStandby() override {}
    void *GetComponent(const char *name) override {
        if(!strcmp(name,IVRVirtualDisplay_Version))return &clock;
        return strcmp(name,IVRDisplayComponent_Version)==0?&panel:nullptr;
    }
    void DebugRequest(const char*,char *buf,uint32_t size) override {if(size) buf[0]=0;}
    DriverPose_t GetPose() override {
        DriverPose_t p{};
        p.qWorldFromDriverRotation.w=p.qDriverFromHeadRotation.w=p.qRotation.w=1;
        look.apply(p.qRotation.w,p.qRotation.y);
        p.vecPosition[1]=1.5;
        p.result=TrackingResult_Running_OK; p.poseIsValid=p.deviceIsConnected=true;
        return p;
    }
    void update() {
        static int frames=0;
        if(++frames==1) VRDriverLog()->Log("First frame");
        if(device==k_unTrackedDeviceIndexInvalid) return;
        if(!aligned) {
            HmdMatrix34_t eye{};
            eye.m[0][0]=eye.m[1][1]=eye.m[2][2]=1;
            VRServerDriverHost()->SetDisplayEyeToHead(device,eye,eye);
            VRDriverLog()->Log("Eye transforms set");
            aligned=true;
        }
        VRServerDriverHost()->TrackedDevicePoseUpdated(device,GetPose(),sizeof(DriverPose_t));
        if(frames==150) {
            TrackedDevicePose_t raw{};
            VRServerDriverHost()->GetRawTrackedDevicePoses(0,&raw,1);
            VRDriverLog()->Log(raw.bPoseIsValid?"Valid raw pose":"Invalid raw pose");
        }
    }
};
struct Provider final : IServerTrackedDeviceProvider {
    Headset headset;
    EVRInitError Init(IVRDriverContext *context) override {
        VR_INIT_SERVER_DRIVER_CONTEXT(context);
        auto &p=headset.panel;
        float hz=VRSettings()->GetFloat(section,"frequency");
        headset.clock.frequency=(hz>=24 && hz<=360)?hz:60;
        if(!headset.clock.start(headset.clock.frequency)) return VRInitError_Driver_Failed;
        int pixels=VRSettings()->GetInt32(section,"pixels");
        if(pixels>=640 && pixels<=8192) p.size=pixels;
        p.x=VRSettings()->GetFloat(section,"tanHalfX");
        p.y=VRSettings()->GetFloat(section,"tanHalfY");
        if(!(p.x>0.04f && p.x<6 && p.y>0.04f && p.y<6)) return VRInitError_Driver_Failed;
        char name[96]{};
        VRSettings()->GetString(section,"lookMap",name,sizeof(name));
        headset.look.open(name,VRSettings()->GetFloat(section,"lookCos"),VRSettings()->GetFloat(section,"lookSin"));
        if(headset.look.sample)VRDriverLog()->Log("Instant look connected");
        if(VRServerDriverHost()->TrackedDeviceAdded(serial,TrackedDeviceClass_HMD,&headset))return VRInitError_None;
        headset.look.close();
        return VRInitError_Driver_Failed;
    }
    void Cleanup() override {headset.look.close();VR_CLEANUP_SERVER_DRIVER_CONTEXT();}
    const char **GetInterfaceVersions() override {return const_cast<const char **>(k_InterfaceVersions);}
    void RunFrame() override {headset.update();}
    bool ShouldBlockStandbyMode() override {return false;}
    void EnterStandby() override {}
    void LeaveStandby() override {}
};
extern "C" __declspec(dllexport) void *HmdDriverFactory(const char *name,int *error) {
    static Provider provider;
    if(!strcmp(name,IServerTrackedDeviceProvider_Version)) return &provider;
    if(error) *error=VRInitError_Init_InterfaceNotFound;
    return nullptr;
}
extern "C" int _fltused = 0;
