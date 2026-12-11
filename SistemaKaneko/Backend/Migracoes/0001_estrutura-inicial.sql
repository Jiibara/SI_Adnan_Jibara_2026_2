-- =====================================================================
-- KERP - Sistema de gestão da assistência técnica Kaneko
-- Script de criação do banco de dados (PostgreSQL 16+)
--
-- Só a estrutura: tabelas, chaves, restrições, índices, view, funções,
-- triggers de auditoria e permissões. Nenhum dado é inserido.
--
-- Primeira migração: é aplicada pelo comando "migrar" (Data/Migracoes.cs), como
-- postgres, num banco vazio. Não edite depois de aplicada: mudanças no banco vão
-- em uma migração nova (0002_..., 0003_...). Veja scripts/banco-local.ps1.
--
-- Auditoria: toda tabela tem data_criacao, data_ultima_alteracao e
-- id_usuario_ultima_alteracao, preenchidas pelo trigger trg_set_data_alteracao
-- (o usuário vem de set_config('app.current_user_id', ...), feito pela aplicação).
-- =====================================================================

SET client_encoding = 'UTF8';

-- =====================================================================
-- USUÁRIO DA APLICAÇÃO
-- Criado sem senha; defina depois: ALTER ROLE adminkerp PASSWORD '...';
-- =====================================================================
DO $$
BEGIN
    IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'adminkerp') THEN
        CREATE ROLE adminkerp LOGIN;
    END IF;
END
$$;

-- =====================================================================
-- EXTENSÕES
-- =====================================================================
CREATE EXTENSION IF NOT EXISTS pgcrypto;  -- crypt()/gen_salt() para senhas BCrypt

-- =====================================================================
-- FUNÇÕES
-- =====================================================================
CREATE FUNCTION historico_permissoes_somente_insercao()
 RETURNS trigger
 LANGUAGE plpgsql
AS $function$
BEGIN
    RAISE EXCEPTION 'O histórico de permissões não pode ser alterado nem excluído.';
END $function$;

CREATE FUNCTION trigger_set_data_alteracao()
 RETURNS trigger
 LANGUAGE plpgsql
AS $function$
DECLARE
    v_user_id INT;
BEGIN
    BEGIN
        v_user_id := NULLIF(
            current_setting('app.current_user_id', true), ''
        )::INT;
    EXCEPTION
        WHEN invalid_text_representation THEN
            v_user_id := NULL;
    END;

    IF TG_OP = 'INSERT' THEN
        NEW.data_criacao := clock_timestamp()::timestamp without time zone;
        NEW.data_ultima_alteracao := clock_timestamp()::timestamp without time zone;
        NEW.id_usuario_ultima_alteracao :=
            COALESCE(v_user_id, NEW.id_usuario_ultima_alteracao);
    ELSE
        NEW.data_criacao := OLD.data_criacao;
        NEW.data_ultima_alteracao := clock_timestamp()::timestamp without time zone;
        NEW.id_usuario_ultima_alteracao := v_user_id;
    END IF;

    RETURN NEW;
END;
$function$;

-- =====================================================================
-- LOCALIZAÇÃO
-- =====================================================================

-- ---------- PAISES: País ----------
CREATE TABLE paises (
    id_pais                      SERIAL       PRIMARY KEY,
    pais                         VARCHAR(55)  NOT NULL,
    sigla                        CHAR(3),
    ddi                          VARCHAR(5),
    moeda                        VARCHAR(5),
    ativo                        BOOLEAN,
    data_criacao                 TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER
);
CREATE UNIQUE INDEX ux_paises_pais ON paises (upper(btrim((pais)::text)));
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON paises FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- ---------- ESTADOS: Estado / UF (pertence a um país) ----------
CREATE TABLE estados (
    id_estado                    SERIAL       PRIMARY KEY,
    estado                       VARCHAR(20)  NOT NULL,
    uf                           CHAR(2),
    id_pais                      INTEGER      NOT NULL,
    ativo                        BOOLEAN,
    data_criacao                 TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER,
    CONSTRAINT fk_estados_paises FOREIGN KEY (id_pais) REFERENCES paises(id_pais)
);
CREATE UNIQUE INDEX ux_estados_pais_estado ON estados (id_pais, upper(btrim((estado)::text)));
CREATE UNIQUE INDEX ux_estados_pais_uf ON estados (id_pais, upper(btrim((uf)::text)));
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON estados FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- ---------- CIDADES: Cidade (pertence a um estado) ----------
CREATE TABLE cidades (
    id_cidade                    SERIAL       PRIMARY KEY,
    cidade                       VARCHAR(40)  NOT NULL,
    ddd                          VARCHAR(3),
    id_estado                    INTEGER      NOT NULL,
    ativo                        BOOLEAN,
    data_criacao                 TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER,
    CONSTRAINT fk_cidades_estados FOREIGN KEY (id_estado) REFERENCES estados(id_estado)
);
CREATE UNIQUE INDEX ux_cidades_estado_cidade ON cidades (id_estado, upper(btrim((cidade)::text)));
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON cidades FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- =====================================================================
-- PAGAMENTO
-- =====================================================================

-- ---------- FORMAS_PAGAMENTOS: Forma de pagamento (dinheiro, Pix, cartão, boleto...) ----------
CREATE TABLE formas_pagamentos (
    id_forma_pagamento           SERIAL       PRIMARY KEY,
    forma_pagamento              VARCHAR(20)  NOT NULL,
    ativo                        BOOLEAN,
    data_criacao                 TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER
);
CREATE UNIQUE INDEX ux_formas_pagamentos_forma ON formas_pagamentos (upper(btrim((forma_pagamento)::text)));
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON formas_pagamentos FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- ---------- CONDICOES_PAGAMENTOS: Condição de pagamento (juros, multa e desconto da condição) ----------
CREATE TABLE condicoes_pagamentos (
    id_condicao_pagamento        SERIAL         PRIMARY KEY,
    condicao_pagamento           VARCHAR(35)    NOT NULL,
    numero_parcela               INTEGER,
    percentual_juro              NUMERIC(10,2)  DEFAULT 0.00,
    percentual_multa             NUMERIC(10,2)  DEFAULT 0.00,
    percentual_desconto          NUMERIC(10,2)  DEFAULT 0.00,
    ativo                        BOOLEAN,
    data_criacao                 TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER
);
CREATE UNIQUE INDEX ux_condicoes_pagamentos_condicao ON condicoes_pagamentos (upper(btrim((condicao_pagamento)::text)));
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON condicoes_pagamentos FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- ---------- PARCELAS: Parcelas de uma condição de pagamento (dias e percentual de cada uma) ----------
CREATE TABLE parcelas (
    id_condicao_pagamento        INTEGER       NOT NULL,
    numero_parcela               INTEGER       NOT NULL,
    percentual                   NUMERIC(5,2)  NOT NULL,
    dias                         INTEGER       NOT NULL DEFAULT 0,
    id_forma_pagamento           INTEGER       NOT NULL,
    data_criacao                 TIMESTAMP     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER,
    CONSTRAINT parcelas_pkey PRIMARY KEY (id_condicao_pagamento, numero_parcela),
    CONSTRAINT fk_parcelas_condicao FOREIGN KEY (id_condicao_pagamento) REFERENCES condicoes_pagamentos(id_condicao_pagamento),
    CONSTRAINT fk_parcelas_forma_pagamento FOREIGN KEY (id_forma_pagamento) REFERENCES formas_pagamentos(id_forma_pagamento)
);
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON parcelas FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- =====================================================================
-- PESSOAS
-- =====================================================================

