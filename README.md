# SpireAdvisor: Reverend Insanity

Compatibility work for the **Gu Zhen Ren / Reverend Insanity** character mod in Slay the Spire 2. The target Workshop mod is `GuZhenRen` by `miku332` and requires `STS2-RitsuLib` 0.6.16 or newer.

## Status

This repository starts with a compatibility audit tool. It compares the character mod's public card, relic, and action identifiers with the vocabulary known to an installed SpireAdvisor build. It does not claim that the existing SpireNet checkpoints understand custom character mechanics: those checkpoints were trained against SpireAdvisor's own observation vocabulary. A useful live advisor requires a compatible observation encoder and a model trained or validated on Gu Zhen Ren runs.

The local reference copy used to start this work has GuZhenRen 0.8.2 and SpireAdvisor 1.2.0 installed. SpireAdvisor's upstream repository currently describes v1.9.0, so the compatibility layer will target the upstream protocol only after its source and game version are pinned and checked.

## First milestone

Run the audit against JSON files exported from the mod's public registry and SpireAdvisor's `vocab/vocab.json`:

```powershell
python -m guzhenren_advisor.audit --base-vocab path\to\vocab.json --ids path\to\guzhenren-ids.json
```

`guzhenren-ids.json` is a JSON object whose `cards`, `relics`, and `actions` fields are arrays of public string identifiers. The tool reports identifiers that the base vocabulary cannot encode and exits nonzero if any are missing.

## Development

```powershell
python -m pip install -e .
python -m unittest discover -s tests -v
```

## Scope and safety

The planned advisor uses only public game state and legal actions. It will not inspect draw order, unrevealed rooms, random seeds, or alter save data. Advice and any optional automation will be opt-in.

The Gu Zhen Ren Workshop files are not copied into this repository. Use the Workshop item and its authors' own distribution for the mod itself.

## License

Original code in this repository is MIT licensed. SpireAdvisor remains the upstream project's MIT-licensed work; this repository will carry attribution for any upstream code that is later incorporated. No Gu Zhen Ren mod code or assets are included here.
