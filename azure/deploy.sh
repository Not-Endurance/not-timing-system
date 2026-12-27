#!/usr/bin/env bash
# Deploys one environment of a project from its Bicep template, after checking the live app.
#
#   azure/deploy.sh <project> <sta|prd> [--tier F1|B1] [--preview]
#
# --tier     Switches the App Service plan. Staging only. Without it, the current tier is kept.
# --preview  Runs the checks and shows what would change, without changing anything.
#
# Needs az (signed in), jq and curl.
set -euo pipefail

usage() {
  sed -n '4,7p' "$0" | cut -c3- >&2
  exit 2
}

fail() {
  echo "Stopped, nothing was changed: $*" >&2
  exit 1
}

report() {
  echo "$*"
  if [ -n "${GITHUB_STEP_SUMMARY:-}" ]; then
    echo "$*" >>"$GITHUB_STEP_SUMMARY"
  fi
}

[ $# -ge 2 ] || usage
project=$1
environment=$2
shift 2
tier=""
preview=false
while [ $# -gt 0 ]; do
  case "$1" in
    --tier) tier=${2:-}; shift 2 || usage ;;
    --preview) preview=true; shift ;;
    *) usage ;;
  esac
done

case "$environment" in sta | prd) ;; *) usage ;; esac
case "$tier" in "" | F1 | B1) ;; *) usage ;; esac
[ "$environment" = sta ] || [ -z "$tier" ] || fail "only staging can switch tier."

directory="$(cd "$(dirname "$0")" && pwd)/$project"
parameters_file="$directory/$environment.bicepparam"
[ -f "$parameters_file" ] || fail "$parameters_file doesn't exist."

group="rg-$project-$environment"
template=$(az bicep build --file "$directory/main.bicep" --stdout)
parameters=$(az bicep build-params --file "$parameters_file" --stdout | jq '.parametersJson | fromjson | .parameters')

parameter() {
  jq -r --arg name "$1" '.[$name].value // empty' <<<"$parameters"
}

app=$(parameter webAppName)
plan=$(parameter planName)
custom_domain=$(parameter customDomain)
key_vault=$(parameter keyVaultName)
key_vault=${key_vault:-kv-$project-$environment}

[ "$(az group exists --name "$group")" = true ] || fail "$group doesn't exist. Run bootstrap.bicep first (see azure/README.md)."

settings_module=$(jq '[.resources[] | .properties.parameters? // empty | select(.keyVaultReferences)][0]' <<<"$template")
[ "$settings_module" != null ] || fail "the template has no app settings module."

# The names come from Azure's management API, which never returns the values.
vault_id=$(az keyvault show --resource-group "$group" --name "$key_vault" --query id --output tsv)
stored=$(az rest --method get --url "$vault_id/secrets?api-version=2023-07-01" --query 'value[].name' --output json)
missing=$(jq -r --argjson stored "$stored" '[.keyVaultReferences.value[]] - $stored | join(", ")' <<<"$settings_module")
[ -z "$missing" ] || fail "$key_vault is missing: $missing."

exists=$(az webapp list --resource-group "$group" --query "length([?name=='$app'])" --output tsv)
current_tier=""
addresses_before=""

