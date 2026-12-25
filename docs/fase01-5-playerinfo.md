# Fase 01.5 — PlayerInfo

API somente leitura, integrada em Player.Info e PlayerStaff.Info. Usa Mapping.Raw e Mapping.Name. Fonte IL: FMRTE2009/FMRTE.exe commit 6843964b9afcdb55966192394d81f5d5059b4905.

- Player.get_FirstName/LastName/Nickname 06000464–466 e PlayerStaff 06000F95–F97 chamam ReadString 06000882 com Nullable<int>(32). Cadeia R32(slot), R32(ptr+32), R32(ptr+12), UTF-16 até 96 bytes. Mapping.Name reutilizado; comportamento de falhas de leitura não replica todos os filtros do FMRTE.
- PlayerStaff.get_CityOfBirth 06000F93 usa constante 64, não PlayerStaffOffsets.CityOfBirth=60. Player usa +300.
- Os campos exclusivos de Player retornam null em PlayerStaff. Os endereços brutos de país e cidade permanecem disponíveis junto aos objetos resolvidos.
- Correção de GameCondition (06000481) na fase 01.5.1. Os três operandos ldc.r8 são 0,86, 0,14 e 100. Com Condition = 9000 e Fitness = 8000, Math.Round((9000 × 0,86 + 8000 × 0,14) / 100) retorna 89. A versão anterior usava 0,01 e o teste esperava 12.

## Fase 01.5.1 — Datas, idade e moeda

