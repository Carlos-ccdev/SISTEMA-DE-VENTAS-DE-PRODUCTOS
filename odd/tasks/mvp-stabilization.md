# MVP stabilization
Branch: fix/mvp-stabilization. Delivery: ask-on-risk. Tests: no runner; MSBuild build plus manual checks.

## Specs
- S1: The database schema and stored procedures are versioned in the project.
- S2: Stock is deducted only once, when the sale is confirmed.
- S3: QR payment is saved correctly.
- S4: Passwords are stored hashed.
- S5: Permissions also control submenus and actions.
- S6: The database connection is configurable per installation.
- S7: Data access errors are no longer hidden.

## Tasks
- [ ] T1 (S1) inline: pending, user exports from SSMS
- [x] T2 (S2) inline: a8a3dd3; build passed; manual check passed (sale 28: stock 9 -> 4 for 5 units)
- [ ] T8 (S8: a cash sale cannot be registered if the amount paid is below the total) inline: "fix(sales): reject cash payments below the total"; build passed, manual check pending
- T3 decision (user): option C, code plus database transaction; database backup required first.
- Note T3: QR sales cannot complete (frmPago omits PAGO.IdVenta, pagoQRRealizado never set); awaiting user decision.
- [ ] T3 (S3) inline: "fix(sales): save QR payments with the sale"; database/001_qr_payment.sql applied after copy-only backup DBSISTEMA_before_qr.bak; rolled-back rehearsal and build passed; manual check pending
- [ ] T4 (S4) inline
- [ ] T5 (S5) inline
- [ ] T6 (S6) inline
- [ ] T7 (S7) inline

## Log
- L1: "si ayudame a corregir los errores en base a tus recomendaciones"
- L2: usp_RegistrarVenta already deducts stock, so the cart deduction doubled it.
- L3: A combined restore/export command was denied by the permission classifier; not retried.
- L4: Baseline MSBuild build passed (exit 0); it modified tracked obj files.
- L5: User approved showing the business QR (uploaded in business settings) when charging; frmPago is lookup only. database/002_business_qr.sql applied after backup. Commit 95a2060.
- L6: User asked to use subagents. Independent static verification: stock, cash, QR and lookup passed; blocker was the QR group covering business controls, fixed in 9485d03 (build passed, visual check pending).
- L8: User correction: "no deberia mas bien mandarme al frm de qr que ahi es donde esta cargada la imagen del qr". Delegated writer, commit 8f6b810: QR sales charge from frmPago; business QR first, built-in QRexample as fallback. Manual check pending. Before selling, remove the built-in personal QR (it also shows an expired date, 2026-11-09).
- L9: User asked to complete QR payment reports and boleta/factura. Delegated writer: db1ff8a, 33df72f; database/003_payment_report.sql applied after backup; build passed; screens, Excel and PDF not run. Sale 00014 has no PAGO row. Independent verification requested.
- L10: User approved report phase 1 and asked for a full QA. Phase 1: d6c864a, 8a45ffc, 67f1b30, a5e686e, 2bf0d85; scratch build passed; screens not run. QA delegated.
- L11: QA verdict: not sellable yet. Blockers: no fresh install (schema, seed, connection), built-in sample QR fallback, name input filters, editable sale price, sale number count(*)+1, plaintext passwords, iTextSharp AGPL licence (to confirm). Root-caused: permissions combo, user login/confirmation, stale id after delete. Role listing needs the symptom. Awaiting user approval for the next batch.
- L12: User approved QA step 1. Commits f8036bb, 6a784d3, 865b7b1, cae2bf6 (sample bank QRs removed; they remain in git history). Rebuild passed; verification delegated; screens not run. Open: role listing symptom; supplier/client/product screens still use row index after sorting.
- L13: Pending items and QA step 2 done: 87dcec6, 9a93bcb, 580dded; database/004 applied after backup DBSISTEMA_before_step2.bak (run 004 again if 001 is re-run). Independent verification found no blockers; screens, concurrency load and encoded PDF rendering not run. Open: step 3 (install script, backup, voids, cash closing, PDF licence), role listing symptom, client email warns but saves.
- L14: User asked for logo theme, home dashboard and responsive forms. Commits f92ad98, 47d089c, plus smaller minimum window size. Verification: no blockers, dashboard figures match SQL; visual check by user pending. Advisories: synchronous queries on login/dashboard, logo bitmap reloaded on each return, a card detail line clips at some scaling.
- L15: User reported another screen appearing quickly when opening Roles. Cause (harness): blank panel plus resize after Show. Fix 42e4ec1; rebuild passed; awaiting user confirmation.
- L7: Advisories: frmPago does not show the transaction number and can keep a previous image; payment report is empty (DETALLE_PAGO has no rows); stock check takes no lock.
- L16: Password rules and branding done (0ccf9f7, 4770395). Final QA verdict: not ready to sell. Missing, in order: clean install script, PDF licence and course code rights, installer with connection setup, backup/restore, void/return, cash closing, error handling plus product name/icon/old assets, manual end-to-end test.
- L17: AGPL PDF library replaced (7722c67): PDFsharp 1.50.5147 (MIT per empira's repository) and HtmlRenderer 1.5.2 (BSD-3). Verification: no blockers; unbroken names up to the 30-character limit untested. Do not upgrade PDFsharp without checking its licence. Third-party notices must ship. Install script (database/000_install.sql) still pending the user's decision on the first administrator.
- L18: User reported payment detail failures and asked for predictive number search including QR. Commits 7442b3d, dd5179c; verification found no blockers. Open: sale 00014 has no PAGO row; suggestions stop at 15; clicking a non-focusable area leaves the list open; install script still pending.
- L19: Predictive search added to every search box (702e3ef). Static verification reproduced no serious defect. Isolated rebuild passed on 2026-12-06 with warnings only; screens not run. Install script still pending.
