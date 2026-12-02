# Robotic Environmental Perception System

A C# desktop application that reads a commercial Arduino UNO ultrasonic scanner over USB, displays its sweep and echoes in 2D, and exports timestamped measurements for analysis.

![A live UNO scan with the current servo angle in green and measured echoes in orange](evidence/live-scan.png)

*Plot generated from a separate 45-second hardware integration run. The taped-distance trial results are below.*

## Hardware validation

I moved a flat cardboard target to three tape-measured distances from the sensor. The table reports repeated echoes in the target sector, using the recorded trial windows and filters in [Test Results](TEST_RESULTS.md).

![Reconstructed polar scans of the 20, 40 and 60 cm trials, with median readings of 23, 43 and 60 cm](evidence/trial-scan-comparison.png)

*Each panel plots selected echoes from the recorded CSVs on the same 0–80 cm scale. The dashed arc marks the tape reference.*

| Tape reference | Sweeps with matching echoes | Selected echoes | Measured range | Median | Median error |
| ---: | ---: | ---: | ---: | ---: | ---: |
| 20 cm | 6 | 83 | 22–27 cm | 23 cm | +3 cm |
| 40 cm | 7 | 131 | 42–46 cm | 43 cm | +3 cm |
| 60 cm | 10 | 220 | 60–62 cm | 60 cm | 0 cm |

[Trial CSVs and selection criteria](evidence/trials/) · [Analysis script](analysis/Measure-DistanceTrials.ps1) · [User Guide](USER_GUIDE.md)

## Run on Windows

With the scanner connected and listed as **COM3**, double-click `Open-Scanner.cmd`. For a different COM port, check **Device Manager → Ports (COM & LPT)** and substitute the port below. The app uses Windows PowerShell 5.1 and Windows Forms.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Run-Radar.ps1 -Port COM3
```

To see the interface with synthetic data, run the same command with `-Demo` in place of `-Port COM3`. Click **Export CSV** to save the current session. The [User Guide](USER_GUIDE.md) documents the CSV fields and timed capture.

## Implementation

```mermaid
flowchart LR
    A["UNO scanner and vendor firmware"] --> B["CH340 USB serial at 9600 baud"]
    B --> C["C# frame decoder and quality flags"]
    C --> D["2D sweep and echo display"]
    C --> E["Timestamped CSV"]
```

- The decoder assembles newline-delimited `angle_deg,distance_cm` frames across reads, synchronizes at the first line ending, and counts malformed frames.
- The display converts range and reported servo angle to sensor-relative Cartesian points using `x = r * cos(theta)` and `y = r * sin(theta)`. Each plotted angle shows its latest reading.
- CSV export retains zero and out-of-display distances with a quality flag and leaves their coordinates empty. The plotted distance range is 1–120 cm.

## Platform and scope

The Arduino UNO, CH340 USB adapter, servo, ultrasonic sensor and preloaded firmware are from a commercial kit. This repository contains the AI-assisted Windows application, analysis and test evidence. The angle reported by the firmware is a servo command. The three distance trials characterize one bench setup and report range repeatability for the selected echoes.
