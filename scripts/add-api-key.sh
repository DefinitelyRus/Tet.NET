#!/usr/bin/env bash
set -euo pipefail

script_dir="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
repo_root="$(cd "${script_dir}/.." && pwd)"
env_path="${1:-${repo_root}/.env}"

read -r -p "Platform (gemini, serper, firecrawl) [gemini]: " platform
platform="${platform:-gemini}"
platform="$(echo "${platform}" | tr '[:upper:]' '[:lower:]')"

case "${platform}" in
    gemini) base_var="GEMINI_GPK" ;;
    serper) base_var="SERPER_SWARM" ;;
    firecrawl) base_var="FIRECRAWL_SWARM" ;;
    *) base_var="$(echo "${platform}" | tr '[:lower:]' '[:upper:]')_API_KEY" ;;
esac

read -r -p "Entry ID (leave blank for default): " entry_id
if [[ -n "${entry_id}" ]]; then
    upper_id="$(echo "${entry_id}" | tr '[:lower:]' '[:upper:]')"
    var_name="${base_var}_${upper_id}"
else
    var_name="${base_var}"
fi

read -r -s -p "API Key for ${var_name}: " api_key
echo ""

if [[ -z "${api_key}" ]]; then
    echo "Error: API Key cannot be empty." >&2
    exit 1
fi

touch "${env_path}"

if grep -qE "^${var_name}=" "${env_path}"; then
    read -r -p "${var_name} already exists in ${env_path}. Overwrite? (y/N): " confirm
    if [[ ! "${confirm}" =~ ^[Yy]$ ]]; then
        echo "Aborted."
        exit 0
    fi
    tmp_file="$(mktemp)"
    awk -v var="${var_name}" -v val="${api_key}" '
        BEGIN { replaced = 0 }
        $0 ~ "^" var "=" { print var "=\"" val "\""; replaced = 1; next }
        { print }
    ' "${env_path}" > "${tmp_file}"
    mv "${tmp_file}" "${env_path}"
else
    printf '%s="%s"\n' "${var_name}" "${api_key}" >> "${env_path}"
fi

echo "Saved ${var_name} to ${env_path}."
