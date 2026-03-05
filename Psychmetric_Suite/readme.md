# TEA-Occ — Test of Everyday Attention (Occupational)

A complete C# Windows Forms implementation of the TEA-Occ battery, covering all 5 major attention domains used in occupational neuropsychological assessment.

## Run

```bash
dotnet run --project TeaOccTest.csproj
# Requires .NET 6+ on Windows
```

---

## Subtests

| # | Name | Attention Domain | Task |
|---|------|-----------------|------|
| 1 | **Phone Search** | Selective Attention | Scan a phone directory and click every entry matching a target 2-digit code |
| 2 | **Lottery Task** | Sustained Attention | Identify winning lottery tickets containing all 3 winning numbers |
| 3 | **Elevator Counting** | Working Memory | Count visual tone flashes (simulating floor stops) and recall the count per sequence |
| 4 | **Map Search** | Selective Attention / Speed | Find and click all ★ symbols on a grid of mixed symbols |
| 5 | **Dual Task** | Divided Attention | Track and click a moving dot WHILE monitoring for tone flashes (SPACEBAR) |

---

## Scoring

Each subtest produces a score 0–100:
- **Phone Search**: (hits / targets) × 100 − (false alarms × 3)
- **Lottery**: (correct tickets / total winners) × 100 − (false alarms × 5)
- **Elevator**: (correct sequences / total) × 100
- **Map Search**: (hits / targets) × 100 − (false alarms × 3)
- **Dual Task**: average of dot accuracy % + tone detection %

### Overall Attention Index (OAI)
Mean of all completed subtest scores → normalised to 0–100.

| OAI | Interpretation |
|-----|---------------|
| 80–100 | Strong attentional functioning |
| 60–79  | Mild difficulties in some domains |
| 40–59  | Moderate attention difficulties |
| < 40   | Significant difficulties — consider follow-up |

---

## Controls

| Input | Action |
|-------|--------|
| Click card / press 1–5 | Launch subtest |
| Click items on screen | Select phone entries, lottery tickets, map symbols, dot |
| SPACEBAR | Respond to tone (Dual Task) |
| ENTER / Confirm button | Submit elevator count |
| ESC | Return to menu / end test early |
| R (from menu) | View final report |
