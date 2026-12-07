-- Dá ao usuário 'admin' todas as permissões em todos os módulos.
--
-- A tabela modulos é preenchida pelo próprio sistema ao iniciar (PermissoesRepository.SincronizarModulosAsync,
-- a partir de Seguranca/ModulosSistema.cs). Por isso: suba o sistema uma vez ANTES de rodar este script.
-- Rodar de novo é seguro (atualiza as linhas existentes) e também serve para incluir no admin
-- os módulos criados depois.
--
-- Como rodar (postgres ou adminkerp; o adminkerp tem INSERT/UPDATE nas duas tabelas):
--   psql -h 127.0.0.1 -p 5432 -U postgres -d kerp -f scripts/permissoes-admin.sql      (banco local)
--   psql -h 127.0.0.1 -p 5434 -U postgres -d kerp -f scripts/permissoes-admin.sql      (servidor, com o túnel do PuTTY)
--
-- Não altera a estrutura do banco.

\set ON_ERROR_STOP on

BEGIN;

DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM modulos) THEN
        RAISE EXCEPTION 'A tabela modulos está vazia: inicie o sistema uma vez e rode este script de novo.';
    END IF;

    IF NOT EXISTS (SELECT 1 FROM usuarios WHERE lower(usuario) = 'admin') THEN
        RAISE EXCEPTION 'Usuário admin não encontrado.';
    END IF;
END $$;

INSERT INTO permissoes_usuarios
       (id_usuario, id_modulo, pode_pesquisar, pode_incluir, pode_editar, pode_deletar, pode_cancelar)
SELECT u.id_usuario, m.id_modulo, TRUE, TRUE, TRUE, TRUE, TRUE
  FROM usuarios u
 CROSS JOIN modulos m
 WHERE lower(u.usuario) = 'admin'
ON CONFLICT (id_usuario, id_modulo) DO UPDATE
   SET pode_pesquisar = TRUE,
       pode_incluir   = TRUE,
       pode_editar    = TRUE,
       pode_deletar   = TRUE,
       pode_cancelar  = TRUE;

COMMIT;

SELECT m.modulo, p.pode_pesquisar, p.pode_incluir, p.pode_editar, p.pode_deletar, p.pode_cancelar
  FROM permissoes_usuarios p
  JOIN modulos m  ON m.id_modulo = p.id_modulo
  JOIN usuarios u ON u.id_usuario = p.id_usuario
 WHERE lower(u.usuario) = 'admin'
 ORDER BY m.id_modulo;
