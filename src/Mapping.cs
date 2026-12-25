using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace FM09
{
    // Recebe uma fonte de bytes somente para leitura. Erros da fonte são propagados.
    public sealed class Mapping
    {
        readonly List<string[]> fields = new List<string[]>();
        readonly Func<int, byte> read;
        readonly Dictionary<string,int> offsets = new Dictionary<string,int>();
        readonly Dictionary<string,int> tags = new Dictionary<string,int>();
        readonly Dictionary<string,string[]> roots = new Dictionary<string,string[]>();

        static IEnumerable<string[]> Rows(string dir, string name)
        {
            var lines = File.ReadAllLines(Path.Combine(dir, name + ".csv"));
            // As três tabelas geradas só contêm identificadores e números.
            for (int i = 1; i < lines.Length; i++) yield return lines[i].Split(',');
        }

        public Mapping(Func<int,byte> source, string product, string version, string part, string dir="docs")
        {
            read = source;
            fields.AddRange(Rows(dir,"campos"));
            string[] kinds = {"Player","Staff","PlayerStaff","Gamer"};
            foreach (var row in Rows(dir,"versoes"))
                if (row[0]==product && row[1]==version && row[2]==part)
                    for (int i=0; i<4; i++) tags[kinds[i]]=Convert.ToInt32(row[i+4],16);
            if (tags.Count==0) throw new ArgumentException("Perfil desconhecido");
            foreach (var row in Rows(dir,"enderecos"))
                if (row[0]==version) roots.Add(row[1],row);
            var all = new List<string[]>(Rows(dir,"offsets"));
            string change = version=="9.1" || version=="9.2" ? "changeTo9_2_Offsets" : "changeTo9_3_Offsets";
            foreach (string suffix in new[]{".cctor",change})
                foreach (var row in all)
                    if (row[0].EndsWith(suffix,StringComparison.Ordinal)) offsets[row[1]]=int.Parse(row[2]);
        }

        // Valor antes de conversão de moeda, escala de atributos ou navegação.
        public object Raw(int b,string getter,int occurrence=0)
        {
            foreach(var row in fields) {
                if(row[1]!=getter || occurrence--!=0) continue;
                int d;
                if(!int.TryParse(row[2],out d)) d=Offset(row[2]);
                int a=checked(b+d);
                switch(row[3]) {
                    case "ReadByte": return Byte(a);
                    case "ReadSByte": return unchecked((sbyte)Byte(a));
                    case "ReadInt16": return Short(a);
                    case "ReadInt32": return Int(a);
                    case "ReadUInt32": return unchecked((uint)Int(a));
                    case "ReadInt64": return (long)Int(a+4)<<32 | (uint)Int(a);
                    case "ReadFloat": return BitConverter.ToSingle(BitConverter.GetBytes(Int(a)),0);
                    case "ReadDateTime": return new short[]{Short(a),Short(a+2)};
                }
            }
            throw new ArgumentException("Leitura ausente: "+getter);
        }

        public int StaffContract(int b)
        {
            int list=Int(b+220);
            return list==0 ? -1 : Int(list);
        }
        public int Nation(int player,bool dual=false) { return Int(player+(dual?68:304)); }
        public int Offset(string key) { return offsets[key]; }
        public int Root(string key) { return Convert.ToInt32(roots[key][2],16); }
        public int Tag(string kind) { return tags[kind]; }
        public byte Byte(int a) { if(a<=0) throw new InvalidDataException(); return read(a); }
        public short Short(int a) { return unchecked((short)(Byte(a) | Byte(a+1)<<8)); }
        public int Int(int a) { return (ushort)Short(a) | Short(a+2)<<16; }

        int[] Vector(int start, int count, int step=4, bool pointers=true)
        {
            if (count<0 || count>1000000 || (start<=0 && count>0))
                throw new InvalidDataException("Vetor inválido");
            var result = new int[count];
            for(int i=0;i<count;i++) {
                int slot=checked(start+i*step);
                result[i]=pointers ? Int(slot) : slot;
            }
            return result;
        }

        public int[] Collection(string key)
        {
            switch(key) {
                case "ActiveObject": case "CurrentDateTime": case "SaveGameOffset": case "Coach":
                    throw new ArgumentException("Sem leitor de coleção confirmado");
            }
            var r=roots[key];
            int a=Root(key), skip=int.Parse(r[3]), length=int.Parse(r[4]);
            int b=Int(a);
            if(b==0) return new int[0];
            if(key=="LanguagesSpoken") return Vector(Int(b),Int(b+length));
            if(skip>0) b=Int(b+skip);
            if(b==0) return new int[0];
            if(r[5]=="1") return Vector(b,Int(Int(a)+length));
            int count=Int((length>4 ? b : a)+length);
            return Vector(skip>0 ? Int(b+skip) : b,count);
        }

        public string Kind(int p)
        {
            if(p==0) return null;
            int tag=Int(p);
            foreach(var pair in tags) if(pair.Value==tag) return pair.Key;
            return null;
        }

        public int PersonBase(int p)
        {
            return AdjustPersonBase(p, Kind(p));
        }

        internal static int AdjustPersonBase(int p, string kind)
        {
            switch(kind) {
                case "Player": return p-236;
                case "Staff": case "Gamer": return p-56;
                case "PlayerStaff": return p;
                default: return 0;
            }
        }

        // Todas as funções abaixo recebem bases já ajustadas.
        public int[] Teams(int owner) { return Vector(Int(owner+72),Byte(owner+76)); }
        public int[] Affiliations(int club) { return Vector(Int(club+260),Byte(club+264)); }
        public int[] Squad(int team)
        {
            int n=Byte(team+168);
            return n>=200 ? new int[0] : Vector(Int(team+164),n);
        }
        public int Owner(int team) { return Int(team+28); }
        public int Team(int player) { return Int(player+360); }
        public int Stadium(int team) { return Int(team+92); }
        public int Capacity(int stadium) { return Int(stadium+40); }
        public int Reputation(int nation) { return Short(nation+Offset("CountryOffsets.Reputation")); }
        public int BalanceRaw(int club) { int f=Int(club+240); return f==0 ? 0 : Int(f+4); }
        public int League(int team) { return Int(team+68); }
        public int[] Standings(int league)
        {
            int x=Int(league+180);
            if(x==0 || (x=Int(x))==0 || (x=Int(x+48))==0) return new int[0];
            return Vector(x,Byte(x-4),80,false);
        }
        public int Position(int row) { return Byte(row+4)+1; }
        public int Points(int row) { return Short(row+30); }
        public uint Uid(int player,bool dual=false) { return (uint)Int(player+(dual?20:256)); }
        public short Ability(int b,string kind,bool potential=false)
        {
            int d;
            switch(kind) {
                case "Player": d=180; break;
                case "Staff": d=42; break;
                case "Gamer": d=-514; break;
                case "PlayerStaff": d=-112; break;
                default: throw new ArgumentException("Tipo desconhecido");
            }
            return Short(b+d+(potential?2:0));
        }
        public int Contract(int b,bool loan=false,bool dual=false)
        {
            if(dual && loan) return -1;
            int slot=checked(b+Offset(dual?"PlayerStaffOffsets.ContractAddress":"PlayerOffsets.ContractAddress"));
            int list=Int(slot);
            if(list<=0 || (loan && Byte(checked(slot+4))<2)) return -1;
            return Int(checked(list+(loan?4:0)));
        }
        public int ContractClub(int c) { return c<=0 ? 0 : Int(c+8); }
        public int ContractPerson(int c) { return c<=0 ? 0 : Int(c+4); }
        public int[] Relations(int player)
        {
            int x=Int(player+328);
            if(x==0 || Byte(x+4)>=100) return new int[0];
            return Vector(Int(x),Byte(x+4),8,false);
        }
        public int Skills(int player,bool dual=false) { return Int(player+(dual?-284:8)); }
        public int Coaching(int b,string kind)
        {
            switch(kind) {
                case "Staff": return Int(b+8);
                case "Gamer": return Int(b-548);
                case "PlayerStaff": return Int(b-52);
                default: throw new ArgumentException("Sem função técnica");
            }
        }
        public int Personality(int player,bool dual=false) { return Int(player+(dual?88:324)); }
        public int SignedAttribute(int block,string field,int divisor=1)
        {
            if(divisor<=0) throw new ArgumentOutOfRangeException("divisor");
            int raw=unchecked((sbyte)Byte(block+Offset(field)));
            return (int)Math.Round((double)raw/divisor);
        }
        public string Name(int field,bool playerName=false)
        {
            int x=Int(field);
            if(playerName && x!=0) x=Int(x+32);
            if(x==0 || (x=Int(x+12))==0) return "";
            var s=new StringBuilder();
            for(int i=0;i<96;i+=2) {
                char c=(char)(ushort)Short(x+i);
                if(c==0) break;
                s.Append(c);
            }
            return s.ToString();
        }
    }
}
