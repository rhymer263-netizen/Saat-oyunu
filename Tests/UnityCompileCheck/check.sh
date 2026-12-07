#!/usr/bin/env bash
# Unity olmadan tüm oyun kodunu derler. Hata yoksa "TAMAM" yazar.
set -euo pipefail
cd "$(dirname "$0")"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1

echo "== Core (Unity'siz) =="
dotnet build Core/Core.csproj -nologo -v q -clp:ErrorsOnly

echo "== Oyun kodu: mobil sürüm tanımlarıyla =="
dotnet build Runtime/Runtime.csproj -nologo -v q -clp:ErrorsOnly -p:UnityDefines="UNITY_ANDROID%3BENABLE_LEGACY_INPUT_MANAGER"

echo "== Oyun kodu: Editor + geliştirme + yeni Input System tanımlarıyla =="
dotnet build Runtime/Runtime.csproj -nologo -v q -clp:ErrorsOnly -p:UnityDefines="UNITY_EDITOR%3BDEVELOPMENT_BUILD%3BENABLE_INPUT_SYSTEM" -p:BaseIntermediateOutputPath=obj-dev/ -p:OutputPath=bin-dev/

echo "== Editor kodu =="
dotnet build Editor/Editor.csproj -nologo -v q -clp:ErrorsOnly

echo "TAMAM: tüm kod derlendi."
