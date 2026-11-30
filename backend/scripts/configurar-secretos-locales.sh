#!/usr/bin/env bash
set -euo pipefail

read -rp "Usuario administrador: " usuario_admin
read -rsp "Contraseña del administrador (mínimo 12 caracteres): " password_admin; echo
read -rp "Usuario operador: " usuario_operador
read -rsp "Contraseña del operador (mínimo 12 caracteres): " password_operador; echo

clave_jwt="$(openssl rand -base64 48)"
proyecto="$(dirname "$0")/../ConsultasPlan.csproj"

escapar() { printf '%s' "$1" | sed 's/\\/\\\\/g; s/"/\\"/g'; }

cat <<JSON | dotnet user-secrets set --project "$proyecto" > /dev/null
{
  "Jwt:SigningKey": "$(escapar "$clave_jwt")",
  "UsuariosIniciales:Usuarios:0:NombreUsuario": "$(escapar "$usuario_admin")",
  "UsuariosIniciales:Usuarios:0:Password": "$(escapar "$password_admin")",
  "UsuariosIniciales:Usuarios:0:Rol": "Administrador",
  "UsuariosIniciales:Usuarios:1:NombreUsuario": "$(escapar "$usuario_operador")",
  "UsuariosIniciales:Usuarios:1:Password": "$(escapar "$password_operador")",
  "UsuariosIniciales:Usuarios:1:Rol": "Operador"
}
JSON

echo "Secretos locales guardados con dotnet user-secrets (fuera del repositorio)."
