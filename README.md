# Robotic Environmental Perception System

**English** · [简体中文](README.zh-CN.md)

A C# desktop application that reads a commercial Arduino UNO ultrasonic scanner over USB, displays its sweep and echoes in 2D, and exports timestamped measurements for analysis.

![A live UNO scan with the current servo angle in green and measured echoes in orange](evidence/live-scan.png)

*The green line shows the reported servo angle and orange points mark echoes. This separate 45-second integration run recorded 146 serial frames, including 32 readings within the 1–120 cm plot range. [Recorded frames](evidence/live-capture.csv)*

## Hardware validation

I moved a flat cardboard target to three tape-measured distances from the sensor. I selected trial windows retrospectively and kept echoes within the 75–118° sector and a distance gate for each target placement. The medians describe those selected echoes on this bench. Adjacent readings within a sweep are correlated. [Test method and limitations](TEST_RESULTS.md)

![Reconstructed polar scans of the 20, 40 and 60 cm trials, with median readings of 23, 43 and 60 cm](evidence/trial-scan-comparison.png)

*Each panel plots selected echoes from the recorded CSVs on the same 0–80 cm scale. The dashed arc marks the tape reference.*

| Tape reference | Sweeps with matching echoes | Selected echoes | Selected range | Median | Median − reference |
| ---: | ---: | ---: | ---: | ---: | ---: |
| 20 cm | 6 | 83 | 22–27 cm | 23 cm | +3 cm |
| 40 cm | 7 | 131 | 42–46 cm | 43 cm | +3 cm |
| 60 cm | 10 | 220 | 60–62 cm | 60 cm | 0 cm |

[Trial windows and distance gates](evidence/trials/trials.csv) · [Analysis script](analysis/Measure-DistanceTrials.ps1) · [User Guide](USER_GUIDE.md)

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

## Contributions and firmware attribution

- **Bench work.** I connected the scanner to the Windows host, positioned the cardboard target against tape references, and recorded the hardware runs linked above.
- **Host software.** I used AI assistance to develop the [C# receiver and display](Radar.cs) and prepare the project documentation. The host decodes the serial stream, projects echoes into 2D and exports measurements. The analysis script computes the trial summaries from those exports.
- **Commercial kit.** The supplier provided the UNO-based hardware, CH340 USB interface, servo, ultrasonic sensor and preloaded firmware. That firmware controls the sweep and reports the commanded servo angle and measured distance. The repository distributes the host application and bench evidence. Vendor firmware and kit materials remain with the supplier.
