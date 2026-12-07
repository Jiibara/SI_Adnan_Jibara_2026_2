-- Faturamento da Ordem de Serviço: nota de saída (produtos) e nota de serviço (serviços).
--
-- A nota de serviço é guardada em notas_saida com tipo_nota = 'SERVICO', para reaproveitar
-- a confirmação, o cancelamento e as contas a receber (contas_receber referencia notas_saida).
-- Os serviços da nota ficam em servicos_nf_saida; os produtos continuam em produtos_nf_saida.
-- numero_os liga a nota à OS de origem, como numero_compra liga a nota de entrada à compra.
--
-- Como rodar (dono das tabelas = postgres; o adminkerp não pode alterar tabelas):
--   psql -h 127.0.0.1 -p 5432 -U postgres -d kerp -f scripts/os-notas.sql      (banco local)
--   psql -h 127.0.0.1 -p 5434 -U postgres -d kerp -f scripts/os-notas.sql      (servidor, com o túnel)
-- Pode ser rodado mais de uma vez: o que já existir é mantido.

\set ON_ERROR_STOP on

BEGIN;

-- ===================== notas_saida: tipo e OS de origem =====================

ALTER TABLE notas_saida ADD COLUMN IF NOT EXISTS tipo_nota character varying(10) DEFAULT 'PRODUTO' NOT NULL;
ALTER TABLE notas_saida ADD COLUMN IF NOT EXISTS numero_os integer;

DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'ck_notas_saida_tipo_nota') THEN
        ALTER TABLE notas_saida
            ADD CONSTRAINT ck_notas_saida_tipo_nota CHECK (tipo_nota IN ('PRODUTO', 'SERVICO'));
    END IF;

    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'fk_notas_saida_ordem_servicos') THEN
        ALTER TABLE notas_saida
            ADD CONSTRAINT fk_notas_saida_ordem_servicos
            FOREIGN KEY (numero_os) REFERENCES ordem_servicos (numero_os);
    END IF;
END $$;

-- Uma OS gera no máximo uma nota de cada tipo que não esteja cancelada.
CREATE UNIQUE INDEX IF NOT EXISTS ux_notas_saida_os_tipo
    ON notas_saida (numero_os, tipo_nota)
    WHERE numero_os IS NOT NULL AND situacao <> 'CANCELADA';

-- ===================== servicos_nf_saida: itens da nota de serviço =====================

CREATE TABLE IF NOT EXISTS servicos_nf_saida (
    numero character varying(9) NOT NULL,
    serie character varying(3) NOT NULL,
    modelo character varying(2) NOT NULL,
    id_cliente integer NOT NULL,
    id_servico integer NOT NULL,
    quantidade numeric(12,3) NOT NULL,
    valor_unitario numeric(10,2) NOT NULL,
    desconto_percentual numeric(8,4) DEFAULT 0 NOT NULL,
    desconto_valor numeric(12,2) DEFAULT 0 NOT NULL,
    valor_total numeric(10,2) NOT NULL,
    data_criacao timestamp without time zone DEFAULT CURRENT_TIMESTAMP NOT NULL,
    data_ultima_alteracao timestamp without time zone DEFAULT CURRENT_TIMESTAMP NOT NULL,
    id_usuario_ultima_alteracao integer,
    CONSTRAINT servicos_nf_saida_pkey PRIMARY KEY (numero, serie, modelo, id_cliente, id_servico),
    CONSTRAINT fk_servicos_nf_saida_nota FOREIGN KEY (numero, modelo, serie, id_cliente)
        REFERENCES notas_saida (numero, modelo, serie, id_cliente) ON DELETE CASCADE,
    CONSTRAINT fk_servicos_nf_saida_servico FOREIGN KEY (id_servico) REFERENCES servicos (id_servico),
    CONSTRAINT ck_servicos_nf_saida_valores CHECK (
        quantidade > 0 AND valor_unitario >= 0 AND valor_total >= 0 AND desconto_valor >= 0
        AND desconto_percentual >= 0 AND desconto_percentual <= 100)
);

DROP TRIGGER IF EXISTS trg_set_data_alteracao ON servicos_nf_saida;
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON servicos_nf_saida
    FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

GRANT SELECT, INSERT, UPDATE, DELETE ON TABLE servicos_nf_saida TO adminkerp;

COMMIT;

\echo 'Faturamento da OS instalado: notas_saida.tipo_nota, notas_saida.numero_os e servicos_nf_saida.'
