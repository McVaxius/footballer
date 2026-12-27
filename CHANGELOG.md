2026-12-26 - 2.0.0.27 - Party member rows

- **Updated Main.** Party members appear as scrollable rows in Regular and Compact, with each member's details kept together. Privacy-hidden members show a lock row.

## 2026-12-04 - DTR commands (2.0.0.25)

- **Added DTR commands.** Use `/footballer dtron` or `/footballer dtroff` to show or hide this plugin's server info bar entry.

2026-11-28 - 2.0.0.23 - Backdrop resource cleanup

- **Fixed backdrop cleanup.** Footballer releases its backdrop while interface fonts load or fail to load.

2026-11-28 - 2.0.0.22 - Shared UI update

- Use the finalized AethertekUI 0.3.7 release for on-demand fonts and backdrops.

2026-11-27 - 2.0.0.21 - End the UI memory pilot

- Turn off the temporary memory profiling logs after the Linux window test.
- Keep on-demand UI resources and the font atlas fix.

2026-11-27 - 2.0.0.20 - Footballer first-open crash fix

- Preserve the font atlas texture references when releasing rasterization inputs after loading fonts.
- Keep Footballer's on-demand font loading and memory diagnostics.

2026-11-27 - 2.0.0.19 - Footballer startup fix

- Fix plugin startup and first-open guidance when Footballer's window resources have yet to load.
- Keep server info bar and toast translations available with Footballer windows closed.

2026-11-27 - 2.0.0.18 - UI memory pilot

- Load fonts and backdrop resources when Footballer windows need them and release them when the windows close.
- Keep the selected language, window typography, and background settings across resource changes.
- Log atlas sizes, resource transitions, and process memory for the Footballer pilot.

2026-11-22 - 2.0.0.17 - Bundled UI fonts for Wine

- Load bundled UI fonts when opening plugin windows on Windows and Wine.

2026-11-12 - 2.0.0.16 - Highlight contrast

- Add a saved Highlight contrast control in Appearance and the Colour menu, defaulting to 50%, with translated captions and help.

2026-11-09 - 2.0.0.15 - Shared UI library update

- Update shared text controls and glass rendering to the reviewed AethertekUI 0.3.1 baseline.
- The shared-library rollout to other existing plugins is in progress.

2026-10-29 - 2.0.0.14 - Background glass and window controls

- Add saved styled/native UI and movement/resize lock controls in Settings, the titlebar and commands.
- Add Background-only Glasswork blur with independent tint and Frost, Waves, three Lights effects, image backgrounds and native Browse. Keep foreground controls and complete-window opacity intact, including each titlebar popup owner's fade.
- Add the shared screenshot-pause control to Colour and Transparency, defaulting off, and translate the new controls in all fifteen catalogs.
- Align the root release feed version, download links and preview image URL with 2.0.0.14 so normal CI preview packaging validates the current release.

2026-10-26 - 2.0.0.13 - Shared material appearance

- Add Glassmorphism, Spatial and Cyberpunk alongside Auto, Picker and LCARS across Main, Settings, character cards, diagnostics and appearance popups while retaining the original font roles and native actions.
- Add independent material palettes, per-colour/current-palette resets, four LCARS colour choices and three Glass wave colours with default-on animation and adjustable speed. Translate the shared controls in all fifteen catalogs.
- Preserve the existing party, privacy, capture, portrait and configuration behavior and all saved geometry.

2026-10-23 - Optional LCARS appearance

- Add LCARS after Auto and Picker, with segmented rails, framed character cards, settings headings and outlined actions. Retain the existing party, privacy, capture and debug controls.
- Add optional UI tones, muted by default, with one saved setting shared by Appearance and the native speaker shortcut. Bind the existing Krangle action to the titlebar and retain all original title actions.
- Translate the LCARS controls in all fifteen supported languages and pin the existing published AethertekUI baseline. Keep release versions and client deployment unchanged.

2026-10-20 - Independent UI colours

- Add Auto and Picker colour choices in the native Colour popup and Appearance settings. Auto preserves the existing theme; Picker saves independent Background, Controls and Text choices through the existing configuration.
- Retain picker colours when returning to Auto, existing language and opacity controls, and native window identities.

2026-10-18 - Keep previews in the existing release feeds

- Add ImageUrls to the existing project manifest and root repo.json, and validate them against the normal release assets. Keep the established repository URLs and plugin version 2.0.0.9.
- Remove the separate release-feed publishing path and temporary preview-test release mode. Publish numbered PNGs alongside the normal plugin ZIP and manifest.

2026-10-18 - Previewtek release images

