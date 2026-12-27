#!/usr/bin/env bash
# Sets up one environment of a project, from nothing to a running web app that waits for its first code deploy.
#
#   azure/setup.sh <project> <sta|prod>
#
# Run it from a clone of the repository, as an Owner of the Azure subscription. It asks before it changes anything,
# and running it again only fills in what's missing. Needs az and gh (both signed in), jq and curl.
set -euo pipefail

fail() {
  echo "Stopped: $*" >&2
  exit 1
}

confirm() {
  local answer
  read -rp "$1 [y/N] " answer
  [ "$answer" = y ] || [ "$answer" = Y ] || fail "nothing more was changed."
}

if [ $# -ne 2 ] || { [ "$2" != sta ] && [ "$2" != prod ]; }; then
  sed -n '4p' "$0" | cut -c3- >&2
  exit 2
fi
project=$1
environment=$2

cd "$(dirname "$0")"
[ -f "$project/$environment.bicepparam" ] || fail "azure/$project/$environment.bicepparam doesn't exist."
for tool in az gh jq curl; do
  command -v "$tool" >/dev/null || fail "$tool isn't installed."
done
subscription=$(az account show --query name --output tsv) || fail "sign in with 'az login' first."
# GitHub returns the name in the letter case that Azure compares the sign-in with.
repository=$(gh repo view --json nameWithOwner --jq .nameWithOwner) || fail "sign in with 'gh auth login' first."

group="rg-$project-$environment"
key_vault="kv-$project-$environment"
echo "Azure subscription: $subscription"
echo "GitHub repository:  $repository, environment $environment"
confirm "Set up $group?"

echo "1/4 Creating the resource group, identities and Key Vault"
for provider in Microsoft.KeyVault Microsoft.ManagedIdentity Microsoft.Web Microsoft.Insights Microsoft.OperationalInsights; do
  if [ "$(az provider show --namespace "$provider" --query registrationState --output tsv)" != Registered ]; then
    az provider register --namespace "$provider" --wait
  fi
done
outputs=$(az deployment sub create --name "bootstrap-$project-$environment" --location westeurope \
  --template-file bootstrap.bicep \
  --parameters "project=$project" "environment=$environment" "githubRepository=$repository" "githubEnvironment=$environment" \
  --query properties.outputs --output json)

echo "2/4 Saving the sign-in variables on GitHub"
# Only a missing environment is created, because creating it again would reset its protection rules.
environments=$(gh api "repos/$repository/environments?per_page=100" --jq '[.environments[].name]')
if ! jq -e --arg name "$environment" 'index($name)' <<<"$environments" >/dev/null; then
  gh api --method PUT "repos/$repository/environments/$environment" --silent
fi
for name in AZURE_CLIENT_ID AZURE_TENANT_ID AZURE_SUBSCRIPTION_ID; do
  # Azure changes the letter case of output names.
  value=$(jq -er --arg name "$name" 'to_entries[] | select(.key | ascii_upcase == $name) | .value.value' <<<"$outputs")
  gh variable set "$name" --repo "$repository" --env "$environment" --body "$value"
done

echo "3/4 Adding the secrets to $key_vault"
# Azure's management API lets an Owner add a secret without a separate role on the vault. It never returns the values.
vault_id=$(az keyvault show --resource-group "$group" --name "$key_vault" --query id --output tsv)
stored=$(az rest --method get --url "$vault_id/secrets?api-version=2023-07-01" --query 'value[].name' --output json)
missing=$(az bicep build --file "$project/main.bicep" --stdout |
  jq -r --argjson stored "$stored" '[.resources[] | .properties.parameters? // empty | .keyVaultReferences.value? // empty | .[]] - $stored | .[]')
for secret in $missing; do
  if [[ $secret == *-secret ]]; then
    value=$(head -c 48 /dev/urandom | base64 -w0)
    echo "$secret: generated a random value"
  else
    value=""
    while [ -z "$value" ]; do
      read -rsp "$secret (hidden): " value
      echo
    done
  fi
  printf %s "$value" | jq -Rs '{properties: {value: .}}' |
    az rest --method put --url "$vault_id/secrets/$secret?api-version=2023-07-01" --body @- --output none
done

echo "4/4 Creating the web app"
./deploy.sh "$project" "$environment" --preview
confirm "Create these resources?"
./deploy.sh "$project" "$environment"
