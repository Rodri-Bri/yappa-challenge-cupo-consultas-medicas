namespace ConsultasPlan.Validators;

public static class ReglasDeCampos
{
    public const int NombreLargoMinimo = 3;
    public const int NombreLargoMaximo = 120;
    public const string PatronNombre = @"^\p{L}[\p{L}\p{M} '.\-]*[\p{L}.]$";
    public const string PatronDni = @"^\d{7,8}$";
    public const int EmailLargoMinimo = 6;
    public const int EmailLargoMaximo = 254;
    public const string PatronEmail = @"^[A-Za-z0-9._%+\-]+@[A-Za-z0-9\-]+(\.[A-Za-z0-9\-]+)*\.[A-Za-z]{2,}$";
    public const string PatronTelefono = @"^\+?\d{8,15}$";
    public const int MotivoLargoMinimo = 3;
    public const int MotivoLargoMaximo = 500;
    public const int AnioMinimoConsulta = 2000;
    public const int AnioMaximoConsulta = 2100;
}

public static class MensajesValidacion
{
    public const string Obligatorio = "El campo es obligatorio.";
    public const string NombreFormato = "El nombre solo puede contener letras, espacios, apóstrofos, puntos y guiones.";
    public const string DniFormato = "El DNI debe tener 7 u 8 dígitos, sin puntos ni espacios.";
    public const string EmailFormato = "El email no tiene un formato válido.";
    public const string TelefonoFormato = "El teléfono debe tener entre 8 y 15 dígitos (puede empezar con +), sin espacios ni guiones.";
    public const string IdentificadorInvalido = "Debe indicar un identificador válido.";
    public const string ModalidadInvalida = "La modalidad indicada no es válida.";
    public const string EstadoInvalido = "El estado indicado no es válido.";
    public const string FechaFutura = "La fecha y hora debe ser posterior al momento actual.";
    public const string TextoConCaracteresDeControl = "El texto contiene caracteres no permitidos.";
    public const string UsuarioFormato = "El usuario solo puede contener letras, números, puntos, guiones y guiones bajos (3 a 50).";
    public const string AnioFueraDeRango = "El año debe estar entre {1} y {2}.";
    public const string PasswordLargo = "La contraseña no puede superar los {MaxLength} caracteres.";

    public static string LargoEntre(string campo, int minimo, int maximo) =>
        $"{campo} debe tener entre {minimo} y {maximo} caracteres.";

    public static string FechaMuyLejana(int diasMaximos) =>
        $"La fecha y hora no puede superar los {diasMaximos} días de anticipación.";
}
