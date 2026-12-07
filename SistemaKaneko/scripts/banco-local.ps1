# Cria um banco local vazio a partir de scripts\criar-banco.sql (só a estrutura, sem dados),
# para rodar o sistema sem o túnel SSH (perfil "local" do launchSettings).
#
# Uso:  powershell -ExecutionPolicy Bypass -File scripts\banco-local.ps1
#       powershell -ExecutionPolicy Bypass -File scripts\banco-local.ps1 -Recriar     (apaga e recria o kerp local)
# O banco de testes usa este mesmo script: veja scripts\banco-teste.ps1.

param(
    [int]$Porta = 5432,
    [string]$PgBin = "C:\Program Files\PostgreSQL\18\bin",
    [string]$Banco = "kerp",
    [switch]$Recriar
)

$ErrorActionPreference = "Stop"
$psql = Join-Path $PgBin "psql.exe"
$schema = Join-Path $PSScriptRoot "criar-banco.sql"

if (-not (Test-Path $psql)) { throw "psql não encontrado em $psql" }
if (-not (Test-Path $schema)) { throw "Script não encontrado: $schema" }
if ($Banco -notmatch '^[a-z_][a-z0-9_]*$') { throw "Nome de banco inválido: $Banco" }

if (-not $env:PGPASSWORD) {
    $senha = Read-Host "Senha do usuário 'postgres' do PostgreSQL local (porta $Porta)" -AsSecureString
    $env:PGPASSWORD = [Runtime.InteropServices.Marshal]::PtrToStringAuto(
        [Runtime.InteropServices.Marshal]::SecureStringToBSTR($senha))
}

function Invoke-Psql([string]$banco, [string[]]$argumentos) {
    & $psql -h 127.0.0.1 -p $Porta -U postgres -d $banco -v ON_ERROR_STOP=1 -q @argumentos
    if ($LASTEXITCODE -ne 0) { throw "psql falhou (código $LASTEXITCODE)" }
}

try {
    # 1. Role usado pela aplicação (senha de desenvolvimento, só no PostgreSQL local)
    Invoke-Psql "postgres" @("-c", "DO `$`$BEGIN IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'adminkerp') THEN CREATE ROLE adminkerp LOGIN PASSWORD 'kerp'; END IF; END`$`$;")

    # 2. Banco vazio
    $existe = & $psql -h 127.0.0.1 -p $Porta -U postgres -d postgres -tAc "SELECT 1 FROM pg_database WHERE datname = '$Banco'"
    if ($existe -eq "1") {
        if (-not $Recriar) { throw "Já existe um banco '$Banco' na porta $Porta. Rode com -Recriar para apagá-lo e criar de novo." }
        Invoke-Psql "postgres" @("-c", "DROP DATABASE $Banco WITH (FORCE);")
    }
    Invoke-Psql "postgres" @("-c", "CREATE DATABASE $Banco TEMPLATE template0 ENCODING 'UTF8';")

    # 3. Estrutura (tabelas, triggers, índices, permissões do adminkerp)
    Invoke-Psql $Banco @("-f", $schema)

    Write-Host "Banco '$Banco' pronto (vazio)." -ForegroundColor Green
}
finally {
    Remove-Item Env:PGPASSWORD -ErrorAction SilentlyContinue
}
