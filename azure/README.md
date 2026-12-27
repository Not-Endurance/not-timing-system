# Infrastructure

NoCompany's Azure resources live in one Entra directory. Each project has its own repository, and gets one resource group per environment.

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

- `connect-github.sh` and `provisioner.bicep`: let GitHub create environments. A person runs the script once per repository.
- `bootstrap.bicep`: an environment's resource group, identities, roles and Key Vault.
- `modules/`: building blocks that are the same in every project.
- `project.json`: the project's name, which every resource name contains. It's the only place that sets it.
- `main.bicep`: what the project needs, with one `.bicepparam` file per environment.
- `add-secrets.sh`: copies secrets from the GitHub environment to the Key Vault.
- `deploy.sh`: checks the live app, then deploys the template. The workflows run it, and it also works from a signed-in shell.

`deploy.sh` stops before changing anything if the deployment would delete an app setting, a secret is missing from the vault, or production's passkey relying-party ID would change.

## Daily use

| Workflow | Use |
|---|---|
| **Create environment** | Creates an environment. Also updates its secrets when they change on GitHub. |
| **Staging tier** | Switches staging between `F1` and `B1`. |
| **Infrastructure** | Previews or applies the template. It keeps staging's current tier. |

GitHub lists a manual workflow only when its file is on the repository's default branch.

### Staging on Free

Staging normally runs on F1. Switch to B1 to test passkeys, and back when you're done.

| | F1 | B1 |
|---|---|---|
| Address | Default `azurewebsites.net` host only | `app.sta.timing.no-company.eu` too |
| Sign-in | Emailed codes | Emailed codes and passkeys |
| CPU | 60 minutes a day, and the app sleeps when idle | No quota |
| WebSockets | 5 at once | About 50,000 |

Free doesn't support custom domains, so switching to F1 removes the domain binding and its certificate, and switching to B1 creates them again. The app, its default host name and the DNS records stay. `Authentication__AppOrigin` and `Authentication__RelyingPartyId` follow the tier, because NoTiming refuses sign-in from any other origin. Passkeys enrolled on B1 work again after the next switch to B1.

**Staging tier**, **Infrastructure** and every app deploy add the app's outbound addresses to the Atlas access list. Old addresses aren't removed. After running `deploy.sh` from a shell, the next app deploy adds them.

Brevo's list isn't updated automatically. **Staging tier** and **Infrastructure** show the current addresses in their summary, so compare them when emails stop arriving. Azure shares these addresses between customers, so the list doesn't identify this app alone.

## Connecting GitHub to Azure

Once per repository, an Owner of the Azure subscription runs this from a clone, for example in Azure Cloud Shell:

```bash
gh auth login
azure/connect-github.sh
```

GitHub can't give itself access to Azure, so this step can't be a workflow. It creates the identity `id-provisioner` in `rg-global`, which can create resources in the whole subscription. These limits apply:

- Only the GitHub environment `infrastructure` can use it. Each run needs the approval of the person who ran the script, and only `master` and `develop` are allowed.
- To also limit who can start the workflow, add a policy for it under the repository's **Settings → Actions → Policies**. Without one, anyone with write access can start it, but not approve it.
- It can grant only the two roles that an environment needs, and only to identities.

## Creating an environment

1. On the GitHub environment (`sta` or `prod`), set the secrets `MONGO_CONNECTION_STRING`, `BREVO_API_KEY`, `ATLAS_PUBLIC_KEY` and `ATLAS_PRIVATE_KEY`, and the variable `ATLAS_PROJECT_ID`.
2. Run **Create environment**, and approve it. If it stops, fix what it names and run it again: it keeps what's already there. The code secret is generated, so nobody has to provide it.
3. Add the variable `AZURE_CLIENT_ID` to the GitHub environment, with the value from the summary of step 2. It's an ID, not a secret, and it's needed once per environment. The app deploy can't sign in to Azure without it.
4. Deploy the app with its CD workflow. It also adds the app's addresses to the Atlas access list.
5. If Brevo blocks API calls from unknown addresses, paste the address list from the summary of step 2 into Brevo, under **Settings → Security → Authorized IPs → Authorize IP addresses → Paste list**. Brevo has no API for this. Without it, sign-in emails aren't sent.
6. Create the two DNS records from the summary of step 2. Then run **Infrastructure** for production, or **Staging tier** with B1 for staging. That binds the domain and creates the certificate. Azure can refuse a domain that another app still has, so remove it from the old app first.

The CD workflow fails until step 3 is done.

When you copy a NoTiming database, copy its `changelog` collection too. Without it, the next deploy runs every migration again.

## Adding a project

A new project gets its own repository, with the same structure as this one:

1. Copy `azure/` and the workflows that use it.
2. Set the name in `project.json`.
3. Adjust `main.bicep`, the parameter files, and the secrets in the **Create environment** workflow.
4. Run `connect-github.sh` from the new repository. It reuses the same Azure identity.
