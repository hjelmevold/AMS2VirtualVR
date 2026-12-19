#define DIRECTINPUT_VERSION 0x0800
#define COBJMACROS
#include <windows.h>
#include <dinput.h>

// One caller thread owns the DirectInput interface and its devices.
static IDirectInput8W *input;
typedef void (__stdcall *Visitor)(const GUID *, const WCHAR *);

static BOOL CALLBACK visit(const DIDEVICEINSTANCEW *info, void *context) {
    ((Visitor)context)(&info->guidInstance,info->tszInstanceName);
    return DIENUM_CONTINUE;
}
__declspec(dllexport) BOOL Controllers(Visitor callback) {
    if(!input && FAILED(DirectInput8Create(GetModuleHandleW(NULL),DIRECTINPUT_VERSION,
        &IID_IDirectInput8W,(void **)&input,NULL))) return FALSE;
    return SUCCEEDED(IDirectInput8_EnumDevices(input,DI8DEVCLASS_GAMECTRL,visit,
        (void *)callback,DIEDFL_ATTACHEDONLY));
}
__declspec(dllexport) IDirectInputDevice8W *OpenController(HWND window,const GUID *id) {
    IDirectInputDevice8W *device=NULL;
    if(!input || FAILED(IDirectInput8_CreateDevice(input,id,&device,NULL))) return NULL;
    if(FAILED(IDirectInputDevice8_SetDataFormat(device,&c_dfDIJoystick2)) ||
       FAILED(IDirectInputDevice8_SetCooperativeLevel(device,window,DISCL_NONEXCLUSIVE|DISCL_BACKGROUND))) {
        IDirectInputDevice8_Release(device);
        return NULL;
    }
    return device;
}
__declspec(dllexport) BOOL ReadButtons(IDirectInputDevice8W *device,BYTE *buttons) {
    DIJOYSTATE2 state={0};
    for(int attempt=0;attempt<2;attempt++) {
        if(SUCCEEDED(IDirectInputDevice8_Poll(device)) &&
            SUCCEEDED(IDirectInputDevice8_GetDeviceState(device,sizeof(state),&state))) {
            CopyMemory(buttons,state.rgbButtons,sizeof(state.rgbButtons));
            return TRUE;
        }
        if(FAILED(IDirectInputDevice8_Acquire(device))) break;
    }
    return FALSE;
}
__declspec(dllexport) void CloseController(IDirectInputDevice8W *device) {
    IDirectInputDevice8_Unacquire(device);
    IDirectInputDevice8_Release(device);
}
__declspec(dllexport) void CloseInput(void) {
    if(input) IDirectInput8_Release(input);
    input=NULL;
}