-- ---------- FUNCOES_FUNCIONARIOS: Função do funcionário ----------
CREATE SEQUENCE funcoes_funcionarios_id_funcao_seq AS INTEGER;
CREATE TABLE funcoes_funcionarios (
    id_funcao_funcionario        INTEGER        NOT NULL DEFAULT nextval('funcoes_funcionarios_id_funcao_seq') PRIMARY KEY,
    funcao_funcionario           VARCHAR(20)    NOT NULL,
    salario_base                 NUMERIC(10,2)  NOT NULL,
    tipo_cnh                     VARCHAR(10),
    ativo                        BOOLEAN,
    data_criacao                 TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER
);
ALTER SEQUENCE funcoes_funcionarios_id_funcao_seq OWNED BY funcoes_funcionarios.id_funcao_funcionario;
CREATE UNIQUE INDEX ux_funcoes_funcionarios_funcao ON funcoes_funcionarios (upper(btrim((funcao_funcionario)::text)));
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON funcoes_funcionarios FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- ---------- FUNCIONARIOS: Funcionário ----------
CREATE TABLE funcionarios (
    id_funcionario               SERIAL         PRIMARY KEY,
    tipo_pessoa                  CHAR(2)        NOT NULL DEFAULT 'PF',
    funcionario                  VARCHAR(50)    NOT NULL,
    apelido                      VARCHAR(50)    NOT NULL,
    logradouro                   VARCHAR(50),
    numero                       INTEGER,
    complemento                  VARCHAR(25),
    bairro                       VARCHAR(25),
    cep                          VARCHAR(8),
    id_cidade                    INTEGER        NOT NULL,
    fone                         VARCHAR(15),
    email                        VARCHAR(30),
    rg_inscest                   VARCHAR(13),
    cpf_cnpj                     VARCHAR(14),
    tipo_cnh                     VARCHAR(10),
    numero_cnh                   INTEGER,
    validade_cnh                 DATE,
    data_nascimento              DATE,
    sexo                         CHAR(1),
    data_admissao                DATE           NOT NULL,
    data_demissao                DATE,
    salario                      NUMERIC(10,2)  NOT NULL,
    id_funcao_funcionario        INTEGER        NOT NULL,
    ativo                        BOOLEAN,
    data_criacao                 TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER,
    CONSTRAINT fk_funcionarios_cidades FOREIGN KEY (id_cidade) REFERENCES cidades(id_cidade),
    CONSTRAINT fk_funcionarios_funcoes FOREIGN KEY (id_funcao_funcionario) REFERENCES funcoes_funcionarios(id_funcao_funcionario)
);
CREATE UNIQUE INDEX ux_funcionarios_cpf_cnpj ON funcionarios (btrim((cpf_cnpj)::text)) WHERE (btrim((cpf_cnpj)::text) <> ''::text);
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON funcionarios FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- ---------- CLIENTES: Cliente (PF/PJ); fone/email guardam o contato principal ----------
CREATE TABLE clientes (
    id_cliente                   SERIAL       PRIMARY KEY,
    tipo_pessoa                  CHAR(2)      NOT NULL DEFAULT 'PJ',
    cliente                      VARCHAR(50)  NOT NULL,
    apelido                      VARCHAR(50)  NOT NULL,
    logradouro                   VARCHAR(50),
    numero                       INTEGER,
    complemento                  VARCHAR(25),
    bairro                       VARCHAR(25),
    cep                          VARCHAR(8),
    id_cidade                    INTEGER      NOT NULL,
    fone                         VARCHAR(15),
    email                        VARCHAR(50),
    rg_inscest                   VARCHAR(13),
    cpf_cnpj                     VARCHAR(14),
    data_nascimento              DATE,
    sexo                         CHAR(1),
    id_condicao_pagamento        INTEGER,
    limite_credito               INTEGER,
    ativo                        BOOLEAN,
    data_criacao                 TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER,
    CONSTRAINT fk_clientes_cidades FOREIGN KEY (id_cidade) REFERENCES cidades(id_cidade),
    CONSTRAINT fk_clientes_condicoes_pagamentos FOREIGN KEY (id_condicao_pagamento) REFERENCES condicoes_pagamentos(id_condicao_pagamento)
);
CREATE UNIQUE INDEX ux_clientes_cpf_cnpj ON clientes (btrim((cpf_cnpj)::text)) WHERE (btrim((cpf_cnpj)::text) <> ''::text);
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON clientes FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- ---------- CLIENTES_TELEFONES: Telefones do cliente (no máximo um principal) ----------
CREATE TABLE clientes_telefones (
    id_cliente                   INTEGER      NOT NULL,
    sequencia                    SMALLINT     NOT NULL,
    fone                         VARCHAR(15)  NOT NULL,
    tipo                         VARCHAR(20)  NOT NULL DEFAULT 'COMERCIAL',
    contato                      VARCHAR(30),
    principal                    BOOLEAN      NOT NULL DEFAULT FALSE,
    data_criacao                 TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER,
    CONSTRAINT pk_clientes_telefones PRIMARY KEY (id_cliente, sequencia),
    CONSTRAINT clientes_telefones_id_cliente_fkey FOREIGN KEY (id_cliente) REFERENCES clientes(id_cliente) ON DELETE CASCADE,
    CONSTRAINT ck_clientes_telefones_fone CHECK (((fone)::text ~ '^[0-9]{10,11}$'::text)),
    CONSTRAINT ck_clientes_telefones_tipo CHECK (((tipo)::text = ANY (ARRAY[('COMERCIAL'::character varying)::text, ('RESIDENCIAL'::character varying)::text, ('CELULAR'::character varying)::text, ('WHATSAPP'::character varying)::text])))
);
CREATE UNIQUE INDEX ux_clientes_telefones_fone ON clientes_telefones (id_cliente, fone);
CREATE UNIQUE INDEX ux_clientes_telefones_principal ON clientes_telefones (id_cliente) WHERE principal;
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON clientes_telefones FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- ---------- CLIENTES_EMAILS: E-mails do cliente (no máximo um principal) ----------
CREATE TABLE clientes_emails (
    id_cliente                   INTEGER      NOT NULL,
    sequencia                    SMALLINT     NOT NULL,
    email                        VARCHAR(50)  NOT NULL,
    tipo                         VARCHAR(20)  NOT NULL DEFAULT 'COMERCIAL',
    contato                      VARCHAR(30),
    principal                    BOOLEAN      NOT NULL DEFAULT FALSE,
    data_criacao                 TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER,
    CONSTRAINT pk_clientes_emails PRIMARY KEY (id_cliente, sequencia),
    CONSTRAINT clientes_emails_id_cliente_fkey FOREIGN KEY (id_cliente) REFERENCES clientes(id_cliente) ON DELETE CASCADE,
    CONSTRAINT ck_clientes_emails_email CHECK ((((email)::text = lower(btrim((email)::text))) AND ((email)::text ~~ '%_@_%'::text))),
    CONSTRAINT ck_clientes_emails_tipo CHECK (((tipo)::text = ANY (ARRAY[('COMERCIAL'::character varying)::text, ('FINANCEIRO'::character varying)::text, ('COMPRAS'::character varying)::text, ('VENDAS'::character varying)::text, ('PESSOAL'::character varying)::text])))
);
CREATE UNIQUE INDEX ux_clientes_emails_email ON clientes_emails (id_cliente, email);
CREATE UNIQUE INDEX ux_clientes_emails_principal ON clientes_emails (id_cliente) WHERE principal;
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON clientes_emails FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- ---------- FORNECEDORES: Fornecedor (PF/PJ); fone/email guardam o contato principal ----------
CREATE TABLE fornecedores (
    id_fornecedor                SERIAL       PRIMARY KEY,
    tipo_pessoa                  CHAR(2)      NOT NULL DEFAULT 'PJ',
    fornecedor                   VARCHAR(50),
    nome_fantasia                VARCHAR(50),
    logradouro                   VARCHAR(50),
    numero                       INTEGER,
    complemento                  VARCHAR(25),
    bairro                       VARCHAR(25),
    cep                          VARCHAR(8),
    id_cidade                    INTEGER      NOT NULL,
    fone                         VARCHAR(15),
    email                        VARCHAR(50),
    site                         VARCHAR(50),
    rg_inscest                   VARCHAR(14),
    cpf_cnpj                     VARCHAR(14),
    id_condicao                  INTEGER,
    ativo                        BOOLEAN,
    data_criacao                 TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER,
    CONSTRAINT fk_fornecedores_cidade FOREIGN KEY (id_cidade) REFERENCES cidades(id_cidade),
    CONSTRAINT fk_fornecedores_condicao FOREIGN KEY (id_condicao) REFERENCES condicoes_pagamentos(id_condicao_pagamento)
);
CREATE UNIQUE INDEX ux_fornecedores_cpf_cnpj ON fornecedores (btrim((cpf_cnpj)::text)) WHERE (btrim((cpf_cnpj)::text) <> ''::text);
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON fornecedores FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- ---------- FORNECEDORES_TELEFONES: Telefones do fornecedor (no máximo um principal) ----------
CREATE TABLE fornecedores_telefones (
    id_fornecedor                INTEGER      NOT NULL,
    sequencia                    SMALLINT     NOT NULL,
    fone                         VARCHAR(15)  NOT NULL,
    tipo                         VARCHAR(20)  NOT NULL DEFAULT 'COMERCIAL',
    contato                      VARCHAR(30),
    principal                    BOOLEAN      NOT NULL DEFAULT FALSE,
    data_criacao                 TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER,
    CONSTRAINT pk_fornecedores_telefones PRIMARY KEY (id_fornecedor, sequencia),
    CONSTRAINT fornecedores_telefones_id_fornecedor_fkey FOREIGN KEY (id_fornecedor) REFERENCES fornecedores(id_fornecedor) ON DELETE CASCADE,
    CONSTRAINT ck_fornecedores_telefones_fone CHECK (((fone)::text ~ '^[0-9]{10,11}$'::text)),
    CONSTRAINT ck_fornecedores_telefones_tipo CHECK (((tipo)::text = ANY (ARRAY[('COMERCIAL'::character varying)::text, ('RESIDENCIAL'::character varying)::text, ('CELULAR'::character varying)::text, ('WHATSAPP'::character varying)::text])))
);
CREATE UNIQUE INDEX ux_fornecedores_telefones_fone ON fornecedores_telefones (id_fornecedor, fone);
CREATE UNIQUE INDEX ux_fornecedores_telefones_principal ON fornecedores_telefones (id_fornecedor) WHERE principal;
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON fornecedores_telefones FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- ---------- FORNECEDORES_EMAILS: E-mails do fornecedor (no máximo um principal) ----------
CREATE TABLE fornecedores_emails (
    id_fornecedor                INTEGER      NOT NULL,
    sequencia                    SMALLINT     NOT NULL,
    email                        VARCHAR(50)  NOT NULL,
    tipo                         VARCHAR(20)  NOT NULL DEFAULT 'COMERCIAL',
    contato                      VARCHAR(30),
    principal                    BOOLEAN      NOT NULL DEFAULT FALSE,
    data_criacao                 TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER,
    CONSTRAINT pk_fornecedores_emails PRIMARY KEY (id_fornecedor, sequencia),
    CONSTRAINT fornecedores_emails_id_fornecedor_fkey FOREIGN KEY (id_fornecedor) REFERENCES fornecedores(id_fornecedor) ON DELETE CASCADE,
    CONSTRAINT ck_fornecedores_emails_email CHECK ((((email)::text = lower(btrim((email)::text))) AND ((email)::text ~~ '%_@_%'::text))),
    CONSTRAINT ck_fornecedores_emails_tipo CHECK (((tipo)::text = ANY (ARRAY[('COMERCIAL'::character varying)::text, ('FINANCEIRO'::character varying)::text, ('COMPRAS'::character varying)::text, ('VENDAS'::character varying)::text, ('PESSOAL'::character varying)::text])))
);
CREATE UNIQUE INDEX ux_fornecedores_emails_email ON fornecedores_emails (id_fornecedor, email);
CREATE UNIQUE INDEX ux_fornecedores_emails_principal ON fornecedores_emails (id_fornecedor) WHERE principal;
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON fornecedores_emails FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- ---------- MARCAS: Marca (de produtos, modelos e veículos) ----------
CREATE TABLE marcas (
    id_marca                     SERIAL       PRIMARY KEY,
    marca                        VARCHAR(20)  NOT NULL,
    ativo                        BOOLEAN,
    data_criacao                 TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER
);
CREATE UNIQUE INDEX ux_marcas_marca ON marcas (upper(btrim((marca)::text)));
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON marcas FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- ---------- TRANSPORTADORES: Transportadora; fone/email guardam o contato principal ----------
CREATE TABLE transportadores (
    id_transportador             SERIAL       PRIMARY KEY,
    tipo_pessoa                  CHAR(2)      NOT NULL DEFAULT 'PJ',
    transportador                VARCHAR(50),
    nome_fantasia                VARCHAR(50),
    logradouro                   VARCHAR(50),
    numero                       INTEGER,
    complemento                  VARCHAR(25),
    bairro                       VARCHAR(25),
    cep                          VARCHAR(8),
    id_cidade                    INTEGER      NOT NULL,
    fone                         VARCHAR(15),
    email                        VARCHAR(50),
    site                         VARCHAR(50),
    rg_inscest                   VARCHAR(14),
    cpf_cnpj                     VARCHAR(14),
    id_condicao                  INTEGER,
    ativo                        BOOLEAN,
    data_criacao                 TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER,
    id_veiculo                   INTEGER,
    CONSTRAINT fk_transportadores_cidade FOREIGN KEY (id_cidade) REFERENCES cidades(id_cidade),
    CONSTRAINT fk_transportadores_condicao FOREIGN KEY (id_condicao) REFERENCES condicoes_pagamentos(id_condicao_pagamento)
);
CREATE UNIQUE INDEX ux_transportadores_cpf_cnpj ON transportadores (btrim((cpf_cnpj)::text)) WHERE (btrim((cpf_cnpj)::text) <> ''::text);
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON transportadores FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- ---------- VEICULOS: Veículo da transportadora ----------
CREATE TABLE veiculos (
    id_veiculo                   SERIAL       PRIMARY KEY,
    modelo                       VARCHAR(20),
    id_marca                     INTEGER      NOT NULL,
    placa_veiculo                VARCHAR(11),
    placa_mercosul               VARCHAR(7),
    id_estado                    INTEGER      NOT NULL,
    antt                         VARCHAR(8),
    id_transportador             INTEGER,
    ativo                        BOOLEAN,
    data_criacao                 TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER,
    CONSTRAINT fk_veiculos_estado FOREIGN KEY (id_estado) REFERENCES estados(id_estado),
    CONSTRAINT fk_veiculos_marca FOREIGN KEY (id_marca) REFERENCES marcas(id_marca),
    CONSTRAINT fk_veiculos_transportador FOREIGN KEY (id_transportador) REFERENCES transportadores(id_transportador)
);
CREATE UNIQUE INDEX ux_veiculos_placa ON veiculos (upper(btrim((placa_veiculo)::text))) WHERE (btrim((placa_veiculo)::text) <> ''::text);
CREATE UNIQUE INDEX ux_veiculos_placa_mercosul ON veiculos (upper(btrim((placa_mercosul)::text))) WHERE (btrim((placa_mercosul)::text) <> ''::text);
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON veiculos FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

