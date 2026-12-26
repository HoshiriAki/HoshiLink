// SPDX-License-Identifier: Apache-2.0
#pragma once
// The Frame Server needs write access only to these counters, never to image data.
typedef struct {
    volatile LONG seq;
    DWORD stamp;
    Profile mode;
    DWORD samples,black;
} Feedback;
static Feedback *openFeedback(BOOL create,SECURITY_ATTRIBUTES *acl,HANDLE *ownerFile){
    WCHAR path[MAX_PATH];
    DWORD n=GetEnvironmentVariableW(L"ProgramData",path,MAX_PATH);
    if(!n||n>MAX_PATH-48)return NULL;
    lstrcatW(path,L"\\ScrcpyMF52-Frames\\live35.stats");
    HANDLE file=CreateFileW(path,GENERIC_READ|GENERIC_WRITE|(create?DELETE:0),
        FILE_SHARE_READ|FILE_SHARE_WRITE|FILE_SHARE_DELETE,acl,create?CREATE_NEW:OPEN_EXISTING,
        create?FILE_ATTRIBUTE_TEMPORARY|FILE_FLAG_DELETE_ON_CLOSE:FILE_FLAG_OPEN_REPARSE_POINT,NULL);
    if(file==INVALID_HANDLE_VALUE)return NULL;
    if(!create){
        BY_HANDLE_FILE_INFORMATION info={};
        if(!GetFileInformationByHandle(file,&info)||(info.dwFileAttributes&FILE_ATTRIBUTE_REPARSE_POINT)
            ||info.nNumberOfLinks!=1||info.nFileSizeHigh||info.nFileSizeLow!=sizeof(Feedback)){
            CloseHandle(file);return NULL;
        }
    }
    HANDLE map=CreateFileMappingW(file,NULL,PAGE_READWRITE,0,sizeof(Feedback),NULL);
    Feedback *data=map?(Feedback*)MapViewOfFile(map,FILE_MAP_WRITE,0,0,sizeof(Feedback)):NULL;
    if(map)CloseHandle(map);
    if(data&&ownerFile)*ownerFile=file;
    else CloseHandle(file);
    return data;
}
