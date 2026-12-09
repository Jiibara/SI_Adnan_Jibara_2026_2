-- Procedimentos sugeridos por defeito.
--
-- No cadastro de Defeitos marcam-se os procedimentos que costumam resolver aquele defeito.
-- Ao abrir uma OS, os procedimentos (ativos) dos defeitos reclamados entram sozinhos no checklist
-- da OS (procedimentos_os), sem checagem; o técnico pode removê-los ou acrescentar outros.
-- Apagar um defeito ou um procedimento remove só as ligações dele (é configuração, não histórico).
--
-- Enquanto este script não for rodado, o sistema funciona como antes (nenhum procedimento automático).
--
-- Como rodar (dono das tabelas = postgres; o adminkerp não pode criar tabelas):
--   psql -h 127.0.0.1 -p 5432 -U postgres -d kerp -f scripts/defeitos-procedimentos.sql      (banco local)
--   psql -h 127.0.0.1 -p 5434 -U postgres -d kerp -f scripts/defeitos-procedimentos.sql      (servidor, com o túnel)
-- Pode ser rodado mais de uma vez. Atualização para bancos já existentes: a migração 0001_estrutura-inicial.sql já inclui isto.

\set ON_ERROR_STOP on

BEGIN;

CREATE TABLE IF NOT EXISTS defeitos_procedimentos (
    id_defeito integer NOT NULL REFERENCES defeitos (id_defeito) ON DELETE CASCADE,
    id_procedimento integer NOT NULL REFERENCES procedimentos (id_procedimento) ON DELETE CASCADE,
    data_criacao timestamp without time zone DEFAULT CURRENT_TIMESTAMP NOT NULL,
    data_ultima_alteracao timestamp without time zone DEFAULT CURRENT_TIMESTAMP NOT NULL,
    id_usuario_ultima_alteracao integer,
    CONSTRAINT pk_defeitos_procedimentos PRIMARY KEY (id_defeito, id_procedimento)
);

CREATE INDEX IF NOT EXISTS ix_defeitos_procedimentos_procedimento
    ON defeitos_procedimentos (id_procedimento);

-- Auditoria padrão (data e usuário de quem fez a alteração).
DROP TRIGGER IF EXISTS trg_set_data_alteracao ON defeitos_procedimentos;
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON defeitos_procedimentos
    FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

GRANT SELECT, INSERT, UPDATE, DELETE ON TABLE defeitos_procedimentos TO adminkerp;

COMMIT;
