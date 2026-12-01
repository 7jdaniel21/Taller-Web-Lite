using AutoTallerLite.Data;
using AutoTallerLite.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace AutoTallerLite.Controllers
{
    public class HomeController(ApplicationDbContext db) : Controller
    {
        [Authorize(Roles = Usuario.RolAdministrador)]
        public async Task<IActionResult> Index()
        {
            var modelo = new DashboardViewModel
            {
                TotalClientes = await db.Clientes.CountAsync(),
                TotalVehiculos = await db.Vehiculos.CountAsync(),
                TotalMecanicos = await db.Mecanicos.CountAsync(),
                TotalInspecciones = await db.Inspecciones.CountAsync(),
                TotalObservaciones = await db.ObservacionesOrden.CountAsync(),
                UltimasInspecciones = await db.Inspecciones
                    .AsNoTracking()
                    .OrderByDescending(i => i.Fecha)
                    .Take(5)
                    .ToListAsync()
            };

            return View(modelo);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
