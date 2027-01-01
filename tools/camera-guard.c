// SPDX-License-Identifier: Apache-2.0
// Read-only check. Registry, CreateFolder and ACL changes belong to MSI.
#define UNICODE
#include <windows.h>
#include <msi.h>
#include <msiquery.h>
#include <wchar.h>
#define SERVER L"SOFTWARE\\Classes\\CLSID\\{C83EB462-5CCA-4312-8991-7BB46E130C92}\\InprocServer32"
static UINT reject(MSIHANDLE session, LPCWSTR message){
    MSIHANDLE record=MsiCreateRecord(0);
    MsiRecordSetStringW(record,0,message);
    MsiProcessMessage(session,INSTALLMESSAGE_ERROR,record);
    MsiCloseHandle(record);
    return ERROR_INSTALL_FAILURE;
}
static BOOL missing(DWORD e){return e==ERROR_FILE_NOT_FOUND || e==ERROR_PATH_NOT_FOUND;}
__declspec(dllexport) UINT __stdcall CheckCamera(MSIHANDLE session){
    INSTALLSTATE before,after;
    if(MsiGetFeatureStateW(session,L"VirtualCamera",&before,&after)!=ERROR_SUCCESS)return ERROR_INSTALL_FAILURE;
    if(after!=INSTALLSTATE_LOCAL && before!=INSTALLSTATE_LOCAL)return ERROR_SUCCESS;
    WCHAR server[MAX_PATH],owner[MAX_PATH],folder[MAX_PATH],target[MAX_PATH],path[MAX_PATH];
    DWORD n=MAX_PATH;
    if(MsiGetTargetPathW(session,L"CameraFrames",folder,&n)||!n||n>MAX_PATH-32)return ERROR_INSTALL_FAILURE;
    n=MAX_PATH;
    if(MsiGetTargetPathW(session,L"INSTALLFOLDER",target,&n)||!n||n>MAX_PATH-48)return ERROR_INSTALL_FAILURE;
    wcscat(target,L"Dependencies\\ScrcpySource.dll");
    DWORD size=sizeof(owner);
    LONG mark=RegGetValueW(HKEY_LOCAL_MACHINE,L"SOFTWARE\\HoshiriAki\\HoshiLink",L"CameraPath",RRF_RT_REG_SZ,NULL,owner,&size);
    BOOL own=mark==ERROR_SUCCESS && !lstrcmpiW(owner,target);
    size=sizeof(server);
    LONG rc=RegGetValueW(HKEY_LOCAL_MACHINE,SERVER,NULL,RRF_RT_REG_SZ,NULL,server,&size);
    if((!missing(rc) && (rc!=ERROR_SUCCESS || !own || lstrcmpiW(server,target))) || (!missing(mark)&&!own))
        return reject(session,L"Another camera registration exists. Keep Virtual Camera disabled or remove the old registration with its original installer.");
    DWORD attr=GetFileAttributesW(folder);
    if(attr==INVALID_FILE_ATTRIBUTES && missing(GetLastError()))return ERROR_SUCCESS;
    if(!own || attr==INVALID_FILE_ATTRIBUTES || !(attr&FILE_ATTRIBUTE_DIRECTORY) || (attr&FILE_ATTRIBUTE_REPARSE_POINT))
        return reject(session,L"Camera frame directory already exists or is inaccessible. No changes made.");
    const WCHAR *files[]={L"live.nv12",L"live35.nv12",L"live35.stats"};
    for(int i=0;i<3;i++){
        wcscpy(path,folder);wcscat(path,files[i]);
        if(GetFileAttributesW(path)!=INVALID_FILE_ATTRIBUTES || !missing(GetLastError()))
            return reject(session,L"Stop capture and close camera applications before changing HoshiLink.");
    }
    return ERROR_SUCCESS;
}