ALTER TABLE transportadores ADD CONSTRAINT fk_transportadores_veiculo FOREIGN KEY (id_veiculo) REFERENCES veiculos(id_veiculo);

-- ---------- TRANSPORTADORES_TELEFONES: Telefones da transportadora (no máximo um principal) ----------
CREATE TABLE transportadores_telefones (
    id_transportador             INTEGER      NOT NULL,
    sequencia                    SMALLINT     NOT NULL,
    fone                         VARCHAR(15)  NOT NULL,
    tipo                         VARCHAR(20)  NOT NULL DEFAULT 'COMERCIAL',
    contato                      VARCHAR(30),
    principal                    BOOLEAN      NOT NULL DEFAULT FALSE,
    data_criacao                 TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER,
    CONSTRAINT pk_transportadores_telefones PRIMARY KEY (id_transportador, sequencia),
    CONSTRAINT transportadores_telefones_id_transportador_fkey FOREIGN KEY (id_transportador) REFERENCES transportadores(id_transportador) ON DELETE CASCADE,
    CONSTRAINT ck_transportadores_telefones_fone CHECK (((fone)::text ~ '^[0-9]{10,11}$'::text)),
    CONSTRAINT ck_transportadores_telefones_tipo CHECK (((tipo)::text = ANY (ARRAY[('COMERCIAL'::character varying)::text, ('RESIDENCIAL'::character varying)::text, ('CELULAR'::character varying)::text, ('WHATSAPP'::character varying)::text])))
);
CREATE UNIQUE INDEX ux_transportadores_telefones_fone ON transportadores_telefones (id_transportador, fone);
CREATE UNIQUE INDEX ux_transportadores_telefones_principal ON transportadores_telefones (id_transportador) WHERE principal;
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON transportadores_telefones FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- ---------- TRANSPORTADORES_EMAILS: E-mails da transportadora (no máximo um principal) ----------
CREATE TABLE transportadores_emails (
    id_transportador             INTEGER      NOT NULL,
    sequencia                    SMALLINT     NOT NULL,
    email                        VARCHAR(50)  NOT NULL,
    tipo                         VARCHAR(20)  NOT NULL DEFAULT 'COMERCIAL',
    contato                      VARCHAR(30),
    principal                    BOOLEAN      NOT NULL DEFAULT FALSE,
    data_criacao                 TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER,
    CONSTRAINT pk_transportadores_emails PRIMARY KEY (id_transportador, sequencia),
    CONSTRAINT transportadores_emails_id_transportador_fkey FOREIGN KEY (id_transportador) REFERENCES transportadores(id_transportador) ON DELETE CASCADE,
    CONSTRAINT ck_transportadores_emails_email CHECK ((((email)::text = lower(btrim((email)::text))) AND ((email)::text ~~ '%_@_%'::text))),
    CONSTRAINT ck_transportadores_emails_tipo CHECK (((tipo)::text = ANY (ARRAY[('COMERCIAL'::character varying)::text, ('FINANCEIRO'::character varying)::text, ('COMPRAS'::character varying)::text, ('VENDAS'::character varying)::text, ('PESSOAL'::character varying)::text])))
);
CREATE UNIQUE INDEX ux_transportadores_emails_email ON transportadores_emails (id_transportador, email);
CREATE UNIQUE INDEX ux_transportadores_emails_principal ON transportadores_emails (id_transportador) WHERE principal;
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON transportadores_emails FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- =====================================================================
-- PRODUTOS E SERVIÇOS
-- =====================================================================

