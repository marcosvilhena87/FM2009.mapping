# Fase 01.5 — PlayerInfo

API somente leitura, integrada em Player.Info e PlayerStaff.Info. Usa Mapping.Raw e Mapping.Name. Fonte IL: FMRTE2009/FMRTE.exe commit 6843964b9afcdb55966192394d81f5d5059b4905.

- Player.get_FirstName/LastName/Nickname 06000464–466 e PlayerStaff 06000F95–F97 chamam ReadString 06000882 com Nullable<int>(32). Cadeia R32(slot), R32(ptr+32), R32(ptr+12), UTF-16 até 96 bytes. Mapping.Name reutilizado; comportamento de falhas de leitura não replica todos os filtros do FMRTE.
- PlayerStaff.get_CityOfBirth 06000F93 usa constante 64, não PlayerStaffOffsets.CityOfBirth=60. Player usa +300.
- Os campos exclusivos de Player retornam null em PlayerStaff. Os endereços de país e cidade continuam disponíveis como ponteiros.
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
