using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PAGAMEXX.Data;
using PAGAMEXX.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace PAGAMEXX.Controllers
{
    [Authorize]
    public class GastosController : Controller
    {
        private readonly ApplicationDbContext _context;

        public GastosController(ApplicationDbContext context)
        {
            _context = context;
        }

        private int ObtenerIdEmpresa()
        {
            var idEmpresaClaim = User.FindFirst("IdEmpresa")?.Value;
            return int.TryParse(idEmpresaClaim, out int id) ? id : 0;
        }

        private async Task<List<Gasto>> ListarGastos(int idEmpresa)
        {
            return await _context.Gastos
                .Where(g => g.IdEmpresa == idEmpresa)
                .OrderByDescending(g => g.FechaPago)
                .ThenByDescending(g => g.IdGasto)
                .ToListAsync();
        }

        private void ValidarReglasGasto(Gasto gasto)
        {
            gasto.Concepto = (gasto.Concepto ?? string.Empty).Trim();
            gasto.Proveedor = (gasto.Proveedor ?? string.Empty).Trim();
            gasto.Categoria = string.IsNullOrWhiteSpace(gasto.Categoria) ? "Operativo" : gasto.Categoria.Trim();

            if (gasto.Concepto.Length < 3 || gasto.Concepto.Length > 120)
            {
                ModelState.AddModelError(nameof(Gasto.Concepto), "El concepto debe tener entre 3 y 120 caracteres.");
            }

            if (gasto.Proveedor.Length < 2 || gasto.Proveedor.Length > 100)
            {
                ModelState.AddModelError(nameof(Gasto.Proveedor), "El proveedor debe tener entre 2 y 100 caracteres.");
            }
            else if (gasto.Proveedor.All(char.IsDigit) && gasto.Proveedor.Length != 8 && gasto.Proveedor.Length != 11)
            {
                ModelState.AddModelError(nameof(Gasto.Proveedor), "Si el proveedor es numérico, debe tener 8 dígitos (DNI) u 11 dígitos (RUC).");
            }

            if (gasto.Monto <= 0 || gasto.Monto > 1000000m)
            {
                ModelState.AddModelError(nameof(Gasto.Monto), "El monto debe ser mayor a S/ 0.00 y no superar S/ 1,000,000.00.");
            }

            if (gasto.FechaPago == default)
            {
                gasto.FechaPago = DateTime.Today;
            }
            else if (gasto.FechaPago.Date > DateTime.Today)
            {
                ModelState.AddModelError(nameof(Gasto.FechaPago), "La fecha de pago no puede ser futura.");
            }
        }

        public async Task<IActionResult> Index()
        {
            int idEmpresa = ObtenerIdEmpresa();
            return View(await ListarGastos(idEmpresa));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Gasto gasto)
        {
            int idEmpresa = ObtenerIdEmpresa();

            if (idEmpresa == 0)
            {
                TempData["ErrorMessage"] = "Tu usuario no tiene una empresa asignada. No se puede registrar el gasto.";
                return RedirectToAction(nameof(Index));
            }

            gasto.IdEmpresa = idEmpresa;

            ModelState.Remove("Empresa");
            ModelState.Remove(nameof(Gasto.IdEmpresa));

            ValidarReglasGasto(gasto);

            if (ModelState.IsValid)
            {
                gasto.Monto = Math.Round(gasto.Monto, 2);
                _context.Gastos.Add(gasto);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Gasto registrado correctamente.";
                return RedirectToAction(nameof(Index));
            }

            TempData["ErrorMessage"] = "No se registró el gasto. " + string.Join(" ", ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .Where(m => !string.IsNullOrWhiteSpace(m))
                .Distinct());

            return View("Index", await ListarGastos(idEmpresa));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            int idEmpresa = ObtenerIdEmpresa();

            var gasto = await _context.Gastos
                .FirstOrDefaultAsync(m => m.IdGasto == id && m.IdEmpresa == idEmpresa);

            if (gasto == null)
            {
                TempData["ErrorMessage"] = "El gasto no existe o no pertenece a tu empresa.";
                return RedirectToAction(nameof(Index));
            }

            _context.Gastos.Remove(gasto);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Gasto eliminado correctamente.";

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Gasto gasto)
        {
            if (id != gasto.IdGasto) return NotFound();

            int idEmpresa = ObtenerIdEmpresa();

            ModelState.Remove("Empresa");
            ModelState.Remove(nameof(Gasto.IdEmpresa));

            ValidarReglasGasto(gasto);

            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "No se actualizó el gasto. " + string.Join(" ", ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .Where(m => !string.IsNullOrWhiteSpace(m))
                    .Distinct());
                return RedirectToAction(nameof(Index));
            }

            var gastoBd = await _context.Gastos
                .FirstOrDefaultAsync(g => g.IdGasto == id && g.IdEmpresa == idEmpresa);

            if (gastoBd == null) return NotFound();

            gastoBd.Concepto = gasto.Concepto;
            gastoBd.Proveedor = gasto.Proveedor;
            gastoBd.Monto = Math.Round(gasto.Monto, 2);
            gastoBd.FechaPago = gasto.FechaPago;
            gastoBd.Categoria = gasto.Categoria;

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Gasto actualizado correctamente.";

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CargarGastosDemo()
        {
            int idEmpresa = ObtenerIdEmpresa();
            if (idEmpresa == 0)
            {
                TempData["ErrorMessage"] = "No se detectó una empresa activa.";
                return RedirectToAction(nameof(Index));
            }

            var gastosDemo = new List<(string Concepto, string Proveedor, string Categoria, decimal Monto, DateTime Fecha)>
            {
                ("Cajas y embalaje corporativo", "Cartones del Sur S.A.C.", "Logística", 340.00m, new DateTime(2026, 11, 03)),
                ("Campaña Meta Ads Noviembre", "Meta Platforms Ireland", "Marketing", 450.00m, new DateTime(2026, 11, 09)),
                ("Servicio de envíos express Lima", "Olva Courier S.A.C.", "Logística", 285.00m, new DateTime(2026, 11, 14)),
                ("Lote de accesorios y exhibidores", "Importaciones Centro S.A.C.", "Mercadería", 890.00m, new DateTime(2026, 11, 19)),
                ("Hosting Cloud y dominio anual", "Microsoft Azure Perú", "Servicios", 220.00m, new DateTime(2026, 11, 25)),
                ("Suministros de oficina y etiquetas", "Tai Loy S.A.", "Operativo", 195.00m, new DateTime(2026, 12, 01))
            };

            int agregados = 0;
            foreach (var item in gastosDemo)
            {
                bool existe = await _context.Gastos.AnyAsync(g =>
                    g.IdEmpresa == idEmpresa &&
                    g.Concepto == item.Concepto &&
                    g.FechaPago.Date == item.Fecha.Date);

                if (!existe)
                {
                    _context.Gastos.Add(new Gasto
                    {
                        IdEmpresa = idEmpresa,
                        Concepto = item.Concepto,
                        Proveedor = item.Proveedor,
                        Categoria = item.Categoria,
                        Monto = item.Monto,
                        FechaPago = item.Fecha
                    });
                    agregados++;
                }
            }

            if (agregados > 0)
            {
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Se cargaron {agregados} gastos reales entre Noviembre y Diciembre 2026.";
            }
            else
            {
                TempData["SuccessMessage"] = "Los gastos demo ya se encontraban registrados.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}