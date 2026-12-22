# README showcase captures

The README screenshots are generated from MarkupString values rather than recreated by hand.
`capture.sh` makes the box, figure and theme captures in this supported Linux x64 environment:

- the .NET SDK selected by the repository's `global.json`;
- Python Playwright 1.59.0 with Chromium v1217 (`Chrome for Testing 147.0.7727.15`);
- ImageMagick 7.1.2-32; and
- DejaVu Sans and DejaVu Sans Mono 2.37.

Install Playwright and its browser with:

```sh
uv tool install playwright==1.59.0
playwright install chromium
```

ImageMagick, Fontconfig, and the two DejaVu fonts come from the operating system. The capture script
checks every prerequisite and stops with a specific error when the supported environment is not
present. After restoring the repository once, run from its root:

```sh
docs/showcase/capture.sh
```

The format pages place the same value's ANSI rendering beside its semantic HTML rendering. The
theme page places the same layout under a preset and a generated palette. ANSI is parsed back only
to make its terminal styling visible in the browser capture; its text and SGR styling come from
`Render(MarkupFormat.Ansi)`. The capture script applies rounded alpha masks and transparent padding
so the dark cards sit cleanly on both GitHub README themes, and omits volatile PNG timestamps so a
repeat capture is byte-for-byte identical.

## Pictures, clips and page-like blocks

`capture-media.mjs` makes `showcase-pictures.webp`, `showcase-video.webp`, `showcase-blocks.webp` and
`showcase-form.webp`. It has requirements of its own: Playwright 1.63.0 with Chromium v1243, and an ffmpeg
with `libvpx-vp9` and `libwebp`. From the repository root:

```sh
npm install --prefix docs/showcase --no-save --no-package-lock playwright@1.63.0
docs/showcase/node_modules/.bin/playwright install chromium
dotnet run --project docs/showcase
node docs/showcase/capture-media.mjs
```

`Scenes.cs` draws the pictures and the clip, so no picture file is checked in for them. In the terminal
panels the ANSI output is read back by `MarkupString.Decoding`: the half blocks are the characters a
terminal is sent, and the moving picture is the one decoded from the Kitty graphics sequences, laid over
the cells it covers. The capture steps the picture and the clip a frame at a time, so both panels show
the same moment.
