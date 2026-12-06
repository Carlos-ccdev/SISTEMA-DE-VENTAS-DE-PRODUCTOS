-- Stores the business payment QR image. Safe to run again.
-- sqlcmd -I -b -d DBSISTEMA -i 002_business_qr.sql
IF COL_LENGTH('dbo.NEGOCIO', 'ImagenQR') IS NULL
    ALTER TABLE dbo.NEGOCIO ADD ImagenQR VARBINARY(MAX) NULL;
GO
