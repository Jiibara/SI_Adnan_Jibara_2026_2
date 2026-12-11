# Cria (ou recria do zero) o banco kerp_teste usado pelos testes automáticos (SistemaKaneko.Tests).
# É um banco vazio montado pelas migrações (Backend/Migracoes/); cada teste cria os próprios dados.
# Rode este script de novo para voltar ao estado inicial.
#
# Uso:  powershell -ExecutionPolicy Bypass -File scripts\banco-teste.ps1
# Pede a senha do usuário 'postgres' (só ele pode criar bancos).

param(
    [int]$Porta = 5432,
    [string]$PgBin = "C:\Program Files\PostgreSQL\18\bin"
)

& (Join-Path $PSScriptRoot "banco-local.ps1") -Porta $Porta -PgBin $PgBin -Banco "kerp_teste" -Recriar
