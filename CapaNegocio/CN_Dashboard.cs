using CapaDatos;
using CapaEntidad;

namespace CapaNegocio
{
    public class CN_Dashboard
    {
        public const int LowStockLimit = 5;

        private readonly CD_Dashboard objcd_dashboard = new CD_Dashboard();

        public DashboardSummary GetSummary() => objcd_dashboard.GetSummary(LowStockLimit);
    }
}
