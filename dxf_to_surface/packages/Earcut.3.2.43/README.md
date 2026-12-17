![Logo](https://raw.githubusercontent.com/goswinr/Earcut/main/Docs/img/logo128.png)

# Earcut


[![Earcut on nuget.org](https://img.shields.io/nuget/v/Earcut)](https://www.nuget.org/packages/Earcut/)
[![Build Status](https://github.com/goswinr/Earcut/actions/workflows/build.yml/badge.svg)](https://github.com/goswinr/Earcut/actions/workflows/build.yml)
[![Docs Build Status](https://github.com/goswinr/Earcut/actions/workflows/docs.yml/badge.svg)](https://github.com/goswinr/Earcut/actions/workflows/docs.yml)
[![Test Status](https://github.com/goswinr/Earcut/actions/workflows/test.yml/badge.svg)](https://github.com/goswinr/Earcut/actions/workflows/test.yml)
[![license](https://img.shields.io/github/license/goswinr/Earcut)](LICENSE.md)
![code size](https://img.shields.io/github/languages/code-size/goswinr/Earcut.svg)

The fastest and smallest polygon triangulation library.   
A port of Mapbox's Earcut algorithm to F#.

https://github.com/mapbox/earcut



## Status

Stable for .NET Standard 2.0 and JS via Fable.

A port of Mapbox Earcut v3.2.4, including all later upstream commits up to
[934e54d](https://github.com/mapbox/earcut/commit/934e54d8bed85387330b7acaa5d2f5ba30a460a3).

[All tests](https://github.com/mapbox/earcut/blob/main/test/test.js) of the original JS version pass,
including the MVT regression suite over 119,680 real-world polygons.
The port produces element-for-element identical output to the reference JS implementation.   
The only exception is degenerate input on .NET: if a single-point hole (Steiner point) sits exactly on the leftmost point
of at least two other holes, the order in which these holes get merged is not defined in the original either
(it depends on the sort algorithm of the JS engine), so the triangles can differ.

All relevant code is in  [Earcut.fs](https://github.com/goswinr/Earcut/blob/main/Earcut.fs).   
It contains the ported code without any major changes to the original logic.   
It has no dependencies.

## Performance

The F# port has about the same performance as the original JS version when compiled back to JS with Fable.   
This holds for Release builds, the default of `dotnet fable`. In Debug builds (the default of `dotnet fable watch`)
array access is bounds-checked, which makes `earcut` about 1.5 times and `refine` about 4 times slower.   
On .NET it is somewhat faster than the original running on Node.js.

Earcut is heavily optimized for its primary workload - triangulating polygons from
[Mapbox Vector Tiles](https://github.com/mapbox/vector-tile-spec).
You can run the MVT benchmark (119,680 real-world polygons, 1.9M vertices) yourself with
`node Test/bench/bench-tiles.js` (after `dotnet fable`), and the refinement benchmark with
`node Test/bench/bench-refine.js`.


## The algorithm

The library implements a modified ear slicing algorithm,   
optimized by [z-order curve](http://en.wikipedia.org/wiki/Z-order_curve) and spatial hashing   
and extended to handle holes, twisted polygons, degeneracies and self-intersections   
in a way that doesn't _guarantee_ correctness of triangulation,   
but attempts to always produce acceptable results for practical data.   

It's based on ideas from
[FIST: Fast Industrial-Strength Triangulation of Polygons](http://www.cosy.sbg.ac.at/~held/projects/triang/triang.html) by Martin Held   
and [Triangulation by Ear Clipping](http://www.geometrictools.com/Documentation/TriangulationByEarClipping.pdf) by David Eberly.   

## Why another triangulation library?

The aim of the original mapbox Earcut project is to create a triangulation library   
that is **fast enough for real-time triangulation in the browser**,   
sacrificing triangulation quality for raw speed and simplicity,   
while being robust enough to handle most practical datasets without crashing or producing garbage,   
with an option to `refine` the result to [Delaunay](https://en.wikipedia.org/wiki/Delaunay_triangulation) quality at a small cost.

If you want to get correct triangulation even on very bad data with lots of self-intersections   
and earcut is not precise enough, take a look at [libtess.js](https://github.com/brendankenny/libtess.js).

## Robustness

Earcut does **not** guarantee a correct triangulation on arbitrary input - it trades quality
for speed, aiming to always produce an acceptable result on practical data without crashing or
emitting garbage. The input is assumed to be a valid polygon: rings that don't self-cross or
overlap, holes that stay inside the outer ring, and no duplicate or zero-length edges. On input
that breaks these assumptions, the result can be noticeably wrong - overlapping triangles, gaps,
or triangles outside the polygon. If correctness matters, clean your input first (see also the
`validate` function below); for a guaranteed-correct triangulation even on bad data, see
[libtess.js](https://github.com/brendankenny/libtess.js) (slower and larger).

The output is also not _conforming_ - a vertex may land in the middle of another triangle's edge
(a T-junction). This is harmless for rendering but can break navmesh or FEM use; if you need a
conforming mesh, remove T-junctions in a post-process.

## Usage

```fsharp
let triangles = Earcut.earcut([| 10.;0.; 0.;50.; 60.;60.; 70.;10.|], [||], 2) // returns [1;0;3; 1;3;2]
```

**Parameters:**

* `vertices` - A flat array of vertex coordinates like `[x0, y0, x1, y1, x2, y2, ...]`.
* `holeIndices` - An array of hole starting indices. These indices refer to the **point array**, not the flattened vertices array.   
  If you have an index into the flattened vertices array, divide it by `dimensions` to get the correct hole index.   
  (e.g. `[|4|]` means the hole starts at point 4, i.e. at `vertices[4 * dimensions]`).   
  Use `null` or an empty array if there are no holes.
* `dimensions` - The number of coordinates per vertex in the vertices array:
  * `2` if the vertices array is made of x and y coordinates only.
  * `3` if it is made of x, y and z coordinates.   
Only the first two are used for triangulation (`x` and `y`), and the rest are ignored.

**Returns:**

A list of integers. They are indices into the **point array** (not the flattened vertices array).   
Every 3 integers represent the corner vertices of a triangle.   
To look up coordinates in the flattened vertices array, multiply the index by `dimensions`:

```fsharp
x = vertices[i * dimensions]
y = vertices[i * dimensions + 1]
```

Output triangles always have a consistent **winding order** regardless of the input polygon's winding:
counter-clockwise in a y-up coordinate system (clockwise in y-down/screen space).   
If you need the opposite orientation (e.g. for back-face culling or normals in 3D), reverse the result.

## Convenience F# API: `earcutTrianglesFromMembersxy` and `earcutTrianglesFromMembersXY`

If your points are objects with `x`/`y` (or `X`/`Y`) properties, you can use the convenience functions
`earcutTrianglesFromMembersxy` and `earcutTrianglesFromMembersXY` instead of manually flattening coordinates.
They accept an `IList` of points (a `ResizeArray`, an array, ...) and an optional list of holes (also as `IList`s of points),
and return a flat `float[]` of triangle vertex coordinates `[x0, y0, x1, y1, x2, y2, ...]`.
Every six consecutive values represent a triangle.

These functions use F# statically resolved type parameters, so any object with the matching members will work.

For example given these Polylines from [Euclid](https://goswinr.github.io/Euclid/reference/euclid-polyline2d.html):


```fsharp
let outerPoly: Polyline2D = ...
let hole1: Polyline2D = ...
let hole2: Polyline2D = ...


// For points with uppercase .X and .Y members:
let triangles = outerPoly.Points |> Earcut.earcutTrianglesFromMembersXY null

// With holes:
let holes = [|hole1.Points; hole2.Points|]
let triangles = outerPoly.Points |> Earcut.earcutTrianglesFromMembersXY holes
```

If your coordinates are already flat lists of numbers `[x0, y0, x1, y1, ...]`, use `Earcut.earcutTriangles` in the same way.
It takes an `IList<float>` (a `ResizeArray<float>` or `float[]`) per ring and also returns the flat `float[]` of triangle coordinates.

All three functions skip empty holes.

## Examples

### Simple polygon (no holes)

```fsharp
// A quadrilateral with 4 vertices, 2D coordinates
let vertices = [| 10.; 0.;  0.; 50.;  60.; 60.;  70.; 10. |]
let triangles = Earcut.earcut(vertices, [||], 2)
// returns [1; 0; 3;  1; 3; 2]
// Triangle 1: points 1, 0, 3
// Triangle 2: points 1, 3, 2

// Retrieve triangle vertex coordinates:
for t in 0 .. 3 .. triangles.Count - 1 do
    let i0 = triangles.[t]
    let i1 = triangles.[t + 1]
    let i2 = triangles.[t + 2]
    printfn "Triangle: (%g, %g) (%g, %g) (%g, %g)"
        vertices.[i0 * 2] vertices.[i0 * 2 + 1]
        vertices.[i1 * 2] vertices.[i1 * 2 + 1]
        vertices.[i2 * 2] vertices.[i2 * 2 + 1]
```

### Polygon with a hole

```fsharp
// Outer square: points 0-3, hole square: points 4-7
let vertices = [|
    0.;0.;  100.;0.;  100.;100.;  0.;100.          // outer ring
    20.;20.;  80.;20.;  80.;80.;  20.;80.           // hole
|]
let triangles = Earcut.earcut(vertices, [|4|], 2)    // hole starts at point index 4
// returns [0;4;7; 5;4;0; 5;0;1; 5;1;2; 3;0;7; 3;7;6; 6;5;2; 6;2;3]
```

### 3D coordinates

```fsharp
// 4 vertices with x, y, z (z is ignored for triangulation)
let vertices = [| 10.;0.;1.;  0.;50.;2.;  60.;60.;3.;  70.;10.;4. |]
let triangles = Earcut.earcut(vertices, null, 3)
// returns [1; 0; 3;  1; 3; 2]

// Retrieve coordinates using dimensions = 3:
let i = triangles.[0]  // e.g. 1
let x = vertices.[i * 3]       // 0.
let y = vertices.[i * 3 + 1]   // 50.
let z = vertices.[i * 3 + 2]   // 2.
```

### Multiple holes

```fsharp
// Outer polygon with two holes
// Outer: points 0-5, Hole1: points 6-9, Hole2: points 10-13
let triangles = Earcut.earcut(vertices, [|6; 10|], 2)
// holeIndices = [|6; 10|] means:
//   hole 1 starts at point 6  -> vertices.[6 * 2]
//   hole 2 starts at point 10 -> vertices.[10 * 2]
```

If you pass a single vertex as a hole, Earcut treats it as a Steiner point.

Note that Earcut is a **2D** triangulation algorithm, and handles 3D data as if it was projected onto the XY plane (with Z component ignored).

If your input is a multi-dimensional array (e.g. [GeoJSON Polygon](http://geojson.org/geojson-spec.html#polygon)),   
you can convert it to the format expected by Earcut with `Earcut.flatten`:

```fsharp
let data = Earcut.flatten(geojson.geometry.coordinates)
let triangles = Earcut.earcut(data.vertices, data.holes, data.dimensions)
```



## Delaunay refinement with `refine`

If triangle quality matters, you can run an optional refinement pass after triangulation:

```fsharp
let triangles = Earcut.earcut(vertices, holes, dimensions)
Earcut.refine(triangles, vertices, dimensions)
```

This mutates `triangles` in place, legalizing interior edges with
[Delaunay](https://en.wikipedia.org/wiki/Delaunay_triangulation) flips while preserving
the polygon boundary and holes. It keeps the same number of triangles and the same index format,
but usually removes many skinny triangles and reduces total triangle edge length.

Refinement is a post-process, so it doesn't affect the speed of normal `earcut` calls unless you
explicitly call it. It assumes a valid manifold triangulation, such as the output of `earcut`, and
doesn't repair invalid polygon input or make the mesh conforming.


## Verification of triangulation correctness

After getting a triangulation, you can verify its correctness with `Earcut.deviation`:

```fsharp
let deviation = Earcut.deviation(vertices, holes, dimensions, triangles)
```

Returns the relative difference between the total area of triangles and the area of the input polygon.   
`0` means the triangulation is fully correct.

## Input validation with `validate`

The original JS library does not validate its input. This F# port adds an optional `validate` function
that raises a descriptive `System.ArgumentException` if the input is malformed
(NaN/Infinity values, wrong array length, bad hole ordering, holes larger than the outer ring, etc.):

```fsharp
Earcut.validate(vertices, holes, dimensions)
```

`earcut` itself only rejects `dimensions` below 2. On .NET other malformed input, like a hole index past the end,
ends in an `IndexOutOfRangeException` or `NullReferenceException`. In Fable Release builds array access is unchecked,
as in the original, so call `validate` first if you don't trust the input.

## Thread safety

On .NET, calls to `earcut`, its convenience wrappers, and `refine` are **thread-safe**:
each thread caches its own internal `Workspace` containing the reusable scratch buffers.
A workspace must never be shared between threads. Buffers grow on demand and are reused
by subsequent calls on the same thread.

Input collections must not be modified while a call is using them. Since `refine` mutates
its triangle list in place, concurrent calls must use separate triangle lists.
Fable/JavaScript uses one workspace per JS context, matching its synchronous execution model.


## Build for .NET Standard 2.0

`dotnet build`


## Build to JS with Fable

Install the pinned Fable version from `.config/dotnet-tools.json` with:

`dotnet tool restore`

then build to JS with:

`dotnet fable`

## Run Tests

There are two test suites with the same tests.

For Fable/JS, build to JS with `dotnet fable` and run `node Test/test.js`   
For .NET, run `dotnet fsi Test/test.fsx`

## Run Benchmarks

For .NET, build the Release library and benchmark large polygons:

```sh
dotnet build -c Release
dotnet fsi Test/bench/bench-large.fsx
```

For Fable/JS, build with `dotnet fable` and run:

```sh
node Test/bench/bench-large.js
node Test/bench/bench-tiles.js
node Test/bench/bench-refine.js
```

The large-polygon benchmarks cover regular 10k/100k polygons, a concave star, a random-radius ring, and a rectangle with collinear boundary vertices. They report the median and range of five measured calls after one warmup. Run before/after versions in separate processes.

## License

[MIT](https://github.com/goswinr/Earcut/blob/main/LICENSE.md)   
The original [Mapbox Earcut](https://github.com/mapbox/earcut) that this library is ported from is ISC licensed,
see the third-party notice in [LICENSE.md](https://github.com/goswinr/Earcut/blob/main/LICENSE.md).

## Images of test cases

bad-diagonals:
![](https://raw.githubusercontent.com/goswinr/Earcut/main/Docs/testimg/bad-diagonals.png)

bad-hole:
![](https://raw.githubusercontent.com/goswinr/Earcut/main/Docs/testimg/bad-hole.png)

boxy:
![](https://raw.githubusercontent.com/goswinr/Earcut/main/Docs/testimg/boxy.png)

building:
![](https://raw.githubusercontent.com/goswinr/Earcut/main/Docs/testimg/building.png)

collinear-diagonal:
![](https://raw.githubusercontent.com/goswinr/Earcut/main/Docs/testimg/collinear-diagonal.png)

dude:
![](https://raw.githubusercontent.com/goswinr/Earcut/main/Docs/testimg/dude.png)

eberly-3:
![](https://raw.githubusercontent.com/goswinr/Earcut/main/Docs/testimg/eberly-3.png)

eberly-6:
![](https://raw.githubusercontent.com/goswinr/Earcut/main/Docs/testimg/eberly-6.png)

filtered-bridge-jhl:
![](https://raw.githubusercontent.com/goswinr/Earcut/main/Docs/testimg/filtered-bridge-jhl.png)

hilbert:
![](https://raw.githubusercontent.com/goswinr/Earcut/main/Docs/testimg/hilbert.png)

hole-touching-outer:
![](https://raw.githubusercontent.com/goswinr/Earcut/main/Docs/testimg/hole-touching-outer.png)

hourglass:
![](https://raw.githubusercontent.com/goswinr/Earcut/main/Docs/testimg/hourglass.png)

issue111:
![](https://raw.githubusercontent.com/goswinr/Earcut/main/Docs/testimg/issue111.png)

issue119:
![](https://raw.githubusercontent.com/goswinr/Earcut/main/Docs/testimg/issue119.png)

issue131:
![](https://raw.githubusercontent.com/goswinr/Earcut/main/Docs/testimg/issue131.png)

issue142:
![](https://raw.githubusercontent.com/goswinr/Earcut/main/Docs/testimg/issue142.png)

issue149:
![](https://raw.githubusercontent.com/goswinr/Earcut/main/Docs/testimg/issue149.png)

issue16:
![](https://raw.githubusercontent.com/goswinr/Earcut/main/Docs/testimg/issue16.png)

issue17:
![](https://raw.githubusercontent.com/goswinr/Earcut/main/Docs/testimg/issue17.png)

issue186:
![](https://raw.githubusercontent.com/goswinr/Earcut/main/Docs/testimg/issue186.png)

issue29:
![](https://raw.githubusercontent.com/goswinr/Earcut/main/Docs/testimg/issue29.png)

issue34:
![](https://raw.githubusercontent.com/goswinr/Earcut/main/Docs/testimg/issue34.png)

issue35:
![](https://raw.githubusercontent.com/goswinr/Earcut/main/Docs/testimg/issue35.png)

issue45:
![](https://raw.githubusercontent.com/goswinr/Earcut/main/Docs/testimg/issue45.png)

issue52:
![](https://raw.githubusercontent.com/goswinr/Earcut/main/Docs/testimg/issue52.png)

outside-ring:
![](https://raw.githubusercontent.com/goswinr/Earcut/main/Docs/testimg/outside-ring.png)

rain:
![](https://raw.githubusercontent.com/goswinr/Earcut/main/Docs/testimg/rain.png)

self-touching:
![](https://raw.githubusercontent.com/goswinr/Earcut/main/Docs/testimg/self-touching.png)

shared-points:
![](https://raw.githubusercontent.com/goswinr/Earcut/main/Docs/testimg/shared-points.png)

simplified-us-border:
![](https://raw.githubusercontent.com/goswinr/Earcut/main/Docs/testimg/simplified-us-border.png)

steiner:
![](https://raw.githubusercontent.com/goswinr/Earcut/main/Docs/testimg/steiner.png)

touching-holes:
![](https://raw.githubusercontent.com/goswinr/Earcut/main/Docs/testimg/touching-holes.png)

touching-holes2:
![](https://raw.githubusercontent.com/goswinr/Earcut/main/Docs/testimg/touching-holes2.png)

touching-holes3:
![](https://raw.githubusercontent.com/goswinr/Earcut/main/Docs/testimg/touching-holes3.png)

touching-holes4:
![](https://raw.githubusercontent.com/goswinr/Earcut/main/Docs/testimg/touching-holes4.png)

touching-holes5:
![](https://raw.githubusercontent.com/goswinr/Earcut/main/Docs/testimg/touching-holes5.png)

touching-holes6:
![](https://raw.githubusercontent.com/goswinr/Earcut/main/Docs/testimg/touching-holes6.png)

touching2:
![](https://raw.githubusercontent.com/goswinr/Earcut/main/Docs/testimg/touching2.png)

touching3:
![](https://raw.githubusercontent.com/goswinr/Earcut/main/Docs/testimg/touching3.png)

touching4:
![](https://raw.githubusercontent.com/goswinr/Earcut/main/Docs/testimg/touching4.png)

water-huge2:
![](https://raw.githubusercontent.com/goswinr/Earcut/main/Docs/testimg/water-huge2.png)

water:
![](https://raw.githubusercontent.com/goswinr/Earcut/main/Docs/testimg/water.png)

water2:
![](https://raw.githubusercontent.com/goswinr/Earcut/main/Docs/testimg/water2.png)

water3:
![](https://raw.githubusercontent.com/goswinr/Earcut/main/Docs/testimg/water3.png)

water3b:
![](https://raw.githubusercontent.com/goswinr/Earcut/main/Docs/testimg/water3b.png)

water4:
![](https://raw.githubusercontent.com/goswinr/Earcut/main/Docs/testimg/water4.png)

