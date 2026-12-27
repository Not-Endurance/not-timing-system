#!/usr/bin/env bash
# Adds a web app's outbound addresses to the MongoDB Atlas access list, so the app can reach its database.
# Adding an address that's already there changes nothing.
#
#   azure/allow-in-atlas.sh <project> <sta|prod>
#
# Needs az (signed in), jq and curl, and ATLAS_PUBLIC_KEY, ATLAS_PRIVATE_KEY and ATLAS_PROJECT_ID.
set -euo pipefail

app="app-$1-$2"
addresses=$(az webapp show --resource-group "rg-$1-$2" --name "$app" --query possibleOutboundIpAddresses --output tsv)
[ -n "$addresses" ] || { echo "$app has no outbound addresses." >&2; exit 1; }

jq -Rc --arg comment "$app" 'split(",") | map({ipAddress: ., comment: $comment})' <<<"$addresses" |
  curl -fsS --digest --user "$ATLAS_PUBLIC_KEY:$ATLAS_PRIVATE_KEY" --output /dev/null \
    -X POST "https://cloud.mongodb.com/api/atlas/v2/groups/$ATLAS_PROJECT_ID/accessList" \
    -H "Accept: application/vnd.atlas.2025-03-12+json" \
    -H "Content-Type: application/json" \
    --data-binary @-
echo "Atlas accepts connections from $app."