-- ---------- MODELOS: Modelo (pertence a uma marca) ----------
CREATE TABLE modelos (
    id_modelo                    SERIAL       PRIMARY KEY,
    modelo                       VARCHAR(40)  NOT NULL,
    id_marca                     INTEGER      NOT NULL,
    ativo                        BOOLEAN      DEFAULT TRUE,
    data_criacao                 TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER,
    CONSTRAINT fk_modelos_marca FOREIGN KEY (id_marca) REFERENCES marcas(id_marca)
);
CREATE UNIQUE INDEX ux_modelos_marca_modelo ON modelos (COALESCE(id_marca, 0), upper(btrim((modelo)::text)));
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON modelos FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- ---------- CATEGORIAS_PRODUTOS: Categoria de produto ----------
CREATE SEQUENCE categorias_id_categoria_seq AS INTEGER;
CREATE TABLE categorias_produtos (
    id_categoria_produto         INTEGER      NOT NULL DEFAULT nextval('categorias_id_categoria_seq'),
    categoria_produto            VARCHAR(20)  NOT NULL,
    ativo                        BOOLEAN,
    data_criacao                 TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER,
    CONSTRAINT categorias_pkey PRIMARY KEY (id_categoria_produto)
);
ALTER SEQUENCE categorias_id_categoria_seq OWNED BY categorias_produtos.id_categoria_produto;
CREATE UNIQUE INDEX ux_categorias_produtos_nome ON categorias_produtos (upper(btrim((categoria_produto)::text)));
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON categorias_produtos FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- ---------- PRODUTOS: Produto; saldo e custo_medio são movidos só pelas notas (movimentos de estoque) ----------
CREATE TABLE produtos (
    id_produto                   SERIAL         PRIMARY KEY,
    produto                      VARCHAR(20)    NOT NULL,
    id_marca                     INTEGER        NOT NULL,
    id_categoria_produto         INTEGER        NOT NULL,
    preco_compra                 NUMERIC(10,2),
    preco_venda                  NUMERIC(10,2),
    saldo                        NUMERIC(12,3)  NOT NULL DEFAULT 0,
    custo_medio                  NUMERIC(12,4)  NOT NULL DEFAULT 0,
    ativo                        BOOLEAN,
    data_criacao                 TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER,
    unidade                      VARCHAR(5)     NOT NULL,
    CONSTRAINT fk_produtos_categoria FOREIGN KEY (id_categoria_produto) REFERENCES categorias_produtos(id_categoria_produto),
    CONSTRAINT fk_produtos_marca FOREIGN KEY (id_marca) REFERENCES marcas(id_marca)
);
CREATE UNIQUE INDEX ux_produtos_marca_produto ON produtos (COALESCE(id_marca, 0), upper(btrim((produto)::text)));
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON produtos FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- ---------- CATEGORIAS_SERVICOS: Categoria de serviço ----------
CREATE TABLE categorias_servicos (
    id_categoria_servico         SERIAL       PRIMARY KEY,
    categoria_servico            VARCHAR(10)  NOT NULL,
    ativo                        BOOLEAN,
    data_criacao                 TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER
);
CREATE UNIQUE INDEX ux_categorias_servicos_nome ON categorias_servicos (upper(btrim((categoria_servico)::text)));
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON categorias_servicos FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- ---------- SERVICOS: Serviço ----------
CREATE TABLE servicos (
    id_servico                   SERIAL         PRIMARY KEY,
    servico                      VARCHAR(20)    NOT NULL,
    id_categoria_servico         INTEGER        NOT NULL,
    ativo                        BOOLEAN,
    data_criacao                 TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER,
    valor                        NUMERIC(10,2),
    CONSTRAINT fk_servicos_categorias_servicos FOREIGN KEY (id_categoria_servico) REFERENCES categorias_servicos(id_categoria_servico)
);
CREATE UNIQUE INDEX ux_servicos_servico ON servicos (upper(btrim((servico)::text)));
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON servicos FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- ---------- APARELHOS: Aparelho (tipo de equipamento atendido) ----------
CREATE TABLE aparelhos (
    id_aparelho                  SERIAL       PRIMARY KEY,
    aparelho                     VARCHAR(15)  NOT NULL,
    ativo                        BOOLEAN,
    data_criacao                 TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER
);
CREATE UNIQUE INDEX ux_aparelhos_aparelho ON aparelhos (upper(btrim((aparelho)::text)));
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON aparelhos FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- ---------- TIPOS_DEFEITOS: Tipo de defeito ----------
CREATE TABLE tipos_defeitos (
    id_tipo_defeito              SERIAL       PRIMARY KEY,
    tipo_defeito                 VARCHAR(30)  NOT NULL,
    ativo                        BOOLEAN,
    data_criacao                 TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER
);
CREATE UNIQUE INDEX ux_tipos_defeitos_tipo ON tipos_defeitos (upper(btrim((tipo_defeito)::text)));
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON tipos_defeitos FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- ---------- DEFEITOS: Defeito (pertence a um tipo) ----------
CREATE TABLE defeitos (
    id_defeito                   SERIAL       PRIMARY KEY,
    defeito                      VARCHAR(50)  NOT NULL,
    id_tipo_defeito              INTEGER      NOT NULL,
    ativo                        BOOLEAN,
    data_criacao                 TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER,
    CONSTRAINT fk_defeitos_tipos_defeitos FOREIGN KEY (id_tipo_defeito) REFERENCES tipos_defeitos(id_tipo_defeito)
);
CREATE UNIQUE INDEX ux_defeitos_tipo_defeito ON defeitos (COALESCE(id_tipo_defeito, 0), upper(btrim((defeito)::text)));
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON defeitos FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- ---------- PROCEDIMENTOS: Procedimento técnico ----------
CREATE TABLE procedimentos (
    id_procedimento              SERIAL       PRIMARY KEY,
    procedimento                 VARCHAR(40)  NOT NULL,
    ativo                        BOOLEAN      DEFAULT TRUE,
    data_criacao                 TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER
);
CREATE UNIQUE INDEX ux_procedimentos_procedimento ON procedimentos (upper(btrim((procedimento)::text)));
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON procedimentos FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- ---------- DEFEITOS_PROCEDIMENTOS: Procedimentos sugeridos para cada defeito (entram na OS ao abrir) ----------
CREATE TABLE defeitos_procedimentos (
    id_defeito                   INTEGER    NOT NULL,
    id_procedimento              INTEGER    NOT NULL,
    data_criacao                 TIMESTAMP  NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP  NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER,
    CONSTRAINT pk_defeitos_procedimentos PRIMARY KEY (id_defeito, id_procedimento),
    CONSTRAINT defeitos_procedimentos_id_defeito_fkey FOREIGN KEY (id_defeito) REFERENCES defeitos(id_defeito) ON DELETE CASCADE,
    CONSTRAINT defeitos_procedimentos_id_procedimento_fkey FOREIGN KEY (id_procedimento) REFERENCES procedimentos(id_procedimento) ON DELETE CASCADE
);
CREATE INDEX ix_defeitos_procedimentos_procedimento ON defeitos_procedimentos (id_procedimento);
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON defeitos_procedimentos FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- ---------- SITUACOES_OS: Situação da ordem de serviço ----------
CREATE TABLE situacoes_os (
    id_situacao_os               SERIAL       PRIMARY KEY,
    situacao_os                  VARCHAR(20)  NOT NULL,
    ativo                        BOOLEAN,
    data_criacao                 TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER
);
CREATE UNIQUE INDEX ux_situacoes_os_situacao ON situacoes_os (upper(btrim((situacao_os)::text)));
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON situacoes_os FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- =====================================================================
-- ORDEM DE SERVIÇO
-- =====================================================================

-- ---------- ORDEM_SERVICOS: Ordem de serviço (abertura no balcão + parte técnica) ----------
CREATE TABLE ordem_servicos (
    numero_os                    SERIAL         PRIMARY KEY,
    data_atendimento             DATE,
    data_inicio_servico          DATE,
    solicitante                  VARCHAR(20),
    acessorio                    VARCHAR(50),
    anotacoes                    VARCHAR(150),
    observacoes                  VARCHAR(150),
    entregue_para                VARCHAR(20),
    data_hora_fim                TIMESTAMP,
    posicao                      VARCHAR(5),
    checagem                     BOOLEAN        NOT NULL DEFAULT FALSE,
    obs                          VARCHAR(150),
    serie                        VARCHAR(10),
    modelo_aparelho              VARCHAR(30),
    tem_garantia                 BOOLEAN        NOT NULL DEFAULT FALSE,
    voltagem                     VARCHAR(5),
    sistema_operacional          VARCHAR(10),
    versao_office                VARCHAR(10),
    office_ativo                 BOOLEAN        NOT NULL DEFAULT FALSE,
    bios                         VARCHAR(15),
    tem_lacres                   BOOLEAN        NOT NULL DEFAULT FALSE,
    equipamento_liga             BOOLEAN        NOT NULL DEFAULT FALSE,
    senha                        VARCHAR(30),
    id_cliente                   INTEGER        NOT NULL,
    id_aparelho                  INTEGER        NOT NULL,
    id_situacao_os               INTEGER        NOT NULL,
    data_ultima_alteracao        TIMESTAMP,
    tipo_os                      VARCHAR(10),
    ativo                        BOOLEAN,
    data_criacao                 TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER,
    id_funcionario               INTEGER        NOT NULL,
    nota_original                VARCHAR(20),
    valor                        NUMERIC(10,2)  NOT NULL DEFAULT 0,
    CONSTRAINT fk_ordem_servicos_aparelhos FOREIGN KEY (id_aparelho) REFERENCES aparelhos(id_aparelho),
    CONSTRAINT fk_ordem_servicos_clientes FOREIGN KEY (id_cliente) REFERENCES clientes(id_cliente),
    CONSTRAINT fk_ordem_servicos_funcionarios FOREIGN KEY (id_funcionario) REFERENCES funcionarios(id_funcionario),
    CONSTRAINT fk_ordem_servicos_situacoes FOREIGN KEY (id_situacao_os) REFERENCES situacoes_os(id_situacao_os)
);
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON ordem_servicos FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- ---------- DEFEITOS_OS: Defeitos relatados na OS ----------
CREATE TABLE defeitos_os (
    numero_os                    INTEGER    NOT NULL,
    id_defeito                   INTEGER    NOT NULL,
    data_criacao                 TIMESTAMP  NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP  NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER,
    CONSTRAINT pk_defeitos_os PRIMARY KEY (numero_os, id_defeito),
    CONSTRAINT fk_defeitos_os_defeitos FOREIGN KEY (id_defeito) REFERENCES defeitos(id_defeito),
    CONSTRAINT fk_defeitos_os_ordem_servicos FOREIGN KEY (numero_os) REFERENCES ordem_servicos(numero_os)
);
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON defeitos_os FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- ---------- EQUIPAMENTOS_OS: Equipamentos/acessórios deixados com a OS ----------
CREATE TABLE equipamentos_os (
    numero_os                    INTEGER       NOT NULL,
    id_produto                   INTEGER       NOT NULL,
    quantidade                   INTEGER,
    observacao                   VARCHAR(150),
    data_criacao                 TIMESTAMP     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER,
    CONSTRAINT pk_equipamentos_os PRIMARY KEY (numero_os, id_produto),
    CONSTRAINT fk_equipamentos_os_ordem_servicos FOREIGN KEY (numero_os) REFERENCES ordem_servicos(numero_os),
    CONSTRAINT fk_equipamentos_os_produtos FOREIGN KEY (id_produto) REFERENCES produtos(id_produto)
);
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON equipamentos_os FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- ---------- PRODUTOS_OS: Peças usadas na OS (com aprovação do cliente) ----------
CREATE TABLE produtos_os (
    numero_os                    INTEGER        NOT NULL,
    id_produto                   INTEGER        NOT NULL,
    quantidade                   INTEGER,
    vlr_unit                     NUMERIC(10,2),
    aprovado                     VARCHAR(10),
    data_criacao                 TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER,
    desconto_percentual          NUMERIC(5,2)   NOT NULL DEFAULT 0,
    desconto_valor               NUMERIC(10,2)  NOT NULL DEFAULT 0,
    CONSTRAINT pk_produtos_os PRIMARY KEY (numero_os, id_produto),
    CONSTRAINT fk_produtos_os_ordem_servicos FOREIGN KEY (numero_os) REFERENCES ordem_servicos(numero_os),
    CONSTRAINT fk_produtos_os_produtos FOREIGN KEY (id_produto) REFERENCES produtos(id_produto),
    CONSTRAINT ck_produtos_os_desconto CHECK (((desconto_percentual >= (0)::numeric) AND (desconto_percentual <= (100)::numeric) AND (desconto_valor >= (0)::numeric)))
);
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON produtos_os FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- ---------- SERVICOS_OS: Serviços executados na OS ----------
CREATE TABLE servicos_os (
    numero_os                    INTEGER        NOT NULL,
    id_servico                   INTEGER        NOT NULL,
    quantidade                   INTEGER,
    vlr_unit                     NUMERIC(10,2),
    tecnico                      VARCHAR(30),
    hora_fim                     TIMESTAMP,
    checagem                     BOOLEAN        NOT NULL DEFAULT FALSE,
    posicao                      VARCHAR(5),
    observacao                   VARCHAR(150),
    data_criacao                 TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER,
    desconto_percentual          NUMERIC(5,2)   NOT NULL DEFAULT 0,
    desconto_valor               NUMERIC(10,2)  NOT NULL DEFAULT 0,
    id_funcionario               INTEGER,
    CONSTRAINT pk_servicos_os PRIMARY KEY (numero_os, id_servico),
    CONSTRAINT fk_servicos_os_funcionarios FOREIGN KEY (id_funcionario) REFERENCES funcionarios(id_funcionario),
    CONSTRAINT fk_servicos_os_ordem_servicos FOREIGN KEY (numero_os) REFERENCES ordem_servicos(numero_os),
    CONSTRAINT fk_servicos_os_servicos FOREIGN KEY (id_servico) REFERENCES servicos(id_servico),
    CONSTRAINT ck_servicos_os_desconto CHECK (((desconto_percentual >= (0)::numeric) AND (desconto_percentual <= (100)::numeric) AND (desconto_valor >= (0)::numeric)))
);
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON servicos_os FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- ---------- PROCEDIMENTOS_OS: Procedimentos da OS (checklist da bancada) ----------
CREATE TABLE procedimentos_os (
    numero_os                    INTEGER       NOT NULL,
    id_procedimento              INTEGER       NOT NULL,
    hora_fim                     TIMESTAMP,
    posicao                      VARCHAR(5),
    checagem                     BOOLEAN       NOT NULL DEFAULT FALSE,
    observacao                   VARCHAR(150),
    data_criacao                 TIMESTAMP     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER,
    CONSTRAINT pk_procedimentos_os PRIMARY KEY (numero_os, id_procedimento),
    CONSTRAINT fk_procedimentos_os_ordem_servicos FOREIGN KEY (numero_os) REFERENCES ordem_servicos(numero_os),
    CONSTRAINT fk_procedimentos_os_procedimentos FOREIGN KEY (id_procedimento) REFERENCES procedimentos(id_procedimento)
);
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON procedimentos_os FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- =====================================================================
-- COMPRAS E NOTA DE ENTRADA
-- =====================================================================

