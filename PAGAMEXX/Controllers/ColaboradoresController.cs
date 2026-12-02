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
    public class ColaboradoresController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ColaboradoresController(ApplicationDbContext context)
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

        private void ValidarColaborador(Colaborador colaborador)
        {
            colaborador.Documento = (colaborador.Documento ?? string.Empty).Trim().ToUpper();
            colaborador.NombresCompletos = (colaborador.NombresCompletos ?? string.Empty).Trim();
            colaborador.Cargo = string.IsNullOrWhiteSpace(colaborador.Cargo) ? "Otro" : colaborador.Cargo.Trim();
            colaborador.RegimenPension = string.IsNullOrWhiteSpace(colaborador.RegimenPension) ? "ONP (13%)" : colaborador.RegimenPension.Trim();

            bool esDniValido = Regex.IsMatch(colaborador.Documento, @"^\d{8}$");
            bool esCeValido = Regex.IsMatch(colaborador.Documento, @"^[A-Z0-9]{9,12}$");

            if (!esDniValido && !esCeValido)
            {
                ModelState.AddModelError(nameof(Colaborador.Documento), "Ingresa un DNI de 8 dígitos o un Carné de Extranjería válido (9 a 12 caracteres).");
            }

            if (colaborador.NombresCompletos.Length < 3 || colaborador.NombresCompletos.Length > 120)
            {
                ModelState.AddModelError(nameof(Colaborador.NombresCompletos), "El nombre completo debe tener entre 3 y 120 caracteres.");
            }

            if (colaborador.SueldoBase <= 0 || colaborador.SueldoBase > 100000m)
            {
                ModelState.AddModelError(nameof(Colaborador.SueldoBase), "El sueldo base debe ser mayor a S/ 0.00 y no superar S/ 100,000.00.");
            }
        }

        public async Task<IActionResult> Index()
        {
            int idEmpresa = ObtenerIdEmpresa();

            var colaboradores = await _context.Colaboradores
                .Where(c => c.IdEmpresa == idEmpresa && c.EstadoActivo)
                .OrderBy(c => c.NombresCompletos)
                .ToListAsync();

            decimal totalPlanilla = Math.Round(colaboradores.Sum(c => c.SueldoBase), 2);
            decimal totalEssalud = Math.Round(totalPlanilla * 0.09m, 2);
            decimal costoTotalEmpleador = Math.Round(totalPlanilla + totalEssalud, 2);

            ViewBag.TotalColaboradores = colaboradores.Count;
            ViewBag.TotalPlanilla = totalPlanilla;
            ViewBag.TotalEssalud = totalEssalud;
            ViewBag.CostoTotalEmpleador = costoTotalEmpleador;

            return View(colaboradores);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Crear(Colaborador colaborador)
        {
            int idEmpresa = ObtenerIdEmpresa();
            if (idEmpresa == 0)
            {
                TempData["ErrorMessage"] = "Tu usuario no tiene una empresa asignada.";
                return RedirectToAction("Login", "Account");
            }

            colaborador.IdEmpresa = idEmpresa;
            colaborador.EstadoActivo = true;
            ModelState.Remove(nameof(Colaborador.IdEmpresa));
            ModelState.Remove("Empresa");

            ValidarColaborador(colaborador);

            bool duplicado = await _context.Colaboradores.AnyAsync(c =>
                c.IdEmpresa == idEmpresa &&
                c.EstadoActivo &&
                c.Documento == colaborador.Documento);

            if (duplicado)
            {
                ModelState.AddModelError(nameof(Colaborador.Documento), $"Ya existe un colaborador activo con el documento {colaborador.Documento}.");
            }

            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "No se registró el colaborador. " + ErroresDeValidacion();
                return RedirectToAction(nameof(Index));
            }

            colaborador.SueldoBase = Math.Round(colaborador.SueldoBase, 2);
            _context.Colaboradores.Add(colaborador);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Colaborador registrado correctamente en la planilla.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Editar(Colaborador colaborador)
        {
            int idEmpresa = ObtenerIdEmpresa();
            if (idEmpresa == 0)
            {
                TempData["ErrorMessage"] = "Tu usuario no tiene una empresa asignada.";
                return RedirectToAction(nameof(Index));
            }

            ModelState.Remove(nameof(Colaborador.IdEmpresa));
            ModelState.Remove("Empresa");

            ValidarColaborador(colaborador);

            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "No se actualizó el colaborador. " + ErroresDeValidacion();
                return RedirectToAction(nameof(Index));
            }

            var colaboradorBd = await _context.Colaboradores
                .FirstOrDefaultAsync(c => c.IdColaborador == colaborador.IdColaborador && c.IdEmpresa == idEmpresa);

            if (colaboradorBd == null)
            {
                TempData["ErrorMessage"] = "El colaborador no existe o no pertenece a tu empresa.";
                return RedirectToAction(nameof(Index));
            }

            bool duplicadoEnOtro = await _context.Colaboradores.AnyAsync(c =>
                c.IdEmpresa == idEmpresa &&
                c.EstadoActivo &&
                c.IdColaborador != colaborador.IdColaborador &&
                c.Documento == colaborador.Documento);

            if (duplicadoEnOtro)
            {
                TempData["ErrorMessage"] = $"Otro colaborador activo ya utiliza el documento {colaborador.Documento}.";
                return RedirectToAction(nameof(Index));
            }

            colaboradorBd.Documento = colaborador.Documento;
            colaboradorBd.NombresCompletos = colaborador.NombresCompletos;
            colaboradorBd.Cargo = colaborador.Cargo;
            colaboradorBd.RegimenPension = colaborador.RegimenPension;
            colaboradorBd.SueldoBase = Math.Round(colaborador.SueldoBase, 2);

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Datos del colaborador actualizados correctamente.";

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Eliminar(int id)
        {
            int idEmpresa = ObtenerIdEmpresa();
            var colaborador = await _context.Colaboradores
                .FirstOrDefaultAsync(c => c.IdColaborador == id && c.IdEmpresa == idEmpresa);

            if (colaborador != null)
            {
                colaborador.EstadoActivo = false;
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Colaborador retirado de la planilla.";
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

            var demo = new List<(string Doc, string Nombre, string Cargo, string Regimen, decimal Sueldo)>
            {
                ("74839201", "Ana Torres Morales", "Creadora de contenido", "ONP (13%)", 1500.00m),
                ("71928340", "Camila Mendoza Rios", "Filmadora", "AFP Integra", 1200.00m),
                ("75102948", "Valeria Paredes Soto", "Editora", "AFP Prima", 1350.00m)
            };

            int agregados = 0;
            foreach (var item in demo)
            {
                bool existe = await _context.Colaboradores.AnyAsync(c =>
                    c.IdEmpresa == idEmpresa && c.EstadoActivo && c.Documento == item.Doc);

                if (!existe)
                {
                    _context.Colaboradores.Add(new Colaborador
                    {
                        IdEmpresa = idEmpresa,
                        Documento = item.Doc,
                        NombresCompletos = item.Nombre,
                        Cargo = item.Cargo,
                        RegimenPension = item.Regimen,
                        SueldoBase = item.Sueldo,
                        EstadoActivo = true
                    });
                    agregados++;
                }
            }

            if (agregados > 0)
            {
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Se cargaron {agregados} colaborador(es) en la planilla.";
            }
            else
            {
                TempData["SuccessMessage"] = "Los colaboradores demo ya están registrados en tu planilla.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}