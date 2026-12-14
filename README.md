# DotCharm.Lipgloss

A **.NET 11** (`net11.0`) feature-for-feature port of [charmbracelet/lipgloss](https://github.com/charmbracelet/lipgloss) (**v2**, `charm.land/lipgloss/v2`) — declarative terminal styling, TrueColor/ANSI256/ANSI16 downsampling, borders, layout, tables, lists, trees, and canvas/layer compositing.

[![CI](https://github.com/applied-inference-lab/dotcharm-lipgloss/actions/workflows/ci.yml/badge.svg)](https://github.com/applied-inference-lab/dotcharm-lipgloss/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/v/DotCharm.Lipgloss.svg)](https://www.nuget.org/packages/DotCharm.Lipgloss/)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

### The `DotCharm` Ecosystem Roadmap

1. **[`DotCharm.Harmonica`](https://github.com/applied-inference-lab/dotcharm-harmonica)** — Damped springs & 2D/3D projectile kinematics.
2. **`DotCharm.Lipgloss`** *(this repo)* — Terminal styling, borders, layout, tables, trees, lists, and canvas/layer compositing.
3. **`DotCharm.BubbleTea`** *(planned)* — Elm-architecture TUI runtime.
4. **`DotCharm.Bubbles`** *(planned)* — Reusable TUI components powered by `DotCharm.Lipgloss` and `DotCharm.Harmonica`.

## Features

- **Immutable Fluent `Style`**: Bold, italic, underline styles (`Single`, `Double`, `Curly`, `Dotted`, `Dashed`), strikethrough, reverse, faint, blink, OSC-8 hyperlinks, padding, margins, alignment, `Width`/`Height`/`MaxWidth`/`MaxHeight`, `Inline`, `TabWidth`, `Transform`, and `Inherit`.
- **Colors & CIELAB Blending**: `Lipgloss.Color(...)` (Hex `#RGB`/`#RRGGBB`, ANSI 0–255), `LightDark(isDark)`, `Complete(profile)`, `Alpha`, `Complementary`, `Darken`, `Lighten`, `Blend1D`, and `Blend2D` in CIELAB space, plus automatic SGR downsampling (`TrueColor` → `Ansi256` → `Ansi` → `Ascii`).
- **ANSI-Aware Unicode Layout**: Grapheme-cluster and East Asian/emoji display width (`Width`, `Height`, `Size`), word/hard wrapping, `JoinHorizontal`, `JoinVertical`, `Place`, `StyleRanges`, and `StyleRunes`.
- **Rich Subpackages**:
  - `DotCharm.Lipgloss.Table` (`Table`, `StringData`, `Filter`, `StyleFunc`, custom borders, wrapping).
  - `DotCharm.Lipgloss.List` (`List`, `Bullet`, `Arabic`, `Alphabet`, `Roman`, `Dash`, `Asterisk`, nested lists).
  - `DotCharm.Lipgloss.Tree` (`Tree`, `DefaultEnumerator`, `RoundedEnumerator`, `DefaultIndenter`, nested nodes).
  - **Canvas & Layers (v2)**: `Layer`, `Canvas`, and `Compositor` for Z-ordered terminal compositing and hit testing.
- **Zero Dependencies & NativeAOT Ready**: `IsAotCompatible` and `IsTrimmable` enabled.

## Installation

```bash
dotnet add package DotCharm.Lipgloss
```

## Usage

### Styling & Layout

```csharp
using DotCharm.Lipgloss;
using L = DotCharm.Lipgloss.Lipgloss;

var style = L.NewStyle()
    .Bold()
    .Foreground(L.Color("#FAFAFA"))
    .Background(L.Color("#7D56F4"))
    .Padding(1, 2)
    .Border(L.RoundedBorder());

L.Println(style.Render("Hello, Lipgloss!"));
```

### Tables, Trees & Lists

```csharp
using DotCharm.Lipgloss.Table;
using L = DotCharm.Lipgloss.Lipgloss;

var table = Table.New()
    .Border(L.RoundedBorder())
    .Headers("LANGUAGE", "FORMAL", "INFORMAL")
    .Row("French", "Bonjour", "Salut")
    .Row("Spanish", "Hola", "¿Qué tal?");

L.Println(table.Render());
```

### Canvas & Layer Compositing (v2)

```csharp
using DotCharm.Lipgloss;
using L = DotCharm.Lipgloss.Lipgloss;

var back = L.NewLayer("AAAA\nAAAA\nAAAA").ID("back").X(0).Y(0).Z(1);
var front = L.NewLayer("BB\nBB").ID("front").X(1).Y(1).Z(2);

L.Println(L.NewCompositor(front, back).Render());
```

## API Parity (Go `lipgloss/v2` → .NET 11)

| Go (`charm.land/lipgloss/v2`) | C# (`DotCharm.Lipgloss`) |
|---|---|
| `lipgloss.NewStyle()` | `Lipgloss.NewStyle()` / `new Style()` |
| `lipgloss.Color("#7D56F4")` | `Lipgloss.Color("#7D56F4")` |
| `lipgloss.LightDark(isDark)` | `Lipgloss.LightDark(isDark)` |
| `lipgloss.Complete(profile)` | `Lipgloss.Complete(profile)` |
| `lipgloss.Blend1D(n, stops...)` | `Lipgloss.Blend1D(n, stops...)` |
| `lipgloss.Blend2D(w, h, angle, stops...)` | `Lipgloss.Blend2D(w, h, angle, stops...)` |
| `lipgloss.JoinHorizontal(pos, strs...)` | `Lipgloss.JoinHorizontal(pos, strs...)` |
| `lipgloss.JoinVertical(pos, strs...)` | `Lipgloss.JoinVertical(pos, strs...)` |
| `lipgloss.Place(w, h, hPos, vPos, str)` | `Lipgloss.Place(w, h, hPos, vPos, str)` |
| `lipgloss.Width(s)` / `Height(s)` / `Size(s)` | `Lipgloss.Width(s)` / `Height(s)` / `Size(s)` |
| `lipgloss.NewLayer(...)` / `NewCanvas(...)` / `NewCompositor(...)` | `Lipgloss.NewLayer(...)` / `NewCanvas(...)` / `NewCompositor(...)` |
| `table.New()` | `DotCharm.Lipgloss.Table.Table.New()` |
| `list.New(...)` | `DotCharm.Lipgloss.List.List.New(...)` |
| `tree.Root(...)` | `DotCharm.Lipgloss.Tree.Tree.Root(...)` |

## Running the Terminal Samples

```bash
dotnet run --project samples/LayoutSample -c Release
dotnet run --project samples/TableSample -c Release
dotnet run --project samples/TreeAndListSample -c Release
dotnet run --project samples/SpringCardSample -c Release   # Uses DotCharm.Harmonica NuGet
```

### Visual Parity (Go Original vs .NET 11 Port)

![Table Parity](docs/images/table-parity.png)

![Tree and List Parity](docs/images/tree-list-parity.png)

![Layout Parity](docs/images/layout-parity.png)

## Building, Testing & Packing

```bash
dotnet test DotCharm.Lipgloss.slnx -c Release
dotnet pack src/DotCharm.Lipgloss/DotCharm.Lipgloss.csproj -c Release
```

## License

MIT — see [LICENSE](LICENSE).
