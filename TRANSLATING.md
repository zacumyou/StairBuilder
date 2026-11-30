# Translating Stair Builder

The local build includes 22 UTF-8 JSON dictionaries. They cover the 20 languages in the 2026 ICLS total-speaker ranking, plus Korean, with separate Simplified and Traditional Chinese resources. See the [ranking and language varieties](https://www.icls.edu/blog/most-spoken-languages-in-the-world).

## Selecting a language

Stair Builder follows the game language by default. In the mod settings, **Mod language** selects an independent translation, including languages absent from the game menu. An unsupported game locale falls back to English. Arabic, Egyptian Arabic and Urdu use right-to-left tool panels.

## Translation files

Edit the values in `lang/<locale>.json`; preserve the keys, shortcuts, dimensions and identifiers. Use `lang/en-US.json` as the key reference. `StairBuilder.*` includes tool text and panel direction. `Options.*` includes mod settings and shortcuts. Each dictionary is embedded in the DLL and shipped unchanged as a loose file. Only dictionaries needed by the game are parsed and cached. Changes to built-in translations require a rebuild.

## I18n Everywhere

The optional mod can read these loose files directly by active game locale ID, including `zh-HANS.json` and `zh-HANT.json`. Its Overwrite option allows external entries to take precedence even over a language explicitly selected in Stair Builder. Use the game-language setting to follow these external translations, or disable Overwrite when using Stair Builder’s independent language selector. I18n Everywhere also supports separate language packs. No runtime translation service or API key is required.
