#!/usr/bin/env bash
set -euo pipefail

script_dir="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
repo_root="$(cd "${script_dir}/.." && pwd)"
config_path="${1:-${repo_root}/config/api-keys.json}"

mkdir -p "$(dirname "${config_path}")"

read_required() {
    local prompt_text="$1"
    local value=""
    while true; do
        read -rp "${prompt_text}: " value
        value="${value#"${value%%[![:space:]]*}"}"
        value="${value%"${value##*[![:space:]]}"}"
        if [[ -n "${value}" ]]; then
            printf '%s' "${value}"
            return 0
        fi
        echo "Value cannot be empty. Please try again." >&2
    done
}

echo "=== Add API Key Entry ==="
echo "Common platforms: gemini, serper, firecrawl"

platform="$(read_required "Platform")"
platform="$(printf '%s' "${platform}" | tr '[:upper:]' '[:lower:]')"
name="$(read_required "Display Name")"
entry_id="$(read_required "Unique ID (e.g. gemini-work)")"

description=""
while true; do
    description="$(read_required "Purpose Description (max 120 chars)")"
    if [[ ${#description} -le 120 ]]; then
        break
    fi
    echo "Description is ${#description} chars; max is 120." >&2
done

read -rsp "API Key: " api_key
echo ""
if [[ -z "${api_key}" ]]; then
    echo "API Key cannot be empty." >&2
    exit 1
fi

read -rp "Set as default for '${platform}'? [y/N]: " default_ans
is_default="false"
if [[ "${default_ans,,}" == "y" || "${default_ans,,}" == "yes" ]]; then
    is_default="true"
fi

python_cmd=()
for candidate in "python3" "python" "py -3" "py"; do
    read -ra parts <<< "${candidate}"
    if "${parts[@]}" --version >/dev/null 2>&1; then
        python_cmd=("${parts[@]}")
        break
    fi
done

if [[ ${#python_cmd[@]} -eq 0 ]]; then
    echo "Error: working Python 3 interpreter not found." >&2
    exit 1
fi

"${python_cmd[@]}" - "${config_path}" "${entry_id}" "${name}" "${platform}" \
    "${description}" "${api_key}" "${is_default}" <<'PY'
import json
import os
import sys

(
    config_path,
    entry_id,
    name,
    platform,
    description,
    api_key,
    is_default_raw,
) = sys.argv[1:8]
is_default = is_default_raw.lower() == "true"

entries = []
if os.path.exists(config_path):
    with open(config_path, "r", encoding="utf-8") as handle:
        raw = handle.read().strip()
        if raw:
            data = json.loads(raw)
            entries = data.get("entries", []) or []

existing = [e for e in entries if e.get("id") == entry_id]
if existing:
    ans = input(f"ID '{entry_id}' already exists. Overwrite? [y/N]: ")
    if ans.strip().lower() not in ("y", "yes"):
        print("Cancelled without changes.")
        sys.exit(0)
    entries = [e for e in entries if e.get("id") != entry_id]

if is_default:
    for entry in entries:
        if entry.get("platform") == platform:
            entry["isDefault"] = False

entries.append({
    "id": entry_id,
    "name": name,
    "platform": platform,
    "description": description,
    "apiKey": api_key,
    "isDefault": is_default,
})

with open(config_path, "w", encoding="utf-8") as handle:
    json.dump({"entries": entries}, handle, indent=2)
    handle.write("\n")

print(f"Saved API key '{entry_id}' ({platform}) to {config_path}")
PY
