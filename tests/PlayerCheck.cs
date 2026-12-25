using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using FM09;

class PlayerCheck
{
    static int checks;
    static void Eq(object a,object b) { if(!Equals(a,b)) throw new Exception(a+" != "+b); checks++; }
    static void Put(Dictionary<int,byte> mem,int a,int v,int n=4) { for(int i=0;i<n;i++) mem[a+i]=unchecked((byte)(v>>(8*i))); }
    static void Profile(string product,string version,string part)
    {
        var mem=new Dictionary<int,byte>();
        var m=new Mapping(a=>mem[a],product,version,part);
        int root=m.Root("Staff");
        Put(mem,root,1000); Put(mem,1004,2000); Put(mem,2004,3000); Put(mem,2008,3);
        Put(mem,3000,5236); Put(mem,3004,9000); Put(mem,3008,12056);
        Put(mem,5236,m.Tag("Player")); Put(mem,9000,m.Tag("PlayerStaff")); Put(mem,12056,m.Tag("Staff"));
        Put(mem,5008,20000); Put(mem,5324,21000); Put(mem,8716,22000); Put(mem,9088,23000);
        Put(mem,5256,123); Put(mem,9020,456); Put(mem,5180,150,2); Put(mem,5182,-2,2); Put(mem,8888,151,2); Put(mem,8890,180,2);
        var players=Players.Enumerate(m).ToArray();
        Eq(2,players.Length); Eq(false,players[0].Dual); Eq(true,players[1].Dual);
        Eq((uint)123,players[0].UID); Eq((uint)456,players[1].UID); Eq((short)150,players[0].CA); Eq((short)-2,players[0].PA); Eq((short)151,players[1].CA); Eq((short)180,players[1].PA);
        foreach(int divisor in new[]{1,5})
        foreach(bool dual in new[]{false,true})
        {
            Player p=dual?(Player)new PlayerStaff(m,9000,divisor):new Player(m,5000,divisor);
            int count=0;
            foreach(string line in File.ReadAllLines("docs/player-attributes-positions-personality.csv").Skip(1))
            {
                var a=line.Split(','); var name=a[1].Split(new[]{".get_"},StringSplitOptions.None);
                PlayerFields block;
                switch(name[0]) {
                    case "TechnicalAttributes": block=p.Attributes.Technical; break;
                    case "MentalAttributes": block=p.Attributes.Mental; break;
                    case "PhysicalAttributes": block=p.Attributes.Physical; break;
                    case "GoalKeeperAttributes": block=p.Attributes.GoalKeeper; break;
                    case "HiddenAttributes": block=p.Attributes.Hidden; break;
                    case "Positions": block=p.Positions; break;
                    case "NewPositions": block=p.NewPositions; break;
                    case "PersonalityAttributes": block=p.Personality; break;
                    default: throw new Exception(name[0]);
                }
                bool personality=name[0]=="PersonalityAttributes";
                int addr=(dual?22000:20000)+(personality?1000:0)+int.Parse(a[3]);
                int d=personality||name[0]=="Positions"||name[0]=="NewPositions"?1:divisor;
                foreach(int raw in new[]{-128,-83,-1,0,1,17,83,100,127})
                {
                    Put(mem,addr,raw,1);
                    Eq((sbyte)raw,block.Raw(name[1]));
                    Eq((int)Math.Round((double)raw/d),block.GetType().GetProperty(name[1]).GetValue(block,null));
                }
                count++;
            }
            Eq(87,count);
        }
        Put(mem,5008,0);
        bool failed=false;
        try { var ignored=players[0].Attributes.Technical.Finishing; } catch(InvalidDataException) { failed=true; }
        Eq(true,failed);
        Put(mem,5008,24000); Put(mem,24055,90,1);
        Eq(18,players[0].Attributes.Technical.Finishing);
    }
    public static void Run()
    {
        foreach(string line in File.ReadAllLines("docs/versoes.csv").Skip(1)) { var a=line.Split(','); Profile(a[0],a[1],a[2]); }
        Console.WriteLine("OK: "+checks+" player checks");
    }
}
