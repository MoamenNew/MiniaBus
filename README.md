# Minia University Bus — OpenGL 2D Animation (IT381)

A 2D OpenGL project in C# (OpenTK 4.8.2, .NET 8). A white-and-blue bus drives through a
colorful city while the day turns into sunset, night and sunrise. After about 28 seconds a
**bus station** appears. The bus drives out of the screen, **turns around** (mirrored) and comes
back in the other lane, three passengers walk from the station and **appear in the bus
windows**, and the bus drives away in the opposite direction. This happens **once**.

## Run

```bash
dotnet --version        # .NET 8 (or 6; then change TargetFramework in MiniaBus.csproj)
dotnet run
```

OpenGL 3.3 or higher is required (it comes with the graphics driver).

## Controls (3)

| Control | Action |
|---|---|
| Play button (left, green triangle) | Bus starts driving |
| Pause button (left, red bars) | Bus stops (the journey freezes) |
| `Space` | Toggle play / pause |
| `Esc` | Close |

The sun and the moon move with **time**, so they keep moving even when the bus is paused.
The window title shows the time of day and the stage of the journey.

## The journey (State Machine, `Journey.cs`)

| Time | Phase | What happens |
|---|---|---|
| 0 – 27.5 s | `Cruise` | Bus in the middle, world moves left, red car crosses from the right (upper lane) |
| 27.5 – 35.5 s | `StationApproach` | Station enters from the right, world slows down and stops, bus drives out to the right |
| 35.5 – 35.8 s | `OffScreen` | Short wait outside the screen |
| 35.8 – 40.8 s | `Returning` | Bus comes from the right in the upper lane, **mirrored**, slows down and stops at the station |
| 40.8 – 46 s | `Boarding` | 3 passengers walk, hide behind the bus, appear in the windows |
| 46 – 48.5 s | `Departing` | World starts moving to the right, bus speeds up |
| after | `CruiseBack` | Bus drives to the left forever; red car now comes from the left in the lower lane |

The times were checked with a headless simulation. The boarding happens at noon (daylight).

## Files

| File | Job |
|---|---|
| `Program.cs` | Entry point |
| `Game.cs` | Window, main loop, resize (keeps aspect ratio), mouse → scene conversion |
| `Shader.cs` | Shader class + GLSL source (vertex shader applies the matrix and mixes colors) |
| `Paint.cs` | Per-vertex color data: day color, night color, kind |
| `Mesh.cs` | `MeshBuilder` (collects vertices) and `Mesh` (VAO/VBO with color attributes) |
| `Shapes.cs` | Line, Line Strip, Line Loop, Points, Triangle, Rect, Polygon, Circle, Ellipse, text |
| `Scene.cs` | Layers, draw order, red car, uses `Journey` for the motion |
| `Journey.cs` | **State Machine**: phases, world speed, bus position, station, passengers |
| `Bus.cs` | Chassis + door / seventh window + driver + passengers in the windows |
| `Vehicle.cs` | Wheels, bus chassis, red car |
| `Passenger.cs` | Walking figure, legs that rotate, head-and-shoulders in a window, the driver |
| `Station.cs` | Shelter with a BUS sign |
| `DayNight.cs` | Day/night cycle from time (40 seconds) |
| `Input.cs` | Keyboard and on-screen buttons |

## Requirements checklist

| # | Requirement | Where |
|---|---|---|
| 1 | At least 4 primitives | Points (stars), Lines (wheel spokes), Line Strip (BUS letters), Line Loop (frames, steering wheel), Triangles (buildings, bodies), Triangle Fan (sun, wheels, heads) |
| 2 | Line, Circle, Ellipse as functions | `Shapes.Line`, `Shapes.Circle`, `Shapes.Ellipse` (center, radius, color) |
| 3 | Vertex colors | Color attributes in the vertex array (`Mesh.cs`), passed from the vertex shader to the fragment shader (`Shader.cs`) |
| 4 | Transformations with a matrix in the vertex shader | `uProj * uModel` in the vertex shader; matrices built in `Scene.cs`, `Vehicle.cs`, `Bus.cs`, `Passenger.cs` |
| 5 | Time-based animation | Everything uses `deltaTime` |
| 6 | At least 3 controls | Play button, Pause button, Space |
| 7 | At least 6 objects, 3 at different speeds | Sky, sun, moon, stars, clouds, buildings, trees, lamps, road, station, passengers, bus, car. Speeds: world 1.0, near buildings 0.6, far buildings 0.25, clouds 0.08, car, passengers |
| 8 | Code structure | Separate classes (see Files) |
| 9 | Own additions | On-screen buttons, day/night cycle, bus station and passengers, State Machine journey, bus turning around, lit windows and lamps |
| 10 | Git | Initialize a repository and make sure every member commits |

### Transformations

| Transformation | Used for |
|---|---|
| Translation | Scrolling layers, car, bus, station, walking passengers |
| Rotation | Wheels, sun and moon, the legs of the passengers |
| Scaling | Sun glow, lamp glow, passengers growing in the windows |
| Shearing | Tree crowns sway (`Scene.Shear`) |
| Reflection | Red car driving left, the whole bus after it turns around |

## Notes for the discussion

- **State Machine:** the bus is in exactly one phase at a time; each phase has a job and a condition
  to move to the next one (`Journey.Update`).
- **Slowing down the world:** `v(t) = v0 (1 - t / T)`; the distance is `v0 T / 2`, so the station starts at
  `82 + 200 · 8 / 2 = 882`, just outside the right edge, and stops exactly at `82`.
- **Why the bus leaves the screen:** the world slows down but the bus keeps its ground speed, so its screen
  speed is `ground − world` and grows from 0 to 200.
- **Reflection of the bus:** move its middle to the origin, `Scale(-1, 1)`, move it to its place.
  Wheel direction is flipped too, so the wheels turn correctly.
- **Door:** it exists on one side only. It is drawn when the bus faces right; when the bus faces left a
  seventh window is drawn in its place.
- **Wheel rotation:** `angle = distance / radius`.
- **Day/night:** every vertex stores a day color and a night color; the vertex shader mixes them with one value.
- **Painter's algorithm:** back to front; the vehicle in the upper lane is drawn first; buttons are last.
