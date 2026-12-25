# Fase 01.3 — Ponteiros e conversão

Fonte primária: FMRTE.exe no commit 6843964b9afcdb55966192394d81f5d5059b4905 de FMRTE2009. Binário obtido via GitHub em base64; corpos IL extraídos diretamente por RVA e seções PE. SHA-256 não recalculado nesta sessão.

## Bases confirmadas
Player: skills = R32(B+8), personality = R32(B+324). PlayerStaff: skills = R32(B-284), personality = R32(B+88). Getters 060004A9/AA e 06000FC7/C8. Consumidores 060004AB–B2 e 06000FC9–D0 passam o resultado diretamente aos construtores. Todos os oito construtores chamam BaseObject..ctor (06000325), que grava o argumento em MemoryAddress. Positions e NewPositions usam skills. Mapping.cs atualmente já desreferencia corretamente em Skills e Personality; não alterar.

## Conversões
Comparação dos corpos dos 87 getters: 54 atributos chamam ReadSByte (06000880) seguido de Common.getGameUsedAttributeValue (06000C05); 25 posições e 8 personalidade retornam ReadSByte diretamente. Config.get_AttributesMultiplier (060009CA) retorna 5 quando o campo de configuração não é 20, e 1 quando é 20. IL: 00 02 7b 45 0a 00 04 1f 14 fe 01 16 fe 01 0b 07 2d 04 1b 0a 2b 04 17 0a 2b 00 06 2a.
Conversor 06000C05: 00 02 6c 7e 54 0a 00 04 6f ca 09 00 06 6c 5b 28 e2 02 00 0a 67 0a 2b 00 06 2a. Divide em double, chama MemberRef 0A0002E2 (nome ainda não resolvido nesta sessão), converte para sbyte. Não há clamp explícito. Setter 06000C06 multiplica pelo mesmo fator e converte para sbyte; não implementar escrita nesta fase. PositionsDesc usa comparação >15 para selecionar posições tradicionais.

Mapping.SignedAttribute já usa Math.Round e divisor configurável; confirmar identidade do MemberRef antes de declarar equivalência completa. tests/Check.cs já contém testes de skills, finalização 83/5 -> 17 e posição 20 direta, em nove perfis; não executados nesta sessão. Acrescentar testes de personalidade, PlayerStaff, divisor 1 e negativos. Nenhuma validação em jogo realizada.
