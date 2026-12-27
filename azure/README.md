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

The app and vault names are also host names, and Azure requires both to be unique across all customers. NoTiming's Judge and Ui settings contain them: staging uses `app-notiming-sta.azurewebsites.net`, which works on both tiers, and production uses `app.timing.no-company.eu`.

## Files

- `bootstrap.bicep`: the resource group, identities, roles and Key Vault. A person runs it once per environment.
- `modules/`: building blocks that aren't specific to a project.
- `<project>/main.bicep`: what the project needs, with one `.bicepparam` file per environment.
- `deploy.sh`: checks the live app, then deploys the template. The workflows run it, and it also works from a signed-in shell.

`deploy.sh` stops before changing anything if the deployment would delete an app setting, a secret is missing from the vault, or production's passkey relying-party ID would change.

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

You need Owner on the subscription. Azure Cloud Shell has every tool you need. These steps use NoTiming staging. For production, use `prd`, with `prod` as the GitHub environment.

1. Run `az provider register --namespace Microsoft.KeyVault --wait`, once per subscription. Then create the group, identities and vault. The repository name is case-sensitive.

   ```bash
   az deployment sub create --location westeurope --template-file azure/bootstrap.bicep \
     --parameters project=notiming environment=sta \
       githubRepository=Not-Endurance/not-timing-system githubEnvironment=sta \
     --query properties.outputs
   ```

2. Save the three outputs as **variables** on the GitHub environment.
3. Give yourself `Key Vault Secrets Officer` on the vault, and add the secrets. For NoTiming they are `mongo-connection-string`, `authentication-code-secret` and `brevo-api-key`. The connection string must match `MONGO_CONNECTION_STRING` in the GitHub environment, which the migrations use.
4. Run `azure/deploy.sh notiming sta --preview`, and then without `--preview`. The app starts on its default host, without the custom domain.
5. Add the outbound addresses from the output to the Atlas access list.
6. Deploy the app with its CD workflow.
7. Create the two DNS records from the output, and run `deploy.sh` again. On B1 it then binds the domain and creates the certificate. Azure can refuse a domain that another app still has, so remove it from the old app first.

The CD workflows deploy to these apps, so run steps 1 to 5 before the workflows run for the first time. Otherwise the migrations run and the deploy fails.

When you copy a NoTiming database, copy its `changelog` collection too. Without it, the next deploy runs every migration again.

## Adding a project

Add `<project>/main.bicep` and a parameters file per environment, and run the setup above. A project in another repository needs `bootstrap.bicep`, `modules/` and `deploy.sh` too.
