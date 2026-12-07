# Velora Fluent Icons

`VeloraFluentIcons.ttf` is a 6,948-byte, 48-codepoint WPF PUA subset built from
[Microsoft Fluent UI System Icons](https://github.com/microsoft/fluentui-system-icons)
at revision `a3de63245b4fa49c30e20d9838593a105affe774`.
The upstream outlines are MIT licensed; the full notice is in `LICENSE` and the
font retains its copyright/license metadata. No Segoe font outlines are used.

`icons.json` maps WPF codepoints to upstream Regular/Filled 20px icon names.
Repeated mappings share an outline. This is a small compatibility subset, not
the full Segoe character repertoire; unmapped characters use normal font fallback.
The backend embeds it with `include_bytes!` and loads it into fontdb in memory.
Requests for `Segoe Fluent Icons`, `Segoe MDL2 Assets`, or `Velora Fluent Icons`
(case insensitive) resolve to this family, independently of installed Segoe fonts.

Regenerate with Python and `fonttools==4.62.1`:

```sh
python generate.py --cache /tmp/velora-fluent-icons
```

The generator downloads the four pinned upstream files when absent, verifies
their SHA-256 values against `upstream-sha256.json`, strips hinting, and fixes
timestamps. Font generation is an asset maintenance step, not part of the build;
normal builds need neither Python nor a network connection for this asset.
