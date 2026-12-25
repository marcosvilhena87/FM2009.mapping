# Inventário de FMRTE.exe

SHA-256 `0c5ea7866344c3c25c178fe527245d7f37eb791f85fb64f2d6298ed69c0d0666`

| Tabela | Registros |
|---|---:|
| [Tipos, incluindo &lt;Module&gt;](tipos.csv) | 393 |
| [Métodos, incluindo sobrecargas](metodos.csv) | 4564 |
| Campos | 4281 |
| Propriedades | 1086 |
| Eventos | 3 |
| [Atribuições literais a campos de offsets](offsets.csv) | 441 |
| [Acessos relativos diretos](campos.csv) | 425 |
| [Chamadas diretas de leitura em getters](leituras.csv) | 513 |
| [Descritores e endereços finais](enderecos.csv) | 72 |

[Membros por tipo](membros.json) · [Despacho de coleções](colecoes.csv) · [Detecção automática](versoes.csv)

Os tokens identificam as linhas de metadados desta compilação. RVA zero indica ausência de corpo local.
O contexto de leitura mostra até seis instruções anteriores em forma abreviada, sem reconstruir a pilha.
Um getter pode ter várias leituras. A lista exclui leituras indiretas feitas por outros métodos.
Em offsets, IL é a posição da atribuição dentro do método. Há também tamanhos e constantes nas classes de offsets.
