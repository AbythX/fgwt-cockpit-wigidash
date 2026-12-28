# Third-party notices

## Lucide

Icons: Lucide (https://lucide.dev), lucide-static 1.96.0, converted to path data in `src/FgwtCockpit.Widget/Drawing/IconData.cs`.

```
ISC License

Copyright (c) 2026 Lucide Icons and Contributors

Permission to use, copy, modify, and/or distribute this software for any
purpose with or without fee is hereby granted, provided that the above
copyright notice and this permission notice appear in all copies.

THE SOFTWARE IS PROVIDED "AS IS" AND THE AUTHOR DISCLAIMS ALL WARRANTIES
WITH REGARD TO THIS SOFTWARE INCLUDING ALL IMPLIED WARRANTIES OF
MERCHANTABILITY AND FITNESS. IN NO EVENT SHALL THE AUTHOR BE LIABLE FOR
ANY SPECIAL, DIRECT, INDIRECT, OR CONSEQUENTIAL DAMAGES OR ANY DAMAGES
WHATSOEVER RESULTING FROM LOSS OF USE, DATA OR PROFITS, WHETHER IN AN
ACTION OF CONTRACT, NEGLIGENCE OR OTHER TORTIOUS ACTION, ARISING OUT OF
OR IN CONNECTION WITH THE USE OR PERFORMANCE OF THIS SOFTWARE.

---

The following Lucide icons are derived from the Feather project:

airplay, alert-circle, alert-octagon, alert-triangle, aperture, arrow-down-circle, arrow-down-left, arrow-down-right, arrow-down, arrow-left-circle, arrow-left, arrow-right-circle, arrow-right, arrow-up-circle, arrow-up-left, arrow-up-right, arrow-up, at-sign, calendar, cast, check, chevron-down, chevron-left, chevron-right, chevron-up, chevrons-down, chevrons-left, chevrons-right, chevrons-up, circle, clipboard, clock, code, columns, command, compass, corner-down-left, corner-down-right, corner-left-down, corner-left-up, corner-right-down, corner-right-up, corner-up-left, corner-up-right, crosshair, database, divide-circle, divide-square, dollar-sign, download, external-link, feather, frown, hash, headphones, help-circle, info, italic, key, layout, life-buoy, link-2, link, loader, lock, log-in, log-out, maximize, meh, minimize, minimize-2, minus-circle, minus-square, minus, monitor, moon, more-horizontal, more-vertical, move, music, navigation-2, navigation, octagon, pause-circle, percent, plus-circle, plus-square, plus, power, radio, rss, search, server, share, shopping-bag, sidebar, smartphone, smile, square, table-2, tablet, target, terminal, trash-2, trash, triangle, tv, type, upload, x-circle, x-octagon, x-square, x, zoom-in, zoom-out

The MIT License (MIT) (for the icons listed above)

Copyright (c) 2013-present Cole Bemis

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

## StarDeck

Copyright Cloud Imperium Games. This product includes material developed by Cloud Imperium Games.

- Source: https://github.com/cig-oss/sc-stardeck-plugin, file `actions.toml`, commit
  `e9b8b22dc3debed8b7192fe19f3cfff9122b87cc` of 2026-12-18
- Used in: `src/FgwtCockpit.Widget/Resources/actions.json` (193 actions)
- Changes: converted from TOML to JSON by `tools/generate-actions.mjs`; name, category and holdability kept, comments left
  out. The widget does not offer the actions it blocks (self destruct, eject, emergency exit, jettison).
- Source: the same repository, `api.proto` and `types.proto` in
  `crates/sc-telemetry-proto/proto/sc/game/telemetry/v1`, commit `8e7c47f9f8834e31eb4363d9aff0d7fbd1ffc78b` of 2026-12-18
- Used in: `src/FgwtCockpit.Widget/Resources/frame.json` (180 values)
- Changes: converted to a JSON list by `tools/generate-frame.mjs`; paths, types and names of states kept, comments, the
  frame's header and its events left out.
- Licence and notice, unchanged: `third-party/stardeck/LICENSE`, `third-party/stardeck/NOTICE`

Only that data was taken over; no StarDeck code, artwork, icons or fonts. The NOTICE is StarDeck's own and also names parts
that are not included here. The licence allows use only in free, non-commercial Star Citizen projects.

FGWT Cockpit is an unofficial, independent project, neither endorsed nor supported by Roberts Space Industries or Cloud
Imperium Games.
