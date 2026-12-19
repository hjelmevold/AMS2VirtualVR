#pragma once
extern "C" {
__declspec(dllimport) void *OpenFileMappingA(unsigned long,int,const char*);
__declspec(dllimport) void *MapViewOfFile(void*,unsigned long,unsigned long,unsigned long,size_t);
__declspec(dllimport) int UnmapViewOfFile(const void*);
__declspec(dllimport) int CloseHandle(void*);
__declspec(dllimport) unsigned long GetTickCount();
}

struct LookPose {
    const volatile unsigned long long *sample=nullptr;
    double cosine=1,sine=0;
    void open(const char *name,float c,float s) {
        if(!name[0] || !(c>=0 && s>0 && c*c+s*s>0.9999 && c*c+s*s<1.0001))return;
        constexpr unsigned long read=4;
        auto file=OpenFileMappingA(read,0,name);
        if(!file)return;
        sample=(const volatile unsigned long long *)MapViewOfFile(file,read,0,0,8);
        CloseHandle(file);
        cosine=c;sine=s;
    }
    void close(){
        if(sample)UnmapViewOfFile((const void*)sample);
        sample=nullptr;
    }
    void apply(double &w,double &y) const {
        if(!sample)return;
        const auto state=*sample;
        if(GetTickCount()-(unsigned long)(state>>8)>150)return;
        // In OpenVR forward is -Z, so positive yaw looks left.
        int direction=(signed char)state;
        if(direction==1 || direction==-1){w=cosine;y=direction*sine;}
    }
};
