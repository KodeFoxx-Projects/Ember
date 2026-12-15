#include <mach-o/dyld.h>
#include <limits.h>
#include <libgen.h>
#include <stdio.h>
#include <stdlib.h>
#include <unistd.h>
#include <string.h>

// The application carries its own arm64 .NET runtime and the matching Godot binary.
int main(int argc, char **argv) {
    char binary[PATH_MAX], resolved[PATH_MAX], runtime[PATH_MAX], engine[PATH_MAX], project[PATH_MAX];
    uint32_t length = sizeof binary;
    if (_NSGetExecutablePath(binary, &length) || !realpath(binary, resolved)) return 1;
    char *dir = dirname(resolved);
    snprintf(runtime,sizeof runtime,"%s/../Resources/dotnet",dir);
    snprintf(project,sizeof project,"%s/../Resources/Valley",dir);
    snprintf(engine,sizeof engine,"%s/../Resources/Godot_mono.app/Contents/MacOS/Godot",dir);
    setenv("DOTNET_ROOT",runtime,1);
    setenv("DOTNET_ROOT_ARM64",runtime,1);
    setenv("DOTNET_CLI_TELEMETRY_OPTOUT","1",1);
    char **args=calloc(argc+5,sizeof(char*));
    args[0]=engine;args[1]="--path";args[2]=project;
    for(int i=1;i<argc;i++)args[i+2]=argv[i];
    execv(engine,args);
    perror("Ember");
    return 1;
}
