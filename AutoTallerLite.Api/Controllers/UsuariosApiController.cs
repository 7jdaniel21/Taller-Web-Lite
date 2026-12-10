using System.Security.Claims;
using AutoTallerLite.Contracts;
using AutoTallerLite.Data;
using AutoTallerLite.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AutoTallerLite.Api.Controllers;

[ApiController]
[Route("api/usuarios")]
[Authorize(Roles = Usuario.RolAdministrador)]
public sealed class UsuariosApiController(
    ApplicationDbContext db,
    IPasswordHasher<Usuario> hasher) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<UsuarioListadoDto>>> Listar(
        [FromQuery] string? rol = null,
        [FromQuery] string? q = null,
        CancellationToken ct = default)
    {
        var consulta = db.Usuarios.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(rol))
        {
            var rolTrim = rol.Trim();
            consulta = consulta.Where(u => u.Rol == rolTrim);
        }

        foreach (var termino in ConsultaTexto.ObtenerTerminos(q))
        {
            var t = termino;
            consulta = consulta.Where(u =>
                u.NombreUsuario.Contains(t) ||
                u.Rol.Contains(t) ||
                (u.Cliente != null && u.Cliente.Nombre.Contains(t)) ||
                (u.Mecanico != null && u.Mecanico.Nombre.Contains(t)));
        }

        var usuarios = await consulta
            .OrderBy(u => u.Rol)
            .ThenBy(u => u.NombreUsuario)
            .Select(u => new UsuarioListadoDto
            {
                UsuarioId = u.UsuarioId,
                NombreUsuario = u.NombreUsuario,
                Rol = u.Rol,
                Activo = u.Activo,
                ClienteId = u.ClienteId,
                ClienteNombre = u.Cliente != null ? u.Cliente.Nombre : null,
                MecanicoId = u.MecanicoId,
                MecanicoNombre = u.Mecanico != null ? u.Mecanico.Nombre : null,
                FechaCreacion = u.FechaCreacion
            })
            .ToListAsync(ct);

        return Ok(usuarios);
    }

    [HttpGet("catalogos")]
    public async Task<ActionResult<UsuariosCatalogosDto>> ObtenerCatalogos(CancellationToken ct = default)
    {
        var clientes = await db.Clientes
            .AsNoTracking()
            .OrderBy(c => c.Nombre)
            .ToListAsync(ct);

        var mecanicos = await db.Mecanicos
            .AsNoTracking()
            .OrderBy(m => m.Nombre)
            .ToListAsync(ct);

        return Ok(new UsuariosCatalogosDto
        {
            Clientes = clientes,
            Mecanicos = mecanicos
        });
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<UsuarioListadoDto>> ObtenerPorId(int id, CancellationToken ct = default)
    {
        var usuario = await db.Usuarios
            .AsNoTracking()
            .Where(u => u.UsuarioId == id)
            .Select(u => new UsuarioListadoDto
            {
                UsuarioId = u.UsuarioId,
                NombreUsuario = u.NombreUsuario,
                Rol = u.Rol,
                Activo = u.Activo,
                ClienteId = u.ClienteId,
                ClienteNombre = u.Cliente != null ? u.Cliente.Nombre : null,
                MecanicoId = u.MecanicoId,
                MecanicoNombre = u.Mecanico != null ? u.Mecanico.Nombre : null,
                FechaCreacion = u.FechaCreacion
            })
            .FirstOrDefaultAsync(ct);

        return usuario is null ? NotFound() : Ok(usuario);
    }

    [HttpPost]
    public async Task<ActionResult<UsuarioListadoDto>> Crear(UsuarioCreateDto input, CancellationToken ct = default)
    {
        var nombre = input.NombreUsuario.Trim();
        var rol = input.Rol.Trim();

        if (!await ValidarUsuarioAsync(null, nombre, rol, input.ClienteId, input.MecanicoId, ct))
            return ValidationProblem(ModelState);

        var entidad = new Usuario
        {
            NombreUsuario = nombre,
            Rol = rol,
            Activo = input.Activo,
            ClienteId = rol == Usuario.RolCliente ? input.ClienteId : null,
            MecanicoId = rol == Usuario.RolMecanico ? input.MecanicoId : null,
            FechaCreacion = DateTime.Now
        };
        entidad.PasswordHash = hasher.HashPassword(entidad, input.Password);

        db.Usuarios.Add(entidad);
        await db.SaveChangesAsync(ct);

        var creado = await ObtenerPorId(entidad.UsuarioId, ct);
        return CreatedAtAction(nameof(ObtenerPorId), new { id = entidad.UsuarioId }, creado.Value);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<UsuarioListadoDto>> Editar(int id, UsuarioUpdateDto input, CancellationToken ct = default)
    {
        var usuario = await db.Usuarios.FindAsync([id], ct);
        if (usuario is null)
            return NotFound();

        var nombre = input.NombreUsuario.Trim();
        var rol = input.Rol.Trim();

        if (!await ValidarUsuarioAsync(id, nombre, rol, input.ClienteId, input.MecanicoId, ct))
            return ValidationProblem(ModelState);

        var eraAdminActivo = usuario.Rol == Usuario.RolAdministrador && usuario.Activo;
        var dejaDeSerAdminActivo = rol != Usuario.RolAdministrador || !input.Activo;

        if (eraAdminActivo && dejaDeSerAdminActivo)
        {
            var otrosAdminsActivos = await db.Usuarios.CountAsync(
                u => u.UsuarioId != id && u.Rol == Usuario.RolAdministrador && u.Activo, ct);
            if (otrosAdminsActivos == 0)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Debe permanecer al menos una cuenta activa con rol Administrador en el sistema.");
                return ValidationProblem(ModelState);
            }
        }

        usuario.NombreUsuario = nombre;
        usuario.Rol = rol;
        usuario.Activo = input.Activo;
        usuario.ClienteId = rol == Usuario.RolCliente ? input.ClienteId : null;
        usuario.MecanicoId = rol == Usuario.RolMecanico ? input.MecanicoId : null;

        if (!string.IsNullOrWhiteSpace(input.NuevaPassword))
        {
            usuario.PasswordHash = hasher.HashPassword(usuario, input.NuevaPassword);
        }

        await db.SaveChangesAsync(ct);

        var actualizado = await ObtenerPorId(id, ct);
        return Ok(actualizado.Value);
    }

    [HttpPost("{id:int}/alternar-estado")]
    public async Task<ActionResult<UsuarioListadoDto>> AlternarEstado(int id, CancellationToken ct = default)
    {
        var usuario = await db.Usuarios.FindAsync([id], ct);
        if (usuario is null)
            return NotFound();

        var usuarioActualId = ObtenerUsuarioIdActual();
        if (usuarioActualId == id && usuario.Activo)
        {
            ModelState.AddModelError(string.Empty, "No puedes desactivar tu propia cuenta mientras tienes sesión iniciada.");
            return ValidationProblem(ModelState);
        }

        if (usuario.Rol == Usuario.RolAdministrador && usuario.Activo)
        {
            var otrosAdminsActivos = await db.Usuarios.CountAsync(
                u => u.UsuarioId != id && u.Rol == Usuario.RolAdministrador && u.Activo, ct);
            if (otrosAdminsActivos == 0)
            {
                ModelState.AddModelError(string.Empty, "Debe permanecer al menos un administrador activo.");
                return ValidationProblem(ModelState);
            }
        }

        usuario.Activo = !usuario.Activo;
        await db.SaveChangesAsync(ct);

        var actualizado = await ObtenerPorId(id, ct);
        return Ok(actualizado.Value);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Eliminar(int id, CancellationToken ct = default)
    {
        var usuario = await db.Usuarios.FindAsync([id], ct);
        if (usuario is null)
            return NotFound();

        if (ObtenerUsuarioIdActual() == id)
        {
            ModelState.AddModelError(string.Empty, "No puedes eliminar tu propia cuenta activa.");
            return ValidationProblem(ModelState);
        }

        if (usuario.Rol == Usuario.RolAdministrador && usuario.Activo)
        {
            var otrosAdminsActivos = await db.Usuarios.CountAsync(
                u => u.UsuarioId != id && u.Rol == Usuario.RolAdministrador && u.Activo, ct);
            if (otrosAdminsActivos == 0)
            {
                ModelState.AddModelError(string.Empty, "No se puede eliminar la última cuenta activa de Administrador.");
                return ValidationProblem(ModelState);
            }
        }

        db.Usuarios.Remove(usuario);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    private async Task<bool> ValidarUsuarioAsync(
        int? usuarioIdActual,
        string nombreUsuario,
        string rol,
        int? clienteId,
        int? mecanicoId,
        CancellationToken ct)
    {
        if (!Usuario.RolesPermitidos.Contains(rol))
        {
            ModelState.AddModelError(nameof(UsuarioCreateDto.Rol), "Selecciona un rol válido (Administrador, Mecanico o Cliente).");
        }

        var existeNombre = await db.Usuarios.AnyAsync(
            u => u.NombreUsuario == nombreUsuario && (!usuarioIdActual.HasValue || u.UsuarioId != usuarioIdActual.Value),
            ct);
        if (existeNombre)
        {
            ModelState.AddModelError(nameof(UsuarioCreateDto.NombreUsuario), "Ya existe una cuenta registrada con ese nombre de usuario.");
        }

        if (rol == Usuario.RolCliente)
        {
            if (!clienteId.HasValue || !await db.Clientes.AnyAsync(c => c.ClienteId == clienteId.Value, ct))
            {
                ModelState.AddModelError(nameof(UsuarioCreateDto.ClienteId), "Selecciona un cliente registrado para vincular esta cuenta.");
            }
        }
        else if (rol == Usuario.RolMecanico)
        {
            if (!mecanicoId.HasValue || !await db.Mecanicos.AnyAsync(m => m.MecanicoId == mecanicoId.Value, ct))
            {
                ModelState.AddModelError(nameof(UsuarioCreateDto.MecanicoId), "Selecciona un mecánico registrado para vincular esta cuenta.");
            }
        }

        return ModelState.IsValid;
    }

    private int? ObtenerUsuarioIdActual()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(raw, out var id) ? id : null;
    }
}

