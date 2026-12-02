# User Guide

## View a live scan

1. Connect the UNO over USB and find its COM port in **Device Manager → Ports (COM & LPT)**. Close any serial monitor using that port.
2. Double-click `Open-Scanner.cmd` in File Explorer if your port is COM3. For another port, open Windows PowerShell in the project folder and run `powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Run-Radar.ps1 -Port COM3`, substituting your COM port.
3. Wait for the frame count to increase. The green line shows the latest reported angle and the orange points show the most recent usable reading at each sampled angle.
4. Click **Export CSV** to save the frames collected since launch. If the board disconnects, save the frames already collected, reconnect USB, and restart the application.

## Demo without hardware

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Run-Radar.ps1 -Demo
```

Simulated recordings have `source=simulated` in the CSV.

## Record a timed session

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Run-Radar.ps1 -Port COM3 -CaptureSeconds 45 -EvidenceDirectory .\my-capture
```

Each timed session writes `live-capture.csv` and `live-scan.png` in the specified directory. Choose a new directory for each trial to preserve earlier recordings.

| CSV field | Meaning |
| --- | --- |
| `received_utc` | Host receipt timestamp in UTC |
| `angle_deg` | Servo angle reported by the scanner firmware |
| `distance_cm` | Raw integer distance reported by the scanner firmware |
| `x_cm`, `y_cm` | Projected sensor-relative coordinates within the plot range |
| `quality` | `in_display` for 1–120 cm, `no_echo` for zero, or `outside_display` above 120 cm |
| `source` | `serial` for hardware data or `simulated` for demo data |

Malformed input is counted in the interface and omitted from the CSV. When the sensor has no echo it may pause between frames. If the frame count stays flat, check the selected COM port, then place a flat target within the sweep and wait for a reading.
