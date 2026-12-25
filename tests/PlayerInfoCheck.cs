using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FM09;

class PlayerInfoCheck
{
    static int checks;
    static void Eq(object a,object b) { if(!Equals(a,b)) throw new Exception(a+" != "+b); checks++; }
    static void Put(Dictionary<int,byte> m,int a,int v,int n=4) { for(int i=0;i<n;i++) m[a+i]=unchecked((byte)(v>>(8*i))); }
    public static void Run()
    {
        foreach(string line in File.ReadAllLines("docs/versoes.csv").Skip(1))
        {
            var a=line.Split(',');
            var mem=new Dictionary<int,byte>();
            var m=new Mapping(x=>mem[x],a[0],a[1],a[2]);
            foreach(bool dual in new[]{false,true})
            {
                int b=5000;
                Player p=dual?(Player)new PlayerStaff(m,b):new Player(m,b);
                var info=p.Info;
                string prefix=dual?"PlayerStaff":"Player";
                foreach(string row in File.ReadAllLines("docs/campos.csv").Skip(1))
                {
                    var f=row.Split(',');
                    if(!f[1].StartsWith(prefix+".get_")) continue;
                    string getter=f[1].Substring(prefix.Length+5);
                    string prop=getter;
                    if(getter=="Value"||getter=="AskValue"||getter=="HairColour") prop+="Raw";
                    if(getter=="CityOfBirth") prop+="Address";
                    var pi=typeof(PlayerInfo).GetProperty(prop);
                    if(pi==null) continue;
                    int off; if(!int.TryParse(f[2],out off)) off=m.Offset(f[2]);
                    object expected;
                    switch(f[3]) {
                        case "ReadByte": Put(mem,b+off,201,1); expected=(byte)201; break;
                        case "ReadInt16": Put(mem,b+off,-123,2); expected=(short)-123; break;
                        case "ReadInt32": Put(mem,b+off,123456); expected=123456; break;
                        case "ReadUInt32": Put(mem,b+off,-1); expected=uint.MaxValue; break;
                        default: continue;
                    }
                    Eq(expected,pi.GetValue(info,null));
                }
                int born=b+m.Offset(prefix+"Offsets.DateOfBirth");
                Put(mem,born,123,2); Put(mem,born+2,1987,2);
                Eq((short)123,info.BornRaw[0]); Eq((short)1987,info.BornRaw[1]);
                foreach(string name in new[]{"FirstName","LastName","Nickname"})
                {
                    int slot=b+m.Offset(prefix+"Offsets."+name);
                    Put(mem,slot,10000); Put(mem,10032,11000); Put(mem,11012,12000);
                    Put(mem,12000,65,2); Put(mem,12002,233,2); Put(mem,12004,0,2);
                    Eq("Aé",typeof(PlayerInfo).GetProperty(name).GetValue(info,null));
                    Put(mem,slot,0); Eq("",typeof(PlayerInfo).GetProperty(name).GetValue(info,null));
                }
                Put(mem,b+m.Offset(prefix+"Offsets.Condition"),9000,2);
                Put(mem,b+m.Offset(prefix+"Offsets.Fitness"),8000,2);
                Eq(dual?null:(object)(short)12,info.GameCondition);
                if(dual) { Eq(null,info.JoinedClubDateRaw); Eq(null,info.JoinedCountryRaw); Eq(null,info.SkinColour); Eq(null,info.HairColourRaw); Eq(null,info.PlayerSID); }
            }
        }
        Console.WriteLine("OK: "+checks+" PlayerInfo checks");
    }
}