- Render a 730 x 380 diagnostic PNG from the checked-out Footballer theme using AethertekUI's software renderer, with fabricated data and a visible version/build identifier. Keep the fixture outside the game plugin.
- Validate numbered previews, carry matching ImageUrls and download links into the ZIP manifest, release manifest and generated repo.json, and upload images before publishing the feed.
- Add an isolated preview_test dispatch on previewtek-footballer using preview-v<version>-<run_id> prereleases; retain plugin version 2.0.0.9.

2026-10-11 - Native titlebar status (I536)

- Show capture progress and current enablement/privacy state in native main and settings titles. Keep concise state and available numeric progress when detailed wording is off; hover retains full details.
- Add saved Show titlebar status and Detailed titlebar status controls in Appearance, both enabled by default. Preserve native window identities, geometry and title actions.
- Use the packaged plugin icon in settings and auxiliary titlebars. Translate the new controls and status labels in every supported language.

2026-10-11 - Appearance titlebar shortcuts (I532)

- Move Main's language, compact and transparency shortcuts into the native titlebar and add a colour palette shortcut. Other titled windows expose the same actions; retained Appearance settings and main-control visibility choices use the existing save path.
- Preserve existing title actions, window identities, geometry, complete-window opacity and release version. Popup ownership and collapsed-window actions remain subject to native and game verification.

2026-10-10 - Compact defaults and main appearance controls (I521)

- Apply Compact on once, with main Compact and Transparency controls hidden. Keep density, transparency and independent visibility choices in Appearance settings; preserve later choices, opacity, automation and unknown saved fields. Advance the release from 2.0.0.5 to 2.0.0.6.

2026-10-09 - Separate XA Slave log-tools shortcut (I512)


- Add Open XA Slave log tools beside the existing manual support exporter when XA Slave is loaded. The new action opens Utility > XA Mods only; preserve the Copy / ZIP button, its handler and cap warning. No automatic cleanup, provider loading or settings changes.

2026-10-09 - Manual Dalamud support log export (I506)

- Add Copy / ZIP Dalamud log and Open Export Folder to the existing settings/support interface. At 100 MiB or above, warn that logging may have stopped and recent activity may be missing; require another explicit click to export. Exports stay local and can be shared or removed manually. Preserve saved settings and release versions.

2026-10-08 - Dedicated Window appearance settings (I505)

- Move colour, language, compact mode and transparency controls into their own settings tab or sidebar page. Retain the existing controls, native IDs, saved preferences and actions; keep normal settings visible without an appearance block above them. Versions and client configuration are unchanged. Local build checks and game visual acceptance are recorded separately in the selected task checkpoint.

2026-10-08 - GitHub Actions shared-library repair

- Build against published AethertekUI main so current shared APIs are available. Retain repository-specific read-only SSH deploy keys, which do not expire, and disabled credential persistence. Publish library APIs before consumer changes.

2026-10-07 - Packaged image branding and operator guidance (I500/I497/I499)

- Use the existing packaged icon in Main branding/titlebars with aspect-ratio fitting and a stable reserved box. Preserve native titlebar controls, saved geometry, motion and complete-window opacity. Copy the original icon beside direct and packaged DLLs as icon.png while retaining the nested images copy.
- Refresh concise README guidance for appearance, focus fade, titlebar shortcuts and this plugin's existing setup/automation controls.
- Probe the optional Hindi menu caption once per existing font generation. Disable only that choice with an ASCII caption when unavailable; retain selected-catalog checks and show explicit ASCII Hindi failure status with a saved Use English action (I499).

# Changelog

## Unreleased - Button sizing (I491)

- Use font-aware Toolbar sizing for ordinary buttons and reduce main action heights to their full text and icon content. Preserve the current action text scale, native IDs/actions, requested widths and small/dense controls.
- Current Debug/x64 compilation passes. Final actual-product native checks pass 4290 assertions across 32 focused scenes and 80 pointer activations, with integer exit 0 in all 2 routes. Coverage uses English/Hindi captions, original exercised font roles, both densities, 100/150 percent scale and enlarged text; game/GPU acceptance remains separate.

## Unreleased - CJK atlas construction

- Request a 4096 x 4096 managed atlas and merge one bundled Noto CJK face per font role for the selected language, including Simplified and Traditional Chinese aliases. Preserve existing font sizes, glyph ranges, Windows and symbol fonts, and font lifecycle.

## Unreleased - Native titlebar shortcuts

- Add Settings, Footballer enabled, Refresh party and Refresh Lodestone shortcuts to the native main titlebar. Keep all body controls and reuse the current refresh guard and party snapshot.
- Reserve title and button space before window motion and keep custom title text clear of native buttons.
- Validate the current Debug/x64 build through the unchanged launcher: zero warnings and errors. Focused English installed-host checks pass 535 assertions and 28 native title/body pointer presses across both densities and 100/150 percent scales, including collapsed shortcuts, fresh refresh admission and exact save/feedback. Managed-icon, GPU and game acceptance remain pending.

