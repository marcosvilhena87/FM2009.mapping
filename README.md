# Football Manager 2009 — mapeamento de objetos

Análise estática do IL do [FMRTE.exe](https://github.com/marcosvilhena87/FMRTE2009/blob/6843964b9afcdb55966192394d81f5d5059b4905/FMRTE.exe). O [log distribuído](https://github.com/marcosvilhena87/FMRTE2009/blob/6843964b9afcdb55966192394d81f5d5059b4905/error.log) registra FMRTE 3.0.050 e FM 9.3.1.88284. Os valores abaixo descrevem o editor e ainda não foram validados com o jogo em execução.

## Localização das coleções

1. `ProcessManager.LoadProcess` procura o processo `fm` e, se necessário, `wsm` via `GetProcessesByName`.
2. `GameVersion` contém inicializadores para 9.1, 9.2, 9.3 e 9.3.1. Cada perfil define endereços e parâmetros de leitura em `MemoryAddressAttribute`.
3. `ObjectManager.Load` carrega coleções como clubes, equipes, estádios e países. Para pessoas, passa **GameVersion.Staff** a `ReadPlayerStaffFromMemory`, inclusive para encontrar jogadores.
4. `ProcessManager` usa `ReadProcessMemory`. Neste documento, `R32(a)` representa a leitura de quatro bytes em ordem little-endian no endereço a. Os deslocamentos estão em bytes.

## Exemplo de leitura de pessoas no perfil 9.3.1

Em `GameVersion.initGameVersion9_3_1`, Staff recebe Address = 34475568 (decimal), BytesToSkip = 4 e CountLength = 8. Aplicando esses parâmetros ao método de pessoas, obtém-se o seguinte pseudocódigo.

```text
raiz = R32(34475568)
descritor = R32(raiz + 4)
quantidade = R32(descritor + 8)
lista = R32(descritor + 4)
para i de 0 até quantidade - 1:
    p = R32(lista + 4 * i)
    tipo = R32(p)
```

O editor compara o valor de tipo com campos de `GameVersion`. A última coluna mostra o argumento que ele passa ao construtor.

| Campo | Classe | Argumento |
|---|---|---|
| PlayerValue | Player | p − 236 |
| PlayerStaffValue | PlayerStaff | p |
| StaffValue | Staff | p − 56 |
| GamerValue | Gamer | p − 56 |

PlayerStaff também entra em Players. Gamer entra em Gamers e NonPlayingStaff. A hipótese de que o primeiro valor seja um ponteiro para uma tabela virtual de C++ permanece em aberto.

## Outros formatos de coleção

`ReadObjectsFromMemory` considera BytesToSkip, CountLength e o sinalizador `LenghtAtSecondStep` (grafia do binário). Em `ReadObjectsFromMemoryV3`, o editor lê o descritor em R32(Address), o início da lista em R32(descritor) e a quantidade em R32(descritor + CountLength). Cada entrada ocupa quatro bytes. A cadeia de Staff é específica do exemplo acima.

## Atributos do jogador

Os métodos de leitura de Player somam um deslocamento à base armazenada em `BaseObject.MemoryAddress`.

| Método | Campo | Leitura |
|---|---|---|
| Player.get_CA | Capacidade atual | ReadInt16(MemoryAddress + PlayerOffsets.Ca) |
| Player.get_PA | Capacidade potencial | ReadInt16(MemoryAddress + PlayerOffsets.Pa) |
| Player.get_Fitness | Condição física | ReadInt16(MemoryAddress + PlayerOffsets.Fitness) |

Outras classes de deslocamentos incluem `ClubOffsets`, `TeamOffsets`, `ContractOffsets`, `StaffOffsets`, `SkillOffsets` e `FinancialOffsets`. Os valores numéricos desses campos ainda precisam ser documentados por versão.
