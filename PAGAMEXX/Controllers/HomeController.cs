using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PAGAMEXX.Data;
using PAGAMEXX.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

namespace PAGAMEXX.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string? periodo = "todos")
        {
            var ventas = await _context.Ventas.ToListAsync();
            var gastos = await _context.Gastos.ToListAsync();
            var colaboradores = await _context.Colaboradores.ToListAsync();
            var recibos = await _context.RecibosHonorarios.ToListAsync();

            var periodoNormalizado = (periodo ?? "todos").Trim().ToLower();
            if (periodoNormalizado == "2026-10" || periodoNormalizado == "2026-11" || periodoNormalizado == "2026-12")
            {
                var partes = periodoNormalizado.Split('-');
                int anio = int.Parse(partes[0]);
                int mes = int.Parse(partes[1]);

                ventas = ventas.Where(v =>
                {
                    var f = GetDateProp(v, "FechaEmision", "Fecha");
                    return f != DateTime.MinValue && f.Year == anio && f.Month == mes;
                }).ToList();

                gastos = gastos.Where(g =>
                {
                    var f = GetDateProp(g, "FechaPago", "Fecha");
                    return f != DateTime.MinValue && f.Year == anio && f.Month == mes;
                }).ToList();
            }
            else
            {
                periodoNormalizado = "todos";
            }

            // 1. Metric as actuales
            decimal totalVentas = ventas.Sum(v => GetDecimalProp(v, "MontoTotal", "Monto", "MontoBase"));
            decimal igvVentas = ventas.Sum(v => GetDecimalProp(v, "Igv", "IGV", "MontoIGV"));

            decimal totalGastos = gastos.Sum(g => GetDecimalProp(g, "Monto", "MontoTotal", "Subtotal"));
            decimal igvGastos = gastos.Sum(g =>
            {
                var igvDirecto = GetDecimalProp(g, "Igv", "IGV", "MontoIGV");
                if (igvDirecto > 0) return igvDirecto;
                var monto = GetDecimalProp(g, "Monto", "MontoTotal");
                return Math.Round(monto - (monto / 1.18m), 2);
            });

            decimal totalPlanilla = colaboradores.Sum(c => c.SueldoBase);
            decimal totalHonorarios = recibos.Sum(r => r.MontoTotal);
            int recibosPendientes = recibos.Count(r =>
                !string.Equals(r.EstadoPago, "Pagado", StringComparison.OrdinalIgnoreCase));

            decimal utilidadNeta = totalVentas - totalGastos - totalPlanilla - totalHonorarios;
            decimal igvAPagar = (igvVentas - igvGastos) > 0 ? Math.Round(igvVentas - igvGastos, 2) : 0m;

            ViewBag.PeriodoSeleccionado = periodoNormalizado;
            ViewBag.TotalVentas = totalVentas;
            ViewBag.TotalGastos = totalGastos;
            ViewBag.TotalPlanilla = totalPlanilla;
            ViewBag.TotalHonorarios = totalHonorarios;
            ViewBag.UtilidadNeta = utilidadNeta;
            ViewBag.IgvAPagar = igvAPagar;
            ViewBag.TotalColaboradores = colaboradores.Count;
            ViewBag.TotalRecibos = recibos.Count;
            ViewBag.RecibosPendientes = recibosPendientes;

            // 2. Motor de Prediccion Financiera y Tributaria
            decimal tasaCrecimientoVentas = 0.12m;
            decimal tasaVariacionGastos = 0.05m;

            decimal ventasProyectadas = Math.Round(totalVentas * (1 + tasaCrecimientoVentas), 2);
            decimal gastosProyectados = Math.Round(totalGastos * (1 + tasaVariacionGastos), 2);
            decimal costosFijosMensuales = totalPlanilla + totalHonorarios;
            decimal utilidadProyectada = Math.Round(ventasProyectadas - gastosProyectados - costosFijosMensuales, 2);

            decimal igvVentasProy = Math.Round(ventasProyectadas - (ventasProyectadas / 1.18m), 2);
            decimal igvGastosProy = Math.Round(gastosProyectados - (gastosProyectados / 1.18m), 2);
            decimal igvProyectado = (igvVentasProy - igvGastosProy) > 0 ? Math.Round(igvVentasProy - igvGastosProy, 2) : 0m;

            decimal puntoEquilibrio = Math.Round(totalGastos + costosFijosMensuales, 2);
            decimal coberturaEquilibrio = puntoEquilibrio > 0
                ? Math.Min(100m, Math.Round((totalVentas / puntoEquilibrio) * 100m, 1))
                : 100m;

            ViewBag.VentasProyectadas = ventasProyectadas;
            ViewBag.GastosProyectados = gastosProyectados;
            ViewBag.UtilidadProyectada = utilidadProyectada;
            ViewBag.IgvProyectado = igvProyectado;
            ViewBag.PuntoEquilibrio = puntoEquilibrio;
            ViewBag.CoberturaEquilibrio = coberturaEquilibrio;

            // 3. Ultimos movimientos combinados (Ventas + Gastos)
            var movimientosVentas = ventas.Select(v => new MovimientoDashboard
            {
                FechaObj = GetDateProp(v, "FechaEmision", "Fecha"),
                Tipo = "Venta",
                Detalle = GetStringProp(v, "Venta registrada", "Cliente", "NumeroComprobante", "RucCliente"),
                Monto = GetDecimalProp(v, "MontoTotal", "Monto", "MontoBase"),
                Estado = GetStringProp(v, "Emitido", "Estado", "TipoComprobante")
            });

            var movimientosGastos = gastos.Select(g =>
            {
                var proveedor = GetStringProp(g, "Proveedor", "Proveedor");
                var concepto = GetStringProp(g, "Gasto", "Concepto");
                return new MovimientoDashboard
                {
                    FechaObj = GetDateProp(g, "FechaPago", "Fecha"),
                    Tipo = "Gasto",
                    Detalle = proveedor + " - " + concepto,
                    Monto = GetDecimalProp(g, "Monto", "MontoTotal", "Subtotal"),
                    Estado = GetStringProp(g, "Operativo", "Categoria")
                };
            });

            var ultimosMovimientos = movimientosVentas
                .Concat(movimientosGastos)
                .OrderByDescending(m => m.FechaObj)
                .Take(8)
                .Select(m => new MovimientoDashboardItem
                {
                    Fecha = m.FechaObj == DateTime.MinValue ? "-" : m.FechaObj.ToString("dd/MM/yyyy"),
                    Tipo = m.Tipo,
                    Detalle = m.Detalle,
                    Monto = m.Monto,
                    Estado = m.Estado,
                    AlertaDetraccion = m.Monto > 700m
                })
                .ToList();

            ViewBag.UltimosMovimientos = ultimosMovimientos;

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

        private static DateTime GetDateProp(object obj, params string[] propertyNames)
        {
            if (obj == null) return DateTime.MinValue;
            var type = obj.GetType();
            foreach (var name in propertyNames)
            {
                var prop = type.GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
                if (prop != null)
                {
                    var val = prop.GetValue(obj);
                    if (val is DateTime dt) return dt;
                    if (val != null && DateTime.TryParse(val.ToString(), out var parsed)) return parsed;
                }
            }
            return DateTime.MinValue;
        }

        private static string GetStringProp(object obj, string fallback, params string[] propertyNames)
        {
            if (obj == null) return fallback;
            var type = obj.GetType();
            foreach (var name in propertyNames)
            {
                var prop = type.GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
                var val = prop?.GetValue(obj)?.ToString();
                if (!string.IsNullOrWhiteSpace(val))
                    return val;
            }
            return fallback;
        }

        private sealed class MovimientoDashboard
        {
            public DateTime FechaObj { get; set; }
            public string Tipo { get; set; } = string.Empty;
            public string Detalle { get; set; } = string.Empty;
            public decimal Monto { get; set; }
            public string Estado { get; set; } = string.Empty;
        }

        public sealed class MovimientoDashboardItem
        {
            public string Fecha { get; set; } = string.Empty;
            public string Tipo { get; set; } = string.Empty;
            public string Detalle { get; set; } = string.Empty;
            public decimal Monto { get; set; }
            public string Estado { get; set; } = string.Empty;
            public bool AlertaDetraccion { get; set; }
        }
    }
}