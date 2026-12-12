using System;
using System.Collections.Generic;

namespace SistemaParqueos.Models.Entidades;

public partial class PRQUsuariosRoles
{
    public int IdUsuario { get; set; }

    public int IdRol { get; set; }

    public virtual PRQRoles IdRolNavigation { get; set; } = null!;

    public virtual PRQUsuarios IdUsuarioNavigation { get; set; } = null!;
}
