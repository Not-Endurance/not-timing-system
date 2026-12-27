# Infrastructure

NoCompany's Azure resources live in one Entra directory. Each project gets one resource group per environment.

| Resource group | Holds |
|---|---|
| `rg-global` | Resources shared by every project. Today that's MongoDB Atlas, managed by hand. |
| `rg-<project>-sta` | A project's staging environment |
| `rg-<project>-prod` | A project's production environment |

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

- `bootstrap.bicep`: the resource group, identities, roles and Key Vault.
- `modules/`: building blocks that aren't specific to a project.
- `<project>/main.bicep`: what the project needs, with one `.bicepparam` file per environment.
- `setup.sh`: creates a new environment. A person runs it, and it calls `bootstrap.bicep` and `deploy.sh`.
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

Both workflows, and every app deploy, add the app's outbound addresses to the Atlas access list. Old addresses aren't removed. After running `deploy.sh` from a shell, the next app deploy adds them.

## Setting up an environment

You need Owner on the Azure subscription and admin access to the GitHub repository. Azure Cloud Shell is the easiest place to run it. The script checks that its tools are installed.

1. Run the script from a clone of the repository. For production, replace `sta` with `prod`.

   ```bash
   gh auth login
   azure/setup.sh notiming sta
   ```

   It creates the environment, saves the sign-in variables on the GitHub environment, and asks for the secrets. Secrets with a name ending in `-secret` get a random value instead. It shows a preview before it creates the web app. If it stops, run it again: it keeps what's already there.
2. Check the GitHub environment's `MONGO_CONNECTION_STRING`, `ATLAS_PUBLIC_KEY` and `ATLAS_PRIVATE_KEY` secrets and its `ATLAS_PROJECT_ID` variable. The connection string must be the same one you gave the script, because the migrations use it.
3. Deploy the app with its CD workflow. It also adds the app's addresses to the Atlas access list.
4. Create the two DNS records from the script's output, and run `azure/deploy.sh notiming sta`. On B1 it then binds the domain and creates the certificate. Azure can refuse a domain that another app still has, so remove it from the old app first.

Run steps 1 and 2 before the CD workflow runs for the first time. Otherwise the migrations run and the deploy fails.

When you copy a NoTiming database, copy its `changelog` collection too. Without it, the next deploy runs every migration again.

## Adding a project

Add `<project>/main.bicep` and a parameters file per environment, and run the setup above. A project in another repository needs `bootstrap.bicep`, `modules/` and the scripts too.
