# How to check HSF frame generation in ARK split screen

In **ARK SplitScreen Enhanced** on Steam Win64 `preaquatica` 358.26, choose **SplitScreen + HSF** and keep the game in focus. Press **Ctrl + Home** to open ReShade and look for **GENERATING** in the HSF tab. Both players share the same frame rate.

[Setup guide](split-screen-pc.md) · [Five log samples (CSV)](hsf-samples.csv) · [Test notes in Russian](../TEST-RU.md) · [All player guides](README.md)

On The Island, HSF reported **41.9 real FPS and 83.8 shown FPS** on average across four consecutive samples with both views and frame generation active. Both rates describe the full image shared by the two players. Generated frames can smooth motion while input and simulation continue at the base rate.

![Four active HSF samples. Real FPS ranged from 38.3 to 48.1 and shown FPS from 76.6 to 96.3.](hsf-fps.svg)

## Check HSF on your PC

1. Back up `ShooterGame\Saved` and follow the [installation steps](../README.md#first-game) on a separate copy. Choose **SplitScreen + HSF**. Frame generation is experimental on RTX 20 and 30 series GPUs.
2. Launch ARK without BattlEye. Use Direct3D 11 in windowed or borderless mode. Load a single-player map, wait for the host to spawn and press **Menu** or **Start** on the second controller.
3. Keep ARK in focus for a minute. Press **Ctrl + Home**, open the **HSF** tab and look for **GENERATING**. Switching windows can pause generation. Check again after returning to ARK.
4. Choose **Diagnostics** in Setup to review the last recorded camera and frame generation results. Use the timestamp to check whether the sample belongs to your current session.

## Reading the overlay

[![ARK on The Island with the two players looking out from a cabin and the HSF mini overlay visible in the upper left](split-screen-hsf.jpg)](split-screen-hsf.jpg)

The top-left counter shows **FG** for displayed frames and **BASE** for source frames. In [a second capture at the green obelisk](the-island-split-screen.jpg), it reads **80 FG** and **40 BASE**. Open the full-size images to inspect each player's hotbar. Both images came from later test sessions with automatic P2 joining. The graphs use the earlier log below.

## How we measured

The test used SplitScreen Enhanced 0.2.0 with HSF 0.13 on a copy of Steam PreAquatica 358.26 at 1920 × 1080 on an RTX 3070 Ti Laptop GPU. One physical controller was connected. A test build joined player two automatically and logged both views. The installer ships without automatic joining.

The [CSV](hsf-samples.csv) starts at the first two-player sample. Generation was still off at 52.5 FPS. That single reading cannot establish performance without HSF. Both charts use only the next four readings marked `generating yes`, roughly ten seconds apart. The FPS means give equal weight to each `real` and `shown` reading from the HSF presenter. A longer play session may give different results.

![HSF timer readings were 22.1 to 28.2 ms. Reflex reports were 37.9 to 55.6 ms.](hsf-latency.svg)

The chart uses the `HSF timer` and `Reflex report` fields from the same log entries. Subtracting them cannot tell you how much delay frame generation adds. This test did not measure the time between a controller press and a visible response.

## What happens just after P2 joins

![Source and displayed FPS for all five samples in each of two later sessions, including a brief low reading at the green obelisk](hsf-sessions.svg)

The [two capture sessions](hsf-sessions.csv) use the first log entry confirming both survivors as time zero for each run. At the green obelisk the presenter reported 0.5 real and 0.9 shown FPS at the first reading. The next reading was 40.8 and 81.6. A single screenshot of the counter misses that variation. These sparse samples cannot establish the duration or cause of the slowdown.
