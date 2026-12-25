# Fase 01.5.3 — PlayerRelations

[Player.Relations](../src/Player.cs) resolve uma coleção somente leitura de [PlayerRelation](../src/PlayerRelations.cs). Cada acesso à propriedade relê o descritor e monta uma lista de endereços. Os campos de cada registro são lidos sob demanda. Obtenha a coleção novamente depois de uma mudança de partida ou de uma realocação da lista.

```csharp
var relations = player.Relations;
if (relations != null)
{
    foreach (var entry in relations.FavoritePeople)
        Console.WriteLine("{0:X8} {1}", entry.ObjectAddress, entry.Value);

    foreach (var entry in relations.OtherNationalities)
        Console.WriteLine("{0} {1}", entry.Nation?.Name, entry.IsEligibleForNation);
}
```

## Evidência primária

A análise usou o [FMRTE.exe](https://github.com/marcosvilhena87/FMRTE2009/blob/6843964b9afcdb55966192394d81f5d5059b4905/FMRTE.exe) e o [índice de métodos](metodos.csv). Os números de token abaixo estão em hexadecimal e os deslocamentos em decimal.

Os métodos 060004A4–060004A6 leem D = R32(base de Player + 328), total = byte(D + 4) e início = R32(D). A entrada de índice i fica em início + 8 × i. R32 lê um Int32 little-endian. As entradas são contíguas. Somente o primeiro campo de cada uma é um ponteiro para o destino.

| Byte | Campo da API | Getter IL | Leitura |
|---|---|---|---|
| 0–3 | ObjectAddress | 06000A5D | Int32 |
| 4 | ObjectType | 06000A5F | byte |
| 5 | Type2 | 06000A63 | byte |
| 6 | Type | 06000A61 | byte |
| 7 | Value | 06000A65 | byte sem sinal, sem conversão |

O editor monta as opções em userRelation.fillCombo (06000AF6) e lê o par de tipos e a intensidade em load (06000AF3). A API corrige a grafia de DeslikesPerson e DeslikesClub para DislikesPerson e DislikesClub, mantendo os códigos originais.

| Filtro | ObjectType | Type |
|---|---|---|
| FavoritePeople | Person (3) | LikesPerson (1) |
| DislikedPeople | Person (3) | DislikesPerson (2) |
| FavoriteClubs | Club (1) | LikesClub (3) |
| DislikedClubs | Club (1) | DislikesClub (4) |
| RivalClubs | Club (1) | RivalClub (5) |
| OtherNationalities | Country (2) | OtherNationality (9) |
| FavoriteCountries | Country (2) | LikesCountry (70) |
| FormationClubs | FormedClub (4) | FormedAtClub (72) |

A opção de rival aparece no outro ramo do seletor de relações. O filtro permite detectar o par quando presente. A frequência desse par em jogadores reais permanece desconhecida. Team (5) e FormedClub (4) são códigos distintos. Em btnMakeHomeGrown_Click (06000DE4), o editor grava Player.TeamAddress no destino do par (4, 72). Por isso o leitor preserva o endereço e evita presumir uma base de Club. O botão btnMakeCountryGrown_Click (06000DE3) reutiliza (2, 70), de modo que esse par sozinho não distingue preferência por um país de formação local.

## Elegibilidade e intensidade

O método save (06000AF5) grava Legend (79) quando Value supera 50 e Other (0) nos demais casos do bloco de atualização. Para Type igual a 9 há uma gravação posterior de EligibleForNation (80). IsLegend e IsEligibleForNation consultam o byte armazenado. Uma intensidade alta por si só não garante Legend. EligibleNations exige Country e Type2 igual a 80. OtherNationalities exige o par (2, 9). O consumidor pode cruzar os dois critérios, como no exemplo. O marcador reproduz o editor e não avalia regras esportivas de convocação.

## Limites e auditoria de PlayerStaff

- O índice e a enumeração direta preservam valores desconhecidos, entradas repetidas e destinos nulos. Find e os filtros nomeados exigem destino positivo. Nation resolve apenas destinos Country. A [Fase 01.5.4](fase01-5-4-resolucao.md) acrescenta a resolução de pessoas, clubes e equipes e preserva o endereço bruto.
- Descritor nulo ou contagem zero gera coleção vazia. A partir de 100 entradas a leitura devolve null, como em 060004A6. Descritor negativo ou intervalo de entradas inválido gera InvalidDataException. Aritmética verificada pode gerar OverflowException. Erros de leitura são propagados.
- O construtor de PlayerStaff (06000F91) chama o de Player (06000456). Não foi encontrado override de get_Relations. A base de PlayerStaff é diferente da base ajustada de Player. Staff tem outros getters (06000644–06000646) e usa +144. Nenhuma dessas evidências confirma um deslocamento próprio para PlayerStaff. A API retorna null sem ler a memória desse tipo.
- Player.Info.OtherNationalities continua retornando uma lista de Nation e usa a mesma cadeia de Player.Relations.

## Testes

[PlayerRelationsCheck.cs](../tests/PlayerRelationsCheck.cs) usa os nove perfis de versões e uma fonte de bytes simulada. Exercita os oito pares, marcadores independentes, endereços inválidos, duplicatas, valores desconhecidos, troca de descritor e contagens 0, 99, 100 e 255. A verificação em partida real permanece pendente.

A [execução 51795836992](https://github.com/marcosvilhena87/FM2009.mapping/actions/runs/51795836992) aprovou 261 verificações de relações e 204.713 das suítes anteriores no commit 5f505a6.
