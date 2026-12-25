# Fase 01 — Player

Auditoria estática dos artefatos IL existentes (campos.csv, leituras.csv, offsets.csv). Referência arquitetural: FM2008.mapping. Não validado em memória real.

## Base
Player na coleção Staff: B = P - 236. PlayerStaff requer tratamento separado. PlayerLength declarado: 500 bytes; não comprova tamanho de alocação.

## Campos padrão

| Getter | Offset decimal | Tipo bruto | Token |
|---|---:|---|---|
| UID | 256 | UInt32 | 0x06000457 |
| TeamAddress | 360 | Int32 | 0x06000458 |
| FirstNameAddress | 280 | Int32 | 0x0600045E |
| LastNameAddress | 284 | Int32 | 0x06000460 |
| NickNameAddress | 288 | Int32 | 0x06000462 |
| NationAddress | 304 | Int32 | 0x0600046C |
| CA | 180 | Int16 | 0x06000470 |
| PA | 182 | Int16 | 0x06000472 |
| Value | 48 | Int32 | 0x06000474 |
| AskValue | 52 | Int32 | 0x06000476 |
| Born | 344 | DateTime | 0x06000478 |
| JoinedClubDate | 460 | DateTime | 0x0600047A |
| Fitness | 170 | Int16 | 0x0600047D |
| Condition | 168 | Int16 | 0x0600047F |
| Jadeness | 172 | Int16 | 0x06000482 |
| Height | 186 | Byte | 0x0600048C |
| Weight | 184 | Byte | 0x0600048E |
| Morale | 208 | Byte | 0x06000490 |
| WorldReputation | 178 | Int16 | 0x06000494 |
| CurrentReputation | 176 | Int16 | 0x06000496 |
| HomeReputation | 174 | Int16 | 0x06000498 |
| ContractAddress | 404 | Int32 | 0x0600049A |
| CityOfBirth | 300 | Int32 | 0x0600049F |
| PreferedMoves | 224 | Int64 | 0x060004B3 |
| PlayerSID | 260 | Int32 | 0x060004C0 |

## Cadeias
R32 = leitura de 32 bits. Equipe = R32(B+360); proprietário = R32(equipe+28). Contratos: lista = R32(B+404), quantidade = R8(B+408), principal = R32(lista), empréstimo = R32(lista+4) somente com quantidade >=2. Relações: descritor = R32(B+328), lista = R32(descritor), quantidade = R8(descritor+4). Validar ponteiros antes de desreferenciar.

## Pendências
- SkillsAddress: getter lê R32(B+8), Mapping.Skills retorna B+8. Auditar consumidores e IL completo antes de decidir.
- PersonalityAddress: getter lê R32(B+324), Mapping.Personality retorna B+324. Mesma auditoria.
- Sobreposições Morale/Harbit1 (208), DeclaredForNation/Harbit2 (209), Team/Ethnicity (348), RelationsAddress/InternationalRetirement (328), ContractAddress/Clausules (404) não são prova de erro; investigar semântica.
- Auditar alterações de offsets por versão, getters de nomes, datas, atributos, posições e personalidade; separar PlayerStaff.
- Implementar classes especializadas somente após resolver cadeias; adicionar testes simulados e validação no jogo.

Nenhum offset foi alterado. Esta etapa usa os inventários IL já extraídos, não uma nova descompilação do executável.
