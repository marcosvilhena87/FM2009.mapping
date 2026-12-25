"""Inventário estático do FMRTE 2009. Uso: python tools/inventario.py FMRTE.exe"""
import csv
import hashlib
import json
import sys
from collections import defaultdict
from pathlib import Path

import dnfile
from dncil.cil.body.reader import read_method_body_from_bytes
from dncil.clr.token import Token

root = Path(__file__).resolve().parents[1]
out = root / 'docs'
out.mkdir(exist_ok=True)
data = Path(sys.argv[1]).read_bytes()
digest = hashlib.sha256(data).hexdigest()
if digest != '0c5ea7866344c3c25c178fe527245d7f37eb791f85fb64f2d6298ed69c0d0666':
    sys.exit('SHA-256 diferente do assembly auditado')
pe = dnfile.dnPE(data=data)
m = pe.net.mdtables
parents = {x.NestedClass.row_index: x.EnclosingClass.row_index for x in m.NestedClass}


def fullname(i):
    t = m.TypeDef[i-1]
    if i in parents:
        return fullname(parents[i]) + '+' + str(t.TypeName)
    return (str(t.TypeNamespace) + '.' + str(t.TypeName)).strip('.')


def table(file, header, rows):
    with (out / (file + '.csv')).open('w', newline='', encoding='utf-8') as f:
        w = csv.writer(f, lineterminator='\n')
        w.writerow(header.split())
        w.writerows(rows)


def members(items):
    return [str(x.row.Name) for x in items]


props = {x.Parent.row_index: members(x.PropertyList) for x in m.PropertyMap}
events = {x.Parent.row_index: members(x.EventList) for x in m.EventMap}
types, methods, inventory, names = [], [], {}, {}
for i, t in enumerate(m.TypeDef, 1):
    name = fullname(i)
    fields = members(t.FieldList)
    funcs = members(t.MethodList)
    inventory[name] = dict(campos=fields, metodos=funcs, propriedades=props.get(i, []),
                           eventos=events.get(i, []))
    types.append([f'0x02{i:06X}', name, len(fields), len(funcs), len(props.get(i, [])), len(events.get(i, []))])
    for x in t.MethodList + t.FieldList:
        names[x.row] = f'{t.TypeName}.{x.row.Name}'
    for x in t.MethodList:
        methods.append([f'0x06{x.row_index:06X}', name, x.row.Name, hex(x.row.Rva), x.row.Signature.value.hex()])
assert len(inventory) == len(types) and len(methods) == len(m.MethodDef)
table('tipos', 'token tipo campos metodos propriedades eventos', types)
table('metodos', 'token tipo metodo RVA assinatura_blob_hex', methods)
(out / 'membros.json').write_text(json.dumps(inventory, ensure_ascii=False, indent=1)+'\n', encoding='utf8')


def decode(ins):
    op, arg = str(ins.opcode), ins.operand
    if op.startswith('ldc.i4'):
        return arg if arg is not None else int(op.split('.')[-1].replace('m1', '-1'))
    if isinstance(arg, Token):
        if arg.table == 112:
            return str(pe.net.user_strings.get(arg.rid))
        row = m.tables[arg.table].rows[arg.rid-1]
        if arg.table == 43:
            row = row.Method.row
        return names.get(row, str(getattr(row, 'Name', '?')))
    return op


