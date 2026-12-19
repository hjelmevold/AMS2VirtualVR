#include <stddef.h>
#include "LookPose.h"

// Exercise the driver's actual mapping and yaw code from the managed tests.
extern "C" __declspec(dllexport) double ReadYaw(const char *name,float c,float s) {
    LookPose pose;
    pose.open(name,c,s);
    double w=1,y=0;
    pose.apply(w,y);
    pose.close();
    return w>0 ? y/w : 0;
}
