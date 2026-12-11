# Aplica as migrações do banco (pasta Backend/Migracoes/) que ainda não rodaram, com o usuário postgres.
# Serve para o banco local, o de testes e o do servidor pelo túnel SSH (porta 5434).
#
# Uso:  powershell -ExecutionPolicy Bypass -File scripts\migrar.ps1                     (kerp local, porta 5432)
#       powershell -ExecutionPolicy Bypass -File scripts\migrar.ps1 -Porta 5434         (servidor, pelo túnel)
#       powershell -ExecutionPolicy Bypass -File scripts\migrar.ps1 -Banco kerp_teste
# Pede a senha do postgres (ou usa $env:PGPASSWORD). No servidor, sem o código-fonte, o mesmo comando é:
#   KERP_MIGRACAO_CONEXAO="Host=...;Database=kerp;Username=postgres;Password=..." dotnet SistemaKaneko.dll migrar

param(
    [string]$Servidor = "127.0.0.1",
    [int]$Porta = 5432,
    [string]$Banco = "kerp",
    [string]$Usuario = "postgres"
)

$ErrorActionPreference = "Stop"
$projeto = Join-Path $PSScriptRoot "..\SistemaKaneko.csproj"

$senha = $env:PGPASSWORD
if (-not $senha) {
    $segura = Read-Host "Senha do usuário '$Usuario' ($Servidor`:$Porta)" -AsSecureString
    $senha = [Runtime.InteropServices.Marshal]::PtrToStringAuto(
        [Runtime.InteropServices.Marshal]::SecureStringToBSTR($segura))
}

# A senha vai por variável de ambiente (não aparece na linha de comando) e é apagada no fim.
$env:KERP_MIGRACAO_CONEXAO = "Host=$Servidor;Port=$Porta;Database=$Banco;Username=$Usuario;Password=$senha"
try {
    & dotnet run --project $projeto --no-launch-profile -- migrar
    if ($LASTEXITCODE -ne 0) { throw "A migração falhou (código $LASTEXITCODE)." }
}
finally {
    Remove-Item Env:KERP_MIGRACAO_CONEXAO -ErrorAction SilentlyContinue
}