## Unreleased - Community invite

- Update the existing Discord community button and current README link to https://discord.gg/ac6gjDvR8R.

## 2026-10-06 - Actions dependency revision

- Pin the existing AethertekUI checkout to published revision `6c193cf06ac67f954c549cafc2033ac0efdd630a`, which includes the Hindi text host required by this plugin. The preceding Actions run checked out the library before those APIs were published; local compilation alone did not establish runner compatibility.

## 2026-10-06 - Hindi text rendering

- Add all 478 Hindi catalog entries alongside the fourteen existing languages, retaining saved locale positions, native controls and opaque profile/service values. Route visible Hindi text, captions and editable values through Windows text shaping while preserving existing font roles and merges. Keep authored game-rendered DTR and toast text in English for Hindi. The Debug x64 build passes without warnings or errors; the focused Footballer/Dheacon probe passes 6,614 assertions with exact current library/resource bytes. Game, GPU, managed-host and IME acceptance remain separate.

## 2026-10-06 - Window appearance and transparency

- Add Window appearance settings for colour, compact mode, UI language and independent main-header visibility, plus a main transparency toggle. Persist 100% normal opacity and automatic 50% unfocused opacity after 10 seconds through existing configuration, applying opacity once after the accepted native minimize/corner restore on Main, Settings and font status. Retain preview controls, image tints, saved placement and original language/compact identities. Translate new settings in all fourteen catalogs. The unchanged local launcher builds successfully with zero warnings and errors. Native appearance/persistence checks and game acceptance remain pending.

## 2026-10-05 - Main typography and header links

- Match the approved title, subtitle and regular character-name sizing with local window-font scaling, retaining the original font atlas and restoring the caller's scale.
- Align header footprint proportions, Main insets, toolbar baselines, Scaling field and help artwork, section gaps and compact card identity rows with the approved reference while preserving complete native cards and scrolling.
- Restore brighter job details, the approved palette/language fields and coloured Ko-fi/Discord link artwork, preserving native identities and existing actions and save callbacks.

## 2026-10-05 - Rounded outer chrome and native minimize

- Draw rounded Main and Settings decorations for owned platform viewports as well as ordinary native windows, retaining original title controls, scrolling, layout, identities and actions.
- Animate the existing native collapse and restore controls while preserving expanded geometry and managed constraints; retain native behavior when motion is disabled.
- Apply the same rounded chrome and native minimize lifecycle to font loading and coverage-error status under the selected theme, preserving the existing status ID and font behavior.

## 2026-10-05 - Settings paragraph sizing

- Wrap explanatory Settings paragraphs to the visible native pane after horizontal content expands, retaining single-line controls, original identities and horizontal access to wider content.
- Restore the approved Ko-fi Heart artwork while retaining the existing action and native identity.

## 2026-10-04 - UI feedback follow-up

- Restore the current assembly version in the main native title bar while retaining its window identity and close/collapse controls.
- Measure character-card names to retain single-line identity labels and allow horizontal access to wider retained Settings controls.
- Size the main Scaling field for its actual percentage and native arrow, and reflow its complete translated label/field/help group together in the approved order.
- Retain four regular cards at the default width after narrow-window use, apply the intended card padding and align job details beneath character names. Keep the additional footwear preference after the primary toolbar actions.
- Restore the approved toolbar Power, footprint, Group, Link and footwear artwork, measuring each complete translated control for reflow while retaining its native identity and action.
- Keep translated field labels on one line above readable native editors, removing hidden English-label width while preserving control identities and existing zero-step numeric defaults.
- Preserve raw padded values, names, terminal newlines and multiline details in displayed service-message templates; allow empty arguments and translate the traced nested status wrappers at the display boundary.
- Add Vietnamese, Brazilian Portuguese, Indonesian, Polish and Turkish alongside the original languages, covering displayed service and diagnostic messages.
- Localize sourced self/row/world fallbacks and capture-stage labels while retaining native schema values and complete raw exception details, including separator-like text. Match refresh progress with its integer grammar so the self suffix stays with the character label.
- Keep lookup exception notes raw using their producer metadata and update displayed capture guidance to the current translated action names; log and copied-report text stays intact.

## 2026-10-03 - Translation encoding repair

- Restore the original authored nine-language resources after a Windows PowerShell pipe replaced native characters and punctuation with question marks. Correct seven damaged punctuation keys to match their displayed text.
- Merge the installed Segoe UI Symbol face into managed font roles, correct the verified Korean CJK face, include English fallback/support glyphs in the ranges and identify the role in missing-glyph diagnostics. Font files stay on the host.

## 2026-10-03 - Compact appearance

