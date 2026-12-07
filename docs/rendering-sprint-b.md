# Managed drawing and streamed Impeller encoding

The Velora drawing walker now splits dashed strokes in managed code. Dash lengths
and offset use pen thickness units; odd patterns repeat twice, and curve lengths
are approximated by adaptive subdivision. Each figure restarts the pattern.
Rectangle, rounded rectangle, ellipse, line and path strokes share this path.

Text layout accepts optional trimming and height constraints. Trimming shapes
candidate prefixes at Unicode text element boundaries with U+2026 appended.
When even the ellipsis cannot fit, the displayed line is empty. TextBlock passes
its trimming and decorations through to layout/rendering. Decoration placement
uses the layout baseline, ascent/descent and em size; custom decoration pens and
offset/thickness units are supported. Original text/caret indices remain available.

DrawingBrush, VisualBrush and ImageBrush share viewbox/viewport mapping, stretch,
alignment, brush transforms and tile/flip handling. Destination geometry, tile
viewport and source viewbox are clipped independently. VisualBrush excludes the
source root's parent placement. Brush recursion is limited to four levels;
degenerate mappings and mappings requiring over 65,536 tiles are skipped.

The display-list builder has an additional SaveLayer overload carrying blur
radius, composite blend mode and optional silhouette tint. The Impeller builder
encodes this as VDLB opcode 18; existing opcodes and exported C function signatures
are unchanged. Older render builder implementations retain their ordinary
SaveLayer behavior through a default interface implementation. Native Impeller
bindings include image-filter blur creation, release and paint attachment.
Blur uses radius/3 as Gaussian sigma and transparent (Decal) edge sampling.
Drop shadows render a tinted/blurred offset source, followed by the source itself.
Opacity masks composite an isolated brush layer with DestinationIn into an
isolated source layer. Gradient stop alpha is applied once, including when the
first stop is fully transparent.

Batch ingestion validates header, lengths, opcodes, path handles and balanced
save nesting before storing one owned byte buffer. Batch save depth is capped
at 511. Handle-based paths are snapshotted for compatibility with subsequent
path mutation/destruction. Inline paths, glyph runs and gradient stops are
borrowed, alignment-independent little-endian views. Rendering traverses the
batch twice: glyph atlas preparation, then direct Impeller encoding. It does
not build an intermediate command tree or glyph/path vectors. The legacy command
API and owned decoder used by existing tests remain available. Gradient scratch
buffers persist with the surface cache; native display-list/filter allocations,
initial cache growth, atlas uploads and the owned batch copy still allocate.

This change does not itself establish pixel correctness or a measured frame-time
improvement. Those require the pixel-readback tests and sample benchmarks to be
run separately.
