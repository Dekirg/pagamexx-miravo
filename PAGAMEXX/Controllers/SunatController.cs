using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PAGAMEXX.Data;

namespace PAGAMEXX.Controllers
{
    [Authorize]
    public class SunatController : Controller
    {
        private readonly ApplicationDbContext _context;

        public SunatController(ApplicationDbContext context)
        {
            _context = context;
        }

        private int ObtenerIdEmpresa()
        {
            var idEmpresaClaim = User.FindFirst("IdEmpresa")?.Value;
            return int.TryParse(idEmpresaClaim, out int id) ? id : 0;
        }

        public async Task<IActionResult> Index()
        {
            int idEmpresa = ObtenerIdEmpresa();

            // 1. Obtener totales de Gastos y Compras de la BD
            var totalGastos = await _context.Gastos
                .Where(g => g.IdEmpresa == idEmpresa)
                .SumAsync(g => (decimal?)g.Monto) ?? 0m;

            // 2. Obtener totales de Ventas reales de la BD
            var totalVentas = await _context.Ventas
                .Where(v => v.IdEmpresa == idEmpresa)
                .SumAsync(v => (decimal?)v.MontoTotal) ?? 0m;

            // 3. Cálculos tributarios (Base Imponible e IGV 18%)
            decimal baseVentas = Math.Round(totalVentas / 1.18m, 2);
            decimal igvDebito = Math.Round(totalVentas - baseVentas, 2); // IGV Ventas

            decimal baseCompras = Math.Round(totalGastos / 1.18m, 2);
            decimal igvCredito = Math.Round(totalGastos - baseCompras, 2); // IGV Compras

            // IGV a pagar = Débito - Crédito (si resulta negativo, es 0)
            decimal igvPagar = Math.Max(0m, igvDebito - igvCredito);

            // Pago a cuenta del Impuesto a la Renta (1.5% sobre la Base Imponible de Ventas)
            decimal rentaPagar = Math.Round(baseVentas * 0.015m, 2);

            ViewBag.TotalVentas = totalVentas;
            ViewBag.TotalGastos = totalGastos;
            ViewBag.IgvDebito = igvDebito;
            ViewBag.IgvCredito = igvCredito;
            ViewBag.IgvPagar = igvPagar;
            ViewBag.RentaPagar = rentaPagar;
            ViewBag.TotalImpuestoEstimado = igvPagar + rentaPagar;

            return View();
        }
    }
}
