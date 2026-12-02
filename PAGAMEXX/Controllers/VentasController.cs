using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PAGAMEXX.Data;
using PAGAMEXX.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace PAGAMEXX.Controllers
{
    [Authorize]
    public class VentasController : Controller
    {
        private readonly ApplicationDbContext _context;

        public VentasController(ApplicationDbContext context)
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

        private void ValidarReglasVenta(Venta venta)
        {
            venta.TipoComprobante = (venta.TipoComprobante ?? "Factura").Trim();
            venta.NumeroComprobante = (venta.NumeroComprobante ?? string.Empty).Trim().ToUpper();
            venta.Cliente = (venta.Cliente ?? string.Empty).Trim();
            venta.RucCliente = (venta.RucCliente ?? string.Empty).Trim();

            if (!Regex.IsMatch(venta.NumeroComprobante, @"^[FB]\d{3}-\d{1,8}$"))
            {
                ModelState.AddModelError(nameof(Venta.NumeroComprobante), "El número de comprobante debe tener el formato F001-0001 o B001-0001.");
            }
            else if (venta.TipoComprobante == "Factura" && !venta.NumeroComprobante.StartsWith("F"))
            {
                ModelState.AddModelError(nameof(Venta.NumeroComprobante), "Una Factura Electrónica debe iniciar con la letra F.");
            }
            else if (venta.TipoComprobante == "Boleta" && !venta.NumeroComprobante.StartsWith("B"))
            {
                ModelState.AddModelError(nameof(Venta.NumeroComprobante), "Una Boleta de Venta debe iniciar con la letra B.");
            }

            if (venta.Cliente.Length < 3 || venta.Cliente.Length > 120)
            {
                ModelState.AddModelError(nameof(Venta.Cliente), "El cliente o razón social debe tener entre 3 y 120 caracteres.");
            }

            if (string.IsNullOrWhiteSpace(venta.RucCliente) || !venta.RucCliente.All(char.IsDigit))
            {
                ModelState.AddModelError(nameof(Venta.RucCliente), "El RUC/DNI del cliente debe contener solo números.");
            }
            else if (venta.TipoComprobante == "Factura" && venta.RucCliente.Length != 11)
            {
                ModelState.AddModelError(nameof(Venta.RucCliente), "Para Factura Electrónica el RUC debe tener exactamente 11 dígitos.");
            }
            else if (venta.TipoComprobante == "Boleta" && venta.RucCliente.Length != 8 && venta.RucCliente.Length != 11)
            {
                ModelState.AddModelError(nameof(Venta.RucCliente), "Para Boleta de Venta el documento debe tener 8 dígitos (DNI) u 11 dígitos (RUC).");
            }

            if (venta.MontoTotal <= 0 || venta.MontoTotal > 1000000m)
            {
                ModelState.AddModelError(nameof(Venta.MontoTotal), "El monto total debe ser mayor a S/ 0.00 y no superar S/ 1,000,000.00.");
            }

            if (venta.FechaEmision == default)
            {
                venta.FechaEmision = DateTime.Today;
            }
            else if (venta.FechaEmision.Date > DateTime.Today)
            {
                ModelState.AddModelError(nameof(Venta.FechaEmision), "La fecha de emisión no puede ser futura.");
            }
        }

        public IActionResult Index()
        {
            int idEmpresa = ObtenerIdEmpresa();

            var ventas = _context.Ventas
                .Where(v => v.IdEmpresa == idEmpresa)
                .OrderByDescending(v => v.FechaEmision)
                .ThenByDescending(v => v.IdVenta)
                .ToList();

            ViewBag.CantidadVentas = ventas.Count;
            ViewBag.TotalBase = ventas.Sum(v => v.MontoBase);
            ViewBag.TotalIgv = ventas.Sum(v => v.Igv);
            ViewBag.TotalVentas = ventas.Sum(v => v.MontoTotal);

            return View(ventas);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Crear(Venta venta)
        {
            int idEmpresa = ObtenerIdEmpresa();
            if (idEmpresa == 0)
            {
                TempData["ErrorMessage"] = "Tu usuario no tiene una empresa asignada. No se puede registrar la venta.";
                return RedirectToAction(nameof(Index));
            }

            venta.IdEmpresa = idEmpresa;
            ModelState.Remove(nameof(Venta.IdEmpresa));
            ModelState.Remove(nameof(Venta.Empresa));

            ValidarReglasVenta(venta);

            bool duplicado = _context.Ventas.Any(v =>
                v.IdEmpresa == idEmpresa &&
                v.NumeroComprobante == venta.NumeroComprobante);

            if (duplicado)
            {
                ModelState.AddModelError(nameof(Venta.NumeroComprobante), $"El comprobante {venta.NumeroComprobante} ya está registrado.");
            }

            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "No se registró la venta. " + ErroresDeValidacion();
                return RedirectToAction(nameof(Index));
            }

            decimal total = Math.Round(venta.MontoTotal, 2);
            decimal subtotal = Math.Round(total / 1.18m, 2);
            decimal igv = Math.Round(total - subtotal, 2);

            venta.MontoTotal = total;
            venta.MontoBase = subtotal;
            venta.Igv = igv;

            _context.Ventas.Add(venta);
            _context.SaveChanges();

            TempData["SuccessMessage"] = "Venta registrada exitosamente.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Editar(Venta venta)
        {
            int idEmpresa = ObtenerIdEmpresa();

            ModelState.Remove(nameof(Venta.IdEmpresa));
            ModelState.Remove(nameof(Venta.Empresa));

            ValidarReglasVenta(venta);

            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "No se actualizó la venta. " + ErroresDeValidacion();
                return RedirectToAction(nameof(Index));
            }

            var ventaBd = _context.Ventas
                .FirstOrDefault(v => v.IdVenta == venta.IdVenta && v.IdEmpresa == idEmpresa);

            if (ventaBd == null)
            {
                TempData["ErrorMessage"] = "La venta no existe o no pertenece a tu empresa.";
                return RedirectToAction(nameof(Index));
            }

            decimal total = Math.Round(venta.MontoTotal, 2);
            decimal subtotal = Math.Round(total / 1.18m, 2);
            decimal igv = Math.Round(total - subtotal, 2);

            ventaBd.TipoComprobante = venta.TipoComprobante;
            ventaBd.NumeroComprobante = venta.NumeroComprobante;
            ventaBd.Cliente = venta.Cliente;
            ventaBd.RucCliente = venta.RucCliente;
            ventaBd.FechaEmision = venta.FechaEmision;
            ventaBd.MontoTotal = total;
            ventaBd.MontoBase = subtotal;
            ventaBd.Igv = igv;

            _context.SaveChanges();

            TempData["SuccessMessage"] = "Venta actualizada correctamente.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Eliminar(int id)
        {
            int idEmpresa = ObtenerIdEmpresa();

            var venta = _context.Ventas
                .FirstOrDefault(v => v.IdVenta == id && v.IdEmpresa == idEmpresa);

            if (venta == null)
            {
                TempData["ErrorMessage"] = "La venta no existe o no pertenece a tu empresa.";
                return RedirectToAction(nameof(Index));
            }

            _context.Ventas.Remove(venta);
            _context.SaveChanges();
            TempData["SuccessMessage"] = "Registro eliminado correctamente.";

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CargarDatosDemo()
        {
            int idEmpresa = ObtenerIdEmpresa();
            if (idEmpresa == 0)
            {
                TempData["ErrorMessage"] = "No se detectó una empresa activa.";
                return RedirectToAction(nameof(Index));
            }

            var ventasDemo = new List<(string Tipo, string Serie, string Cliente, string Doc, DateTime Fecha, decimal Total)>
            {
                ("Factura", "F005-0008", "Estudio Creativo Sur S.A.C.", "20604589123", new DateTime(2026, 11, 04), 1450.00m),
                ("Factura", "F005-0009", "Inversiones Miraflores E.I.R.L.", "20548712369", new DateTime(2026, 11, 11), 2360.00m),
                ("Boleta",  "B001-0014", "Valeria Quispe Mendoza", "72485961", new DateTime(2026, 11, 16), 480.00m),
                ("Factura", "F005-0010", "Grupo Comercial Andino S.A.C.", "20608974512", new DateTime(2026, 11, 21), 3186.00m),
                ("Factura", "F005-0011", "Clínica Dental Sonrisa Perú S.A.C.", "20603321458", new DateTime(2026, 11, 27), 1890.00m),
                ("Factura", "F005-0012", "Eventos & Producción Lima S.A.C.", "20607741258", new DateTime(2026, 12, 01), 2650.00m)
            };

            int agregados = 0;
            foreach (var item in ventasDemo)
            {
                bool existe = _context.Ventas.Any(v => v.IdEmpresa == idEmpresa && v.NumeroComprobante == item.Serie);
                if (!existe)
                {
                    decimal baseImp = Math.Round(item.Total / 1.18m, 2);
                    decimal igv = Math.Round(item.Total - baseImp, 2);
                    _context.Ventas.Add(new Venta
                    {
                        IdEmpresa = idEmpresa,
                        TipoComprobante = item.Tipo,
                        NumeroComprobante = item.Serie,
                        Cliente = item.Cliente,
                        RucCliente = item.Doc,
                        FechaEmision = item.Fecha,
                        MontoBase = baseImp,
                        Igv = igv,
                        MontoTotal = item.Total
                    });
                    agregados++;
                }
            }

            if (agregados > 0)
            {
                _context.SaveChanges();
                TempData["SuccessMessage"] = $"Se agregaron {agregados} comprobantes de venta realistas (Nov–Dic 2026).";
            }
            else
            {
                TempData["SuccessMessage"] = "Los comprobantes demo ya estaban cargados en tu historial.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
