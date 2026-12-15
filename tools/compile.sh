#!/bin/bash
source "$(dirname "$0")/env.sh"
dotnet build game/Ember.csproj --nologo --disable-build-servers -p:UseSharedCompilation=false
