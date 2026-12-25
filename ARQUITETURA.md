# Arquitetura do FMRTE 2009

Reconstrução a partir do IL de [FMRTE.exe](https://github.com/marcosvilhena87/FMRTE2009/blob/6843964b9afcdb55966192394d81f5d5059b4905/FMRTE.exe). O diagrama representa as classes do editor. O pseudocódigo resume os acessos observados. A estrutura nativa do jogo e o comportamento em execução ainda precisam de validação.

**Para descobrir em qual equipe o jogador atua**, consulte TeamAddress e confira o elenco. **Para identificar o clube de cada vínculo**, siga Contract e LoanContract separadamente. Um único campo de clube perderia essa distinção.

```mermaid
classDiagram
    ListViewCustomComparer <|-- BaseObject
    BaseObject <|-- Player
    BaseObject <|-- Club
    BaseObject <|-- Team
    BaseObject <|-- Contract
    Player <|-- PlayerStaff
    ObjectManager ..> GameVersion : consulta perfis
    ObjectManager --> Player : Players
    ObjectManager --> Club : Clubs
    ObjectManager --> Team : Teams
    Club --> "*" Team : Teams
    Team --> Club : Club
    Team --> "*" Player : Players
    Player --> "0..1" Contract : Contract
    Player --> "0..1" Contract : LoanContract
    Contract --> Club : Club
```

As cardinalidades dos contratos representam as propriedades que o editor expõe. O limite total de contratos que o jogo aceita permanece desconhecido.

## 1. GameVersion define como interpretar a memória

SetGameVersion compara versão e número de compilação. UserSelectedGameVersion oferece outro caminho de seleção. Os inicializadores initGameVersion9_1, initGameVersion9_2, initGameVersion9_3 e initGameVersion9_3_1 configuram os perfis.

| Informação | Exemplo | Como o editor usa |
|---|---|---|
| Descritor de coleção | GameVersion.Staff | Address indica onde começar. BytesToSkip e CountLength orientam as leituras seguintes. |
| Identificador de tipo | GameVersion.PlayerValue | Compara com o primeiro inteiro no endereço de uma pessoa. |
| Deslocamento de atributo | PlayerOffsets.Id | Soma à base de um jogador já identificado. Os deslocamentos ficam em classes próprias. |

O [mapeamento de pessoas](README.md) detalha o perfil 9.3.1. Os exemplos abaixo usam R32 para uma leitura de quatro bytes e R8 para um byte. Todos os deslocamentos são em bytes.

## 2. ObjectManager monta as coleções

- **Load** cria Players, carrega clubes, equipes e estádios e passa GameVersion.Staff a ReadPlayerStaffFromMemory. Esse método distribui pessoas entre as coleções. PlayerStaff entra na coleção especializada e em Players. Gamer entra em Gamers e NonPlayingStaff.
- **Reload** desativa DataLoaded, limpa Players, Teams, Clubs e ClubsDebts e usa GameVersion.Player para repovoar Players. Também atualiza dados de transferências e aposentadorias. Não se deve pressupor que repita a classificação de pessoas de Load.
- **DataLoaded** volta a verdadeiro em Reload. Em Load, a atribuição ocorre antes das leituras finais de transferências e idiomas. O sinalizador isolado não comprova que todas as coleções já estejam prontas.

## 3. BaseObject e a identidade de um registro

O construtor guarda o endereço recebido em MemoryAddress. O operador de igualdade compara referências, trata valores nulos e compara endereços. GetHashCode devolve MemoryAddress. CompareTo ordena por endereço. Já Player.get_UID lê um UInt32 em PlayerOffsets.Id.

Assim, duas instâncias de Player criadas por caminhos diferentes podem representar o mesmo registro. Para investigar uma divergência dentro da mesma carga, compare as bases e confira o UID. Ao trocar de partida, resolva os endereços novamente.

| Origem | Valor lido | Construtor observado |
|---|---|---|
| ReadPlayerStaffFromMemory, tipo PlayerValue | p | Player(p − 236) |
| Mesmo método, tipo PlayerStaffValue | p | PlayerStaff(p), que chama Player(p) |
| Team.get_Players | q | Player(q) |

**Exemplo ilustrativo** — se p vale 10.236 em decimal para um jogador comum, a base é 10.000. Se a entrada do elenco já vale 10.000, os dois caminhos coincidem. Subtrair 236 novamente produziria 9.764.

## 4. Player lê atributos e referências

Os getters abaixo fazem leituras quando chamados. B representa Player.MemoryAddress.

| Propriedade | Leitura relativa a B | Resultado |
|---|---|---|
| UID | ReadUInt32(B + PlayerOffsets.Id) | Identificador |
| CA, PA, Fitness | ReadInt16 com Ca, Pa ou Fitness de PlayerOffsets | Capacidade atual, potencial e condição física |
| JoinedClubDate | ReadDateTime(B + PlayerOffsets.DateJoinedClub) | Data de entrada |
| TeamAddress | R32(B + PlayerOffsets.TeamAddress) | Endereço da equipe |
| ContractAddress | R32(B + PlayerOffsets.ContractAddress) | Início da lista de ponteiros para contratos |

### Clube e elenco

Club.get_Teams e Team.get_Players leem contagens de um byte e percorrem listas com entradas de quatro bytes. O pseudocódigo mostra um passo de cada percurso, com índices iniciados em zero.

```text
equipes = R32(clube + ClubOffsets.TeamsListAddress)
equipe  = R32(equipes + 4*i)       # i < R8(clube + ClubOffsets.NumberOfTeams)
elenco  = R32(equipe + TeamOffsets.PlayersAddress)
jogador = R32(elenco + 4*j)        # j < R8(equipe + TeamOffsets.NumberOfPlayers)
```

Team.get_Players retorna null para contagem igual ou superior a 200. Abaixo disso, inclui o jogador se FirstName, LastName ou Nickname diferir da string vazia. Por isso o tamanho da lista exibida pode divergir do contador. Team.get_Club constrói Club a partir de Team.get_ClubAddress e retorna null em caso de exceção.

### Contrato principal e empréstimo

Reconstrução conjunta de Player.get_Contract e Player.get_LoanContract, omitindo leituras repetidas.

```text
campo = B + PlayerOffsets.ContractAddress
lista = R32(campo)
quantidade = R8(campo + 4)
principal = Contract(R32(lista)) se lista != 0, senão Contract(-1)
emprestimo = Contract(R32(lista + 4)) se lista != 0 e quantidade >= 2,
             senão Contract(-1)
```

O contador fica junto ao campo do jogador. O segundo ponteiro fica dentro da lista. O getter principal testa apenas a lista. Contract.IsNull verifica se MemoryAddress é −1. HasContract e HasLoanContract invertem esse teste. Um endereço zero lido de uma entrada não satisfaz esse teste de ausência.

Contract.get_Club cria Club com R32(baseContrato + ContractOffsets.ClubPointer). PersonPointer expõe R32(baseContrato + ContractOffsets.PersonPointer). A equivalência desse último ponteiro com a base ajustada de Player ainda precisa ser testada. O contrato também expõe ContractStarted, ContractExpiryDate, WagePerWeek, TeamStatus e SquadNumber.

## 5. Verificação pendente no jogo

Compare um jogador sem vínculo, um com contrato simples e um emprestado na mesma compilação. Registre UID, base resolvida pela lista global, base obtida no elenco, TeamAddress, Team.Club, Contract.Club e LoanContract.Club. Consulte IsNull antes de acessar cada clube contratual. Confira os resultados na tela do jogo e repita após Reload, especialmente para PlayerStaff. Isso permite verificar separadamente a identidade do jogador, sua equipe e cada vínculo.