-- ---------- COMPRAS: Pedido de compra ----------
CREATE SEQUENCE compras_numero_compra_seq AS BIGINT;
CREATE TABLE compras (
    numero_compra                INTEGER        NOT NULL DEFAULT nextval('compras_numero_compra_seq') PRIMARY KEY,
    id_fornecedor                INTEGER        NOT NULL,
    data_compra                  DATE           NOT NULL DEFAULT CURRENT_DATE,
    data_previsao_entrega        DATE,
    id_condicao_pagamento        INTEGER,
    valor_produtos               NUMERIC(10,2)  NOT NULL DEFAULT 0.00,
    valor_desconto               NUMERIC(10,2)  NOT NULL DEFAULT 0.00,
    valor_frete                  NUMERIC(10,2)  NOT NULL DEFAULT 0.00,
    valor_seguro                 NUMERIC(10,2)  NOT NULL DEFAULT 0.00,
    outras_despesas              NUMERIC(10,2)  NOT NULL DEFAULT 0.00,
    valor_total                  NUMERIC(10,2)  NOT NULL DEFAULT 0.00,
    observacoes                  TEXT,
    situacao                     VARCHAR(20)    NOT NULL DEFAULT 'ABERTA',
    data_criacao                 TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER,
    CONSTRAINT fk_compras_condicao FOREIGN KEY (id_condicao_pagamento) REFERENCES condicoes_pagamentos(id_condicao_pagamento),
    CONSTRAINT fk_compras_fornecedor FOREIGN KEY (id_fornecedor) REFERENCES fornecedores(id_fornecedor),
    CONSTRAINT ck_compras_data_previsao CHECK (((data_previsao_entrega IS NULL) OR (data_previsao_entrega >= data_compra)))
);
ALTER SEQUENCE compras_numero_compra_seq OWNED BY compras.numero_compra;
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON compras FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- ---------- PRODUTOS_COMPRAS: Itens do pedido de compra ----------
CREATE TABLE produtos_compras (
    numero_compra                INTEGER        NOT NULL,
    id_fornecedor                INTEGER        NOT NULL,
    id_produto                   INTEGER        NOT NULL,
    quantidade                   NUMERIC(10,2)  NOT NULL,
    valor_unitario               NUMERIC(10,2)  NOT NULL,
    desconto_percentual          NUMERIC(10,2)  NOT NULL DEFAULT 0.00,
    desconto_valor               NUMERIC(10,2)  NOT NULL DEFAULT 0.00,
    valor_total                  NUMERIC(10,2)  NOT NULL DEFAULT 0.00,
    rateio_frete                 NUMERIC(10,2)  NOT NULL DEFAULT 0.00,
    rateio_seguro                NUMERIC(10,2)  NOT NULL DEFAULT 0.00,
    rateio_outras                NUMERIC(10,2)  NOT NULL DEFAULT 0.00,
    custo_final                  NUMERIC(10,2)  NOT NULL DEFAULT 0.00,
    data_criacao                 TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER,
    CONSTRAINT produtos_compras_pkey PRIMARY KEY (numero_compra, id_produto),
    CONSTRAINT fk_produtos_compras_compra FOREIGN KEY (numero_compra) REFERENCES compras(numero_compra) ON DELETE CASCADE,
    CONSTRAINT fk_produtos_compras_produto FOREIGN KEY (id_produto) REFERENCES produtos(id_produto)
);
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON produtos_compras FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- ---------- NOTAS_ENTRADA: Nota fiscal de entrada (PENDENTE -> CONFERIDA soma estoque e gera contas a pagar) ----------
CREATE TABLE notas_entrada (
    numero                       VARCHAR(9)     NOT NULL,
    serie                        VARCHAR(3)     NOT NULL,
    modelo                       VARCHAR(2)     NOT NULL,
    id_fornecedor                INTEGER        NOT NULL,
    data_emissao                 DATE           NOT NULL DEFAULT CURRENT_DATE,
    data_chegada                 DATE,
    tipo_frete                   CHAR(3)        NOT NULL,
    valor_produtos               NUMERIC(10,2)  NOT NULL DEFAULT 0.00,
    valor_frete                  NUMERIC(10,2)  NOT NULL DEFAULT 0.00,
    valor_seguro                 NUMERIC(10,2)  NOT NULL DEFAULT 0.00,
    outras_despesas              NUMERIC(10,2)  NOT NULL DEFAULT 0.00,
    valor_desconto               NUMERIC(10,2)  NOT NULL DEFAULT 0.00,
    valor_total                  NUMERIC(10,2)  NOT NULL DEFAULT 0.00,
    id_condicao_pagamento        INTEGER,
    id_transportador             INTEGER,
    placa_veiculo                VARCHAR(11),
    observacoes                  TEXT,
    situacao                     VARCHAR(20)    DEFAULT 'PENDENTE',
    data_criacao                 TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER,
    motivo_cancelamento          VARCHAR(150),
    numero_compra                INTEGER,
    CONSTRAINT notas_entrada_pkey PRIMARY KEY (numero, modelo, serie, id_fornecedor),
    CONSTRAINT fk_notas_entrada_compras FOREIGN KEY (numero_compra) REFERENCES compras(numero_compra),
    CONSTRAINT fk_notas_entrada_condicao FOREIGN KEY (id_condicao_pagamento) REFERENCES condicoes_pagamentos(id_condicao_pagamento),
    CONSTRAINT fk_notas_entrada_fornecedor FOREIGN KEY (id_fornecedor) REFERENCES fornecedores(id_fornecedor),
    CONSTRAINT fk_notas_entrada_transportador FOREIGN KEY (id_transportador) REFERENCES transportadores(id_transportador)
);
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON notas_entrada FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- ---------- PRODUTOS_NF_ENTRADA: Itens da nota de entrada (com rateio de frete, seguro e despesas) ----------
CREATE TABLE produtos_nf_entrada (
    numero                       VARCHAR(9)     NOT NULL,
    serie                        VARCHAR(3)     NOT NULL,
    modelo                       VARCHAR(2)     NOT NULL,
    id_fornecedor                INTEGER        NOT NULL,
    id_produto                   INTEGER        NOT NULL,
    quantidade                   NUMERIC(12,3)  NOT NULL,
    valor_unitario               NUMERIC(10,2)  NOT NULL,
    valor_total                  NUMERIC(10,2)  NOT NULL,
    rateio_frete                 NUMERIC(10,2)  NOT NULL,
    rateio_seguro                NUMERIC(10,2)  NOT NULL,
    rateio_outras                NUMERIC(10,2)  NOT NULL,
    custo_final                  NUMERIC(10,2)  NOT NULL,
    data_criacao                 TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER,
    desconto_percentual          NUMERIC(10,2)  NOT NULL DEFAULT 0.00,
    desconto_valor               NUMERIC(10,2)  NOT NULL DEFAULT 0.00,
    CONSTRAINT produtos_nf_entrada_pkey PRIMARY KEY (numero, serie, modelo, id_fornecedor, id_produto),
    CONSTRAINT fk_produtos_nf_entrada_nota FOREIGN KEY (numero, modelo, serie, id_fornecedor) REFERENCES notas_entrada(numero, modelo, serie, id_fornecedor) ON DELETE CASCADE,
    CONSTRAINT fk_produtos_nf_entrada_produto FOREIGN KEY (id_produto) REFERENCES produtos(id_produto)
);
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON produtos_nf_entrada FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- =====================================================================
-- NOTA DE SAÍDA E NOTA DE SERVIÇO
-- =====================================================================

