# Hardware test results

## Setup

The commercial Arduino UNO scanner remained on the same base while a flat cardboard target was placed in front of it at tape references of 20, 40 and 60 cm. The Windows application received serial data at 9600 baud and exported cumulative CSVs during the session. Tests were recorded on December 2, 2026.

## Reproduce the table

From the repository root, run the following command in Windows PowerShell:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\analysis\Measure-DistanceTrials.ps1
```

| Reference | Exported frames in trial window | Sweeps with matching echoes | Selected echoes | Selected minimum | Selected median | Selected maximum |
| ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 20 cm | 501 | 6 | 83 | 22 cm | 23 cm | 27 cm |
| 40 cm | 581 | 7 | 131 | 42 cm | 43 cm | 46 cm |
| 60 cm | 833 | 10 | 220 | 60 cm | 60 cm | 62 cm |

### Selection method

1. The published captures preserve the original serial export rows within the three non-overlapping windows listed in [the trial manifest](evidence/trials/trials.csv). The windows were chosen retrospectively from sustained changes in the central echoes.
2. The analysis selects readings marked `in_display` in the 75–118 degree sector. It uses 18–28 cm, 32–48 cm and 52–70 cm as distance gates for the three trials, respectively. The gates identify likely returns from the paper target among background objects.
3. A sweep changes when the sequence of reported servo angles reverses. The table counts sweeps containing at least one selected echo. The median error is the selected median minus the tape reference.

### Interpretation

The 20 cm and 40 cm trials both had a selected median 3 cm above the tape reference. The 60 cm trial had a selected median equal to the reference. The result reflects one target and one bench arrangement. Adjacent angular readings are correlated, and the selected-echo count describes the filtered sample. Estimating detection rates or general distance accuracy would require predefined gates, separate reference measurements and independent repeated trials. The 1191–1192 cm values recurring in the captures were outside the visualization range and excluded from the comparison.

## Evidence files

- [20 cm CSV](evidence/trials/trial-20cm.csv)
- [40 cm CSV](evidence/trials/trial-40cm.csv)
- [60 cm CSV](evidence/trials/trial-60cm.csv)
- [Separate integration run](evidence/live-capture.csv) with 146 serial frames over 45 seconds and 32 echoes within the plot range.
