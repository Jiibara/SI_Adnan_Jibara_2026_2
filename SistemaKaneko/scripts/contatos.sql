-- Vários e-mails e telefones por cliente, fornecedor e transportador.
--
-- Cria, para cada um dos três cadastros, uma tabela de e-mails e outra de telefones:
--   clientes_emails / clientes_telefones, fornecedores_emails / fornecedores_telefones,
--   transportadores_emails / transportadores_telefones
-- Chave (id_<cadastro>, sequencia). Cada linha tem um tipo (lista fixa), o nome do contato (opcional) e
-- "principal": no máximo um principal de cada (índice único parcial). O mesmo e-mail/telefone não se
-- repete no mesmo cadastro. Excluir o cadastro exclui os contatos dele.
--
-- As colunas fone/email dos cadastros continuam existindo e guardam o contato PRINCIPAL (o sistema as
-- atualiza ao salvar), para as listas, consultas e a OS continuarem iguais. O e-mail passa de 30 para
-- 50 caracteres (nas tabelas novas e na coluna email dos três cadastros).
--
-- Os fone/email que já existem viram o contato principal (tipo COMERCIAL) de cada cadastro.
--
-- Enquanto este script não for rodado, as telas aceitam só um e-mail e um telefone, como antes.
--
-- Como rodar (dono das tabelas = postgres; o adminkerp não pode criar tabelas):
--   psql -h 127.0.0.1 -p 5432 -U postgres -d kerp -f scripts/contatos.sql      (banco local)
--   psql -h 127.0.0.1 -p 5434 -U postgres -d kerp -f scripts/contatos.sql      (servidor, com o túnel)
-- Pode ser rodado mais de uma vez. Atualização para bancos já existentes: a migração 0001_estrutura-inicial.sql já inclui isto.

\set ON_ERROR_STOP on

BEGIN;

DO $$
DECLARE
    cad text;
    id  text;
BEGIN
    FOREACH cad IN ARRAY ARRAY['clientes', 'fornecedores', 'transportadores'] LOOP
        id := CASE cad WHEN 'clientes' THEN 'id_cliente'
                       WHEN 'fornecedores' THEN 'id_fornecedor'
                       ELSE 'id_transportador' END;

        EXECUTE format('ALTER TABLE %I ALTER COLUMN email TYPE character varying(50)', cad);

        -- ───── E-mails ─────
        EXECUTE format($f$
            CREATE TABLE IF NOT EXISTS %1$I (
                %2$I integer NOT NULL REFERENCES %3$I (%2$I) ON DELETE CASCADE,
                sequencia smallint NOT NULL,
                email character varying(50) NOT NULL,
                tipo character varying(20) DEFAULT 'COMERCIAL' NOT NULL,
                contato character varying(30),
                principal boolean DEFAULT false NOT NULL,
                data_criacao timestamp without time zone DEFAULT CURRENT_TIMESTAMP NOT NULL,
                data_ultima_alteracao timestamp without time zone DEFAULT CURRENT_TIMESTAMP NOT NULL,
                id_usuario_ultima_alteracao integer,
                CONSTRAINT %4$I PRIMARY KEY (%2$I, sequencia),
                CONSTRAINT %5$I CHECK (tipo IN ('COMERCIAL', 'FINANCEIRO', 'COMPRAS', 'VENDAS', 'PESSOAL')),
                CONSTRAINT %6$I CHECK (email = lower(btrim(email)) AND email LIKE '%%_@_%%')
            )$f$,
            cad || '_emails', id, cad,
            'pk_' || cad || '_emails', 'ck_' || cad || '_emails_tipo', 'ck_' || cad || '_emails_email');

        EXECUTE format('CREATE UNIQUE INDEX IF NOT EXISTS %I ON %I (%I) WHERE principal',
            'ux_' || cad || '_emails_principal', cad || '_emails', id);
        EXECUTE format('CREATE UNIQUE INDEX IF NOT EXISTS %I ON %I (%I, email)',
            'ux_' || cad || '_emails_email', cad || '_emails', id);

        -- ───── Telefones (só dígitos, DDD + número) ─────
        EXECUTE format($f$
            CREATE TABLE IF NOT EXISTS %1$I (
                %2$I integer NOT NULL REFERENCES %3$I (%2$I) ON DELETE CASCADE,
                sequencia smallint NOT NULL,
                fone character varying(15) NOT NULL,
                tipo character varying(20) DEFAULT 'COMERCIAL' NOT NULL,
                contato character varying(30),
                principal boolean DEFAULT false NOT NULL,
                data_criacao timestamp without time zone DEFAULT CURRENT_TIMESTAMP NOT NULL,
                data_ultima_alteracao timestamp without time zone DEFAULT CURRENT_TIMESTAMP NOT NULL,
                id_usuario_ultima_alteracao integer,
                CONSTRAINT %4$I PRIMARY KEY (%2$I, sequencia),
                CONSTRAINT %5$I CHECK (tipo IN ('COMERCIAL', 'RESIDENCIAL', 'CELULAR', 'WHATSAPP')),
                CONSTRAINT %6$I CHECK (fone ~ '^[0-9]{10,11}$')
            )$f$,
            cad || '_telefones', id, cad,
            'pk_' || cad || '_telefones', 'ck_' || cad || '_telefones_tipo', 'ck_' || cad || '_telefones_fone');

        EXECUTE format('CREATE UNIQUE INDEX IF NOT EXISTS %I ON %I (%I) WHERE principal',
            'ux_' || cad || '_telefones_principal', cad || '_telefones', id);
        EXECUTE format('CREATE UNIQUE INDEX IF NOT EXISTS %I ON %I (%I, fone)',
            'ux_' || cad || '_telefones_fone', cad || '_telefones', id);

        -- ───── Auditoria e permissões ─────
        EXECUTE format('DROP TRIGGER IF EXISTS trg_set_data_alteracao ON %I', cad || '_emails');
        EXECUTE format('CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON %I
                        FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao()', cad || '_emails');
        EXECUTE format('DROP TRIGGER IF EXISTS trg_set_data_alteracao ON %I', cad || '_telefones');
        EXECUTE format('CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON %I
                        FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao()', cad || '_telefones');

        EXECUTE format('GRANT SELECT, INSERT, UPDATE, DELETE ON TABLE %I, %I TO adminkerp',
            cad || '_emails', cad || '_telefones');

        -- ───── O fone/email atual vira o principal (só quem ainda não tem contatos) ─────
        EXECUTE format($f$
            INSERT INTO %1$I (%2$I, sequencia, email, tipo, principal)
            SELECT c.%2$I, 1, lower(btrim(c.email)), 'COMERCIAL', true
              FROM %3$I c
             WHERE lower(btrim(c.email)) LIKE '%%_@_%%'
               AND NOT EXISTS (SELECT 1 FROM %1$I e WHERE e.%2$I = c.%2$I)$f$,
            cad || '_emails', id, cad);

        EXECUTE format($f$
            INSERT INTO %1$I (%2$I, sequencia, fone, tipo, principal)
            SELECT c.%2$I, 1, regexp_replace(c.fone, '[^0-9]', '', 'g'), 'COMERCIAL', true
              FROM %3$I c
             WHERE regexp_replace(c.fone, '[^0-9]', '', 'g') ~ '^[0-9]{10,11}$'
               AND NOT EXISTS (SELECT 1 FROM %1$I t WHERE t.%2$I = c.%2$I)$f$,
            cad || '_telefones', id, cad);
    END LOOP;
END $$;

COMMIT;
