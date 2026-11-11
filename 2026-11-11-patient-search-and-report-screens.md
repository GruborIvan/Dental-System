# Ordinacija: patient search and report/UZ screens

Status: **approved 2026-11-11** · all five steps are built and waiting for your check · nothing committed yet

## Work to do, in this order

- [?] 1. Report/UZ form: layout and patient header
- [?] 2. Patient without reports: message
- [?] 3. No "save changes?" prompt when nothing changed (+ test project)
- [?] 4. Patient search on Enter / "Pretraži"
- [?] 5. Earlier reports side panel

`[?]` = built and tested here (53 automated tests, rendered screenshots), waiting for your check on a real database.
- [ ] Release to the clinic (once, at the end)

---

## 1. Report/UZ form: layout and patient header

Applies to new report, new UZ and edit report (one window).

| Left column | Right column |
|---|---|
| Lekar | **Dijagnoza**: size unchanged (140) |
| Datum nalaza | **Terapija**: 130 (same as Kontrola) |
| **Anamneza**: tall, about 480 px at 1080p, stretches to the free height | **Kontrola**: 130 (unchanged) |
| | **Opis**: one line, no length limit |

- Header under the title, centered, one line: `Marko Marković · rođen 12.03.2015.`
- Fix the swapped "Ime" / "Prezime" labels on the reports screen (`MedicalReportsView.xaml:48-51`). Names are stored as "Ime Prezime".
- Unchanged: Anamneza, Dijagnoza, Terapija and Kontrola stay required; Opis stays optional and is still not shown or printed.

**Done when:** the layout matches the table at 1920×1080 and 1600×900, the header is visible without scrolling, and the UZ template reads well in the tall Anamneza.

## 2. Patient without reports

- Show only **"Pacijent nema nijedan nalog."** and the two add buttons ("Dodaj novi UZ", "Dodaj novi nalaz").
- Hide the empty form, "Uredi nalaz", "Štampaj" and the pager.

**Done when:** a patient with no reports shows just that; after saving a first report, the normal view appears. Patients with reports look as before.

## 3. No "save changes?" prompt when nothing changed

- **Patient edit:** closing with "Poništi" asks only if something changed. The day, month and year boxes count; changing a value back counts as unchanged.
- **Doctor add and edit forms:** same rule.
- **Report/UZ form:** "Otkaži" and "Nazad" ask before discarding only if something was typed (today they never ask).
- **Not changed:** the new-patient form (still always asks) and the window's X button (still closes without asking).
- Add a small automated **test project** for the "has anything changed" check.

**Done when:** an untouched form closes silently, a changed one asks (No keeps the form and values), saving works as before, and `dotnet test` passes.

## 4. Patient search

- Typing does nothing. **Enter** or a **"Pretraži"** button searches the database. "Pretraži" replaces "Osveži prikaz pacijenata".
- All patients show on open (under 1,000 patients). An empty search + Pretraži shows everyone again.
- Searches the name only. Every typed word must match, in any order, ignoring case and diacritics: "petrovic marko" finds "Marko Petrović"; c finds ć and č, s finds š, z finds ž, dj finds đ. If the database collation does not equate dj and đ, normalise the text in code.
- Order stays as today, no result cap. Show **"Nema rezultata"** when nothing matches.
- After adding or editing a patient, run the current search again.
- If the database is unreachable, show the existing "Server nije dostupan" message and keep the previous list.
- Add tests for the matching rules.

**Done when:** typing triggers no query, both Enter and the button search, a patient created on another PC is found right after, the diacritics cases above work, and `dotnet test` passes.

## 5. Earlier reports side panel

- A **"Prethodni nalazi"** button in the report/UZ form opens a read-only panel beside the form (about 36% of the width). The draft in the form is untouched.
- Panel content: patient name and date of birth only; earlier reports newest first, one at a time, with the ◀ 1 / 4 ▶ pager; text can be selected and copied.
- No earlier reports: "Pacijent nema nijedan nalog."
- Works for new report, new UZ and edit report.
- Screens are 1920×1080 or a bit below, so the panel is the design; check at 1600×900 and 1920×1080. If a PC is narrower than about 1440 px, use the minimize option instead (form can be minimized so the reports window behind it is usable).

**Done when:** text typed in the form is intact after opening and closing the panel, the pager works, and saving or cancelling still refreshes and closes correctly with no orphan windows.

---

## Release

- Release **once**, after all five steps are tested on the dev server.
- The clinic uses the copied folder: `Deploy\Publish-Ordinacija.ps1 -Mode Folder` (for a clean copy publish with `-OutputDir` into an empty folder, then copy it). Keep the previous clinic folder as a backup.
- Each step is its own commit, so any step can be reverted before the release.

## Ground rules

- No database schema changes. UZ and reports share one form. UI text stays Serbian.
- `dotnet build` has 0 errors after every step; login, doctors and printing behave as before.
- Each step is checked by hand on screen before the next one starts.
