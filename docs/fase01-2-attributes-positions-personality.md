# Fase 01.2 — Attributes, Positions e Personality

Fonte: inventários IL campos.csv, offsets.csv, leituras.csv e metodos.csv. Referência arquitetural: FM2008.mapping. Catálogo: player-attributes-positions-personality.csv, 87 getters, todos com offset localizado e ReadSByte.

| Grupo | Quantidade |
|---|---:|
| TechnicalAttributes | 14 |
| MentalAttributes | 14 |
| PhysicalAttributes | 10 |
| GoalKeeperAttributes | 11 |
| HiddenAttributes | 5 |
| Positions | 12 |
| NewPositions | 13 |
| PersonalityAttributes | 8 |

Atributos: offsets 53–107, lacuna 70. Positions: 28–39; NewPositions: 40–52; Personality: 28–35 em sua própria base. Não presumir base comum. Nenhuma alteração de SkillOffsets, PositionOffsets ou PlayerOffsets foi encontrada nas linhas changeTo do inventário, o que não comprova compatibilidade em execução.

## Evidência das bases
- Player.get_AttributesAddress (0x060004A9): R32(B+8).
- Player.get_PersonalityAddress (0x060004AA): R32(B+324).
- PlayerStaff.get_AttributesAddress (0x06000FC7): R32(B-284).
- PlayerStaff.get_PersonalityAddress (0x06000FC8): R32(B+88).
- Player.get_Positions (0x060004B0), get_NewPositions (0x060004B1); PlayerStaff.get_Positions (0x06000FCE), get_NewPositions (0x06000FCF): identificados em metodos.csv, corpos completos não auditados.

Mapping.Skills e Mapping.Personality retornam endereços dos slots sem desreferenciar. Auditar consumidores e construtores antes de escolher base efetiva. Diferenças Player/PlayerStaff: 292 bytes para skills e 236 para personalidade; não assumir deslocamento uniforme.

## Conversão
ReadSByte representa -128..127. Divisor, arredondamento, limites e tratamento de sentinelas por getter ainda não confirmados. Preservar valores brutos; não assumir divisor 5 universal.

## Próximos testes
1. Obter IL integral dos getters e construtores consumidores; identificar base efetiva e conversões.
2. Testar memória simulada com valores diferentes no slot e no destino do ponteiro, incluindo PlayerStaff.
3. Testar valores negativos, zero, limites e arredondamento.
4. Comparar resultados com FMRTE e FM em execução por versão.

Sem nova descompilação, sem testes executados e sem alterações no código-fonte nesta etapa.