-- ---------- NOTAS_SAIDA: Nota de saída (tipo_nota PRODUTO) e nota de serviço (tipo_nota SERVICO); numero_os = OS faturada ----------
CREATE TABLE notas_saida (
    numero                       VARCHAR(9)     NOT NULL,
    serie                        VARCHAR(3)     NOT NULL,
    modelo                       VARCHAR(2)     NOT NULL,
    id_cliente                   INTEGER        NOT NULL,
    data_emissao                 DATE           NOT NULL DEFAULT CURRENT_DATE,
    data_saida                   DATE,
    tipo_frete                   CHAR(3)        NOT NULL,
    valor_produtos               NUMERIC(10,2)  NOT NULL DEFAULT 0.00,
    valor_frete                  NUMERIC(10,2)  NOT NULL DEFAULT 0.00,
    valor_seguro                 NUMERIC(10,2)  NOT NULL DEFAULT 0.00,
    outras_despesas              NUMERIC(10,2)  NOT NULL DEFAULT 0.00,
    valor_desconto               NUMERIC(10,2)  NOT NULL DEFAULT 0.00,
    valor_total                  NUMERIC(10,2)  NOT NULL DEFAULT 0.00,
    id_condicao_pagamento        INTEGER,
    id_transportador             INTEGER,
    placa_veiculo                VARCHAR(11),
    observacoes                  TEXT,
    situacao                     VARCHAR(20)    DEFAULT 'PENDENTE',
    data_criacao                 TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER,
    motivo_cancelamento          VARCHAR(150),
    tipo_nota                    VARCHAR(10)    NOT NULL DEFAULT 'PRODUTO',
    numero_os                    INTEGER,
    CONSTRAINT notas_saida_pkey PRIMARY KEY (numero, modelo, serie, id_cliente),
    CONSTRAINT fk_notas_saida_cliente FOREIGN KEY (id_cliente) REFERENCES clientes(id_cliente),
    CONSTRAINT fk_notas_saida_condicao FOREIGN KEY (id_condicao_pagamento) REFERENCES condicoes_pagamentos(id_condicao_pagamento),
    CONSTRAINT fk_notas_saida_ordem_servicos FOREIGN KEY (numero_os) REFERENCES ordem_servicos(numero_os),
    CONSTRAINT fk_notas_saida_transportador FOREIGN KEY (id_transportador) REFERENCES transportadores(id_transportador),
    CONSTRAINT ck_notas_saida_tipo_nota CHECK (((tipo_nota)::text = ANY (ARRAY[('PRODUTO'::character varying)::text, ('SERVICO'::character varying)::text])))
);
CREATE UNIQUE INDEX ux_notas_saida_os_tipo ON notas_saida (numero_os, tipo_nota) WHERE ((numero_os IS NOT NULL) AND ((situacao)::text <> 'CANCELADA'::text));
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON notas_saida FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- ---------- PRODUTOS_NF_SAIDA: Itens da nota de saída (baixam o estoque ao confirmar) ----------
CREATE TABLE produtos_nf_saida (
    numero                       VARCHAR(9)     NOT NULL,
    serie                        VARCHAR(3)     NOT NULL,
    modelo                       VARCHAR(2)     NOT NULL,
    id_cliente                   INTEGER        NOT NULL,
    id_produto                   INTEGER        NOT NULL,
    quantidade                   NUMERIC(12,3)  NOT NULL,
    valor_unitario               NUMERIC(10,2)  NOT NULL,
    valor_total                  NUMERIC(10,2)  NOT NULL,
    rateio_frete                 NUMERIC(10,2)  NOT NULL,
    rateio_seguro                NUMERIC(10,2)  NOT NULL,
    rateio_outras                NUMERIC(10,2)  NOT NULL,
    custo_final                  NUMERIC(10,2)  NOT NULL,
    data_criacao                 TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER,
    desconto_percentual          NUMERIC(8,4)   NOT NULL DEFAULT 0,
    desconto_valor               NUMERIC(12,2)  NOT NULL DEFAULT 0,
    CONSTRAINT produtos_nf_saida_pkey PRIMARY KEY (numero, serie, modelo, id_cliente, id_produto),
    CONSTRAINT fk_produtos_nf_saida_nota FOREIGN KEY (numero, modelo, serie, id_cliente) REFERENCES notas_saida(numero, modelo, serie, id_cliente) ON DELETE CASCADE,
    CONSTRAINT fk_produtos_nf_saida_produto FOREIGN KEY (id_produto) REFERENCES produtos(id_produto)
);
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON produtos_nf_saida FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- ---------- SERVICOS_NF_SAIDA: Itens da nota de serviço ----------
CREATE TABLE servicos_nf_saida (
    numero                       VARCHAR(9)     NOT NULL,
    serie                        VARCHAR(3)     NOT NULL,
    modelo                       VARCHAR(2)     NOT NULL,
    id_cliente                   INTEGER        NOT NULL,
    id_servico                   INTEGER        NOT NULL,
    quantidade                   NUMERIC(12,3)  NOT NULL,
    valor_unitario               NUMERIC(10,2)  NOT NULL,
    desconto_percentual          NUMERIC(8,4)   NOT NULL DEFAULT 0,
    desconto_valor               NUMERIC(12,2)  NOT NULL DEFAULT 0,
    valor_total                  NUMERIC(10,2)  NOT NULL,
    data_criacao                 TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER,
    CONSTRAINT servicos_nf_saida_pkey PRIMARY KEY (numero, serie, modelo, id_cliente, id_servico),
    CONSTRAINT fk_servicos_nf_saida_nota FOREIGN KEY (numero, modelo, serie, id_cliente) REFERENCES notas_saida(numero, modelo, serie, id_cliente) ON DELETE CASCADE,
    CONSTRAINT fk_servicos_nf_saida_servico FOREIGN KEY (id_servico) REFERENCES servicos(id_servico),
    CONSTRAINT ck_servicos_nf_saida_valores CHECK (((quantidade > (0)::numeric) AND (valor_unitario >= (0)::numeric) AND (valor_total >= (0)::numeric) AND (desconto_valor >= (0)::numeric) AND (desconto_percentual >= (0)::numeric) AND (desconto_percentual <= (100)::numeric)))
);
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON servicos_nf_saida FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- =====================================================================
-- ESTOQUE
-- =====================================================================

-- ---------- MOVIMENTOS_ESTOQUE_ENTRADA: Entradas de estoque (saldo e custo médio antes/depois) ----------
CREATE TABLE movimentos_estoque_entrada (
    numero                       VARCHAR(9)     NOT NULL,
    modelo                       VARCHAR(2)     NOT NULL,
    serie                        VARCHAR(3)     NOT NULL,
    id_fornecedor                INTEGER        NOT NULL,
    id_produto                   INTEGER        NOT NULL,
    quantidade                   NUMERIC(12,3)  NOT NULL,
    custo_unitario               NUMERIC(12,4)  NOT NULL,
    valor_total                  NUMERIC(12,2)  NOT NULL,
    saldo_anterior               NUMERIC(12,3)  NOT NULL,
    saldo_posterior              NUMERIC(12,3)  NOT NULL,
    custo_medio_anterior         NUMERIC(12,4)  NOT NULL,
    custo_medio_posterior        NUMERIC(12,4)  NOT NULL,
    data_movimento               TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    observacao                   VARCHAR(100),
    data_criacao                 TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER,
    CONSTRAINT movimentos_estoque_entrada_pkey PRIMARY KEY (numero, modelo, serie, id_fornecedor, id_produto),
    CONSTRAINT fk_mov_estoque_entrada_nota FOREIGN KEY (numero, modelo, serie, id_fornecedor) REFERENCES notas_entrada(numero, modelo, serie, id_fornecedor),
    CONSTRAINT fk_mov_estoque_entrada_produto FOREIGN KEY (id_produto) REFERENCES produtos(id_produto),
    CONSTRAINT chk_mov_estoque_entrada_quantidade CHECK ((quantidade > (0)::numeric))
);
CREATE INDEX idx_mov_estoque_entrada_produto_data ON movimentos_estoque_entrada (id_produto, data_movimento);
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON movimentos_estoque_entrada FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- ---------- MOVIMENTOS_ESTOQUE_SAIDA: Saídas de estoque (saldo e custo médio antes/depois) ----------
CREATE TABLE movimentos_estoque_saida (
    numero                       VARCHAR(9)     NOT NULL,
    modelo                       VARCHAR(2)     NOT NULL,
    serie                        VARCHAR(3)     NOT NULL,
    id_cliente                   INTEGER        NOT NULL,
    id_produto                   INTEGER        NOT NULL,
    quantidade                   NUMERIC(12,3)  NOT NULL,
    custo_unitario               NUMERIC(12,4)  NOT NULL,
    valor_total                  NUMERIC(12,2)  NOT NULL,
    saldo_anterior               NUMERIC(12,3)  NOT NULL,
    saldo_posterior              NUMERIC(12,3)  NOT NULL,
    custo_medio_anterior         NUMERIC(12,4)  NOT NULL,
    custo_medio_posterior        NUMERIC(12,4)  NOT NULL,
    data_movimento               TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    observacao                   VARCHAR(100),
    data_criacao                 TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER,
    CONSTRAINT movimentos_estoque_saida_pkey PRIMARY KEY (numero, modelo, serie, id_cliente, id_produto),
    CONSTRAINT fk_mov_estoque_saida_nota FOREIGN KEY (numero, modelo, serie, id_cliente) REFERENCES notas_saida(numero, modelo, serie, id_cliente),
    CONSTRAINT fk_mov_estoque_saida_produto FOREIGN KEY (id_produto) REFERENCES produtos(id_produto),
    CONSTRAINT chk_mov_estoque_saida_quantidade CHECK ((quantidade > (0)::numeric))
);
CREATE INDEX idx_mov_estoque_saida_produto_data ON movimentos_estoque_saida (id_produto, data_movimento);
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON movimentos_estoque_saida FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- ---------- MOVIMENTO_ESTOQUE: entradas e saídas de estoque juntas (coluna tipo) ----------
CREATE VIEW movimento_estoque AS
 SELECT 'ENTRADA'::text AS tipo,
    movimentos_estoque_entrada.numero,
    movimentos_estoque_entrada.modelo,
    movimentos_estoque_entrada.serie,
    movimentos_estoque_entrada.id_fornecedor AS id_parceiro,
    movimentos_estoque_entrada.id_produto,
    movimentos_estoque_entrada.quantidade,
    movimentos_estoque_entrada.custo_unitario,
    movimentos_estoque_entrada.valor_total,
    movimentos_estoque_entrada.saldo_anterior,
    movimentos_estoque_entrada.saldo_posterior,
    movimentos_estoque_entrada.custo_medio_anterior,
    movimentos_estoque_entrada.custo_medio_posterior,
    movimentos_estoque_entrada.data_movimento,
    movimentos_estoque_entrada.observacao
   FROM movimentos_estoque_entrada
