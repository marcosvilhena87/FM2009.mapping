"""python tools/auditar.py /caminho/FMRTE.exe. Nunca executa o assembly."""
import csv
import re
import sys
from collections import defaultdict
from pathlib import Path
from tempfile import TemporaryDirectory
from shutil import copy
from subprocess import run

import dnfile
from dncil.cil.body.reader import read_method_body_from_bytes
from dncil.clr.token import Token

root = Path(__file__).resolve().parents[1]
docs = root / 'docs'
out = docs / 'auditoria00'
binary = Path(sys.argv[1]).resolve()


def require(ok, context):
    if not ok:
        raise ValueError(context)


def read(path):
    with path.open(encoding='utf8', newline='') as f:
        return list(csv.DictReader(f))


def save(name, header, data):
    with (out / (name+'.csv')).open('w', encoding='utf8', newline='') as f:
        w = csv.writer(f, lineterminator='\n')
        w.writerow(header.split())
        w.writerows(data)


# Regerar em isolamento. O extrator exige o hash do original.
with TemporaryDirectory() as tmp:
    script = Path(tmp)/'tools'/'inventario.py'
    script.parent.mkdir()
    copy(root/'tools'/script.name, script)
    run([sys.executable, str(script), str(binary)], check=True)
    for path in sorted((Path(tmp)/'docs').iterdir()):
        require(path.read_bytes() == (docs/path.name).read_bytes(), path.name)

pe = dnfile.dnPE(data=binary.read_bytes())
m = pe.net.mdtables
types = read(docs/'tipos.csv')
methods = read(docs/'metodos.csv')
profiles = read(docs/'versoes.csv')
require(len(set(tuple(list(p.values())[:3]) for p in profiles)) == len(profiles) == 9, 'perfis')
matrix = read(out/'matriz.csv')
groups = {}
for row in matrix:
    key = row['id']
    require(key not in groups, key)
    groups[key] = re.compile(row['tipos'], re.I)
    for col, folder in [('fonte','src'), ('teste','tests')]:
        for file in row[col].split():
            require((root/folder/file).is_file(), file)

# A primeira regra aplicável ao tipo externo vence. Não confundir homônimos.
domain = {}
for t in types:
    outer = t['tipo'].split('+')[0]
    domain[t['tipo']] = next(k for k, pat in groups.items() if pat.search(outer))
require(set(domain.values()) == set(groups), set(groups)-set(domain.values()))

refs = defaultdict(set)
for folder in ['src','tests']:
    for p in sorted((root/folder).glob('*.cs')):
        for word in re.findall(r'\b[A-Za-z_]\w*', re.sub(r'//.*','',p.read_text(encoding='utf8'))):
            refs[folder, word].add(p.stem)


def hits(word, folder):
    return ' '.join(sorted(refs[folder, word]))


def token(tag, i):
    return f'{tag:02X}{i:06X}'


rows = []
access = defaultdict(list)
for x in m.MethodSemantics:
    if x.Association.table is m.Property:
        access[x.Association.row_index].append(token(6,x.Method.row_index))
