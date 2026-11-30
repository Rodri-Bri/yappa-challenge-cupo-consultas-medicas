using ConsultasPlan.Configuration;
using ConsultasPlan.Contracts.Consultas;
using ConsultasPlan.Services;
using FluentValidation;
using Microsoft.Extensions.Options;

namespace ConsultasPlan.Validators;

public sealed class CrearConsultaRequestValidator : AbstractValidator<CrearConsultaRequest>
{
    public CrearConsultaRequestValidator(IRelojNegocio reloj, IOptions<AgendaOptions> agenda)
    {
        var diasMaximos = agenda.Value.DiasMaximosAnticipacion;

        RuleFor(r => r.AfiliadoId).IdentificadorValido();
        RuleFor(r => r.ProfesionalId).IdentificadorValido();

        RuleFor(r => r.Modalidad)
            .Cascade(CascadeMode.Stop)
            .NotNull().WithMessage(MensajesValidacion.Obligatorio)
            .IsInEnum().WithMessage(MensajesValidacion.ModalidadInvalida);

        RuleFor(r => r.FechaHora)
            .Cascade(CascadeMode.Stop)
            .NotNull().WithMessage(MensajesValidacion.Obligatorio)
            .Must(fecha => reloj.NormalizarFechaHoraLocal(fecha!.Value) > reloj.AhoraLocal)
                .WithMessage(MensajesValidacion.FechaFutura)
            .Must(fecha => reloj.NormalizarFechaHoraLocal(fecha!.Value) <= reloj.AhoraLocal.AddDays(diasMaximos))
                .WithMessage(MensajesValidacion.FechaMuyLejana(diasMaximos));

        RuleFor(r => r.Motivo)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(MensajesValidacion.Obligatorio)
            .LargoRecortadoEntre("El motivo", ReglasDeCampos.MotivoLargoMinimo, ReglasDeCampos.MotivoLargoMaximo)
            .SinCaracteresDeControl();
    }
}
