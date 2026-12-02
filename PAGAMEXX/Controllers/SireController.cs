using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PAGAMEXX.Data;

namespace PAGAMEXX.Controllers
{
    public class SireController : Controller
    {
        private readonly ApplicationDbContext _context;

        public SireController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var ventas = await _context.Ventas.ToListAsync();
            var gastos = await _context.Gastos.ToListAsync();

            // Procesamiento dinámico para Ventas
            decimal totalVentas = 0m;
            decimal totalVentasIgv = 0m;

            foreach (var v in ventas)
            {
                dynamic vDyn = v;
                try { totalVentas += (decimal)vDyn.MontoTotal; } catch { try { totalVentas += (decimal)vDyn.Monto; } catch { } }
                try { totalVentasIgv += (decimal)vDyn.MontoIGV; } catch { try { totalVentasIgv += (decimal)vDyn.Igv; } catch { } }
            }

            ViewBag.TotalVentasCount = ventas.Count;
            ViewBag.TotalVentasMonto = totalVentas;
            ViewBag.TotalVentasIgv = totalVentasIgv;

            // Procesamiento dinámico para Gastos
            decimal totalCompras = 0m;
            decimal totalComprasIgv = 0m;

            foreach (var g in gastos)
            {
                dynamic gDyn = g;
                try { totalCompras += (decimal)gDyn.MontoTotal; } catch { try { totalCompras += (decimal)gDyn.Monto; } catch { } }
                try { totalComprasIgv += (decimal)gDyn.MontoIGV; } catch { try { totalComprasIgv += (decimal)gDyn.Igv; } catch { } }
            }

            ViewBag.TotalComprasCount = gastos.Count;
            ViewBag.TotalComprasMonto = totalCompras;
            ViewBag.TotalComprasIgv = totalComprasIgv;

            return View();
        }
    }
}