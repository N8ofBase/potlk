# Art rules

1. **No unpigmented skin on Talus.** Every skin has real color. Greenish is fine for Leyf and Lizerus.
2. **No tails.** Hoods and masks are OK when they look good (Nov 16, 2026: the old ban came from the HTML SVG versions looking bad, not from the story).
3. Plague gremlins: **red and black, never green**. Small, quick, weak.
4. Starvos: black and red death dragon, called "it".
5. Lifeform sizes: Sapien is the base. Melkin about 56% of Sapien height. Dimoneesh medium.
6. Looks from the ICYN Canva Heroes that carry over: Brawler (Sapien) shaggy-furred like a wookie but leaner; Maverick (Leyf) is female with a turtle head and no shell. Losing poses kneel, never lie down.
7. Logo: Mandala Crest, plain, with a small blue d20 under the title (`assets/logos/lb-mandala.png`).
8. The prototypes draw Keepers as layered SVG (`heroSVG` in the HTML, `art_data.gd` in Godot) from a Customization Catalog: https://claude.ai/artifact/Bf1VyLnjCJ4bTpaqvZkA7s
9. Only commercial-OK art. See `asset-licenses.md`.
10. **Clothes are drawn side-on** (N8, Nov 17). Figures face right, so aprons hang along the front edge and tie at the back, vests open at the front edge, coats flare behind, scarves trail behind. Nothing faces the camera. This goes for townsfolk, the castle folk **and Light Keepers**: future Keeper outfits and gear start from the same garment set (`WEAR` in castle-comet.html, tried out in `docs/art-lab/outfits.html`, built by `tools/make_outfit_lab.mjs`).
11. No crowns, no bandanas. A Lizerus crest comes off under a hat. No Sapien wrist fur.

## Prompts
`canva-hero-prompts-ICYN.txt` holds the Canva AI prompts used for the I Crit You Not! Heroes. Hoods and masks in them are fine if the result looks good; drop any tails.
