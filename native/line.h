// SPDX-License-Identifier: Apache-2.0
#pragma once
#include <stdio.h>
#include <stdarg.h>
#include <windows.h>
// One pipe write per record, including newline. ADB shares stdout.
static void hl_line(const char *fmt,...){
    char buf[512];
    va_list ap;va_start(ap,fmt);
    int n=vsnprintf(buf,sizeof(buf),fmt,ap);va_end(ap);
    if(n>0&&n<(int)sizeof(buf)){
        DWORD done;WriteFile(GetStdHandle(STD_OUTPUT_HANDLE),buf,n,&done,NULL);
    }
}
