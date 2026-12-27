# AEROGATE

*A 3D quadcopter flight simulator featuring multi-stage obstacle courses, industrial turbine wind physics, and open-airspace Free Flight.*

---

## Overview

**AeroGate** is a 3D quadcopter flight simulation built in **Unity 6.3 LTS** using the Universal Render Pipeline (URP) for our Game Development course at the **Cambodia Academy of Digital Technology (CADT)**. Pilots progress through three distinct aerial courses—navigating city skylines, industrial wind turbines, and tight warehouse interiors—while mastering flight telemetry, turbo boost management, and FPV/TPV camera perspectives.

---

## Objective and Modes

- **Multi-Stage Flight Courses:** Pilot the quadcopter from the launch pad through all sequential checkpoint gates and land safely to record your completion time.
  - **Level 01: Skyline (`Stage01_Skyline`)** – High-altitude city corridor flight with turbine wind hazards.
  - **Level 02: Industrial (`Stage02_IndustrialZone`)** – Industrial obstacle course featuring active ventilation turbines that push the drone off course.
  - **Level 03: Warehouse (`Stage03_Warehouse`)** – Tight indoor precision flying around warehouse structures.
- **Free Flight Mode:** Explore open airspace with no gate timers or route restrictions.
- **Best Time Tracking:** Records fastest run times locally via `PlayerPrefs`.
- **Collision & Safety Rules:**
  - Colliding with buildings, obstacles, or the ground triggers **Drone Crashed**.
  - Active **Industrial Ventilation Turbines** generate directional wind zones (`TurbineWindZone`) that physically push the drone backward even while hovering.
  - Pressing **`R`** immediately resets the drone's position and restarts the current stage.

---

## Stage Progression

| Stage | Scene | Flight Focus & Hazards |
| :--- | :--- | :--- |
| **Main Menu** | `Mainlevel.unity` | Stage selection (`Level 01–03` / `Free Flight`), **Settings** menu, and **Leave** button |
| **Level 01** | `Stage01_Skyline.unity` | Vertical takeoff, skyline navigation, and initial turbine wind resistance |
| **Level 02** | `Stage02_IndustrialZone.unity` | Tighter corridors, dynamic banking turns, and strong directional wind push |
| **Level 03** | `Stage03_Warehouse.unity` | Close-quarters indoor maneuvering, precision yaw control, and speed management |
| **Bonus** | Free Flight | Unrestricted open-airspace exploration |

---

## Controls

| Key / Input | Action |
| :--- | :--- |
| **`W` / `A` / `S` / `D`** | Move (pitch forward/back, roll left/right) |
| **`Space`** | Ascend (increase throttle) |
| **`Left Ctrl`** | Descend (decrease throttle) |
| **`Q` / `E`** | Rotate (yaw left / right) |
| **`Left Shift`** | Turbo Boost (uses rechargeable Boost Energy) |
| **`Mouse`** | Yaw / Tilt camera & steering |
| **`Tab`** | Toggle camera view (**FPV / TPV**) |
| **`R`** | Reset position / Restart stage |
| **`Esc`** | Pause / Resume game |
| **On-Screen UI** | Select stage, open **Settings**, retry, return to menu, or **Leave** (quit) |

---

## Key Features

- **Custom Quadcopter Physics (`DroneController.cs`):** Responsive flight handling with selectable **Flight Modes** (e.g., *Easy*) and handling **Presets** (e.g., *Balanced*), plus external wind-velocity simulation so turbine fans realistically push the drone without being canceled out by hover damping.
- **Flight Data HUD:** Real-time display for Flight Mode, Preset, Speed (`m/s`), Boost Energy bar, boost status, and elapsed stage timer.
- **On-Screen Flight Controls Panel:** Quick-reference keybind overlay during gameplay.
- **Audio & UI Polish:** Dedicated `AudioManager` and settings panel alongside a clean icon-based **Leave** button (`SceneLoader.QuitGame()`) on the main menu.

---

## Unity Version and Requirements

| Specification | Details |
| :--- | :--- |
| **Unity Editor Version** | Unity `6000.3.8f1` (Unity 6.3 LTS) |
| **Render Pipeline** | Universal Render Pipeline (URP) |
| **Main Scene** | `Assets/Aerogate/Scenes/Mainlevel.unity` |
| **Supported Platforms** | Windows (Intel 64-bit) & macOS (Universal: Apple Silicon & Intel) |
| **Input System** | Unity Input System / Keyboard & Mouse |

---

## GitHub Repository

[Go to GitHub Repository](https://github.com/VitouPorleak78/Aerogate.git)

---

## Demo Video

[Watch Aerogate v2.0 on YouTube](https://youtu.be/9OeOICGeuM0)

---

## Setup and Play

Click a link below to download the build directly:

- **[Download for Windows](https://github.com/VitouPorleak78/Aerogate/releases/download/v2.0/Aerogate-v2.0-Windows.zip)**
- **[Download for macOS](https://github.com/VitouPorleak78/Aerogate/releases/download/v2.0/Aerogate-v2.0-macOS.zip)**

### How to run
- **Windows:** Extract the `.zip` folder and double-click `Aerogate.exe`.
- **macOS:** Extract the `.zip` file and open the `Aerogate.app`. *(If macOS blocks it, right-click the app → **Open** → **Open**.)*
