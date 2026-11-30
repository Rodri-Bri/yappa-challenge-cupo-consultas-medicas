using ConsultasPlan.Contracts.Afiliados;
using FluentValidation;

namespace ConsultasPlan.Validators;

public sealed class ReactivarAfiliadoRequestValidator : AbstractValidator<ReactivarAfiliadoRequest>
{
    public ReactivarAfiliadoRequestValidator()
    {
        RuleFor(r => r.Dni)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(MensajesValidacion.Obligatorio)
            .CumplePatron(ReglasDeCampos.PatronDni, MensajesValidacion.DniFormato);
    }
}
