# Auditoria e rastreabilidade do FM 2009

A fonte é o [assembly de 2009](https://github.com/marcosvilhena87/FMRTE2009/blob/6843964b9afcdb55966192394d81f5d5059b4905/FMRTE.exe). O [extrator](../tools/inventario.py) confere o SHA-256 antes de ler os metadados e o IL. O inventário cobre o assembly inteiro, inclusive interface e tipos gerados. O [leitor](../src/Mapping.cs) reproduz um subconjunto das consultas em memória fornecida pelo chamador.

## Decisões de interpretação

- O FM2008 procura assinaturas de listas em determinadas rotinas. No fluxo principal de 2009, ObjectManager.Load recebe descritores já preenchidos. Os marcadores de pessoa classificam entradas depois de localizar a lista.
- [versoes.csv](versoes.csv) cobre os nove ramos de detecção automática. O extrator associa os destinos dos saltos às comparações com FilePrivatePart. A seleção manual UserSelectedGameVersion é um caminho separado. RightFinancesValue começa em −1 e pode permanecer assim.
- [enderecos.csv](enderecos.csv) mantém a última atribuição de cada inicializador. Em 9.3.1 há atribuições repetidas. Coach conserva 0x020537E8 nas quatro versões. LoadNonPlayingStaff tem lógica própria e o leitor recusa esse descritor. SaveGameOffset, CurrentDateTime e ActiveObject também ficam fora das listas.
- [offsets.csv](offsets.csv) registra cada atribuição literal. Execute mentalmente o inicializador estático antes da alteração por versão. CountryOffsets.changeTo9_2_Offsets vale para 9.1 e 9.2. A rotina changeTo9_3_Offsets vale para 9.3 e 9.3.1. A reputação de Nation passa de +814 para +718.
- [campos.csv](campos.csv) seleciona chamadas em getters com a sequência imediata MemoryAddress, campo ou constante, soma ou subtração e leitura. Raw aceita o nome do getter e um índice de ocorrência a partir de zero. Por exemplo, Kit.get_Trim lê três bytes distintos. A ordem é a do IL. Uma ocorrência pode depender de um ramo condicional. A tabela não modela o fluxo inteiro.

## Coleções

R(x) lê quatro bytes. A é Address. Todos os vetores desta tabela têm entradas de quatro bytes. Consulte [colecoes.csv](colecoes.csv) para ver qual método é realmente chamado.

| Exemplo | Base da lista | Quantidade |
|---|---|---|
| Player em Reload | R(A) | R(A + 4) |
| Staff em Load, Club, Team, Country | D = R(R(A) + 4), lista = R(D + 4) | R(D + 8) |
| ClubsDebt com LenghtAtSecondStep | R(R(A) + 4) | R(R(A) + 8) |
| LanguagesSpoken pelo leitor V3 | R(R(A)) | R(R(A) + 4) |

## Pessoas e contratos

Os deslocamentos abaixo são decimais. Primeiro aplique o ajuste a p, o ponteiro da lista Staff. Depois use a base resultante B para as outras colunas. Os pares de capacidade usam Int16 com sinal.

| Tipo | B | CA / PA | Ponteiro de atributos de jogador | Ponteiro de comissão técnica | Campo da lista de contratos |
|---|---|---|---|---|---|
| Player | p − 236 | +180 / +182 | +8 | — | +404 |
| Staff | p − 56 | +42 / +44 | — | +8 | +220 |
| Gamer | p − 56 | −514 / −512 | — | −548 | não verificado |
| PlayerStaff | p | −112 / −110 | −284 | −52 | +168 |

PlayerStaff.get_CA e get_PA são os getters do jogador de função dupla. Não inferir capacidade de treinador a partir desses dois campos. PlayerStaff.get_ContractAddress usa +168, apesar de existir uma constante ContractPointer de valor 164. Seu get_LoanContract cria sempre Contract(−1). Para Player, o empréstimo depende da contagem em +408. Veja o [fluxo completo](../ARQUITETURA.md).

Contract expõe PersonPointer em +4, ClubPointer em +8 e salário semanal bruto em +12. ReadDateTime lê dois Int16, dia e ano, em cada data. O início fica em +20 e o vencimento em +28. Raw preserva o par antes de Common.dataCalculation.

## Navegação por domínio

| Origem no IL | Sequência confirmada | Consulta no leitor |
|---|---|---|
| Player.get_FirstName, ProcessManager.ReadString | Campo +280, ponteiro intermediário em +32, texto em +12, até 48 unidades UTF-16LE | Name(B+280,true) |
| Player.get_Relations | Descritor em +328, vetor em +0 e contagem byte em +4, registros de 8 bytes | Relations |
| Player.get_PersonalityAddress | Ponteiro em +324, ou +88 em PlayerStaff | Personality |
| TechnicalAttributes.get_Finishing | Byte com sinal em habilidades +55, divisão pelo multiplicador e arredondamento | SignedAttribute(bloco,"SkillOffsets.Finishing",multiplicador) |
| Positions.get_Attacker | Byte com sinal em habilidades +34, sem conversão | SignedAttribute(bloco,"PositionOffsets.Attacker") |
| CoachingAttributes.get_Fitness | Byte com sinal em atributos técnicos +64, dividido e arredondado | Coaching e SignedAttribute |
| Club e Nation, get_TeamsListAddress | Vetor +72, contagem byte +76 | Teams |
| Club.get_Affiliations | Vetor +260, contagem byte +264 | Affiliations |
| Club.get_Finances, Finances.get_Balance | Ponteiro +240, saldo Int32 em +4 | BalanceRaw |
| Team.get_ClubAddress, get_Players | Proprietário +28, vetor +164, contagem byte +168 | Owner e Squad |
| Team.get_StadiumAddress, Stadium.get_StadiumCapacity | Ponteiro +92, capacidade Int32 em +40 | Stadium e Capacity |
| Team.get_LeagueAddress, League.get_StandingsAddress | Liga em equipe +68. Siga liga +180, depois +0 e +48. Contagem byte quatro bytes antes da primeira linha | League e Standings |
| Standing.get_TeamAddress, get_Position, get_TotalPts | Linhas de 80 bytes. Equipe +0, posição byte +4 acrescida de 1, pontos Int16 +30 | Int, Position e Points |

## Diferenças e testes

O leitor preserva valores monetários brutos. BalanceRaw devolve zero se faltar o ponteiro financeiro. Squad preserva entradas sem filtrar nomes e devolve vetor vazio a partir de 200. Relations usa limite de 100. Standings devolve vetor vazio se a cadeia for interrompida. O leitor impõe um máximo próprio de um milhão de entradas. Name verifica a unidade UTF-16 completa para detectar o terminador. O IL testa o byte inferior. A origem de bytes substitui a verificação de regiões do processo. O leitor não abre processos nem altera a partida.

[Check.cs](../tests/Check.cs) faz 53 verificações por perfil com endereços sintéticos, incluindo dois clubes contratuais, elenco, treinador, reputação e classificação. Outras 425 verificações exercitam a resolução das linhas de campos com bytes zerados. Essas últimas detectam símbolos ausentes ou tipos sem suporte, sem comprovar o valor de cada deslocamento. Os perfis compartilham parte das tabelas com os testes. A validação independente exige comparar uma partida real com a tela do jogo.
