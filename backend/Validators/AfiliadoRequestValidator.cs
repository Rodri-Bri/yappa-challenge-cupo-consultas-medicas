using ConsultasPlan.Contracts.Afiliados;
using FluentValidation;

namespace ConsultasPlan.Validators;

public sealed class AfiliadoRequestValidator : AbstractValidator<AfiliadoRequest>
{
    public AfiliadoRequestValidator()
    {
        RuleFor(r => r.NombreCompleto)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(MensajesValidacion.Obligatorio)
            .LargoRecortadoEntre("El nombre", ReglasDeCampos.NombreLargoMinimo, ReglasDeCampos.NombreLargoMaximo)
            .CumplePatron(ReglasDeCampos.PatronNombre, MensajesValidacion.NombreFormato);

        RuleFor(r => r.Dni)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(MensajesValidacion.Obligatorio)
            .CumplePatron(ReglasDeCampos.PatronDni, MensajesValidacion.DniFormato);

        RuleFor(r => r.Email)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(MensajesValidacion.Obligatorio)
            .LargoRecortadoEntre("El email", ReglasDeCampos.EmailLargoMinimo, ReglasDeCampos.EmailLargoMaximo)
            .CumplePatron(ReglasDeCampos.PatronEmail, MensajesValidacion.EmailFormato);

        RuleFor(r => r.Telefono)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(MensajesValidacion.Obligatorio)
            .CumplePatron(ReglasDeCampos.PatronTelefono, MensajesValidacion.TelefonoFormato);
    }
}
