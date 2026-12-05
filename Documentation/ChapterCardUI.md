# Chapter card UI

The chapter selector is implemented in `Assets/Tapasya/UI/MainMenu/MainMenu.uxml` with its own `ChapterCards.uss`, loaded after the shared main-menu stylesheet. The existing `MainMenuController` button names, navigation, focus, and loading behavior are preserved. Chapter 2 remains disabled; the unlock message is presentation only and does not add a progression system.

Art assets:
- `Assets/Tapasya/UI/MainMenu/ChapterAshram.png`
- `Assets/Tapasya/UI/MainMenu/ChapterTapasya.png`

Generated with the built-in image generation tool. Shared prompt: "Create a landscape 4:3 cinematic realistic game chapter card illustration for Tapasya. [subject] Deep forest greens, antique gold highlights, painterly realistic detail matching premium Indian mythology game concept art. Environment only, no people, no text, no letters, no UI, no borders. Strong scene readability at thumbnail size."

Ashram subject: "An ancient Indian forest ashram: humble thatched huts, stone steps, banyan tree, warm dawn sunlight, lush sacred jungle."

Tapasya subject: "A sacred Himalayan forest clearing: small stone havan altar with orange fire, trident beside it, distant mountain summit and waterfalls, ancient Indian ascetic atmosphere."

Validation (15 November 2026): Unity imported the assets; scriptCompilationFailed was false. Rendered the real UXML and USS through a temporary UIDocument with a cloned PanelSettings into 1600x900 and 1200x900 render textures. Visually inspected `Screenshots/ChapterCards.png` and `Screenshots/ChapterCards-4x3.png`. Live NavigationSubmit on Back returned home; reopening the chapter panel worked; Chapter 1's scene was loadable and Chapter 2 remained disabled. Did not load gameplay or build a player. Existing shared-menu and Skills edits from concurrent work were preserved.