props = {x.Parent.row_index:x.PropertyList for x in m.PropertyMap}
events = {x.Parent.row_index:x.EventList for x in m.EventMap}
by_type = defaultdict(list)
for i, t in enumerate(m.TypeDef,1):
    name = types[i-1]['tipo']
    group = domain[name]
    for tag, items in [(2,[None]),(4,t.FieldList),(6,t.MethodList),(23,props.get(i,[])),(20,events.get(i,[]))]:
        for item in items:
            rid = item.row_index if item else i
            ident = token(tag,rid)
            word = str(item.row.Name) if item else str(t.TypeName)
            info = ''
            calls, fields, targets = [], [], []
            if tag == 23:
                targets = access[rid]
                info = 'propriedade'
            elif tag == 4:
                info = 'constante' if item.row.Flags.fdLiteral else 'estático' if item.row.Flags.fdStatic else 'instância'
            elif tag == 6:
                method = item.row
                info = 'sem RVA'
                if method.Rva:
                    body = read_method_body_from_bytes(pe.get_data(method.Rva,200000))
                    ops = [str(ins.opcode) for ins in body.instructions if str(ins.opcode) != 'nop']
                    info = 'ret' if ops == ['ret'] else str(len(ops))
                    for ins in body.instructions:
                        arg = ins.operand
                        if not isinstance(arg,Token):
                            continue
                        if arg.table == 43:
                            arg = m.MethodSpec[arg.rid-1].Method
                            if arg.table is not m.MethodDef:
                                continue
                            rid2 = arg.row_index
                        elif arg.table == 6:
                            rid2 = arg.rid
                        elif arg.table == 4:
                            fields.append(token(4,arg.rid))
                            continue
                        else:
                            continue
                        if str(ins.opcode) not in ('call','callvirt','newobj','jmp'):
                            continue
                        targets.append(token(6,rid2))
                        callee = methods[rid2-1]
                        if callee['tipo'].endswith('.ProcessManager'):
                            calls.append(callee['metodo'])
            label = re.sub('^(get_|set_)','',word)
            src = hits(label,'src')
            test = hits(label,'tests')
            if tag == 2:
                info = 'tipo'
            if tag == 20:
                info = 'evento'
            entry = [group,ident,token(2,i),word,info,src,test]
            entry.extend(' '.join(dict.fromkeys(seq)) for seq in (targets,fields,calls))
            rows.append(entry)
            by_type[i].append(entry)

require(len(rows)==len(set(r[1] for r in rows))==393+4564+4281+1086+3,'tokens')
summary = []
for i,t in enumerate(types,1):
    body = [r for r in by_type[i] if r[1].startswith('06')]
    summary.append([domain[t['tipo']],*t.values(),sum(r[4]=='ret' for r in body),
                    sum('Read' in r[9] for r in body),sum('Write' in r[9] for r in body)])
save('tipos','id token tipo campos metodos propriedades eventos vazios leem_PM gravam_PM',summary)
save('evidencias','id token dono nome detalhe src_lexico testes_lexico metodos_alvo campos_referidos ProcessManager',rows)

# Comparar acessores associados por MethodSemantics, sem inferi-los pelo nome.
index = {r[1]: r for r in rows}
raw = {r['token'][2:].upper() for r in read(docs/'campos.csv')}
require(len(raw) == 417 and raw <= index.keys(), 'campos.csv')
properties = []
for r in rows:
    if not r[1].startswith('17'):
        continue
    links = [index[k] for k in r[7].split()]
    get = next((a for a in links if a[3].startswith('get_')), None)
    put = next((a for a in links if a[3].startswith('set_')), None)
    flags = []
    if get and put and 'Read' in get[9] and 'Write' in put[9]:
        if set(get[8].split()) != set(put[8].split()):
            flags.append('campos')
        reads = {x[4:] for x in get[9].split() if x.startswith('Read')}
        writes = {x[5:] for x in put[9].split() if x.startswith('Write')}
        if reads != writes:
            flags.append('operações')
    properties.append([*r[:4],get[1] if get else '',put[1] if put else '',
                       get[9] if get else '',put[9] if put else '',
                       int(bool(get and get[1] in raw)),r[5],r[6],' '.join(flags)])
require(len(properties)==1086,'propriedades')
save('propriedades','id token dono nome getter setter chamadas_get chamadas_set tabela_bruta src_lexico testes_lexico revisar',properties)
print(len(rows),'registros,',len(groups),'grupos,',len(profiles),'perfis')

# Fixar as assimetrias que justificam a regressão em PlayerInfoCheck.
for method, field in [('06000FAB','04000A24'),('06000FAC','04000A23'),
                      ('06000FA9','04000A23'),('06000FAA','04000A23')]:
    require(field in index[method][8].split(), method)
require(index['04000A24'][3]=='Jadeness' and index['04000A23'][3]=='Condition','fadiga')
