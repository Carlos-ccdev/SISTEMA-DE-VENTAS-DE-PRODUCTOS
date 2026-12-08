# Sellable release
Objective: make the system installable and usable by a customer. Branch: fix/mvp-stabilization. Delivery: ask-on-risk (local commits only). No test runner: verify with MSBuild in a scratch copy.

## Specs
- S1: `database/000_install.sql` creates the full database from scratch on a clean SQL Server, equivalent to the current schema including patches 001-004, with required seed data (roles, permissions, catalogs the app needs) and no users or business data.
- S2: The connection is configurable on the customer PC without recompiling; a failed connection offers to configure it instead of crashing.
- S3: When no user exists, first start asks to create the administrator. No default password ships. (Accepted recommendation.)
- S4: Unhandled errors show a readable message and are logged; the app does not just close.
- S5: Backup and restore of the database from the app.
- S6: Void a whole sale: administrator only, mandatory reason, stock returns, the sale stays marked as voided and is never deleted. No partial returns. Voided sales do not count in totals, reports mark them, and the sale note PDF shows ANULADA.
- S7: Cash closing. Assumption (single till): covers everything since the previous closing; opening amount, cash sales, QR sales shown separately, counted cash, expected cash = opening + cash sales, difference, optional note; saved with user and date, never edited; history list. Voided sales excluded.
- S8: Installer. Depends on S1-S3.

## Tasks
- T1 (S1) delegated: done, tested on a temporary database (SQL Server 2014 Express)
- T2 (S2-S4) delegated: committed, scratch build passed, behavior not run; code-review verification found no blockers, runtime checks denied by permissions
- T3 (S5) delegated: committed, build passed, SQL exercised on a test database, app not run; verifier blocker (old-schema restore accepted) fixed, query rechecked; UI restore not run
- T4 (S6) delegated: committed, build and SQL tests passed, app not run; independent verification passed on a temporary database; UI not run
- T5 (S7) delegated: committed, same evidence as T4; independent verification passed on a temporary database; UI not run
verifier blocker (database check always failed) fixed, exit codes rechecked with sqlcmd

- S9: Input validation and casing, new entries only (existing rows untouched, no database patch). Money accepts comma or point, no thousands, 2 decimals, >= 0.01; whole quantities; no zero-price or inactive-product sales; no crash without categories; valid emails; no silent truncation; trimmed, no blank-only names or space duplicates; casing through CN_Texto. Client and supplier documents: letters and digits, no fixed length.

- S10: Void a whole purchase with the same rules as S6 (administrator only, mandatory reason, marked and never deleted, excluded from totals and marked in reports, detail, search, PDF, Excel). Stock is subtracted; rejected entirely if any product lacks that stock. Assumption: product purchase and sale prices are not reverted.

- S11: Single-location product. Client name required; document optional (when filled: digits, optionally a hyphen complement like 1234567-1A); phone optional (digits only, 7 to 15); email optional (when filled, valid). Empty values never count as duplicates. Sales can be made to a generic "Cliente general" without registering a client. Existing records are not rewritten and stay editable.

- S12: Records with important associations or whose removal would lose data cannot be deleted (a readable message says why and suggests deactivating). The sale PDF shows no empty client document line.

- S13: An administrator can change a product sale price without registering a purchase; a price below purchase price or not above zero is rejected.
- S14: After registering a sale the user is offered the sale note PDF, also without report permissions.
- S15: Editing or deactivating users, changing roles or editing permissions can never leave the system without an active administrator or remove your own administrator access.

## Log
- L1: "dale hagamos los pasos faltantes usa subagentes para hacerlos mas rapido cualquier cosa me preguntas"
- L2: Route: T1 and T2 are independent with disjoint surfaces, launched in parallel.
- L3: "continua con solucionar los bloqueantes que faltan no olvides tu rol orquestador". Assumption: the installer requires SQL Server already present and does not download it.
- L4: Internal sale codes, no tax integration. User approved "Nota de venta" with the proposed layout (0247409). PDF rendering not checked.
- L5: "si haz la anulacion de la venta para que sea uso diario y lo de cierre de caja tmabien si se puede usa sub agente no olvides tu rol orquestador"
- L6: Verifier advisories: first closing includes all history; "1,500" read as 1.50 (not run); deleting a user with closings or voids shows a raw FK error; installer does not ship 005; refunds after a closing show as shortage. Applying 005 to DBSISTEMA awaits the user.
- L7: "si aplica el plan con subagentes no olvides tu rol orquestador"
- L8: "si agrega la anulacion de compras con las mismas reglas"
- L9: T8 (S10) committed in 4b82f7f; independent verification passed on a temporary database; UI not run; 006 not yet applied to DBSISTEMA. Backups taken before 006 are rejected by in-app restore.
- L10: "si aplica los cambios de la tabla, este es para vender a un unico local ya si hay mas sucursales ya seria otro tipo de sistema"
- L11: T9 verified, no blockers. Open: sale PDF prints an empty document line for general sales; client deletion does not detect sales because VENTA.IdCliente is never filled (pre-existing).
- L12: "si me gustaria que corrijas esos detalles usando subagentes no olvides tu rol orquestador donde hay cosas que no se deberian eliminar si tuvieran alguna asociacion importante o datos que se pudieran perder y tambien me gustaria que revises la coherencia en general del sistema como tal"
- L13: T10 independent verification passed (UI not run). Patch 007 applied to DBSISTEMA after backup DBSISTEMA_antes_007_20261207_175551.bak.
- L14: "si corrige esas tres cosas usando subagentes"
- L15: T11 and T12 (fb2d9f8) passed independent verification on a temporary database; UI not run; 008 not yet applied to DBSISTEMA. Open advisories: price box only applies through "Cambiar precio"; no retry if the post-sale PDF fails to save; ObtenerDetalleVenta swallows read errors.
- L16: Patch 008 applied to DBSISTEMA after backup DBSISTEMA_antes_008_20261207_235456.bak. L15 advisories fixed (price typed only in a dialog, PDF retry, detail read errors surface); build passed, UI not run.
- L17: Layout fixes for clipped grid headers, Consultar pago when maximized, and report toolbars; checked with offscreen captures; manual pass pending.
