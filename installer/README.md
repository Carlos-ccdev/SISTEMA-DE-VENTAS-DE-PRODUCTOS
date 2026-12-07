# Installer

Status: **not compiled and never run** (no Inno Setup compiler on the authoring machine).

## Build

1. Install Inno Setup 6.3 or later (includes `Spanish.isl`).
2. Build the solution in `Release`.
3. Run `ISCC.exe installer\SistemaVentas.iss`. For a build elsewhere, add `/DBuildDir=<folder with the exe>`.
4. Output: `installer\Output\SistemaVentas-Setup.exe`.

## Behavior

- Requires .NET Framework 4.8, an existing SQL Server 2014+ and `sqlcmd`.
- Creates `DBSISTEMA` only when it does not exist (`sqlcmd -I`, because the script needs `QUOTED_IDENTIFIER ON`).
- Writes `%ProgramData%\SistemaVentas\connection.txt` only when absent.
- `/SERVIDOR=name` sets the server for unattended installs.
- Uninstall leaves the database and `%ProgramData%\SistemaVentas`.
- The installing Windows account needs permission to create databases.

## Before shipping

- `AVISOS-DE-TERCEROS.txt` names the licences but does not contain the full MIT, BSD-3-Clause, Apache-2.0
  or AForge texts. Add them from each project's official source, with their copyright lines.
- Test on a clean PC: new install, reinstall over an existing database, uninstall.

## Open: database access per Windows user

The optional task (off by default) gives the local `Users` group `db_datareader`, `db_datawriter` and `EXECUTE`.
Anyone in that group can then read and change the data directly, bypassing the application roles.
Without it, an administrator must grant each account. Backup and restore from the application need more
rights than these (`db_backupoperator` for backup; restore needs server-level rights), which are not granted.
