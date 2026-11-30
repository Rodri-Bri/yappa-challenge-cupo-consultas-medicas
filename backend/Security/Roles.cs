namespace ConsultasPlan.Security;

public static class Roles
{
    public const string Administrador = "Administrador";
    public const string Operador = "Operador";
}

public static class PoliticasAutorizacion
{
    public const string SoloAdministrador = "SoloAdministrador";
}

public static class ReglasCredenciales
{
    public const string PatronNombreUsuario = "^[a-zA-Z0-9._-]{3,50}$";
    public const int LargoMaximoNombreUsuario = 50;
    public const int LargoMinimoPassword = 12;
    public const int LargoMaximoPassword = 128;
}
