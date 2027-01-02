<!-- design-system guide: copied at version 1.0.1 by node scripts/design-system.mjs guide; do not edit -->
# Changelog

One entry per version of `Digiverse.DesignSystem.Theme` and `Digiverse.DesignSystem.Components`, which always share their version. While the version is `0.y.z`, a minor may break.

## 1.0.1 (2026-12-21)

- Published on nuget.org; MIT licence; package README.
- Consumers restore from nuget.org with no token, no `nuget.config` and no secret; GitHub Packages stays as a secondary feed.
- The packages no longer name the (private) repository.

## 1.0.0 (2026-12-20)

The first version.

- **Tokens**: the Digiverse token set (`tokens/tokens.json`), generated into `--dv-` CSS custom properties for light and dark (`digiverse-tokens.css`) and C# constants (`DigiverseTokens`); a token set that misses WCAG AA contrast does not generate.
- **Theme** (`Digiverse.DesignSystem.Theme`): `AddDigiverseDesignSystem()`, the generated MudBlazor theme, `DigiverseThemeProvider`, light, dark and the system's mode with `DvModeToggle` (the choice kept, applied before the first paint by the boot script), run-time tenant theming through `IDigiverseThemeState.SetTenantTheme` (primary colour, logo address and name, validated), `DvLogo`, and `DigiverseContrast`.
- **Components** (`Digiverse.DesignSystem.Components`): `DvAppShell`, the application shell with top bar, navigation and responsive drawer, its texts in English, Dutch and French.
- **Adoption**: the adoption guide (`docs/adoption-guide.md`); packages published to GitHub Packages by the `publish` workflow.
- **Package docs**: both packages carry the adoption guide and this changelog at the package root, as `adoption-guide.md` and `CHANGELOG.md` (not content files: nothing is copied into a consuming project).
- Depends on MudBlazor `[9.5.0, 10.0.0)`.
