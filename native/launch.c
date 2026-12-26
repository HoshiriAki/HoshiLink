// SPDX-License-Identifier: Apache-2.0
#include <windows.h>
#include <wchar.h>

int WINAPI WinMain(HINSTANCE instance, HINSTANCE previous, LPSTR args, int show) {
    static WCHAR path[32768];
    const WCHAR suffix[] = L"Dependencies\\HoshiLink.exe";
    DWORD n = GetModuleFileNameW(NULL, path, 32768);
    if (n && n < 32768 - ARRAYSIZE(suffix)) {
        WCHAR *slash = wcsrchr(path, L'\\');
        if (slash) {
            wcscpy(slash+1, suffix);
            STARTUPINFOW start = { .cb = sizeof(start) };
            PROCESS_INFORMATION child = {0};
            if (CreateProcessW(path, NULL, NULL, NULL, FALSE, 0, NULL, NULL, &start, &child)) {
                CloseHandle(child.hThread);
                CloseHandle(child.hProcess);
                return 0;
            }
        }
    }
    MessageBoxW(NULL,L"Extract the entire HoshiLink folder, including Dependencies.",L"HoshiLink",MB_ICONERROR);
    return 1;
}
