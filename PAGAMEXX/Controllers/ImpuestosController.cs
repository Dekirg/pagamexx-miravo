using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PAGAMEXX.Data;
using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

namespace PAGAMEXX.Controllers
{
    [Authorize]
    public class ImpuestosController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ImpuestosController(ApplicationDbContext context)
        {
            _context = context;
        }

        private int ObtenerIdEmpresa()
        {
            var idEmpresaClaim = User.FindFirst("IdEmpresa")?.Value;
            return int.TryParse(idEmpresaClaim, out int id) ? id : 0;
        }

        public async Task<IActionResult> Index(decimal saldoFavorAnterior = 0m)
        {
            int idEmpresa = ObtenerIdEmpresa();

            var ventasQuery = _context.Ventas.AsQueryable();
            var gastosQuery = _context.Gastos.AsQueryable();

            if (idEmpresa > 0)
            {
                ventasQuery = ventasQuery.Where(v => v.IdEmpresa == idEmpresa);
                gastosQuery = gastosQuery.Where(g => g.IdEmpresa == idEmpresa);
            }

            var ventas = await ventasQuery.ToListAsync();
            var gastos = await gastosQuery.ToListAsync();

            decimal totalVentasNeto = 0m;
            decimal totalVentasIgv = 0m;

            foreach (var v in ventas)
            {
                decimal montoTotal = GetDecimalProp(v, "MontoTotal", "Monto", "MontoBase");
                decimal montoBase = GetDecimalProp(v, "MontoBase", "Subtotal");
                decimal igvVenta = GetDecimalProp(v, "Igv", "IGV", "MontoIGV");

                if (montoBase <= 0m && montoTotal > 0m)
                {
                    montoBase = Math.Round(montoTotal / 1.18m, 2);
                }

                if (igvVenta <= 0m && montoTotal > 0m)
                {
                    igvVenta = Math.Round(montoTotal - montoBase, 2);
                }

                totalVentasNeto += montoBase;
                totalVentasIgv += igvVenta;
            }

            decimal totalComprasIgv = 0m;
            decimal totalGastosMonto = 0m;

            foreach (var g in gastos)
            {
                decimal montoGasto = GetDecimalProp(g, "Monto", "MontoTotal", "Subtotal");
                decimal igvGasto = GetDecimalProp(g, "Igv", "IGV", "MontoIGV");

                if (igvGasto <= 0m && montoGasto > 0m)
                {
                    decimal baseGasto = Math.Round(montoGasto / 1.18m, 2);
                    igvGasto = Math.Round(montoGasto - baseGasto, 2);
                }

                totalGastosMonto += montoGasto;
                totalComprasIgv += igvGasto;
            }

            totalVentasNeto = Math.Round(totalVentasNeto, 2);
            totalVentasIgv = Math.Round(totalVentasIgv, 2);
            totalComprasIgv = Math.Round(totalComprasIgv, 2);
            saldoFavorAnterior = Math.Max(0m, Math.Round(saldoFavorAnterior, 2));

            // Liquidación Mensual (IGV + Saldo a Favor + Pago a Cuenta Renta 1.5% sobre venta neta)
            decimal diferenciaIgv = totalVentasIgv - totalComprasIgv - saldoFavorAnterior;
            decimal igvResultante = diferenciaIgv > 0m ? Math.Round(diferenciaIgv, 2) : 0m;
            decimal saldoFavorPeriodo = diferenciaIgv < 0m ? Math.Round(Math.Abs(diferenciaIgv), 2) : 0m;
            decimal pagoACuentaRenta = Math.Round(totalVentasNeto * 0.015m, 2);
            decimal totalImpuestos = Math.Round(igvResultante + pagoACuentaRenta, 2);

            ViewBag.CantidadVentas = ventas.Count;
            ViewBag.CantidadGastos = gastos.Count;
            ViewBag.TotalVentasNeto = totalVentasNeto;
            ViewBag.TotalGastosMonto = totalGastosMonto;
            ViewBag.IgvDebito = totalVentasIgv;
            ViewBag.IgvCredito = totalComprasIgv;
            ViewBag.SaldoFavorAnterior = saldoFavorAnterior;
            ViewBag.IgvResultante = igvResultante;
            ViewBag.SaldoFavorIgv = saldoFavorPeriodo;
            ViewBag.PagoRenta = pagoACuentaRenta;
            ViewBag.TotalImpuestos = totalImpuestos;

            return View();
        }

        private static decimal GetDecimalProp(object obj, params string[] propertyNames)
        {
            if (obj == null) return 0m;
            var type = obj.GetType();
            foreach (var name in propertyNames)
            {
                var prop = type.GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
                if (prop != null)
                {
                    var val = prop.GetValue(obj);
                    if (val != null && decimal.TryParse(val.ToString(), out var dec))
                        return dec;
                }
            }
            return 0m;
        }
    }
}
