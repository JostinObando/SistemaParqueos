using System;
using System.Collections.Generic;

namespace SistemaParqueos.Models.Entidades;

public partial class PRQRoles
{
    public int Id { get; set; }

    public string Nombre { get; set; } = null!;

    public virtual ICollection<PRQUsuariosRoles> PRQUsuariosRoles { get; set; } = new List<PRQUsuariosRoles>();
}