UNION ALL
 SELECT 'SAIDA'::text AS tipo,
    movimentos_estoque_saida.numero,
    movimentos_estoque_saida.modelo,
    movimentos_estoque_saida.serie,
    movimentos_estoque_saida.id_cliente AS id_parceiro,
    movimentos_estoque_saida.id_produto,
    movimentos_estoque_saida.quantidade,
    movimentos_estoque_saida.custo_unitario,
    movimentos_estoque_saida.valor_total,
    movimentos_estoque_saida.saldo_anterior,
    movimentos_estoque_saida.saldo_posterior,
    movimentos_estoque_saida.custo_medio_anterior,
    movimentos_estoque_saida.custo_medio_posterior,
    movimentos_estoque_saida.data_movimento,
    movimentos_estoque_saida.observacao
   FROM movimentos_estoque_saida;

-- =====================================================================
-- FINANCEIRO
-- =====================================================================

-- ---------- CONTAS_PAGAR: Contas a pagar geradas pela nota de entrada ----------
CREATE TABLE contas_pagar (
    nota_numero                  VARCHAR(9)     NOT NULL,
    nota_serie                   VARCHAR(3)     NOT NULL,
    nota_modelo                  VARCHAR(2)     NOT NULL,
    id_fornecedor                INTEGER        NOT NULL,
    numero_parcela               INTEGER        NOT NULL,
    total_parcelas               INTEGER        NOT NULL,
    valor_original               NUMERIC(10,2)  NOT NULL,
    valor_pago                   NUMERIC(10,2)  NOT NULL DEFAULT 0.00,
    valor_desconto               NUMERIC(10,2)  NOT NULL DEFAULT 0.00,
    valor_juros                  NUMERIC(10,2)  NOT NULL DEFAULT 0.00,
    valor_multa                  NUMERIC(10,2)  NOT NULL DEFAULT 0.00,
    percentual_desconto          NUMERIC(10,2)  NOT NULL DEFAULT 0.00,
    percentual_juros             NUMERIC(10,2)  NOT NULL DEFAULT 0.00,
    percentual_multa             NUMERIC(10,2)  NOT NULL DEFAULT 0.00,
    valor_total                  NUMERIC(10,2)  NOT NULL,
    data_emissao                 DATE           NOT NULL,
    data_vencimento              DATE           NOT NULL,
    data_pagamento               DATE,
    id_forma_pagamento           INTEGER,
    situacao                     VARCHAR(20)    NOT NULL DEFAULT 'PENDENTE',
    observacoes                  TEXT,
    data_criacao                 TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER,
    CONSTRAINT pk_contas_pagar PRIMARY KEY (nota_numero, nota_serie, nota_modelo, id_fornecedor, numero_parcela),
    CONSTRAINT fk_contas_pagar_forma_pagamento FOREIGN KEY (id_forma_pagamento) REFERENCES formas_pagamentos(id_forma_pagamento),
    CONSTRAINT fk_contas_pagar_fornecedor FOREIGN KEY (id_fornecedor) REFERENCES fornecedores(id_fornecedor),
    CONSTRAINT fk_contas_pagar_nota FOREIGN KEY (nota_numero, nota_modelo, nota_serie, id_fornecedor) REFERENCES notas_entrada(numero, modelo, serie, id_fornecedor) ON DELETE CASCADE
);
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON contas_pagar FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- ---------- CONTAS_PAGAR_AVULSA: Contas a pagar avulsas (sem nota de entrada) ----------
CREATE TABLE contas_pagar_avulsa (
    nota_numero                  VARCHAR(9)     NOT NULL,
    nota_serie                   VARCHAR(3)     NOT NULL,
    nota_modelo                  VARCHAR(2)     NOT NULL,
    id_fornecedor                INTEGER        NOT NULL,
    numero_parcela               INTEGER        NOT NULL,
    total_parcelas               INTEGER        NOT NULL,
    valor_original               NUMERIC(10,2)  NOT NULL,
    valor_pago                   NUMERIC(10,2)  NOT NULL DEFAULT 0.00,
    valor_desconto               NUMERIC(10,2)  NOT NULL DEFAULT 0.00,
    valor_juros                  NUMERIC(10,2)  NOT NULL DEFAULT 0.00,
    valor_multa                  NUMERIC(10,2)  NOT NULL DEFAULT 0.00,
    percentual_desconto          NUMERIC(10,2)  NOT NULL DEFAULT 0.00,
    percentual_juros             NUMERIC(10,2)  NOT NULL DEFAULT 0.00,
    percentual_multa             NUMERIC(10,2)  NOT NULL DEFAULT 0.00,
    valor_total                  NUMERIC(10,2)  NOT NULL,
    data_emissao                 DATE           NOT NULL,
    data_vencimento              DATE           NOT NULL,
    data_pagamento               DATE,
    id_forma_pagamento           INTEGER        NOT NULL,
    situacao                     VARCHAR(20)    NOT NULL DEFAULT 'PENDENTE',
    observacoes                  TEXT,
    data_criacao                 TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER,
    id_condicao_pagamento        INTEGER        NOT NULL,
    CONSTRAINT pk_contas_pagar_avs PRIMARY KEY (nota_numero, nota_serie, nota_modelo, id_fornecedor, numero_parcela),
    CONSTRAINT fk_contas_pagar_avs_forma_pagamento FOREIGN KEY (id_forma_pagamento) REFERENCES formas_pagamentos(id_forma_pagamento),
    CONSTRAINT fk_contas_pagar_avs_fornecedor FOREIGN KEY (id_fornecedor) REFERENCES fornecedores(id_fornecedor),
    CONSTRAINT fk_contas_pagar_avulsa_condicao FOREIGN KEY (id_condicao_pagamento) REFERENCES condicoes_pagamentos(id_condicao_pagamento)
);
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON contas_pagar_avulsa FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- ---------- CONTAS_RECEBER: Contas a receber geradas pela nota de saída / serviço ----------
CREATE TABLE contas_receber (
    nota_numero                  VARCHAR(9)     NOT NULL,
    nota_serie                   VARCHAR(3)     NOT NULL,
    nota_modelo                  VARCHAR(2)     NOT NULL,
    id_cliente                   INTEGER        NOT NULL,
    numero_parcela               INTEGER        NOT NULL,
    total_parcelas               INTEGER        NOT NULL,
    valor_original               NUMERIC(10,2)  NOT NULL,
    valor_recebido               NUMERIC(10,2)  NOT NULL DEFAULT 0.00,
    valor_desconto               NUMERIC(10,2)  NOT NULL DEFAULT 0.00,
    valor_juros                  NUMERIC(10,2)  NOT NULL DEFAULT 0.00,
    valor_multa                  NUMERIC(10,2)  NOT NULL DEFAULT 0.00,
    percentual_desconto          NUMERIC(10,2)  NOT NULL DEFAULT 0.00,
    percentual_juros             NUMERIC(10,2)  NOT NULL DEFAULT 0.00,
    percentual_multa             NUMERIC(10,2)  NOT NULL DEFAULT 0.00,
    valor_total                  NUMERIC(10,2)  NOT NULL,
    data_emissao                 DATE           NOT NULL DEFAULT CURRENT_DATE,
    data_vencimento              DATE           NOT NULL,
    data_recebimento             DATE,
    id_forma_pagamento           INTEGER,
    situacao                     VARCHAR(20)    NOT NULL DEFAULT 'PENDENTE',
    observacoes                  TEXT,
    data_criacao                 TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER,
    CONSTRAINT pk_contas_receber PRIMARY KEY (nota_numero, nota_serie, nota_modelo, id_cliente, numero_parcela),
    CONSTRAINT fk_contas_receber_cliente FOREIGN KEY (id_cliente) REFERENCES clientes(id_cliente),
    CONSTRAINT fk_contas_receber_forma_pagamento FOREIGN KEY (id_forma_pagamento) REFERENCES formas_pagamentos(id_forma_pagamento),
    CONSTRAINT fk_contas_receber_nota FOREIGN KEY (nota_numero, nota_modelo, nota_serie, id_cliente) REFERENCES notas_saida(numero, modelo, serie, id_cliente) ON DELETE CASCADE
);
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON contas_receber FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- =====================================================================
-- NF-e (ainda sem tela)
-- =====================================================================

