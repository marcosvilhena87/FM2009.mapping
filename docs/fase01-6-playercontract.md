# Fase 01.6 — PlayerContract

[Player](../src/Player.cs) expõe Contract, LoanContract, FutureContract e Clauses. A classe [PlayerContract](../src/PlayerContract.cs) lê o vínculo no endereço resolvido. Releia a propriedade do jogador para acompanhar trocas de contrato. A API não altera a memória do jogo.

```csharp
var contrato = player.Contract;
if (contrato != null)
{
    Console.WriteLine(contrato.Club?.DisplayedName);
    Console.WriteLine(contrato.ContractStarted);
    Console.WriteLine(contrato.ContractExpiryDate);
    Console.WriteLine(contrato.WagePerWeek(GameCurrency.Euro));
    Console.WriteLine(contrato.GoalBonus(GameCurrency.Euro));
}
var clausulas = player.Clauses;
if (clausulas != null)
    foreach (var item in clausulas)
        Console.WriteLine("{0} {1}", item.Type, item.Value(GameCurrency.Euro));
```

## Como localizar os vínculos

Fonte primária usada na investigação, [FMRTE.exe](https://github.com/marcosvilhena87/FMRTE2009/blob/6843964b9afcdb55966192394d81f5d5059b4905/FMRTE.exe). Os tokens em hexadecimal remetem ao [índice de métodos](metodos.csv). Os deslocamentos são decimais. R32 lê um Int32 little-endian e B lê um byte sem sinal.

Para Player, S = base + 404 e L = R32(S). Para PlayerStaff, S = base + 168. L aponta para uma lista de ponteiros.

| Propriedade | Leitura | Evidência IL |
|---|---|---|
| Contract | R32(L) se L for positivo | 0600049A, 0600049E, 06000FC1, 06000FC5 |
| NumberOfContracts | B(S + 4) em Player | 060004A2 |
| LoanContract | R32(L + 4) com lista presente e contagem ≥ 2 | 060004A1 |
| FutureContract | Cadeia abaixo | 060004BF |
| FutureTransferStatus | B(S + 20), sem tradução | 060004BD |

O contrato principal não depende do contador. O editor representa a ausência pelo endereço −1 (0600032D). A API retorna null para ponteiros não positivos e oferece HasContract e HasLoanContract. PlayerStaff.get_LoanContract (06000FC6) sempre devolve a sentinela. A contagem, as cláusulas e os dados futuros ficam nulos em PlayerStaff porque os getters de Player usam o deslocamento da base de Player e não há confirmação para a base de PlayerStaff.

### Contrato futuro

O getter 060004BB lê apenas R32(S + 8). O getter de objeto 060004BF procura o primeiro ponteiro externo positivo na ordem **S + 12, S + 8, S + 16**, isto é, base + 416, +412 e +420. Para o ponteiro selecionado P, o contrato fica em R32(R32(P) + 4). A API interrompe a leitura com null se o intermediário ou o destino for inválido. Não avança para outro vínculo após selecionar P.

## Campos do contrato

| Deslocamento | Propriedade | Leitura original | Token |
|---|---|---|---|
| +4 | PersonPointer | Int32 | 06000331 |
| +8 | ClubPointer e Club | Int32 e objeto Club | 0600032F, 06000333 |
| +12 | WagePerWeek | Int32 | 0600033E |
| +20 | ContractStarted | Dois Int16 | 06000336 |
| +28 | ContractExpiryDate | Dois Int16 | 06000334 |
| +34 | TeamStatus | Byte | 06000342 |
| +40 | Unhappy | Int64 | 0600034A |
| +48 | TransferStatusRaw | Byte | 06000344 |
| +49 | Happiness | Byte | 06000348 |
| +50 | SquadNumber | SByte | 0600034C |
| +58 | ContractType | Byte | 06000340 |
| +60 | AgreedPrice | Int32 | 06000346 |
| +69 | JobType | Byte | 0600034E |
| +72 | AppearanceBonus | Int32 | 06000338 |
| +76 | GoalBonus | Int32 | 0600033A |
| +80 | CleanSheetBonus | Int32 | 0600033C |

A periodicidade confirmada é semanal. Os valores monetários brutos são libras inteiras. Os cinco métodos monetários recebem GameCurrency e usam a [conversão da fase 01.5.1](fase01-5-playerinfo.md). Os campos com sufixo Raw preservam os valores originais de moeda e data. As datas usam índice de dia iniciado em zero e ano. O leitor mantém a sentinela de 01/01/1900 nos casos previstos pelo conversor. Não há estimativas mensais ou anuais.

O seletor 06000C7D identifica tempo parcial (0), integral (1), amador (2), jovem (3) e sem contrato formal (6). O código 6 é um tipo armazenado, diferente de um ponteiro ausente. Os códigos desconhecidos permanecem acessíveis por conversão do enum para byte.

O método 06000351 testa dois grupos no mesmo byte. Em cada linha vence o primeiro bit ativo na ordem indicada.

| Grupo | Ordem das máscaras decimais | Sem bit |
|---|---|---|
| TransferStatus | 1 listado, 4 sem indicação, 8 a pedido, 16 indisponível | 0 |
| LoanStatus | 2 listado, 64 indisponível | 0 |

LoanStatus sinaliza disponibilidade. HasLoanContract indica existência de outro vínculo. A API mantém Unhappy como Int64 e não atribui motivos aos bits sem evidência adicional.

## Cláusulas

Os getters 060004B7–060004B9 usam o contrato principal C. O início é R32(C + 88), a contagem é B(C + 92) e o registro i começa em início + 12 × i. Clausule.get_Type (060009FC) lê o byte em +8 e get_Value (060009FE) lê o Int32 em +4. Os métodos 06000A1A e 06000A1D corroboram a distinção entre dinheiro e percentual.

| Código | Significado | Tratamento |
|---|---|---|
| 0 | Rescisão por valor mínimo | Moeda |
| 1 | Rescisão por rebaixamento | Moeda |
| 2 | Rescisão por ausência de promoção | Moeda |
| 3 | Aumento salarial anual | Percentual bruto |
| 4 | Aumento salarial por promoção | Percentual bruto |
| 5 | Redução salarial por rebaixamento | Percentual bruto |
| 6 | ManagerJobRelease, presente no enum | Valor bruto, sem unidade inferida |
| Outros | Desconhecido | Valor bruto |

Contagem zero produz lista vazia. Contagem ≥ 100, ausência do contrato ou tipo de jogador sem suporte produzem null. Um intervalo inválido com contagem positiva abaixo do limite gera InvalidDataException. As cláusulas foram confirmadas somente para o contrato principal de Player.

## Validação

[PlayerContractCheck](../tests/PlayerContractCheck.cs) simula os nove perfis com endereços fixados independentemente das tabelas da implementação. Testa as 256 combinações de estados por perfil, datas, valores monetários, campos com sinal, cláusulas, vínculos ausentes e precedência dos contratos futuros. A comparação com uma partida em execução permanece pendente.

A [execução 51796909239](https://github.com/marcosvilhena87/FM2009.mapping/actions/runs/51796909239) aprovou as 5.247 verificações de PlayerContract e as 205.343 verificações anteriores no commit f106dd2.
