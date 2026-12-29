#!/bin/sh
set -eu
cd "$(dirname "$0")"

if [ "${1:-}" = "--modules-only" ]; then
    # 宿主正在运行时只构建插件，避免改写正在使用的宿主程序。
    for module in EnemyModule UiModule; do
        dotnet build "Modules/$module/$module.csproj" --configuration Debug
    done
else
    dotnet build DynamicModuleDemo.slnx --configuration Debug
fi
for module in EnemyModule UiModule; do
    cp "Modules/$module/bin/Debug/net11.0/$module.dll" Host/modules/
done
