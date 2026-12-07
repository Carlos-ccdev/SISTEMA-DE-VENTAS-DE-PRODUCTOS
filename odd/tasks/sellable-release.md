# Sellable release
Objective: make the system installable and usable by a customer. Branch: fix/mvp-stabilization. Delivery: ask-on-risk (local commits only). No test runner: verify with MSBuild in a scratch copy.

## Specs
- S1: `database/000_install.sql` creates the full database from scratch on a clean SQL Server, equivalent to the current schema including patches 001-004, with required seed data (roles, permissions, catalogs the app needs) and no users or business data.
- S2: The connection is configurable on the customer PC without recompiling; a failed connection offers to configure it instead of crashing.
- S3: When no user exists, first start asks to create the administrator. No default password ships. (Accepted recommendation.)
- S4: Unhandled errors show a readable message and are logged; the app does not just close.
- S5: Backup and restore of the database from the app.
- S6: Void or return a sale. Rules pending the user.
- S7: Cash closing. Rules pending the user.
- S8: Installer. Depends on S1-S3.

## Tasks
- T1 (S1) delegated: done, tested on a temporary database (SQL Server 2014 Express)
- T2 (S2-S4) delegated: committed, scratch build passed, behavior not run; code-review verification found no blockers, runtime checks denied by permissions
- T3 (S5) delegated: committed, build passed, SQL exercised on a test database, app not run; verifier blocker (old-schema restore accepted) fixed, query rechecked; UI restore not run
- T4 (S6), T5 (S7): blocked on user rules
verifier blocker (database check always failed) fixed, exit codes rechecked with sqlcmd

## Log
- L1: "dale hagamos los pasos faltantes usa subagentes para hacerlos mas rapido cualquier cosa me preguntas"
- L2: Route: T1 and T2 are independent with disjoint surfaces, launched in parallel.
- L3: "continua con solucionar los bloqueantes que faltan no olvides tu rol orquestador". Assumption: the installer requires SQL Server already present and does not download it.
- L4: Internal sale codes, no tax integration. User approved "Nota de venta" with the proposed layout (0247409). PDF rendering not checked.
