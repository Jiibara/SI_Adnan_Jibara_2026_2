-- Itens de pedido de compra gravados com um fornecedor diferente do pedido (erro antigo da tela de
-- compras, já corrigido no código): passam a ter o fornecedor do próprio pedido.
-- Num banco novo não há linhas a corrigir e o script não muda nada. Como roda fora do sistema, a
-- auditoria das linhas corrigidas fica sem usuário (id_usuario_ultima_alteracao nulo).
UPDATE produtos_compras pc
   SET id_fornecedor = c.id_fornecedor
  FROM compras c
 WHERE c.numero_compra = pc.numero_compra
   AND pc.id_fornecedor <> c.id_fornecedor;
