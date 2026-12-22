# Wizard Chess launcher art

![Wizard Chess](Logo.svg)

- [Logo.svg](Logo.svg): transparent vector logo in the game's own title font, fire over ice. Drawn by `tools/draw-logos.mjs` in the launcher repository. Cinzel Decorative is outlined, so no font is needed; it is under the SIL Open Font License.
- [Poster.jpg](Poster.jpg): library cover. The title screen artwork with soft edges, so wide launcher windows never show a hard border.
- `screenshot-*.png`: captured from the running game with `PlaytestCapture` at 1920x1080 and scaled to 1600x900.

The launcher copies these files with `npm run import-art -- .. wizard-chess`.
