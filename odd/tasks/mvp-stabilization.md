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
