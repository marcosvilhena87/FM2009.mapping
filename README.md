# Football Manager 2009 — mapeamento de objetos

[Fase 00.1 — Auditoria integral, matriz e plano de reconstrução](docs/auditoria00/README.md)

[Arquitetura](ARQUITETURA.md) · [Inventário](docs/inventario.md) · [Auditoria](docs/auditoria.md) · [Leitor C#](src/Mapping.cs) · [Testes](tests/Check.cs) · [Contratos de jogadores](docs/fase01-6-playercontract.md)

## Como escolher o perfil

ProcessManager.LoadProcess passa FileVersion, FilePrivatePart convertido em texto e isWSM a GameVersion.SetGameVersion. Use os três valores. Em 9.3, FM e WSM compartilham o código interno 5, mas os identificadores das pessoas diferem. Em 9.3.1, o texto 88284 do log e o valor 22748 comparado pelo editor correspondem a campos distintos na documentação. Não use o rótulo do log para selecionar o perfil.

| Versão | FilePrivatePart FM | FilePrivatePart WSM | Pessoas (Staff) | Jogadores (Player) | Clubes | Equipes |
|---|---|---|---|---|---|---|
| 9.1 | 26064 | 26584 ou 26491 | 0x020536D8 | 0x0205371C | 0x020536B0 | 0x02053708 |
| 9.2 | 30301 | 30301 | 0x020A9E10 | 0x020A9E54 | 0x020A9DE8 | 0x020A9E40 |
| 9.3 | 36289 | 36301 | 0x020E0E30 | 0x020E0E74 | 0x020E0E08 | 0x020E0E60 |
| 9.3.1 | 22748 | 22748 | 0x020E0E30 | 0x020E0E74 | 0x020E0E08 | 0x020E0E60 |

Consulte os [identificadores por perfil](docs/versoes.csv), os [endereços finais](docs/enderecos.csv) e o [despacho das coleções](docs/colecoes.csv). Os valores vêm dos inicializadores do editor de 2009. A [investigação do FM2008](https://github.com/marcosvilhena87/FM2008.mapping) serviu de referência para o escopo.

## Como consultar um campo

1. Localize o getter em [campos.csv](docs/campos.csv). Por exemplo, Player.get_CA usa PlayerOffsets.Ca e ReadInt16.
2. Procure a chave em [offsets.csv](docs/offsets.csv). O valor 180 (0xB4) é relativo à base ajustada do jogador.
3. Para getters com mais etapas, consulte [leituras.csv](docs/leituras.csv) e use o token em [metodos.csv](docs/metodos.csv) para localizar a implementação no assembly.

O exemplo usa uma fonte local de bytes. O delegado recebe um endereço virtual e deve retornar o byte correspondente ou lançar uma exceção se a região estiver ausente.

```csharp
var fm = new FM09.Mapping(lerByte, "FM", "9.3.1", "22748");
foreach (int p in fm.Collection("Staff"))
{
    if (fm.Kind(p) != "Player") continue;
    int b = fm.PersonBase(p);
    int contrato = fm.Contract(b);
    int equipe = fm.Team(b);
    int clubeEquipe = equipe > 0 ? fm.Owner(equipe) : 0;
    System.Console.WriteLine($"{fm.Uid(b)} CA={fm.Raw(b, "Player.get_CA")} equipe={clubeEquipe} contrato={fm.ContractClub(contrato)}");
}
```

## Reprodução

Na raiz do repositório, use Python 3 com as dependências indicadas para regenerar o inventário. O leitor C# usa os CSV já publicados e pode ser testado sem o executável.

```sh
python -m pip install -r tools/requirements.txt
python tools/inventario.py /caminho/FMRTE.exe
git diff --exit-code -- docs
mcs -out:/tmp/FM09.exe src/*.cs tests/Check.cs
mono /tmp/FM09.exe
```

## Evidência e escopo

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