- Added the approved compact presentation with a header C checkbox and localized Compact mode setting, saved through existing configuration without changing its version.
- Shared density across all windows; retained readable body typography, native actions, saved widths and independent status colours.
- The main header displays the actual assembly version; its separate read-only AethertekUI Actions credential is now provisioned.


## 2026-10-02 - Build and release repair

- Pin GitHub builds to SDK 10.0.201 and pass the downloaded Dalamud library path. Restore and build plugin projects with matching configuration, platform and runtime; stop on restore failure.
- Keep build tokens read-only and release writes in a separate job. Use packaged manifest versions for untagged releases.
- Checkout private AethertekUI as a sibling using AETHERTEKUI_DEPLOY_KEY. Its consumer-specific read-only credential remains a CI prerequisite.
- Local launchers build the plugin directly in the pinned environment and return its exit status.

## 2026-10-02

- Adopted the approved Footballer main-window layout with native chrome, rose vector branding, a responsive toolbar, capture/privacy counts, and one saved feet preview per character card.
- Added **Without footwear** to the main toolbar using the existing saved preference and preview-only removal handler; retained the Settings control.
- Added shared colour/language selectors, relative whole-theme colours, nine embedded language resources, locale formatting and managed Segoe/CJK fonts with explicit readiness checks.
- Preserved native IDs, capture/privacy behavior, commands, window positioning and retained Settings/debug layouts. Logs, copied reports and raw diagnostic data remain in their original form.
- Updated the local batch launcher to build the plugin project with the pinned AethertekUI environment and packaging disabled. Versions remain Footballer 0.0.1.3, configuration 4 and AethertekUI 0.3.0.

## 2026-10-01

- Build only the plugin project in GitHub Actions so test and regression projects do not block production artifacts.

## 2026-07-25

- Split the normal-mode toolbar into clear primary and secondary workflow rows.
- Added an always-visible party-feet refresh status and contextual guidance for disabled, solo, and uncaptured states.
- Disabled refresh and preview-scaling controls while the sequential party capture queue is active so the running queue cannot be reset.
- Added compact foot status to normal showcase cards and actionable missing-preview guidance.
- Kept debug/research surfaces, services, privacy gates, configuration, and data behavior unchanged.

## 2026-04-09

- Added a saved CharacterInspect preview-scaling selector in the main window plus an open-time guidance toast so capture math can match preview window UI scaling from 60% to 200%.
- Added an optional one-shot auto-refresh-on-showcase-open setting in the Footballer settings window.
- Added a saved main-window `Krangle Names` / `Un-Krangle` toggle so Footballer no longer pre-krangles all user-facing labels by default.
- Updated the main window, config window, chat/status text, manifests, and README so the saved krangle preference is reflected consistently.

## 2026-04-08

- Hid the raw CharacterInspect and BannerParty research surfaces behind `/footballer debug` instead of leaving them in the normal main-window path.
- Removed the normal-window frame-by-frame inspect and portrait research polling; debug snapshots now refresh only on demand.
- Added a queued CharacterInspect side-angle pose preset so inspect requests can land back on the previously working rotation before capture.
- Replaced the single-slot barefoot attempt with a preview-only CharacterInspect multi-seam feet clear and redraw path so `Without footwear` can drive the inspect item, model, draw-data, and live preview seams together.
- Reworked the main window around the normal flow: `Inspect`, then `Capture Current Preview`, with the accepted `65 / 20` crop profile kept as the stored default.
- Updated manifests, README, and plugin status text to reflect preview-only barefoot mode plus hidden debug research surfaces.
- Removed the approved-foot-asset packaging path and updated the live showcase/config text to point at direct CharacterInspect research instead.
- Added Inspect buttons plus a live CharacterInspect/inspect-side CharaView research section so the next foot-capture work can come from the character themselves.
- Kept the foot side honest by reporting direct-capture readiness/status instead of pretending bundled art is the intended runtime path.
- Added the first live party-foot showcase cards with bundled local image rendering.
- Added cached Lodestone face thumbnails next to showcase cards when privacy and config allow it.
- Added the Footballer-local KrangleService and applied krangled labels to the live UI, reports, and Lodestone warning logs.
- Updated manifests, README, and plugin status text to reflect the live showcase phase instead of the earlier shell-only wording.
- Corrected shell metadata to `McVaxius` in `footballer.json` and `repo.json`.
- Clarified the Footballer UI so it explicitly separates live shell controls from future research/default toggles.
- Updated the README to document what is live today versus what is still unimplemented.
- Fixed the stale scaffold leftovers that still referenced the wrong earlier shell history.

## 2026-04-07

- Bootstrapped the `Footballer` repository shell.
- Added the Dalamud project, solution, plugin manifest, windows, and DTR/Ko-fi baseline.
- Added icon assets and the initial README shell.