-- ---------- NFES: NF-e ----------
CREATE TABLE nfes (
    numero                       VARCHAR(9)     NOT NULL,
    serie                        VARCHAR(3)     NOT NULL,
    modelo                       VARCHAR(2)     NOT NULL,
    id_fornecedor                INTEGER,
    pagina                       INTEGER,
    nat_operacao                 VARCHAR(50),
    protocolo_acesso             VARCHAR(15),
    data_hora_protocolo          TIMESTAMP,
    chave_acesso                 VARCHAR(44),
    data_emissao                 DATE,
    data_hora_entrada            TIMESTAMP,
    base_calc_icms               NUMERIC(12,2)  DEFAULT 0.00,
    valor_icms                   NUMERIC(12,2)  DEFAULT 0.00,
    base_calc_icms_sub           NUMERIC(12,2)  DEFAULT 0.00,
    valor_icms_sub               NUMERIC(12,2)  DEFAULT 0.00,
    valor_frete                  NUMERIC(12,2)  DEFAULT 0.00,
    valor_seguro                 NUMERIC(12,2)  DEFAULT 0.00,
    desconto                     NUMERIC(12,2)  DEFAULT 0.00,
    outras_despesas              NUMERIC(12,2)  DEFAULT 0.00,
    valor_ipi                    NUMERIC(12,2)  DEFAULT 0.00,
    id_transportador             INTEGER,
    frete_por_conta              VARCHAR(20),
    id_veiculo                   INTEGER,
    quantidade                   INTEGER,
    especie                      VARCHAR(15),
    marca                        VARCHAR(20),
    peso_bruto                   NUMERIC(10,2)  DEFAULT 0.00,
    peso_liquido                 NUMERIC(10,2)  DEFAULT 0.00,
    inf_complementar             TEXT,
    ativo                        BOOLEAN        DEFAULT TRUE,
    data_criacao                 TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER,
    CONSTRAINT nfes_pkey PRIMARY KEY (numero, serie, modelo),
    CONSTRAINT fk_nfes_fornecedores FOREIGN KEY (id_fornecedor) REFERENCES fornecedores(id_fornecedor),
    CONSTRAINT fk_nfes_transportadores FOREIGN KEY (id_transportador) REFERENCES transportadores(id_transportador),
    CONSTRAINT fk_nfes_veiculos FOREIGN KEY (id_veiculo) REFERENCES veiculos(id_veiculo)
);
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON nfes FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- ---------- PROD_NFES: Itens da NF-e ----------
CREATE TABLE prod_nfes (
    numero                       VARCHAR(9)     NOT NULL,
    serie                        VARCHAR(3)     NOT NULL,
    modelo                       VARCHAR(2)     NOT NULL,
    id_produto                   INTEGER        NOT NULL,
    csosn                        VARCHAR(10),
    cfop                         VARCHAR(10),
    quantidade                   NUMERIC(10,2)  DEFAULT 0.00,
    valor_unitario               NUMERIC(12,2)  DEFAULT 0.00,
    desconto                     NUMERIC(12,2)  DEFAULT 0.00,
    base_calc_icms               NUMERIC(12,2)  DEFAULT 0.00,
    valor_icms                   NUMERIC(12,2)  DEFAULT 0.00,
    valor_ipi                    NUMERIC(12,2)  DEFAULT 0.00,
    aliq_icms                    NUMERIC(10,2)  DEFAULT 0.00,
    aliq_ipi                     NUMERIC(10,2)  DEFAULT 0.00,
    data_criacao                 TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER,
    CONSTRAINT prod_nfes_pkey PRIMARY KEY (numero, serie, modelo, id_produto),
    CONSTRAINT fk_prod_nfes_nfe FOREIGN KEY (numero, serie, modelo) REFERENCES nfes(numero, serie, modelo) ON DELETE CASCADE,
    CONSTRAINT fk_prod_nfes_produto FOREIGN KEY (id_produto) REFERENCES produtos(id_produto)
);
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON prod_nfes FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- =====================================================================
-- SEGURANÇA
-- =====================================================================

-- ---------- USUARIOS: Usuário do sistema (login e e-mail únicos; nunca é excluído, só desativado) ----------
CREATE TABLE usuarios (
    id_usuario                   SERIAL        PRIMARY KEY,
    usuario                      VARCHAR(30)   NOT NULL,
    email                        VARCHAR(50)   NOT NULL,
    senha                        VARCHAR(128)  NOT NULL,
    ativo                        BOOLEAN       DEFAULT TRUE,
    data_criacao                 TIMESTAMP     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER,
    id_funcionario               INTEGER,
    CONSTRAINT fk_usuarios_funcionarios FOREIGN KEY (id_funcionario) REFERENCES funcionarios(id_funcionario),
    CONSTRAINT usuarios_email_key UNIQUE (email),
    CONSTRAINT usuarios_usuario_key UNIQUE (usuario)
);
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON usuarios FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- ---------- MODULOS: Telas do sistema (preenchida pela aplicação ao iniciar) ----------
CREATE TABLE modulos (
    id_modulo                    SERIAL       PRIMARY KEY,
    modulo                       VARCHAR(20)  NOT NULL,
    data_criacao                 TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER,
    CONSTRAINT modulos_modulo_key UNIQUE (modulo)
);
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON modulos FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- ---------- PERMISSOES_USUARIOS: Permissões de cada usuário em cada tela ----------
CREATE TABLE permissoes_usuarios (
    id_usuario                   INTEGER    NOT NULL,
    id_modulo                    INTEGER    NOT NULL,
    pode_pesquisar               BOOLEAN    NOT NULL DEFAULT FALSE,
    pode_incluir                 BOOLEAN    NOT NULL DEFAULT FALSE,
    pode_editar                  BOOLEAN    NOT NULL DEFAULT FALSE,
    pode_deletar                 BOOLEAN    NOT NULL DEFAULT FALSE,
    pode_cancelar                BOOLEAN    NOT NULL DEFAULT FALSE,
    data_criacao                 TIMESTAMP  NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP  NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER,
    CONSTRAINT permissoes_usuarios_pkey PRIMARY KEY (id_usuario, id_modulo),
    CONSTRAINT fk_permissoes_modulo FOREIGN KEY (id_modulo) REFERENCES modulos(id_modulo) ON DELETE CASCADE,
    CONSTRAINT fk_permissoes_usuario FOREIGN KEY (id_usuario) REFERENCES usuarios(id_usuario) ON DELETE CASCADE
);
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON permissoes_usuarios FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- ---------- HISTORICO_PERMISSOES: Histórico de usuários e permissões (somente inclusão) ----------
CREATE TABLE historico_permissoes (
    id_historico                 INTEGER      GENERATED BY DEFAULT AS IDENTITY PRIMARY KEY,
    id_usuario                   INTEGER      NOT NULL,
    acao                         VARCHAR(10)  NOT NULL,
    alteracoes                   TEXT         NOT NULL,
    permissoes_antes             JSONB,
    permissoes_depois            JSONB,
    data_criacao                 TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER,
    CONSTRAINT historico_permissoes_id_usuario_fkey FOREIGN KEY (id_usuario) REFERENCES usuarios(id_usuario),
    CONSTRAINT ck_historico_permissoes_acao CHECK (((acao)::text = ANY (ARRAY[('CADASTRO'::character varying)::text, ('ALTERACAO'::character varying)::text, ('SENHA'::character varying)::text])))
);
CREATE INDEX ix_historico_permissoes_usuario ON historico_permissoes (id_usuario, id_historico DESC);
CREATE TRIGGER trg_historico_permissoes_somente_insercao BEFORE DELETE OR UPDATE ON historico_permissoes FOR EACH ROW EXECUTE FUNCTION historico_permissoes_somente_insercao();
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON historico_permissoes FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- ---------- RECUPERACAO_SENHA: Pedidos de "Esqueceu a senha?" (guarda só o hash do token) ----------
CREATE TABLE recuperacao_senha (
    id_recuperacao               INTEGER      GENERATED BY DEFAULT AS IDENTITY PRIMARY KEY,
    id_usuario                   INTEGER      NOT NULL,
    token_hash                   CHAR(64)     NOT NULL,
    expira_em                    TIMESTAMP    NOT NULL,
    usado_em                     TIMESTAMP,
    invalidado_em                TIMESTAMP,
    ip_solicitante               VARCHAR(45),
    data_criacao                 TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_ultima_alteracao        TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_usuario_ultima_alteracao  INTEGER,
    CONSTRAINT recuperacao_senha_id_usuario_fkey FOREIGN KEY (id_usuario) REFERENCES usuarios(id_usuario),
    CONSTRAINT uq_recuperacao_senha_token UNIQUE (token_hash)
);
CREATE INDEX ix_recuperacao_senha_usuario ON recuperacao_senha (id_usuario, data_criacao DESC);
CREATE TRIGGER trg_set_data_alteracao BEFORE INSERT OR UPDATE ON recuperacao_senha FOR EACH ROW EXECUTE FUNCTION trigger_set_data_alteracao();

-- =====================================================================
-- PERMISSÕES DO USUÁRIO DA APLICAÇÃO
-- (só lê e grava dados; não altera a estrutura)
-- =====================================================================
GRANT USAGE ON SCHEMA public TO adminkerp;
GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA public TO adminkerp;
GRANT SELECT, USAGE ON ALL SEQUENCES IN SCHEMA public TO adminkerp;

-- Histórico de permissões é somente inclusão: a aplicação não altera nem exclui.
REVOKE UPDATE, DELETE ON historico_permissoes FROM adminkerp;
