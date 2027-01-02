<!-- design-system guide: copied at version 1.0.1 by node scripts/design-system.mjs guide; do not edit -->
# Adoption guide: the Digiverse design system

This guide is for whoever applies the Digiverse design system to a Blazor application, usually an agent of the spec-driven kit on a port or a new website. It is versioned with the packages `Digiverse.DesignSystem.Theme` and `Digiverse.DesignSystem.Components` and attached to each release, next to the token CSS. Each package also carries this guide and the changelog at its root, as `adoption-guide.md` and `CHANGELOG.md`, so the guide of the pinned version can be read from the restored package. It holds no colour or token value: the gallery's token pages (`/tokens/color`, `/tokens/typography`, `/tokens/layout`) show them.

## 1. Adopt

Follow these steps in order. An application that follows them to the letter builds with warnings as errors.

1. **Package source.** The packages are on nuget.org (from version 1.0.1). Nothing to configure: no `nuget.config`, no token and no secret; the default nuget.org source restores them.

   *Secondary feed.* The packages are also pushed to GitHub Packages. Only an application that must restore from there adds the feed to its `nuget.config`, with the credentials read from the environment variable `DV_PACKAGES_TOKEN` (a GitHub token with `read:packages`):

   ```xml
   <?xml version="1.0" encoding="utf-8"?>
   <configuration>
     <packageSources>
       <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
       <add key="digiverse" value="https://nuget.pkg.github.com/geobarteam/index.json" />
     </packageSources>
     <packageSourceCredentials>
       <digiverse>
         <add key="Username" value="digiverse" />
         <add key="ClearTextPassword" value="%DV_PACKAGES_TOKEN%" />
       </digiverse>
     </packageSourceCredentials>
   </configuration>
   ```

   The token is a personal access token (classic) with the `read:packages` scope: GitHub Packages' NuGet feed does not take fine-grained tokens. The file holds only the variable's name, never the token. On a developer's machine `DV_PACKAGES_TOKEN` is set once in the user's environment; in a build pipeline or an unattended kit job it comes from that pipeline's or job's secrets.

2. **Package reference.** Reference `Digiverse.DesignSystem.Components`; it brings `Digiverse.DesignSystem.Theme` and MudBlazor. An application that wants only the theme references `Digiverse.DesignSystem.Theme`. The application does not reference MudBlazor itself.

   ```xml
   <PackageReference Include="Digiverse.DesignSystem.Components" Version="1.0.1" />
   ```

3. **`Program.cs`, one call:**

   ```csharp
   builder.Services.AddDigiverseDesignSystem();
   ```

4. **The host page** (`wwwroot/index.html`, or `App.razor` for a Blazor Web App), in its `head` and in this order:

   ```html
   <script src="_content/Digiverse.DesignSystem.Theme/js/digiverse-theme-boot.js"></script>
   <link href="_content/MudBlazor/MudBlazor.min.css" rel="stylesheet" />
   <link href="_content/Digiverse.DesignSystem.Theme/css/digiverse.css" rel="stylesheet" />
   <link href="_content/Digiverse.DesignSystem.Components/css/digiverse-components.css" rel="stylesheet" />
   <script src="_content/MudBlazor/MudBlazor.min.js"></script>
   ```

   The boot script is plain, not deferred: it applies the user's stored light or dark choice before anything is painted.

5. **`_Imports.razor`:**

   ```razor
   @using MudBlazor
   @using Digiverse.DesignSystem.Theme
   @using Digiverse.DesignSystem.Components
   ```

6. **The layout:** one `DigiverseThemeProvider` around the `DvAppShell`, which holds the page:

   ```razor
   <DigiverseThemeProvider>
       <DvAppShell NavItems="navItems">@Body</DvAppShell>
   </DigiverseThemeProvider>
   ```

   `DigiverseThemeProvider` brings MudBlazor's theme, popover, dialog and snackbar providers; there is one per application, and a second one throws. `DvAppShell` shows `DvLogo` and `DvModeToggle` (light, dark or the system's mode) in its top bar.

7. **Multi-tenant:** call `IDigiverseThemeState.SetTenantTheme(...)` with the tenant's primary colour, logo address and name when the tenant is known; `SetTenantTheme(null)` restores the Digiverse default. A value that fails the safety rules is dropped and reported in the result, and the default stays.

A static website takes only `digiverse-tokens.css` (attached to each release) and uses its `--dv-` properties.

## 2. Use the MudBlazor controls the house way

What to use for what. The components named here that do not exist yet in this version arrive in later versions of the packages.

