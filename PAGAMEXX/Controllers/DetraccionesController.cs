using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PAGAMEXX.Data;

namespace PAGAMEXX.Controllers
{
    public class DetraccionesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DetraccionesController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var ventas = await _context.Ventas.ToListAsync();
            var gastos = await _context.Gastos.ToListAsync();

            // Filtrar o estimar operaciones sujetas a detracción (> S/ 700)
            decimal montoTotalDetraccionesVentas = 0m;
            decimal montoTotalDetraccionesCompras = 0m;

            foreach (var v in ventas)
            {
                dynamic vDyn = v;
                decimal monto = 0m;
                try { monto = (decimal)vDyn.MontoTotal; } catch { try { monto = (decimal)vDyn.Monto; } catch { } }

                if (monto > 700m)
                {
                    montoTotalDetraccionesVentas += monto * 0.10m; // Tasa promedio SPOT 10%
                }
            }

            foreach (var g in gastos)
            {
                dynamic gDyn = g;
                decimal monto = 0m;
                try { monto = (decimal)gDyn.MontoTotal; } catch { try { monto = (decimal)gDyn.Monto; } catch { } }

                if (monto > 700m)
                {
                    montoTotalDetraccionesCompras += monto * 0.10m;
                }
            }

            ViewBag.DetraccionesVentas = montoTotalDetraccionesVentas;
            ViewBag.DetraccionesCompras = montoTotalDetraccionesCompras;
            ViewBag.SaldoEstimadoCuentaBN = montoTotalDetraccionesVentas - montoTotalDetraccionesCompras;

            return View();
        }
    }
}
