# Fase 00.1 — Auditoria estática do FMRTE 2009

A revisão [6fc72a5](https://github.com/marcosvilhena87/FM2009.mapping/tree/6fc72a5d5532643897dc5c624e97c79de66eccb4) já contém um leitor C# e testes sintéticos. O principal risco de reconstrução é tratar leitura de um valor como reprodução da ação que o modifica. O leitor recebe bytes por uma função. Não há sessão Windows, interface WPF ou gravação no processo em src. Nenhum desses componentes foi introduzido nesta auditoria.

## Escopo e reprodução

Original [FMRTE.exe](https://github.com/marcosvilhena87/FMRTE2009/blob/6843964b9afcdb55966192394d81f5d5059b4905/FMRTE.exe), SHA-256 `0c5ea7866344c3c25c178fe527245d7f37eb791f85fb64f2d6298ed69c0d0666`. O arquivo foi lido como dados. A regeneração isolada dos artefatos de inventario.py coincidiu byte a byte com os versionados. A partir da raiz, com Python 3.12 e uma cópia do original, execute

```sh
python -m pip install -r tools/requirements.txt
python tools/auditar.py /caminho/FMRTE.exe
git diff --exit-code -- docs/auditoria00
```

O [auditor](../../tools/auditar.py) exige o hash pelo extrator original. Só regenera os três índices derivados. A [matriz](matriz.csv) é revisada manualmente. O binário não integra a entrega.

| Índice | Conteúdo e uso |
|---|---|
| [Tipos](tipos.csv) | 393 TypeDef, incluindo módulo, classes aninhadas e tipos gerados. Junção pelo token sem o prefixo 0x. |
| [Evidências](evidencias.csv) | Uma linha por token. 393 tipos, 4.281 campos, 4.564 métodos, 1.086 propriedades e 3 eventos. Identificar a classe por dono. |
| [Propriedades](propriedades.csv) | Pares obtidos por MethodSemantics, chamadas diretas, acesso genérico e diferenças a revisar. |
| [Métodos originais](../metodos.csv) | RVA e assinatura para distinguir sobrecargas. |
| [Matriz](matriz.csv) | 35 grupos de investigação com cenário, fonte e teste de referência. A primeira expressão aplicável ao tipo externo define a classificação. Ações podem atravessar vários grupos. |

Em evidencias, detalhe indica tipo de armazenamento do campo ou quantidade de instruções sem nop. Dos 4.564 métodos, 122 não têm RVA e 4.442 tiveram corpo decodificado, incluindo 58 com apenas ret após excluir nop. A ausência de corpo não demonstra ausência funcional. Os tokens de métodos alvo são chamadas locais explícitas, construtores ou acessores de propriedades. Campos referidos incluem referências locais mesmo quando indiretas. As listas eliminam repetições e não descrevem fluxo, multiplicidade ou destinos virtuais efetivos. Não expandem reflexão, BAML, delegates e chamadas externas.

As colunas léxicas localizam palavras em arquivos C# sem distinguir classe ou direção do acesso. Exemplo crítico, set_GoalBonus encontra PlayerContract por causa da leitura. Isso não implementa o setter. Ausência lexical também não exclui aliases ou acesso genérico. Os estados da matriz resultam da revisão por domínio, sem estimar percentual de paridade por contagem de símbolos.

## Resultado por domínio

| Estado | Grupos | Limite da evidência |
|---|---:|---|
| leitura | 3 | Contratos, relações e atributos possuem APIs específicas. Há restrições por subtipo e ausência de edição. |
| parcial | 12 | Há parte da cadeia de dados, como classificação e pontuação sem a página da liga. |
| ausente | 18 | Não foi encontrado o fluxo de usuário correspondente em src. Pode haver leituras brutas úteis. |
| revisar | 2 | Controles residuais e infraestrutura. Separar dependências internas de recursos do usuário. |

A contagem é de grupos, não de funcionalidades individuais. A edição de 2008 serve de referência metodológica. Não se presumem os mesmos 59 itens. Faltam a reprodução de cada comando, o exame manual de todos os caminhos e a validação em partidas.

## Leituras, gravações e assimetrias

Há 1.078 getters e 846 setters associados. 499 métodos chamam diretamente leitura de ProcessManager e 382 chamam gravação, incluindo métodos fora das propriedades. Em 366 propriedades os dois acessores têm as respectivas chamadas diretas. Em 474 getters há 513 ocorrências de leitura. As 425 linhas de [campos](../campos.csv) abrangem 417 getters diferentes. Staff.Team, Staff.NationalTeam e Clausule.Value repetem endereços. As três cores de Kit leem componentes em endereços diferentes. Uma ocorrência isolada não reconstrói uma cor. A tabela bruta indica presença em Mapping.Raw e não comprova uma API tipada nem conversão final.

A comparação dos conjuntos de campos e tipos de leitura e escrita gerou seis alertas. A inspeção do CIL distingue os seguintes casos.

| Evidência | Diagnóstico | Critério de regressão |
|---|---|---|
| PlayerStaff.Jadeness 06000FAB / 06000FAC | **Divergência comprovada no original.** O getter usa 04000A24, deslocamento −126. O setter usa 04000A23, deslocamento −124, o mesmo de Condition em 06000FAA. | [PlayerInfoCheck](../../tests/PlayerInfoCheck.cs) separa as leituras por constantes independentes para Player e PlayerStaff. Em futura prévia, alterar fadiga deve preservar condição. Confirmar em cópia antes de habilitar edição. |
| Player.InternationalRetirement 060004C6 / 060004C7 | A leitura de ponteiro auxilia ambos os caminhos. O valor final é byte em ambos. | Conferir presença do vínculo e o valor final. |
| Player.Number 060004CF / 060004D0 | Operação composta com contratos e registros adicionais. SquadNumber não substitui a propriedade inteira. | Comparar contrato atual, empréstimo e número internacional separadamente. |
| Club.Chairman 060008AA / 060008AB | O getter consulta NonPlayingStaff. Ambos usam +212. | Conferir identidade resolvida e referência ausente. |
| ClubDebt.Club 060009F3 / 060009F4 | O getter consulta Clubs. Ambos usam o início do registro. | Testar clube válido, ausente e não indexado. |
| Team.Manager 06000DC2 / 06000DC3 | Resolução em NonPlayingStaff, posição +100 nos dois caminhos. | Verificar treinador e equipe após recarga. |

A comparação não detecta todos os literais divergentes. Em Player, FutureContractAddress lê S+8 (060004BB), mas seu setter (060004BC) atinge S+8, S+12 e S+16. FutureContract (060004BF) prioriza +12, +8 e +16. A prévia deve preservar os três valores originais e testar ponteiros conflitantes. Não há prova de que cada página invoque o setter. Em PlayerStaff, HasLoanContract (06000FC4) usa callvirt para 060004A1. A sobrescrita 06000FC6 devolve um contrato sentinela −1, coerente com a ausência representada por null na API.

## Rastreabilidade de ações prioritárias

Há 37 métodos locais chamados save. O botão 06000A81 referencia basePage.save (06000026). É necessário verificar o despacho por página. As rotas abaixo são pontos de entrada estáticos, não confirmação de visibilidade, persistência ou de todos os efeitos.

| Grupo | Entrada e destinos CIL | Situação e cenário |
|---|---|---|
| 09-21 | player_information.save 06000DEC → 0600046B e 06000469 | Suspensão e lesão sem API específica. Comparar as quatro combinações e ausência da estrutura. |
| 09-17 | 060006BF → 060004B4, leitura 060004B3 | Acesso bruto de 64 bits. Falta verificar seleção, tradução e preservação de bits desconhecidos. |
| 09-13 | player_contract.save 06000C7C → 060004D0, 06000337, 06000335 | Leitura disponível. Conferir número e datas juntos e isolados. Os 16 setters de Contract chamam gravação direta. |
| 09-12 / 09-11 | 060002DB → 06000469, 06000480, 06000483, 0600047E | Recuperação coletiva sem equivalente. Verificar despacho em híbridos e invariância de não selecionados. |
| 09-12 / 09-13 | 060002DC → 06000491, 06000483, 0600034B, 06000349 | Inspiração alcança moral, fadiga e felicidade contratual. Testar vínculo ausente. |
| 09-10 / 09-21 | 060005D7, 060005D8, 060005DB → 06000F04 → 06000F02 | A lista do clube delega ao ActionManager. Comparar resultados com os comandos diretos da página de comissão. |
| 09-06 / 09-07 | makeWonderKid 060000AD e btnClone_Click 060006E0 | Inventariar parâmetros, dependências e seleção. Preservar a origem e comparar destinos em cópia. |
| 09-09 / 09-27 | Team.SwapPlayer 06000DC4, SwapStaff 06000DC5, SwapPhysio 06000DC6 | Conferir ambos os lados da troca e índices dependentes. |
| 09-04 / 09-05 | 0600011D, 060005A2 e tipos 0200001E a 02000023 | Conferir filtros salvos, listas e notas por posição. Classes Scouting homônimas não são os atributos do jogador. |

## Plano de reconstrução e critérios de saída

1. **00.2, mapa de interface.** Desdobrar os grupos em comandos com controle, recurso, idioma, manipulador, método de domínio e teste. Revisar os grupos 34 e 35, os 37 save e ações disparadas sem save. Separar recursos inacessíveis, código gerado e extensões.
2. **01–02, sessão e pesquisa.** Preservar Mapping e introduzir uma origem de leitura independente. Reproduzir seleção, recarga, falha, nomes, UID, tela e filtros. Comparar contagens com uma referência externa para cada perfil.
3. **03, jogador.** Consolidar PlayerInfo, atributos, posições, relações, contratos e híbridos. Resolver as seis assimetrias, cobrir movimentos, lesões, suspensões, aposentadoria e histórico. Exigir testes com valores independentes das tabelas geradas.
4. **04–09, entidades.** Resolver comissão, equipes, finanças, dívidas, patrocínios, uniformes, filiações, estádios, geografia, idiomas, ligas, transferências e propostas. Verificar referências de ida e volta, vazios e limites.
5. **10–11, ações.** Modelar alterações em cópias, captura do estado anterior, cancelamento, releitura e restauração. Depois comparar ações em massa, clonagem, trocas, geração de promessas e avaliação. Verificar cada destino e ausência de alterações colaterais.
6. **12–13, aplicação.** Reproduzir configurações, moedas, traduções, exportação, navegação e janela mini. Conferir persistência após reinício e cancelamento em cada tela.
7. **14–16, homologação.** Reexecutar cada cenário com original e reconstrução sobre cópias equivalentes. Registrar versão, hash, partida, idioma, UID, resultado antes e depois, recarga e divergências. Só marcar homologado por perfil com evidência independente.

A [tabela de perfis](../versoes.csv) contém FM 9.1/26064, 9.2/30301, 9.3/36289, 9.3.1/22748 e WSM 9.1/26584, 9.1/26491, 9.2/30301, 9.3/36301, 9.3.1/22748. Produto, versão e parte privada formam a chave. O enum 5 é compartilhado em 9.3 e o enum 2 distingue mal as duas entradas WSM 9.1. As raízes são selecionadas por versão em Mapping. Validar separadamente o compartilhamento com WSM. Nenhum dos nove perfis teve homologação dinâmica nesta fase.