offsets, profiles, reads, paths = [], [], [], []
direct = []
for i, method in enumerate(m.MethodDef, 1):
    if not method.Rva:
        continue
    name = names[method]
    body = read_method_body_from_bytes(pe.get_data(method.Rva, 200000))
    code = [decode(ins) for ins in body.instructions]
    for j, ins in enumerate(body.instructions):
        v = code[j]
        if str(ins.opcode) == 'stsfld' and 'Offsets.' in v and isinstance(code[j-1], int):
            offsets.append([name, v, code[j-1], hex(code[j-1]), hex(ins.offset-body.header_size)])
        if name.startswith('ObjectManager.') and str(v).startswith('ObjectManager.Read'):
            paths.append([name, code[j-1], v, code[j+1]])
        if '.get_' in name and str(v).startswith('ProcessManager.Read'):
            if j>=3 and code[j-3]=='BaseObject.MemoryAddress' and code[j-1] in ('add','sub'):
                d=code[j-2]
                if isinstance(d,int):
                    d=d if code[j-1]=='add' else -d
                elif 'Offsets.' not in str(d) or code[j-1]!='add':
                    continue
                direct.append([f'0x06{i:06X}',name,d,v.split('.')[1]])
            reads.append([f'0x06{i:06X}', name, v, ' '.join(map(str,code[max(0,j-6):j]))])
    if name.startswith('GameVersion.initGameVersion'):
        version = name.split('initGameVersion')[1].replace('_','.')
        desc = defaultdict(dict)
        for j, v in enumerate(code):
            if v == 'GameVersion.SaveGameOffset':
                desc['SaveGameOffset']['Address'] = code[j-1]
            if str(v).startswith('MemoryAddressAttribute.set_') or v == 'MemoryAddressAttribute.LenghtAtSecondStep':
                assert isinstance(code[j-1], int) and str(code[j-2]).startswith('GameVersion.')
                desc[code[j-2].split('.')[1]][v.split('.')[-1].replace('set_', '')] = code[j-1]
        for field, d in sorted(desc.items()):
            profiles.append([version, field, hex(d['Address']), d.get('BytesToSkip',0),
                             d.get('CountLength',0), d.get('LenghtAtSecondStep',0)])
    if name == 'GameVersion.SetGameVersion':
        builds, values, targets = [], {}, {}
        # Cada comparação com FilePrivatePart aponta para o bloco do perfil.
        for j, v in enumerate(code):
            if isinstance(v, str) and v.isdigit():
                assert code[j+1] == 'op_Equality' and code[j+2].startswith('brtrue')
                targets[body.instructions[j+2].operand] = v
            if body.instructions[j].offset in targets:
                build = targets[body.instructions[j].offset]
            if str(v).startswith('GameVersion.') and isinstance(code[j-1], int):
                values[v.split('.')[1]] = code[j-1]
            if str(v).startswith('GameVersion.initGameVersion'):
                builds.append(['FM' if len(builds)<4 else 'WSM', v.split('initGameVersion')[1].replace('_','.'),
                               build, values['gameVersion']] + [hex(values[k]) for k in
                               ('PlayerValue','StaffValue','PlayerStaffValue','GamerValue','RightFinancesValue')])
                values = {'RightFinancesValue': -1}
        assert len(builds) == 9
table('versoes','produto versao FilePrivatePart enum Player Staff PlayerStaff Gamer RightFinancesValue',builds)
table('offsets','origem campo decimal hexadecimal IL',offsets)
table('enderecos','versao campo Address BytesToSkip CountLength LenghtAtSecondStep',profiles)
table('campos','token getter deslocamento leitura_bruta',direct)
table('leituras','token getter chamada contexto_IL_anterior',reads)
table('colecoes','origem descritor leitor destino',paths)
(out/'inventario.md').write_text(f"""# Inventário de FMRTE.exe

SHA-256 `{digest}`

| Tabela | Registros |
|---|---:|
| [Tipos, incluindo &lt;Module&gt;](tipos.csv) | {len(types)} |
| [Métodos, incluindo sobrecargas](metodos.csv) | {len(methods)} |
| Campos | {len(m.Field)} |
| Propriedades | {len(m.Property)} |
| Eventos | {len(m.Event)} |
| [Atribuições literais a campos de offsets](offsets.csv) | {len(offsets)} |
| [Acessos relativos diretos](campos.csv) | {len(direct)} |
| [Chamadas diretas de leitura em getters](leituras.csv) | {len(reads)} |
| [Descritores e endereços finais](enderecos.csv) | {len(profiles)} |

[Membros por tipo](membros.json) · [Despacho de coleções](colecoes.csv) · [Detecção automática](versoes.csv)

Os tokens identificam as linhas de metadados desta compilação. RVA zero indica ausência de corpo local.
O contexto de leitura mostra até seis instruções anteriores em forma abreviada, sem reconstruir a pilha.
Um getter pode ter várias leituras. A lista exclui leituras indiretas feitas por outros métodos.
Em offsets, IL é a posição da atribuição dentro do método. Há também tamanhos e constantes nas classes de offsets.
""",encoding='utf8')
