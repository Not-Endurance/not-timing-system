#!/usr/bin/env bash
# Copies the secrets that the template refers to into the environment's Key Vault.
#
#   azure/add-secrets.sh <sta|prod>
#
# Each value comes from the environment variable with the same name: mongo-connection-string comes from
# MONGO_CONNECTION_STRING. A secret whose name ends in -secret is generated instead, once.
# Needs az (signed in) and jq.
set -euo pipefail

environment=$1
directory=$(dirname "$0")
project=$(jq -r .name "$directory/project.json")
key_vault="kv-$project-$environment"
template=$(az bicep build --file "$directory/main.bicep" --stdout)
mapfile -t secrets < <(jq -r '[.resources[] | .properties.parameters? // empty | .keyVaultReferences.value? // empty | .[]] | unique[]' <<<"$template")

variable_of() {
  tr 'a-z-' 'A-Z_' <<<"$1"
}

for secret in "${secrets[@]}"; do
  variable=$(variable_of "$secret")
  if [[ $secret != *-secret ]] && [ -z "${!variable:-}" ]; then
    echo "Stopped, no secret was changed: $variable isn't set in the GitHub environment $environment." >&2
    exit 1
  fi
done

# Azure's management API accepts secrets from the deploy identity without a role on the vault, and never returns them.
vault_id=$(az keyvault show --resource-group "rg-$project-$environment" --name "$key_vault" --query id --output tsv)
stored=$(az rest --method get --url "$vault_id/secrets?api-version=2023-07-01" --query 'value[].name' --output json)
for secret in "${secrets[@]}"; do
  if [[ $secret == *-secret ]]; then
    if jq -e --arg name "$secret" 'index($name)' <<<"$stored" >/dev/null; then
      continue
    fi
    value=$(head -c 48 /dev/urandom | base64 -w0)
  else
    variable=$(variable_of "$secret")
    value=${!variable}
  fi
  printf %s "$value" | jq -Rs '{properties: {value: .}}' |
    az rest --method put --url "$vault_id/secrets/$secret?api-version=2023-07-01" --body @- --output none
  echo "$secret is in $key_vault."
done
