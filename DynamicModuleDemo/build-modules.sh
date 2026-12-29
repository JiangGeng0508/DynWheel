#!/bin/sh
set -eu
cd "$(dirname "$0")"

dotnet build DynamicModuleDemo.slnx --configuration Debug
for module in EnemyModule UiModule; do
    cp "Modules/$module/bin/Debug/net11.0/$module.dll" Host/modules/
done
