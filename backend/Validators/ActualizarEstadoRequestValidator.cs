using ConsultasPlan.Contracts.Consultas;
using FluentValidation;

namespace ConsultasPlan.Validators;

public sealed class ActualizarEstadoRequestValidator : AbstractValidator<ActualizarEstadoRequest>
{
    public ActualizarEstadoRequestValidator()
    {
        RuleFor(r => r.Estado)
            .Cascade(CascadeMode.Stop)
            .NotNull().WithMessage(MensajesValidacion.Obligatorio)
            .IsInEnum().WithMessage(MensajesValidacion.EstadoInvalido);
    }
}
