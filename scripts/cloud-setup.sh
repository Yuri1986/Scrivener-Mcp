#!/usr/bin/env bash
# Przygotowanie środowiska w chmurze (kontener Linux): .NET 10 SDK + dotnet restore.
# Idempotentny: jeśli SDK 10.x już jest, tylko przywraca pakiety.
#
# Kolejność źródeł SDK:
#   1. oficjalny dotnet-install.sh (kanał 10.0) z builds.dotnet.microsoft.com,
#   2. pakiet dotnet-sdk-10.0 z archiwum Ubuntu (apt), gdy (1) jest niedostępne.
# Wymagany dostęp sieciowy: patrz README, sekcja "Rozwój w chmurze".
set -euo pipefail

REPO_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
DOTNET_LOCAL="${HOME}/.dotnet"

export DOTNET_CLI_TELEMETRY_OPTOUT=1
export DOTNET_NOLOGO=1
export TESTINGPLATFORM_TELEMETRY_OPTOUT=1

has_sdk10() {
  command -v dotnet >/dev/null 2>&1 && dotnet --list-sdks 2>/dev/null | grep -q '^10\.'
}

if [[ -x "${DOTNET_LOCAL}/dotnet" ]]; then
  export PATH="${DOTNET_LOCAL}:${PATH}"
fi

if has_sdk10; then
  echo "[cloud-setup] .NET SDK 10 już zainstalowany: $(dotnet --version)"
else
  echo "[cloud-setup] Instaluję .NET SDK 10..."
  installed=0
  tmp_script="$(mktemp)"
  if curl -fsSL --max-time 60 https://builds.dotnet.microsoft.com/dotnet/scripts/v1/dotnet-install.sh -o "${tmp_script}"; then
    if bash "${tmp_script}" --channel 10.0 --install-dir "${DOTNET_LOCAL}"; then
      export PATH="${DOTNET_LOCAL}:${PATH}"
      installed=1
    fi
  else
    echo "[cloud-setup] dotnet-install.sh niedostępny (sieć?). Próbuję apt."
  fi
  rm -f "${tmp_script}"

  if [[ ${installed} -eq 0 ]] && command -v apt-get >/dev/null 2>&1; then
    SUDO=""
    if [[ $(id -u) -ne 0 ]]; then SUDO="sudo"; fi
    ${SUDO} apt-get update -qq
    DEBIAN_FRONTEND=noninteractive ${SUDO} apt-get install -y -qq dotnet-sdk-10.0
  fi

  if ! has_sdk10; then
    echo "[cloud-setup] BŁĄD: nie udało się zainstalować .NET SDK 10. Sprawdź listę dozwolonych domen (README)." >&2
    exit 1
  fi
  echo "[cloud-setup] Zainstalowano .NET SDK $(dotnet --version)"
fi

if [[ -x "${DOTNET_LOCAL}/dotnet" ]] && ! grep -q '.dotnet' "${HOME}/.bashrc" 2>/dev/null; then
  echo 'export PATH="$HOME/.dotnet:$PATH"' >> "${HOME}/.bashrc"
fi
for v in DOTNET_CLI_TELEMETRY_OPTOUT DOTNET_NOLOGO TESTINGPLATFORM_TELEMETRY_OPTOUT; do
  grep -q "^export ${v}=" "${HOME}/.bashrc" 2>/dev/null || echo "export ${v}=1" >> "${HOME}/.bashrc"
done

cd "${REPO_ROOT}"
dotnet restore ScrivenerMcp.slnx
echo "[cloud-setup] Gotowe. Dalej: dotnet build && dotnet test"
