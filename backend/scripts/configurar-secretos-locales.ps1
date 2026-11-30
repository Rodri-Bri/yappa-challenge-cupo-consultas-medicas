param(
    [Parameter(Mandatory = $true)] [string] $UsuarioAdministrador,
    [Parameter(Mandatory = $true)] [SecureString] $PasswordAdministrador,
    [Parameter(Mandatory = $true)] [string] $UsuarioOperador,
    [Parameter(Mandatory = $true)] [SecureString] $PasswordOperador
)

$ErrorActionPreference = 'Stop'

function ConvertirATexto([SecureString] $valor) {
    [System.Net.NetworkCredential]::new('', $valor).Password
}

$bytes = New-Object byte[] 48
[System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)

$secretos = [ordered]@{
    'Jwt:SigningKey'                              = [Convert]::ToBase64String($bytes)
    'UsuariosIniciales:Usuarios:0:NombreUsuario' = $UsuarioAdministrador
    'UsuariosIniciales:Usuarios:0:Password'      = ConvertirATexto $PasswordAdministrador
    'UsuariosIniciales:Usuarios:0:Rol'           = 'Administrador'
    'UsuariosIniciales:Usuarios:1:NombreUsuario' = $UsuarioOperador
    'UsuariosIniciales:Usuarios:1:Password'      = ConvertirATexto $PasswordOperador
    'UsuariosIniciales:Usuarios:1:Rol'           = 'Operador'
}

$proyecto = Join-Path $PSScriptRoot '..\ConsultasPlan.csproj'
$temporal = [System.IO.Path]::GetTempFileName()
try {
    [System.IO.File]::WriteAllText($temporal, ($secretos | ConvertTo-Json), [System.Text.UTF8Encoding]::new($false))
    $proceso = Start-Process -FilePath 'dotnet' -ArgumentList @('user-secrets', 'set', '--project', "`"$proyecto`"") `
        -RedirectStandardInput $temporal -NoNewWindow -Wait -PassThru
    if ($proceso.ExitCode -ne 0) { throw 'No se pudieron guardar los secretos locales.' }
}
finally {
    Remove-Item $temporal -Force -ErrorAction SilentlyContinue
}

Write-Host 'Secretos locales guardados con dotnet user-secrets (fuera del repositorio).'
