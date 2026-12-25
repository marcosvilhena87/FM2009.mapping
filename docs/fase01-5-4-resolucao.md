# Fase 01.5.4 — Destinos das relações

[PlayerRelation.Resolve](../src/PlayerRelations.cs) devolve um [IRelationTarget](../src/RelationTargets.cs) com BaseAddress e DisplayedName. O endereço bruto permanece em ObjectAddress. Use Person, Club, Team ou Nation para acessar os campos específicos. A leitura continua somente para consulta.

```csharp
var relations = player.Relations;
if (relations != null)
{
    var people = new RelationPersonIndex(map);
    foreach (var relation in relations)
    {
        var target = relation.Resolve(people);
        if (target == null) continue;
        Console.WriteLine("{0} {1}", target.DisplayedName, relation.Value);
        var person = target as Person;
        if (person != null)
            Console.WriteLine("{0} {1}", person.Kind, person.UID);
    }
}
```

Crie o índice uma vez por cadastro e reutilize-o entre jogadores. Reconstrua-o ao trocar de partida ou atualizar o cadastro. Resolve() sem índice lê a etiqueta diretamente no endereço pessoal. Resolve(people) restringe as pessoas às entradas indexadas e reconhece também o endereço alternativo de PlayerStaff. Para uma coleção já carregada, o segundo construtor aceita os ponteiros originais da lista Staff antes dos ajustes de base.

## Evidência do editor

No [FMRTE 2009](https://github.com/marcosvilhena87/FMRTE2009/blob/6843964b9afcdb55966192394d81f5d5059b4905/FMRTE.exe), userRelation.showObjectTypeName (06000AF4) consulta listas de objetos carregados. Os predicados 060011A2–060011A7 comparam AddressUsedInGame para jogadores e funcionários e MemoryAddress para equipe, clube, país e cidade. O leitor usa o tipo do registro e a etiqueta do perfil para dispensar a busca global por padrão. O enum RelationObjectType não define City, portanto a API não deduz cidade a partir de um código desconhecido.

| Destino | Base a partir de p | Identificação e nome |
|---|---|---|
| Player | p − 236 | UID e Info.DisplayedName |
| Staff | p − 56 | ID UInt32 em base + 76. Nome, sobrenome e apelido em +96, +100 e +104 |
| PlayerStaff | p da lista Staff | UID em +20 e getters sobrescritos de nome |
| Club | p | ID Int32 em +20. ShortName em +44 e Name em +40 |
| Team e FormedClub | p | Type SByte em +40. Ponteiro do clube em +28 |
| Country | p | Nation.ID e Nation.Name |

Os ajustes de pessoa vêm de ReadPlayerStaffFromMemory (06000799) e dos getters 0600045A e 06000601. Staff.get_ID e os getters 0600060B–0600060E confirmam a preferência por apelido e a etapa +32 na leitura dos nomes. O leitor devolve null para etiquetas desconhecidas e para Gamer, que tem classe própria no editor.

### PlayerStaff

O construtor 06000F91 conserva a base da lista. O getter não virtual de Player usado pelo predicado 060011A2 soma 236. O índice registra ambas as chaves e devolve null quando uma chave corresponde a pessoas diferentes. Isso evita subtrair 236 de um destino desconhecido para tentar descobrir o tipo.

Resolver PlayerStaff como destino não confirma onde fica sua própria lista de relações. O carregador 06000AFF compara bases de Player, Staff e Club e instancia as respectivas classes. Não foi identificado um caminho específico que valide um descritor de PlayerStaff. A propriedade PlayerStaff.Relations continua retornando null.

### Clubes e equipes

Club.get_ID, get_Name e get_ShortName (060008B1, 06000895 e 06000897) fornecem a identidade do clube. A exibição usa o nome curto quando preenchido. Team.get_ClubAddress, get_Type e get_Club (06000DA9, 06000DAB e 06000DAC) fundamentam a navegação. O botão de formação (06000DE4) grava TeamAddress no par (4, 72). Por isso Resolve devolve Team e a propriedade Club segue o ponteiro de proprietário. O nome exibido é o do clube. Sem proprietário, Club retorna null e o nome fica vazio.

TeamOffsets.Id declara +20. A API oferece IdRaw como Int32 por conveniência. Não foi encontrado um getter de ID de equipe que confirme o tipo ou a semântica. O código não usa esse campo como ID do clube.

### Limites e validação

A resolução não valida a existência de todo endereço positivo nas coleções globais. Para clubes, equipes e países, a interpretação depende do tipo fornecido pelo registro. Erros de leitura da fonte são propagados. Os [testes](../tests/PlayerRelationsCheck.cs) usam memória simulada nos nove perfis e cobrem nomes acentuados, IDs sem sinal, endereços alternativos, colisões, ponteiros nulos, tipos desconhecidos e equipes sem proprietário. Falta comparar com uma partida em execução.
