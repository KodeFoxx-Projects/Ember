#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <wchar.h>

// Hints for hybrid drivers. Godot selects its own adapter in the child process.
__declspec(dllexport) DWORD NvOptimusEnablement = 1;
__declspec(dllexport) DWORD AmdPowerXpressRequestHighPerformance = 1;

enum { CAP = 32768 };
static wchar_t dir[CAP], exe[CAP], runtime[CAP], path[CAP], command[CAP];

int WINAPI wWinMain(HINSTANCE app, HINSTANCE prior, LPWSTR args, int show) {
    DWORD len = GetModuleFileNameW(NULL, dir, CAP);
    if (!len || len >= CAP || !wcsrchr(dir, L'\\')) goto failed;
    *wcsrchr(dir, L'\\') = 0;
    if (swprintf(exe, CAP, L"%ls\\engine\\%ls", dir, ENGINE_NAME) < 0 ||
        swprintf(runtime, CAP, L"%ls\\dotnet", dir) < 0 ||
        swprintf(command, CAP, L"\"%ls\" --path \"%ls\\Valley\" %ls", exe, dir, args) < 0)
        goto failed;
    if (!SetEnvironmentVariableW(L"DOTNET_ROOT", runtime) ||
        !SetEnvironmentVariableW(L"DOTNET_ROOT_X64", runtime)) goto failed;
    size_t prefix = wcslen(runtime) + 1;
    if (prefix >= CAP) goto failed;
    wcscpy(path, runtime); path[prefix - 1] = L';';
    if (GetEnvironmentVariableW(L"PATH", path + prefix, CAP - prefix) >= CAP - prefix ||
        !SetEnvironmentVariableW(L"PATH", path)) goto failed;
    STARTUPINFOW startup = { .cb = sizeof(STARTUPINFOW) };
    PROCESS_INFORMATION process;
    if (!CreateProcessW(exe, command, NULL, NULL, FALSE, 0, NULL, dir, &startup, &process))
        goto failed;
    CloseHandle(process.hThread);
    WaitForSingleObject(process.hProcess, INFINITE);
    DWORD status = 1;
    GetExitCodeProcess(process.hProcess, &status);
    CloseHandle(process.hProcess);
    return (int)status;
failed:
    MessageBoxW(NULL, L"Pak de hele zip uit, inclusief engine, dotnet en Valley.", L"Ember", MB_ICONERROR);
    return 1;
}
