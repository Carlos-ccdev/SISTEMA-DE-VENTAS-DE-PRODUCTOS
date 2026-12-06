-- Payment report: cash and QR payments by date range and payment method.
-- Run against DBSISTEMA after taking a backup: sqlcmd -I -b -d DBSISTEMA -i 003_payment_report.sql
-- Safe to run again. Compatible with SQL Server 2014.
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID('dbo.sp_ReportePago', 'P') IS NULL
    EXEC('CREATE PROCEDURE dbo.sp_ReportePago AS RETURN;');
GO

ALTER PROCEDURE dbo.sp_ReportePago
(
    @fechainicio DATE,
    @fechafin DATE,
    @metodopago VARCHAR(50) = ''
)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT p.IdPago,
           CONVERT(CHAR(10), p.FechaRegistro, 103) AS FechaRegistro,
           p.MetodoPago,
           p.NumeroTransaccion,
           v.TipoDocumento,
           v.NumeroDocumento,
           v.DocumentoCliente,
           v.NombreCliente,
           p.TotalAPagar AS MontoTotal,
           u.NombreCompleto AS UsuarioRegistro
    FROM dbo.PAGO p
    INNER JOIN dbo.VENTA v ON v.IdVenta = p.IdVenta
    INNER JOIN dbo.USUARIO u ON u.IdUsuario = v.IdUsuario
    WHERE p.FechaRegistro >= @fechainicio
      AND p.FechaRegistro < DATEADD(DAY, 1, @fechafin)
      AND (@metodopago = '' OR p.MetodoPago = @metodopago)
    ORDER BY p.FechaRegistro, p.IdPago;
END;
GO
