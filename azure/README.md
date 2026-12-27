# Infrastructure

NoCompany's Azure resources live in one Entra directory. Each project gets one resource group per environment.

| Resource group | Holds |
|---|---|
| `rg-global` | Resources shared by every project. Today that's MongoDB Atlas, managed by hand. |
| `rg-<project>-sta` | A project's staging environment |
| `rg-<project>-prd` | A project's production environment |

An environment never shares an App Service plan, identity or Key Vault with another one. Each deploy identity has access to its own group only.

| Resource | Name |
|---|---|
| App Service plan | `asp-<project>-<environment>` |
| Web app | `app-<project>-<environment>` |
| Key Vault | `kv-<project>-<environment>` |
| Application Insights and its log workspace | `appi-<project>-<environment>`, `log-<project>-<environment>` |
| App identity, reads the vault | `id-<project>-<environment>-app` |
| Deploy identity, used by GitHub Actions | `id-<project>-<environment>-deploy` |

NoTiming's web apps and staging plan are older than the convention and keep their names. Azure can't rename them, and installed Judge apps contain the default host names.

## Files

- `bootstrap.bicep`: the resource group, identities, roles and Key Vault. A person runs it once per environment.
- `modules/`: building blocks that aren't specific to a project.
- `<project>/main.bicep`: what the project needs, with one `.bicepparam` file per environment.
- `deploy.sh`: checks the live app, then deploys the template. The workflows run it, and it also works from a signed-in shell.

`deploy.sh` stops before changing anything if the deployment would delete an app setting, a secret is missing from the vault, the app is on a different plan than the parameters say, or production's passkey relying-party ID would change.

## Daily use

| Workflow | Use |
|---|---|
| **Staging tier** | Switches staging between `F1` and `B1`. |
| **Infrastructure** | Previews or applies the template. It keeps staging's current tier. |

GitHub lists a manual workflow only once its file is on `master`. Until then, run `azure/deploy.sh notiming sta --tier B1` from a shell.

### Staging on Free

Staging normally runs on F1. Switch to B1 to test passkeys, and back when you're done.

| | F1 | B1 |
|---|---|---|
| Address | Default `azurewebsites.net` host only | `app.sta.timing.no-company.eu` too |
| Sign-in | Emailed codes | Emailed codes and passkeys |
| CPU | 60 minutes a day, and the app sleeps when idle | No quota |
| WebSockets | 5 at once | About 50,000 |

Free doesn't support custom domains, so switching to F1 removes the domain binding and its certificate, and switching to B1 creates them again. The app, its default host name and the DNS records stay. `Authentication__AppOrigin` and `Authentication__RelyingPartyId` follow the tier, because NoTiming refuses sign-in from any other origin. Passkeys enrolled on B1 work again after the next switch to B1.

If the app's outbound addresses change, the run summary lists the new ones for the Atlas access list.

## Setting up an environment

You need Owner on the subscription.

1. Run `az provider register --namespace Microsoft.KeyVault --wait`, once per subscription. Then create the group, identities and vault. The repository name is case-sensitive, and NoTiming's GitHub environments are `sta` and `prod`.

   ```bash
   az deployment sub create --location westeurope --template-file azure/bootstrap.bicep \
     --parameters project=notiming environment=sta \
       githubRepository=Not-Endurance/not-timing-system githubEnvironment=sta \
     --query properties.outputs
   ```

2. Save the three outputs as **variables** on the GitHub environment.
3. Give yourself `Key Vault Secrets Officer` on the vault, and add the secrets. For NoTiming they are `mongo-connection-string`, `authentication-code-secret` and `brevo-api-key`.
4. For a custom domain, create a CNAME from the app host to the default host, and a TXT record `asuid.<app host>` with the app's verification ID. A new app has no default host yet, so deploy it on F1 first. The `no-company.eu` zone is hosted at Namecheap, so these records are made by hand.
5. Run `azure/deploy.sh <project> <environment> --preview`, and then without `--preview`.

## Moving an existing app into its group

A move keeps the app, its default host name and its settings, so nothing needs to be redeployed. Do this between steps 3 and 5. The custom domain is down from step 1 here until the deploy finishes.

1. Remove the custom domain from the app, and delete its managed certificate. Azure can't move managed certificates.
2. Move the web app and its plan together.

   ```bash
   az resource move --destination-group rg-notiming-sta --ids <web app ID> <plan ID>
   ```

3. Compare the app's settings with `main.bicep` and the parameters file. Settings that only one environment has go in `extraSettings`. Never put a secret there.

Staging's old Application Insights stays in `NTS`. The template creates a new one, and the old one can be deleted when its history is no longer needed.

These steps are for a move within one subscription. Moving to another subscription in the same directory also needs `--destination-subscription-id`, and a target group without other App Service resources. A move can't cross directories.

### Production

`nts-warp-prod` isn't in the NoCompany subscription, so its move isn't settled. Before any deployment to production:

- Deploy a build that contains `NoTiming.Shell.dll`. The live app is older, and the template's startup command would stop it from starting.
- Create the CNAME and `asuid` records for `app.timing.no-company.eu`. Neither exists.
- Fill in the plan's name and tier in `prd.bicepparam`.

## Adding a project

Add `<project>/main.bicep` and a parameters file per environment, and run the setup above. A project in another repository needs `bootstrap.bicep`, `modules/` and `deploy.sh` too.
