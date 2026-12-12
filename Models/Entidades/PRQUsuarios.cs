using System;
using System.Collections.Generic;

namespace SistemaParqueos.Models.Entidades;

public partial class PRQUsuarios
{
    public int Id { get; set; }

    public string Proveedor { get; set; } = null!;

    public string IdentificadorExterno { get; set; } = null!;

    public string Correo { get; set; } = null!;

    public string Nombre { get; set; } = null!;

    public DateTime FechaRegistro { get; set; }

    public virtual ICollection<PRQUsuariosRoles> PRQUsuariosRoles { get; set; } = new List<PRQUsuariosRoles>();
}
