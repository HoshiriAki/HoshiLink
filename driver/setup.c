// On-demand lab package. Windows enforces driver package trust. No certificate or policy changes.
#include <windows.h>
#include <setupapi.h>
#include <newdev.h>
#include <wchar.h>
#include <stdio.h>
static const GUID media={0x4d36e96c,0xe325,0x11ce,{0xbf,0xc1,8,0,0x2b,0xe1,3,0x18}};
#define NODE L"ROOT\\HOSHILINKMIC\\0000"
#define OWNER L"SOFTWARE\\HoshiriAki\\HoshiLinkMic"
static const WCHAR hw[]=L"ROOT\\HoshiLinkMic\0";
static BOOL ours(HDEVINFO list,SP_DEVINFO_DATA *dev){
    WCHAR ids[256]={0};DWORD n=0;
    return IsEqualGUID(&dev->ClassGuid,&media)&&SetupDiGetDeviceRegistryPropertyW(list,dev,SPDRP_HARDWAREID,NULL,(BYTE*)ids,sizeof(ids),&n)
        &&n==sizeof(hw)&&!memcmp(ids,hw,n);
}
static DWORD fail(void){DWORD e=GetLastError();return e?e:ERROR_INVALID_DATA;}
static DWORD clean(HDEVINFO list,SP_DEVINFO_DATA *dev,BOOL exists){
    WCHAR name[MAX_PATH]={0},path[MAX_PATH],store[MAX_PATH];
    DWORD n=sizeof(name);
    LONG e=RegGetValueW(HKEY_LOCAL_MACHINE,OWNER,L"Package",RRF_RT_REG_SZ,NULL,name,&n);
    if(e==ERROR_FILE_NOT_FOUND)return 0;
    if(e)return e;
    if(wcsncmp(name,L"oem",3)||!iswdigit(name[3])||_wcsicmp(name+3+wcsspn(name+3,L"0123456789"),L".inf"))return ERROR_INVALID_DATA;
    if(!GetWindowsDirectoryW(path,MAX_PATH)||wcslen(path)+wcslen(name)+6>=MAX_PATH)return ERROR_INVALID_DATA;
    wcscat(path,L"\\INF\\");wcscat(path,name);
    BOOL present=GetFileAttributesW(path)!=INVALID_FILE_ATTRIBUTES;
    if(!present&&GetLastError()!=ERROR_FILE_NOT_FOUND)return fail();
    typedef BOOL (WINAPI *Lookup)(PCWSTR,void*,PCWSTR,PWSTR,DWORD,PDWORD);
    Lookup lookup=(Lookup)GetProcAddress(GetModuleHandleW(L"setupapi.dll"),"SetupGetInfDriverStoreLocationW");
    if(present&&(!lookup||!lookup(path,NULL,NULL,store,MAX_PATH,NULL)||
        !wcsrchr(store,'\\')||_wcsicmp(wcsrchr(store,'\\')+1,L"HoshiLinkMic.inf")))return ERROR_INVALID_DATA;
    if(exists){
        if(!ours(list,dev))return ERROR_INVALID_DATA;
        SP_DEVINSTALL_PARAMS_W params={.cbSize=sizeof(params)};
        if(!SetupDiCallClassInstaller(DIF_REMOVE,list,dev)||!SetupDiGetDeviceInstallParamsW(list,dev,&params))return fail();
        if(params.Flags&(DI_NEEDREBOOT|DI_NEEDRESTART))return ERROR_SUCCESS_REBOOT_REQUIRED;
    }
    // Never force-delete an in-use package.
    if(present&&!SetupUninstallOEMInfW(name,0,NULL))return fail();
    return RegDeleteKeyW(HKEY_LOCAL_MACHINE,OWNER);
}
int wmain(int argc,WCHAR **argv){
    if(argc!=2)return ERROR_INVALID_PARAMETER;
    if(!wcscmp(argv[1],L"remove")&&RegGetValueW(HKEY_LOCAL_MACHINE,OWNER,L"Package",RRF_RT_REG_SZ,NULL,NULL,NULL)==ERROR_FILE_NOT_FOUND)return 0;
    WCHAR path[MAX_PATH],dest[MAX_PATH],*name=NULL;
    if(!wcscmp(argv[1],L"install")){
        DWORD len=GetModuleFileNameW(NULL,path,MAX_PATH);
        if(!len||len>=MAX_PATH-32||!wcsrchr(path,'\\'))return ERROR_INVALID_NAME;
        wcscpy(wcsrchr(path,'\\'),L"\\WaveRT\\HoshiLinkMic.inf");
        if(GetFileAttributesW(path)==INVALID_FILE_ATTRIBUTES)return ERROR_FILE_NOT_FOUND;
        GUID cls;
        WCHAR className[64];
        if(!SetupDiGetINFClassW(path,&cls,className,64,NULL)||!IsEqualGUID(&cls,&media))return ERROR_INVALID_DATA;
    }
    HDEVINFO list=SetupDiCreateDeviceInfoList(&media,NULL);
    SP_DEVINFO_DATA dev={.cbSize=sizeof(dev)};
    if(list==INVALID_HANDLE_VALUE)return fail();
    BOOL exists=SetupDiOpenDeviceInfoW(list,NODE,NULL,0,&dev);
    if(!exists&&GetLastError()!=ERROR_NO_SUCH_DEVINST)return fail();
    if(!wcscmp(argv[1],L"remove"))return clean(list,&dev,exists);
    if(wcscmp(argv[1],L"install"))return ERROR_INVALID_PARAMETER;
    if(exists||RegGetValueW(HKEY_LOCAL_MACHINE,OWNER,L"Package",RRF_RT_REG_SZ,NULL,NULL,NULL)!=ERROR_FILE_NOT_FOUND)return ERROR_ALREADY_EXISTS;
    if(!SetupCopyOEMInfW(path,NULL,SPOST_PATH,SP_COPY_NOOVERWRITE,dest,MAX_PATH,NULL,&name))return fail();
    if(!name)return ERROR_INVALID_DATA;
    LONG e=RegSetKeyValueW(HKEY_LOCAL_MACHINE,OWNER,L"Package",REG_SZ,name,(DWORD)((wcslen(name)+1)*sizeof(WCHAR)));
    if(e){SetupUninstallOEMInfW(name,0,NULL);return e;}
    BOOL registered=FALSE,reboot=FALSE;
    if(SetupDiCreateDeviceInfoW(list,NODE,&media,L"HoshiLink Microphone",NULL,0,&dev)&&
       SetupDiSetDeviceRegistryPropertyW(list,&dev,SPDRP_HARDWAREID,(BYTE*)hw,sizeof(hw))&&
       (registered=SetupDiCallClassInstaller(DIF_REGISTERDEVICE,list,&dev))&&
       UpdateDriverForPlugAndPlayDevicesW(NULL,hw,path,INSTALLFLAG_NONINTERACTIVE,&reboot))
        return reboot?ERROR_SUCCESS_REBOOT_REQUIRED:0;
    DWORD error=fail();
    clean(list,&dev,registered);
    return error;
}