if [ "$exists" = 1 ]; then
  live=$(az webapp show --resource-group "$group" --name "$app" --output json)
  addresses_before=$(jq -r '.possibleOutboundIpAddresses' <<<"$live" | tr ',' '\n' | sort)

  plan_id=$(jq -r '.appServicePlanId // .serverFarmId' <<<"$live")
  live_plan=${plan_id##*/}
  [ "${live_plan,,}" = "${plan,,}" ] || fail "$app runs on plan $live_plan, but the parameters say $plan."
  current_tier=$(az appservice plan show --ids "$plan_id" --query sku.name --output tsv)

  live_settings=$(az webapp config appsettings list --resource-group "$group" --name "$app" --output json)
  unknown=$(jq -r --argjson module "$settings_module" --argjson parameters "$parameters" '
    [.[].name]
    - ($module.settings.value | keys)
    - ($module.keyVaultReferences.value | keys)
    - ($parameters.extraSettings.value // {} | keys)
    | join(", ")' <<<"$live_settings")
  [ -z "$unknown" ] || fail "$app has settings that this deployment would delete: $unknown. Add them to the template or to extraSettings."

  if [ "$environment" = prd ]; then
    live_rp=$(jq -r '.[] | select(.name == "Authentication__RelyingPartyId") | .value' <<<"$live_settings")
    rp=$(parameter relyingPartyId)
    [ -z "$live_rp" ] || [ "$live_rp" = "$rp" ] ||
      fail "the passkey relying-party ID would change from $live_rp to $rp, which invalidates every enrolled passkey."
  fi
elif [ "$(az webapp list --query "length([?name=='$app'])" --output tsv)" != 0 ]; then
  fail "$app exists in another resource group. Move it to $group first (see azure/README.md)."
fi

if [ "$environment" = prd ]; then
  tier=$(parameter sku)
  [ -z "$current_tier" ] || [ "$current_tier" = "$tier" ] || fail "$plan is on $current_tier, but the parameters say $tier."
else
  tier=${tier:-${current_tier:-$(parameter sku)}}
fi

deployment=(--resource-group "$group" --parameters "$parameters_file" --parameters "sku=$tier")

if [ "$preview" = true ]; then
  report "Preview of $group on $tier (currently ${current_tier:-not deployed})."
  # The repository's workflow logs are public, so they get the resource names only.
  format=FullResourcePayloads
  [ -z "${GITHUB_ACTIONS:-}" ] || format=ResourceIdOnly
  az deployment group what-if "${deployment[@]}" --result-format "$format"
  exit
fi

# Free allows neither Always On nor a custom domain, and Azure refuses the switch while the app still has them.
if [ "$exists" = 1 ] && [ "$tier" = F1 ] && [ "$current_tier" != F1 ]; then
  az webapp config set --resource-group "$group" --name "$app" --always-on false --output none

  bound=$(az webapp show --resource-group "$group" --name "$app" --query "length(hostNames[?@=='$custom_domain'])" --output tsv)
  if [ "$bound" != 0 ]; then
    az webapp config hostname delete --resource-group "$group" --webapp-name "$app" --hostname "$custom_domain" --output none
  fi

  # Found by host, because a certificate made in the portal has a different name than the template's.
  mapfile -t certificates < <(az webapp config ssl list --resource-group "$group" --output json |
    jq -r --arg host "$custom_domain" '.[] | select(.canonicalName == $host or .hostNames == [$host]) | .id')
  if [ ${#certificates[@]} -gt 0 ]; then
    az resource delete --ids "${certificates[@]}" --output none
  fi
fi

az deployment group create "${deployment[@]}" --name "$project-$environment-$(date -u +%Y%m%d%H%M%S)" --output none

live=$(az webapp show --resource-group "$group" --name "$app" --output json)
default_host=$(jq -r '.defaultHostName' <<<"$live")
report "$app is on $tier in $group."

hosts=("$default_host")
[ "$tier" = F1 ] || hosts+=("$custom_domain")
for host in "${hosts[@]}"; do
  # A new app has nothing deployed yet, so only an existing one is expected to answer.
  if [ "$exists" = 1 ]; then
    status=$(curl -fsS --max-time 30 --retry 20 --retry-delay 15 --retry-all-errors "https://$host/healthz" | jq -r .status)
    [ "$status" = ok ] || { report "https://$host/healthz answered '$status'."; exit 1; }
    report "https://$host is healthy."
  else
    report "https://$host is ready for its first deploy."
  fi
done

addresses_after=$(jq -r '.possibleOutboundIpAddresses' <<<"$live" | tr ',' '\n' | sort)
if [ -n "$addresses_before" ] && [ "$addresses_before" != "$addresses_after" ]; then
  report "The app's possible outbound addresses changed. Update the Atlas access list to: $(paste -sd' ' <<<"$addresses_after")"
fi
