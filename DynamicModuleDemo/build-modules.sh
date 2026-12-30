#!/bin/sh
set -eu
cd "$(dirname "$0")"
modules="EnemyModule UiModule PlayerControllerModule ShrineSceneModule DunesSceneModule AuroraSceneModule CitySceneModule RegionModule SkyPilotModule SkyIslandModule"
config=${CONFIGURATION:-Debug}

if [ "${1:-}" = "--modules-only" ]; then
    # 宿主正在运行时只构建插件，避免改写正在使用的宿主程序。
    for module in $modules; do
        dotnet build "Modules/$module/$module.csproj" --configuration "$config"
    done
else
    dotnet build DynamicModuleDemo.slnx --configuration "$config"
    exit 0
fi
mkdir -p "Host/bin/$config/net11.0/modules"
for module in $modules; do
    source="Modules/$module/bin/$config/net11.0/$module.dll"
    target="Host/bin/$config/net11.0/modules/$module.dll"
    cmp -s "$source" "$target" || cp "$source" "$target"
done
