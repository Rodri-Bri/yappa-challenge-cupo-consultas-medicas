using ConsultasPlan.Contracts.Auth;
using ConsultasPlan.Security;
using FluentValidation;

namespace ConsultasPlan.Validators;

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(r => r.NombreUsuario)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(MensajesValidacion.Obligatorio)
            .Matches(ReglasCredenciales.PatronNombreUsuario).WithMessage(MensajesValidacion.UsuarioFormato);

        RuleFor(r => r.Password)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(MensajesValidacion.Obligatorio)
            .MaximumLength(ReglasCredenciales.LargoMaximoPassword).WithMessage(MensajesValidacion.PasswordLargo);
    }
}
