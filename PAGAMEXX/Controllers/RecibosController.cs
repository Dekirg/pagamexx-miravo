using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PAGAMEXX.Data;
using PAGAMEXX.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace PAGAMEXX.Controllers
{
    [Authorize]
    public class RecibosController : Controller
    {
        private readonly ApplicationDbContext _context;

        public RecibosController(ApplicationDbContext context)
        {
            _context = context;
        }

        private int ObtenerIdEmpresa()
        {
            var idEmpresaClaim = User.FindFirst("IdEmpresa")?.Value;
            return int.TryParse(idEmpresaClaim, out int id) ? id : 0;
        }

        private string ErroresDeValidacion()
        {
            return string.Join(" ", ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .Where(m => !string.IsNullOrWhiteSpace(m))
                .Distinct());
        }

        private void ValidarRecibo(ReciboHonorario recibo)
        {
            recibo.SerieNumero = (recibo.SerieNumero ?? string.Empty).Trim().ToUpper();
            recibo.RucEmisor = (recibo.RucEmisor ?? string.Empty).Trim();
            recibo.NombreEmisor = (recibo.NombreEmisor ?? string.Empty).Trim();
            recibo.Concepto = (recibo.Concepto ?? string.Empty).Trim();
            recibo.EstadoPago = string.Equals(recibo.EstadoPago, "Pendiente", StringComparison.OrdinalIgnoreCase)
                ? "Pendiente"
                : "Pagado";

            if (!Regex.IsMatch(recibo.SerieNumero, @"^[A-Z0-9]{2,6}-\d{1,8}$"))
            {
                ModelState.AddModelError(nameof(ReciboHonorario.SerieNumero), "La serie y número debe tener formato como E001-1 o E001-45.");
            }

            if (!Regex.IsMatch(recibo.RucEmisor, @"^\d{11}$"))
            {
                ModelState.AddModelError(nameof(ReciboHonorario.RucEmisor), "El RUC del emisor debe tener exactamente 11 dígitos numéricos.");
            }

            if (recibo.NombreEmisor.Length < 2 || recibo.NombreEmisor.Length > 120)
            {
                ModelState.AddModelError(nameof(ReciboHonorario.NombreEmisor), "Ingresa el nombre o razón social del emisor (mínimo 2 caracteres).");
            }

            if (recibo.Concepto.Length < 3 || recibo.Concepto.Length > 160)
            {
                ModelState.AddModelError(nameof(ReciboHonorario.Concepto), "El concepto del servicio debe tener entre 3 y 160 caracteres.");
            }

            if (recibo.MontoTotal <= 0 || recibo.MontoTotal > 1000000m)
            {
                ModelState.AddModelError(nameof(ReciboHonorario.MontoTotal), "El monto total debe ser mayor a S/ 0.00 y no superar S/ 1,000,000.00.");
            }
        }

        private static (decimal Retencion, decimal MontoNeto) CalcularMontos(decimal montoTotal, bool tieneSuspension)
        {
            decimal totalRedondeado = Math.Round(montoTotal, 2);
            decimal retencion = (!tieneSuspension && totalRedondeado > 1500m)
                ? Math.Round(totalRedondeado * 0.08m, 2)
                : 0m;
            decimal neto = Math.Round(totalRedondeado - retencion, 2);
            return (retencion, neto);
        }

        public async Task<IActionResult> Index()
        {
            int idEmpresa = ObtenerIdEmpresa();
            var query = _context.RecibosHonorarios.AsQueryable();
            if (idEmpresa > 0)
            {
                query = query.Where(r => r.IdEmpresa == idEmpresa);
            }

            var recibos = await query
                .OrderByDescending(r => r.FechaEmision)
                .ThenByDescending(r => r.IdRecibo)
                .ToListAsync();

            return View(recibos);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Crear([FromForm] ReciboHonorario recibo, bool tieneSuspension = false)
        {
            int idEmpresa = ObtenerIdEmpresa();
            if (idEmpresa == 0)
            {
                TempData["ErrorMessage"] = "No se detectó una empresa activa para registrar el recibo.";
                return RedirectToAction(nameof(Index));
            }

            recibo.IdEmpresa = idEmpresa;
            ModelState.Remove(nameof(ReciboHonorario.IdEmpresa));
            ModelState.Remove("Empresa");

            ValidarRecibo(recibo);

            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "No se registró el recibo. " + ErroresDeValidacion();
                return RedirectToAction(nameof(Index));
            }

            var calculos = CalcularMontos(recibo.MontoTotal, tieneSuspension);
            recibo.MontoTotal = Math.Round(recibo.MontoTotal, 2);
            recibo.Retencion = calculos.Retencion;
            recibo.MontoNeto = calculos.MontoNeto;
            recibo.FechaEmision = recibo.FechaEmision == default ? DateTime.Now : recibo.FechaEmision;

            _context.RecibosHonorarios.Add(recibo);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Recibo por honorarios registrado correctamente.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Editar([FromForm] ReciboHonorario recibo, bool tieneSuspension = false)
        {
            int idEmpresa = ObtenerIdEmpresa();
            ModelState.Remove(nameof(ReciboHonorario.IdEmpresa));
            ModelState.Remove("Empresa");

            ValidarRecibo(recibo);

            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "No se actualizó el recibo. " + ErroresDeValidacion();
                return RedirectToAction(nameof(Index));
            }

            var reciboBd = await _context.RecibosHonorarios
                .FirstOrDefaultAsync(r => r.IdRecibo == recibo.IdRecibo && (idEmpresa == 0 || r.IdEmpresa == idEmpresa));

            if (reciboBd == null)
            {
                TempData["ErrorMessage"] = "El recibo no existe o no pertenece a tu empresa.";
                return RedirectToAction(nameof(Index));
            }

            var calculos = CalcularMontos(recibo.MontoTotal, tieneSuspension);
            reciboBd.SerieNumero = recibo.SerieNumero;
            reciboBd.RucEmisor = recibo.RucEmisor;
            reciboBd.NombreEmisor = recibo.NombreEmisor;
            reciboBd.Concepto = recibo.Concepto;
            reciboBd.MontoTotal = Math.Round(recibo.MontoTotal, 2);
            reciboBd.Retencion = calculos.Retencion;
            reciboBd.MontoNeto = calculos.MontoNeto;
            reciboBd.EstadoPago = recibo.EstadoPago;

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Recibo por honorarios actualizado.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CambiarEstado(int id)
        {
            int idEmpresa = ObtenerIdEmpresa();
            var recibo = await _context.RecibosHonorarios
                .FirstOrDefaultAsync(r => r.IdRecibo == id && (idEmpresa == 0 || r.IdEmpresa == idEmpresa));

            if (recibo != null)
            {
                recibo.EstadoPago = string.Equals(recibo.EstadoPago, "Pagado", StringComparison.OrdinalIgnoreCase)
                    ? "Pendiente"
                    : "Pagado";
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Estado actualizado a '{recibo.EstadoPago}'.";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Eliminar(int id)
        {
            int idEmpresa = ObtenerIdEmpresa();
            var recibo = await _context.RecibosHonorarios
                .FirstOrDefaultAsync(r => r.IdRecibo == id && (idEmpresa == 0 || r.IdEmpresa == idEmpresa));

            if (recibo != null)
            {
                _context.RecibosHonorarios.Remove(recibo);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Recibo eliminado correctamente.";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CargarDemo()
        {
            int idEmpresa = ObtenerIdEmpresa();
            if (idEmpresa == 0)
            {
                TempData["ErrorMessage"] = "No se detectó una empresa activa.";
                return RedirectToAction(nameof(Index));
            }

            var demo = new List<(string Serie, string Ruc, string Emisor, string Concepto, decimal Monto, bool Suspension, string Estado, DateTime Fecha)>
            {
                ("E001-12", "10458912341", "Luis Vargas Medina", "Diseño de piezas gráficas campaña navideña", 1850.00m, false, "Pagado", new DateTime(2026, 11, 12)),
                ("E001-15", "10723456192", "Carla Quispe Ramos", "Edición de video para redes sociales", 950.00m, true, "Pendiente", new DateTime(2026, 11, 24)),
                ("E001-18", "10412098763", "Diego Flores Castro", "Consultoría de analítica y pauta digital", 2200.00m, false, "Pendiente", new DateTime(2026, 12, 01))
            };

            int agregados = 0;
            foreach (var item in demo)
            {
                bool existe = await _context.RecibosHonorarios.AnyAsync(r =>
                    r.IdEmpresa == idEmpresa && r.SerieNumero == item.Serie);

                if (!existe)
                {
                    var calc = CalcularMontos(item.Monto, item.Suspension);
                    _context.RecibosHonorarios.Add(new ReciboHonorario
                    {
                        IdEmpresa = idEmpresa,
                        SerieNumero = item.Serie,
                        RucEmisor = item.Ruc,
                        NombreEmisor = item.Emisor,
                        Concepto = item.Concepto,
                        MontoTotal = item.Monto,
                        Retencion = calc.Retencion,
                        MontoNeto = calc.MontoNeto,
                        EstadoPago = item.Estado,
                        FechaEmision = item.Fecha
                    });
                    agregados++;
                }
            }

            if (agregados > 0)
            {
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Se cargaron {agregados} recibo(s) por honorarios de ejemplo.";
            }
            else
            {
                TempData["SuccessMessage"] = "Los recibos de ejemplo ya están registrados.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
