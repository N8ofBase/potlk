# Castle Comet dialog

Every Castle Comet talk tree now lives in one editable doc: `docs/dialog.md` at the repo root (all 14 talks: the three questions, the Role intros, Bruxanna's wake-up, Wexler, Shnee, Faux, the Barracks, the Boutique, Treywind and the section folk).

Edit that file, then run `node tools/dialog_doc.mjs import`. It writes the talks into `prototypes/html/castle-comet.html` (the TALK:BEGIN to TALK:END block) and rebuilds Unity's `Data/Dialog/castle-comet.json` and the dialog fixtures. `node tools/dialog_doc.mjs export` writes the doc again from the page.
