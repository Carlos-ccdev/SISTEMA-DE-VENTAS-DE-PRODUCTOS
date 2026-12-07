using CapaEntidad;
using System;
using System.Data;
using System.Data.SqlClient;

namespace CapaDatos
{
    public class CD_Dashboard
    {
        // Read-only. Errors are not caught here so the screen can tell them apart from empty data.
        private const string Query = @"
SET NOCOUNT ON;
DECLARE @today datetime = CAST(CAST(GETDATE() AS date) AS datetime);
DECLARE @tomorrow datetime = DATEADD(day, 1, @today);
DECLARE @month datetime = DATEADD(day, 1 - DAY(@today), @today);

SELECT
    ISNULL(SUM(CASE WHEN FechaRegistro >= @today THEN MontoTotal ELSE 0 END), 0),
    ISNULL(SUM(CASE WHEN FechaRegistro >= @today THEN 1 ELSE 0 END), 0),
    ISNULL(SUM(MontoTotal), 0),
    COUNT(*)
FROM VENTA WHERE FechaRegistro >= @month AND FechaRegistro < @tomorrow AND Anulada = 0;

SELECT m.Method, ISNULL(SUM(m.MontoTotal), 0), COUNT(*)
FROM (
    SELECT v.MontoTotal,
        COALESCE(v.MetodoPago, (SELECT TOP 1 p.MetodoPago FROM PAGO p WHERE p.IdVenta = v.IdVenta)) AS Method
    FROM VENTA v WHERE v.FechaRegistro >= @month AND v.FechaRegistro < @tomorrow AND v.Anulada = 0
) m
GROUP BY m.Method;

SELECT ISNULL(SUM(MontoTotal), 0), COUNT(*)
FROM COMPRA WHERE FechaRegistro >= @month AND FechaRegistro < @tomorrow AND Anulada = 0;

SELECT COUNT(*), ISNULL(SUM(Stock), 0) FROM PRODUCTO WHERE Estado = 1;

SELECT COUNT(*) FROM CLIENTE WHERE Estado = 1;

SELECT Codigo, Nombre, Stock FROM PRODUCTO
WHERE Estado = 1 AND Stock <= @lowStock ORDER BY Stock, Nombre;

SELECT TOP 10 v.FechaRegistro, v.NumeroDocumento, v.NombreCliente,
    COALESCE(v.MetodoPago, (SELECT TOP 1 p.MetodoPago FROM PAGO p WHERE p.IdVenta = v.IdVenta)),
    v.MontoTotal, v.Anulada
FROM VENTA v ORDER BY v.FechaRegistro DESC, v.IdVenta DESC;";

        public DashboardSummary GetSummary(int lowStockLimit)
        {
            DashboardSummary summary = new DashboardSummary();

            using (SqlConnection connection = new SqlConnection(Conexion.cadena))
            {
                SqlCommand cmd = new SqlCommand(Query, connection);
                cmd.Parameters.Add("@lowStock", SqlDbType.Int).Value = lowStockLimit;
                connection.Open();

                using (SqlDataReader dr = cmd.ExecuteReader())
                {
                    if (dr.Read())
                    {
                        summary.SalesTodayAmount = Convert.ToDecimal(dr[0]);
                        summary.SalesTodayCount = Convert.ToInt32(dr[1]);
                        summary.SalesMonthAmount = Convert.ToDecimal(dr[2]);
                        summary.SalesMonthCount = Convert.ToInt32(dr[3]);
                    }

                    dr.NextResult();
                    while (dr.Read())
                    {
                        string method = Convert.ToString(dr[0]);
                        if (string.Equals(method, "Efectivo", StringComparison.OrdinalIgnoreCase))
                        {
                            summary.CashAmount = Convert.ToDecimal(dr[1]);
                            summary.CashCount = Convert.ToInt32(dr[2]);
                        }
                        else if (string.Equals(method, "QR", StringComparison.OrdinalIgnoreCase))
                        {
                            summary.QrAmount = Convert.ToDecimal(dr[1]);
                            summary.QrCount = Convert.ToInt32(dr[2]);
                        }
                    }

                    dr.NextResult();
                    if (dr.Read())
                    {
                        summary.PurchasesMonthAmount = Convert.ToDecimal(dr[0]);
                        summary.PurchasesMonthCount = Convert.ToInt32(dr[1]);
                    }

                    dr.NextResult();
                    if (dr.Read())
                    {
                        summary.ActiveProducts = Convert.ToInt32(dr[0]);
                        summary.UnitsInStock = Convert.ToInt32(dr[1]);
                    }

                    dr.NextResult();
                    if (dr.Read())
                        summary.ActiveClients = Convert.ToInt32(dr[0]);

                    dr.NextResult();
                    while (dr.Read())
                    {
                        summary.LowStock.Add(new LowStockItem()
                        {
                            Code = Convert.ToString(dr[0]),
                            Name = Convert.ToString(dr[1]),
                            Stock = Convert.ToInt32(dr[2])
                        });
                    }

                    dr.NextResult();
                    while (dr.Read())
                    {
                        summary.RecentSales.Add(new RecentSale()
                        {
                            Date = Convert.ToDateTime(dr[0]),
                            Number = Convert.ToString(dr[1]),
                            Client = Convert.ToString(dr[2]),
                            PaymentMethod = Convert.ToString(dr[3]),
                            Total = Convert.ToDecimal(dr[4]),
                            IsVoided = Convert.ToBoolean(dr[5])
                        });
                    }
                }
            }

            return summary;
        }
    }
}