A análise estática usou o [executável original](https://github.com/marcosvilhena87/FMRTE2009/blob/6843964b9afcdb55966192394d81f5d5059b4905/FMRTE.exe). Os identificadores abaixo são tokens de metadados. Os endereços RVA constam em [metodos.csv](metodos.csv). A implementação fica em [PlayerConversions.cs](../src/PlayerConversions.cs) e [PlayerInfo.cs](../src/PlayerInfo.cs).

### Layout de data

| Método | Token | Operação |
|---|---|---|
| ProcessManager.ReadDateTime | 0600087B | Lê quatro bytes. BitConverter.ToInt16 nos deslocamentos 0 e 2 fornece índice do dia e ano, respectivamente. |
| Common.dataCalculation | 06000C16 | Soma o índice a 1º de janeiro com AddDays e extrai mês e dia. |
| ProcessManager.WriteDateTime | 06000884 | Grava DayOfYear menos 1 e Year com WriteInt16. EncodeDate apenas devolve esse par. |
| Global.get_IngameDate | 060001C8 | Lê a data diretamente no endereço CurrentDateTime do perfil. |
| Player.get_Born e PlayerStaff.get_Born | 06000478 e 06000FA4 | Usam DateOfBirth do tipo correspondente. |
| Player.get_JoinedClubDate e get_JoinedCountry | 0600047A e 060004D2 | Usam DateJoinedClub e o deslocamento fixo 452. |

Os dois inteiros têm sinal e ordem little-endian. O par [59, 2008] representa 29/02/2008. Em 2009 o mesmo índice indica 01/03. Se o ano for inválido ou AddDays sair do domínio de DateTime, a leitura devolve 01/01/1900. Essa sentinela também pode representar uma data real. Consulte BornRaw para distinguir a origem.

O editor recompõe a data com o **ano de entrada**. Por isso [365, 2009] vira 01/01/2009 e [-1, 2009] vira 31/12/2009. Se um índice anômalo produzir 29/02 para um ano original comum, o construtor final lança ArgumentOutOfRangeException. Erros da fonte de bytes continuam sendo propagados.

### Idade exibida pelo editor

- Player.get_Age (0600047C) subtrai os ticks de nascimento dos ticks da data do jogo. Se a diferença for positiva, usa o ano de um DateTime construído com essa duração e subtrai 1. Caso contrário devolve zero.
- PlayerStaff.get_Age (06000FA6) usa o nascimento virtual da classe derivada e divide TimeSpan.Days por 365 com divisão inteira em direção a zero. Datas futuras podem produzir valores negativos.

Para nascimento em 01/01/2000 e jogo em 31/12/2003, passaram 1.460 dias. Player exibe 3 e PlayerStaff exibe 4. AgeOn permite reproduzir a regra com uma data explícita. Age consulta a data do jogo a cada leitura. A sentinela de 1900 participa normalmente do cálculo.

### Valores monetários

Os getters Value e AskValue (06000474, 06000476, 06000FA0 e 06000FA2) leem Int32 em libras e chamam ConvertToUsedCurrency (06000C0A). A API recebe a moeda explicitamente e preserva ValueRaw e AskValueRaw. Os valores abaixo são constantes históricas do programa.

| GameCurrencies | Campo estático | Fator por libra | Bytes de ldc.r8 em ordem de leitura |
|---|---|---|---|
| Euro (0) | 04000BF1 | 1,100000020441951 | 35 5C 16 9F 99 99 F1 3F |
| Dollar (1) | 04000BF2 | 1,9047 | 28 0F 0B B5 A6 79 FE 3F |
| Pound (2) e demais códigos | — | 1 | retorno direto |

Common..cctor (06000C27) inicializa os fatores. Os métodos 06000C12 e 06000C13 multiplicam para exibição. ConvertToGameCurrency (06000C0B) chama 06000C14 ou 06000C15 para dividir no sentido inverso. Ambas as direções usam Double, Math.Round com empate para o par e conv.i4. Assim, 15 libras viram 17 euros. Reduzir o fator para 1,1 daria 16. A conversão inversa pode perder informação por arredondamento.

Por decisão da API, resultados fora de Int32 lançam OverflowException. O IL usa conv.i4 sem verificação. A API também dispensa a interface gráfica de tratamento de erros do editor e mantém todas as operações em memória local, sem escrita no jogo.

```csharp
var info = player.Info;
DateTime nascimento = info.Born;
int idade = info.Age;
int euros = info.Value(GameCurrency.Euro);
int dolaresPedidos = info.AskValue(GameCurrency.Dollar);
short[] par = PlayerConversions.EncodeDate(nascimento);
```

### Validação

A [execução 51794034606](https://github.com/marcosvilhena87/FM2009.mapping/actions/runs/51794034606) aprovou o commit 734bf84 com 902 verificações gerais, 56.511 de Player e 146.913 de PlayerInfo. Os [testes](../tests/PlayerInfoCheck.cs) percorrem as 146.097 datas de 1800 a 2199, exercitam casos de limite e simulam a leitura de Player e PlayerStaff nos nove perfis FM/WSM. A validação combina inspeção de IL e testes em memória simulada. Falta a comparação com uma partida em execução.

## Fase 01.5.2 — Identidade e geografia

A API distingue a nacionalidade principal, o país associado à cidade natal e as nacionalidades adicionais. Um jogador nascido em Belém com nacionalidade portuguesa pode ter `CountryOfBirth.Name == "Brasil"` e `Nation.Name == "Portugal"` mesmo quando a lista de outras nacionalidades estiver vazia.

### Identidade

| Propriedade | Regra | Evidência no FMRTE 2009 |
|---|---|---|
| FullName | Nome e sobrenome separados por um espaço | Composição auxiliar extraída de 0600045B |
| DisplayedName | Apelido se diferente de string vazia, senão FullName | 0600045B |
| AllNames | FullName, espaço e apelido, preservando o espaço final quando vazio | 06000492 |
| PlayerInfo.ToString() | Retorna DisplayedName | Equivalente a Player.ToString, 06000493 |

Os métodos de composição chamam os getters virtuais. PlayerStaff os sobrescreve. Os slots de nome, sobrenome e apelido ficam em +280/+284/+288 para Player e +44/+48/+52 para PlayerStaff. A leitura de nomes geográficos pula a etapa +32 dos nomes pessoais. O leitor compartilhado encerra em um código UTF-16 nulo, enquanto o laço de 06000882 verifica o byte baixo. O limite permanece em 96 bytes.

### Cadeias de ponteiros

Deslocamentos em bytes decimais. R32 lê um Int32 no endereço indicado. N e C representam os endereços de Nation e City.

| Relação | Player | PlayerStaff | Tokens |
|---|---|---|---|
| Nation | R32(base + 304) | R32(base + 68) | 0600046C/46E, 06000F98/F9A |
| CityOfBirth | R32(base + 300) | R32(base + 64) | 0600049F, 06000F93 |
| CountryOfBirth | R32(C + 36) | R32(C + 36) | 0600068F |
| DeclaredForNation | byte em +209 igual a 1 | Indisponível | 060004C2 |

Nation.ID e City.ID leem Int32 em +20 (06000664 e 0600068E). Para Nation.Name e City.Name, os slots ficam em +40 e +28 (06000681 e 0600068D). O texto começa em R32(R32(slot) + 12). A API mantém os endereços originais e retorna null para objetos com endereço não positivo, inclusive quando o construtor do editor aceitaria o ponteiro. As propriedades resolvem os vínculos a cada acesso.

### Outras nacionalidades

A [Fase 01.5.3](fase01-5-3-playerrelations.md) centraliza a leitura em `Player.Relations` e documenta os critérios de elegibilidade e intensidade.

Player.get_RelationsAddress, get_RelationsTotal e get_Relations (060004A4–060004A6) usam um descritor D = R32(base + 328). O total é um byte em D + 4. O primeiro registro fica em R32(D) e cada registro ocupa oito bytes.

| Deslocamento | Campo | Token |
|---|---|---|
| +0 | ObjectAddress (Int32) | 06000A5D |
| +4 | ObjectType | 06000A5F |
| +5 | RelationType2 | 06000A63 |
| +6 | RelationType | 06000A61 |
| +7 | Value | 06000A65 |

Os valores das enumerações e o método userRelation.fillCombo (06000AF6) confirmam o par **Country (2) e OtherNationality (9)** associado ao recurso `/MainWindow/Attributes/Relations/OtherNationality/@Name`. LikesCountry (70) e EligibleForNation (80, no byte +5) isoladamente não conferem nacionalidade. A coleção preserva a ordem dos registros com destino positivo. Não há deduplicação nem escolha arbitrária de uma única segunda nacionalidade.

- Descritor nulo ou contador zero produz lista vazia. Um descritor negativo ou uma lista com contagem válida positiva e ponteiro inválido gera InvalidDataException.
- A partir de 100 registros o editor retorna null. O leitor mantém esse limite.
- PlayerStaff não possui um mapeamento próprio confirmado para essa lista ou para DeclaredForNation. Ambas as propriedades retornam null. O deslocamento +328 pertence à base de Player.

```csharp
var info = player.Info;
string nome = info.DisplayedName;
string nacionalidade = info.Nation?.Name;
string cidade = info.CityOfBirth?.Name;
string paisNatal = info.CountryOfBirth?.Name;
var outras = info.OtherNationalities;
if (outras != null)
    foreach (var pais in outras) Console.WriteLine(pais.Name);
```

### Cobertura

[PlayerInfoCheck](../tests/PlayerInfoCheck.cs) usa endereços sintéticos nos nove perfis. Verifica nomes acentuados, apelido ausente, separação de país natal e nacionalidade, ponteiros nulos, múltiplas nacionalidades, relações irrelevantes, limite do contador e lista inconsistente. A validação em uma partida real permanece pendente.