| Need | Use | Not |
|---|---|---|
| The application's frame: top bar, navigation, logo, mode toggle | `DvAppShell` inside `DigiverseThemeProvider` | a layout of its own with `MudLayout`, `MudAppBar` and `MudDrawer` |
| The logo and the product or tenant name | `DvLogo` (the shell shows it) | an `img` of its own |
| Light, dark or the system's mode | `DvModeToggle` (the shell shows it) | a toggle of its own, or MudBlazor's `IsDarkMode` set by hand |
| Who is signed in, sign in and sign out | `DvUserMenu`, through the shell's `User`, `UserMenuItems`, `SignInHref` and `OnSignOut` | a `MudMenu` of its own in the top bar |
| Switching between the user's tenants | `DvTenantSwitch`, through the shell's `Tenants`, `CurrentTenantId` and `OnTenantSelected`; the application answers the callback and calls `SetTenantTheme` | a select of its own in the top bar |
| A page's title, breadcrumbs, page actions | `DvPageHeader` | a `MudText` `h1` of its own |
| The main action of a page or a form (one per view) | `MudButton` `Variant.Filled`, `Color.Primary` (in a form: `DvFormActions`) | a second filled button beside it |
| A secondary action | `MudButton` `Variant.Outlined`, `Color.Primary` | a filled button |
| Cancel, back, a minor action | `MudButton` `Variant.Text` | a filled or outlined button |
| A destructive action | `MudButton` `Variant.Filled`, `Color.Error`, confirmed through MudBlazor's message box | a delete without confirmation |
| A panel or card | `MudPaper` or `MudCard` with `Outlined="true"` and `Elevation="0"` | an elevation above 0 in page content |
| A list of records | `DvDataTable` | `MudTable` or `MudDataGrid` set up per page |
| Nothing to show | `DvEmptyState` | a bare "No items" text |
| A form | `EditForm`, `DvFormSection`, MudBlazor fields `Variant.Outlined` with a `Label` and bound with `For`, `DvValidationSummary`, `DvFormActions` | placeholder text as the only label |
| A status of a record | `MudChip` `Size.Small` in the status colour | a coloured text |
| A message on the page | `MudAlert` with its severity | a hand-styled box |
| Feedback after an action | MudBlazor's snackbar service | an alert that stays |
| A question or a short task over the page | MudBlazor's dialog service | a new page for a two-field task |
| Icons | MudBlazor's `Icons.Material.Outlined` | an icon font |
| Colours, spacing, radius | the theme's colours (`Color.*`) and the `--dv-` properties | a colour literal, an own `MudTheme` or theme provider |
| Selectors in the application's tests | the components' `data-dv` and `data-dv-part` hooks | CSS classes |

## 3. From existing markup

Per legacy construct, its design-system form. Written for Bootstrap (Bootstrap 3, the markup of the first port).

| Legacy | Design system |
|---|---|
| The Bootstrap stylesheet, theme and icon-font links | the host-page lines of section 1, step 4 |
| The hand-written navbar layout (`.navbar`, a side menu) | `DvAppShell`; application menus (search, project switch, language) in its `TopBarContent` slot |
| The brand image in the navbar | `DvLogo`, shown by the shell |
| A light or dark switch of its own | `DvModeToggle`, shown by the shell |
| A user dropdown or a "Log out" link in the navbar | `DvUserMenu`, shown by the shell from its `User` and `OnSignOut` |
| A tenant or organisation picker in the navbar | `DvTenantSwitch`, shown by the shell from its `Tenants` |
| `.page-header` | `DvPageHeader` |
| `.panel` | an outlined `MudPaper` (`Outlined="true"`, `Elevation="0"`) |
| `table.table` with `.pagination` | `DvDataTable` |
| `.form-group` and `.form-control` | MudBlazor fields (`Variant.Outlined`, a `Label`, bound with `For`) in a `DvFormSection` |
| The form's buttons | `DvFormActions` |
| `.alert-*` | `MudAlert` with its severity |
| `.label-*` and `.badge` | `MudChip` `Size.Small` |
| `.btn-*` | `MudButton` as the button rows of section 2 |
| `.modal` | MudBlazor's dialog service |
| Font Awesome and glyphicons | `Icons.Material.Outlined` |
| select2 | `MudSelect` or `MudAutocomplete` |
| A date picker | `MudDatePicker` |
| dropzone | `MudFileUpload` |
| An e-mail code sign-in page | `DvSignIn` |
| A rich-text editor | not covered: the application keeps its own |

## 4. Existing websites

Convert page by page.

1. First the packages, the one call, the host-page lines, the provider and the shell (section 1).
2. The legacy stylesheet stays linked until its last page is converted; then it and its files are removed.
3. Where a legacy rule clashes with the theme on a page not yet converted, the page is converted, not patched.
4. An application already on MudBlazor removes its own MudBlazor package reference (it now comes through the design system, so its MudBlazor version must lie in the theme's range, 9.5.0 up to but not including 10.0.0), replaces its own MudBlazor registration with `AddDigiverseDesignSystem()`, removes its own theme and its MudBlazor theme, popover, dialog and snackbar providers, and keeps its MudBlazor markup, then brings it to section 2.
5. A page rendered statically on the server, without interactivity, gets the token CSS only (`digiverse-tokens.css`), as the static website does.
