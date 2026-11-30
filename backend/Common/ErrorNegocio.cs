namespace ConsultasPlan.Common;

public enum TipoError
{
    NoEncontrado,
    Conflicto,
    ReglaDeNegocio
}

public sealed record ErrorNegocio(string Codigo, string Mensaje, TipoError Tipo);
