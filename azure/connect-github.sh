#!/usr/bin/env bash
# Lets this repository's "Create environment" workflow create environments in Azure. Run it once per repository, as an
# Owner of the Azure subscription and an admin of the repository. Running it again changes nothing.
#
# Needs az and gh (both signed in) and jq.
set -euo pipefail

fail() {
  echo "Stopped: $*" >&2
  exit 1
}

cd "$(dirname "$0")"
for tool in az gh jq; do
  command -v "$tool" >/dev/null || fail "$tool isn't installed."
done
account=$(az account show --output json) || fail "sign in with 'az login' first."
# GitHub returns the name in the letter case that Azure compares the sign-in with.
repository=$(gh repo view --json nameWithOwner --jq .nameWithOwner) || fail "sign in with 'gh auth login' first."
repositories=$(gh api "repos/$repository" --jq '[.full_name, "\(.owner.login)@\(.owner.id)/\(.name)@\(.id)"]')
reviewer=$(gh api user --jq .id)

echo "Azure subscription: $(jq -r .name <<<"$account")"
echo "GitHub repository:  $repository"
read -rp "Let this repository create environments in this subscription, with your approval each time? [y/N] " answer
[ "$answer" = y ] || [ "$answer" = Y ] || fail "nothing was changed."

# GitHub's side comes first, so the identity is never usable without the approval. Only master and develop may use it.
gh api --method PUT "repos/$repository/environments/infrastructure" --silent --input - <<<"{
  \"reviewers\": [{\"type\": \"User\", \"id\": $reviewer}],
  \"deployment_branch_policy\": {\"protected_branches\": false, \"custom_branch_policies\": true}
}"
policies="repos/$repository/environments/infrastructure/deployment-branch-policies"
allowed=$(gh api "$policies" --jq '[.branch_policies[].name]')
for branch in master develop; do
  if ! jq -e --arg name "$branch" 'index($name)' <<<"$allowed" >/dev/null; then
    gh api --method POST "$policies" -f "name=$branch" --silent
  fi
done

for provider in Microsoft.KeyVault Microsoft.ManagedIdentity Microsoft.Web Microsoft.Insights Microsoft.OperationalInsights; do
  if [ "$(az provider show --namespace "$provider" --query registrationState --output tsv)" != Registered ]; then
    az provider register --namespace "$provider" --wait
  fi
done
client_id=$(az deployment sub create --name provisioner --location westeurope --template-file provisioner.bicep \
  --parameters "githubRepositories=$repositories" --query properties.outputs.clientId.value --output tsv)

gh variable set AZURE_CLIENT_ID --repo "$repository" --env infrastructure --body "$client_id"
gh variable set AZURE_TENANT_ID --repo "$repository" --body "$(jq -r .tenantId <<<"$account")"
gh variable set AZURE_SUBSCRIPTION_ID --repo "$repository" --body "$(jq -r .id <<<"$account")"
echo "Done. Create environments with the \"Create environment\" workflow."
