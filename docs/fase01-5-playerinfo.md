# Fase 01.5 — PlayerInfo

API somente leitura, integrada em Player.Info e PlayerStaff.Info. Usa Mapping.Raw e Mapping.Name. Fonte IL: FMRTE2009/FMRTE.exe commit 6843964b9afcdb55966192394d81f5d5059b4905.

- Player.get_FirstName/LastName/Nickname 06000464–466 e PlayerStaff 06000F95–F97 chamam ReadString 06000882 com Nullable<int>(32). Cadeia R32(slot), R32(ptr+32), R32(ptr+12), UTF-16 até 96 bytes. Mapping.Name reutilizado; comportamento de falhas de leitura não replica todos os filtros do FMRTE.
- PlayerStaff.get_CityOfBirth 06000F93 usa constante 64, não PlayerStaffOffsets.CityOfBirth=60. Player usa +300.
- Value/AskValue (06000474/476, 06000FA0/FA2) chamam ConvertToUsedCurrency 06000C0A. API mantém valores brutos; fatores monetários pendentes.
- Born e datas de entrada expõem dois Int16 brutos. ReadDateTime 0600087B chama dataCalculation 06000C16; conversão e idade pendentes. Player e PlayerStaff têm algoritmos de idade distintos.
- GameCondition 06000481: Round((Condition*0.01+Fitness*0.14)/100), conv.i2. Não extrapolado a PlayerStaff.
- Campos exclusivos de Player retornam null em PlayerStaff. Endereços de país/cidade não são nomes resolvidos.
- Testes PlayerInfoCheck adicionados ao runner e CI, execução ainda a confirmar. Memória real não validada.
