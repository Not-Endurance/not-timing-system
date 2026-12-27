#!/usr/bin/env bash
# Deploys one environment from the Bicep template, after checking the live app.
#
#   azure/deploy.sh <sta|prod> [--tier F1|B1] [--preview]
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

[ $# -ge 1 ] || usage
environment=$1
shift
tier=""
preview=false
while [ $# -gt 0 ]; do
  case "$1" in
    --tier) tier=${2:-}; shift 2 || usage ;;
    --preview) preview=true; shift ;;
    *) usage ;;
  esac
done

case "$environment" in sta | prod) ;; *) usage ;; esac
case "$tier" in "" | F1 | B1) ;; *) usage ;; esac
[ "$environment" = sta ] || [ -z "$tier" ] || fail "only staging can switch tier."

directory="$(cd "$(dirname "$0")" && pwd)"
project=$(jq -r .name "$directory/project.json")
parameters_file="$directory/$environment.bicepparam"
[ -f "$parameters_file" ] || fail "$parameters_file doesn't exist."

group="rg-$project-$environment"
template=$(az bicep build --file "$directory/main.bicep" --stdout)
parameters=$(az bicep build-params --file "$parameters_file" --stdout | jq '.parametersJson | fromjson | .parameters')

parameter() {
  jq -r --arg name "$1" '.[$name].value // empty' <<<"$parameters"
}

app="app-$project-$environment"
plan="asp-$project-$environment"
key_vault="kv-$project-$environment"
custom_domain=$(parameter customDomain)

# Whether the domain's records point at the app, which Azure checks before it binds a domain.
dns_ready() {
  local cname verification
  cname=$(curl -fsS --max-time 20 "https://dns.google/resolve?name=$custom_domain&type=CNAME" | jq -r '.Answer[0].data // empty')
  verification=$(curl -fsS --max-time 20 "https://dns.google/resolve?name=asuid.$custom_domain&type=TXT" | jq -r '.Answer[]?.data | gsub("\""; "")')
  [ "${cname%.}" = "$default_host" ] && grep -qixF "$verification_id" <<<"$verification"
}

read_live() {
  live=$(az webapp show --resource-group "$group" --name "$app" --output json)
  default_host=$(jq -r .defaultHostName <<<"$live")
  verification_id=$(jq -r .customDomainVerificationId <<<"$live")
}

[ "$(az group exists --name "$group")" = true ] || fail "$group doesn't exist. Run the \"Create environment\" workflow first."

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
healthy_before=false

if [ "$exists" = 1 ]; then
  read_live
  addresses_before=$(jq -r '.possibleOutboundIpAddresses' <<<"$live" | tr ',' '\n' | sort)

  current_tier=$(az appservice plan show --resource-group "$group" --name "$plan" --query sku.name --output tsv)
  if curl -fsS --max-time 60 --retry 2 --retry-all-errors --output /dev/null "https://$default_host/healthz"; then
    healthy_before=true
  fi

  live_settings=$(az webapp config appsettings list --resource-group "$group" --name "$app" --output json)
  unknown=$(jq -r --argjson module "$settings_module" --argjson parameters "$parameters" '
    [.[].name]
    - ($module.settings.value | keys)
    - ($module.keyVaultReferences.value | keys)
    - ($parameters.extraSettings.value // {} | keys)
    | join(", ")' <<<"$live_settings")
  [ -z "$unknown" ] || fail "$app has settings that this deployment would delete: $unknown. Add them to the template or to extraSettings."

  if [ "$environment" = prod ]; then
    live_rp=$(jq -r '.[] | select(.name == "Authentication__RelyingPartyId") | .value' <<<"$live_settings")
    rp=$(parameter relyingPartyId)
    # Before the domain is bound, the ID is the parent of the default host, where passkeys can't be enrolled.
    [ -z "$live_rp" ] || [ "$live_rp" = "$rp" ] || [ "$live_rp" = "${default_host#*.}" ] ||
      fail "the passkey relying-party ID would change from $live_rp to $rp, which invalidates every enrolled passkey."
  fi
fi

if [ "$environment" = prod ]; then
  tier=$(parameter sku)
else
  tier=${tier:-${current_tier:-$(parameter sku)}}
fi

# A bound domain stays bound even if the lookup fails, so a DNS problem can't take the app off its domain.
bound=false
if [ "$exists" = 1 ] && jq -e --arg host "$custom_domain" '.hostNames | index($host)' <<<"$live" >/dev/null; then
  bound=true
fi
bind_domain=false
if [ "$tier" != F1 ] && [ "$exists" = 1 ]; then
  if [ "$bound" = true ] || dns_ready; then
    bind_domain=true
  fi
fi

deployment=(--resource-group "$group" --parameters "$parameters_file" --parameters "sku=$tier" "bindDomain=$bind_domain")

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

  if [ "$bound" = true ]; then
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

read_live
report "$app is on $tier in $group."

hosts=("$default_host")
[ "$bind_domain" = false ] || hosts+=("$custom_domain")
for host in "${hosts[@]}"; do
  # A new app has nothing deployed yet, so only one that answered before is expected to answer now.
  if [ "$healthy_before" = true ]; then
    status=$(curl -fsS --max-time 30 --retry 20 --retry-delay 15 --retry-all-errors "https://$host/healthz" | jq -r .status)
    [ "$status" = ok ] || { report "https://$host/healthz answered '$status'."; exit 1; }
    report "https://$host is healthy."
  else
    report "https://$host wasn't answering before this run, so its health wasn't checked."
  fi
done

addresses_after=$(jq -r '.possibleOutboundIpAddresses' <<<"$live" | tr ',' '\n' | sort)
if [ "$addresses_before" != "$addresses_after" ]; then
  report "The app's possible outbound addresses are new or changed. The workflows add them to the Atlas access list."
fi
# Brevo has no API for this list, so a person pastes it.
report "If Brevo blocks unknown addresses, paste these under Settings > Security > Authorized IPs > Authorize IP addresses > Paste list:"
report "$(paste -sd, <<<"$addresses_after")"

if [ "$bind_domain" = false ] && ! dns_ready; then
  report "To use $custom_domain, create these DNS records, then run this again on B1:"
  report "- CNAME $custom_domain -> $default_host"
  report "- TXT asuid.$custom_domain -> $verification_id"
fi
