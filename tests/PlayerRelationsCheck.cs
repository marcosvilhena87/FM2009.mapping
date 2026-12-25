using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FM09;

static class PlayerRelationsCheck
{
    static int checks;
    static void Eq(object expected, object actual)
    {
        if (!Equals(expected, actual)) throw new Exception("Relations: "+expected+" != "+actual);
        checks++;
    }

    static void Put(Dictionary<int,byte> mem, int address, int value)
    {
        for (int i=0; i<4; i++) mem[address+i] = unchecked((byte)(value >> (8*i)));
    }

    static void Name(Dictionary<int,byte> mem,int slot,int ptr,string value,bool personal=false)
    {
        Put(mem,slot,ptr);
        if (personal) { Put(mem,ptr+32,ptr+64); ptr+=64; }
        Put(mem,ptr+12,ptr+128);
        int address=ptr+128;
        foreach(char c in value+"\0")
        {
            mem[address++]=(byte)c;
            mem[address++]=(byte)(c>>8);
        }
    }

    static void CheckTargets(Dictionary<int,byte> mem, Mapping map, PlayerRelations rows)
    {
        var person=rows[0];
        int slot=person.BaseAddress;
        Put(mem,20000,map.Tag("Player"));
        Put(mem,21000,map.Tag("Staff"));
        Put(mem,22000,map.Tag("PlayerStaff"));
        foreach(int p in new[]{20000,21000,22000}) Put(mem,p+20,-2);
        Name(mem,20052,40000,"Zé",true);
        Put(mem,21048,0);
        Name(mem,21040,41000,"Luís",true);
        Name(mem,21044,42000,"Sá",true);
        Name(mem,22052,43000,"Pelé",true);
        Put(mem,slot,20000);
        Eq(19764,person.Person.BaseAddress);
        Eq("Zé",person.Resolve().DisplayedName);
        Eq(4294967294u,person.Person.Player.UID);
        Eq(null,person.Person.Staff);
        Eq(null,person.Club);
        Put(mem,slot,21000);
        Eq(20944,person.Person.Staff.BaseAddress);
        Eq("Luís Sá",person.Person.DisplayedName);
        Eq(4294967294u,person.Person.UID);
        Eq(null,person.Person.Player);
        Put(mem,slot,22000);
        Eq(22000,person.Person.PlayerStaff.BaseAddress);
        Eq("Pelé",person.Person.DisplayedName);
        Eq(null,person.Person.PlayerStaff.Relations);
        var index=new RelationPersonIndex(map,new[]{20000,21000,22000,22000});
        Put(mem,slot,22236);
        Eq(22000,person.Resolve(index).BaseAddress);
        Eq("Pelé",person.Resolve(index).DisplayedName);
        Put(mem,map.Root("Staff"),50000);
        Put(mem,50004,51000);
        Put(mem,51004,52000);
        Put(mem,51008,3);
        Put(mem,52000,20000);
        Put(mem,52004,21000);
        Put(mem,52008,22000);
        var roster=new RelationPersonIndex(map);
        Eq(22000,person.Resolve(roster).BaseAddress);
        Put(mem,slot,20000);
        Eq(19764,person.Resolve(roster).BaseAddress);
        Put(mem,slot,21000);
        Eq(20944,person.Resolve(roster).BaseAddress);
        Put(mem,slot,22236);
        Put(mem,22236,map.Tag("Staff"));
        Eq(null,person.Resolve(new RelationPersonIndex(map,new[]{22000,22236})));
        Put(mem,slot,23000);
        Put(mem,23000,0);
        Eq(null,person.Resolve());
        Eq(null,person.Resolve(index));
        Put(mem,slot,0);
        Eq(null,person.Person);
        Eq(null,rows[11].Resolve());

        Put(mem,rows[2].BaseAddress,30000);
        Put(mem,30020,101);
        Name(mem,30040,44000,"Clube do Pará");
        Name(mem,30044,45000,"Pará");
        Eq(101,rows[2].Club.ID);
        Eq("Pará",rows[2].Resolve().DisplayedName);
        Eq(null,rows[2].Team);
        Put(mem,30044,0);
        Eq("Clube do Pará",rows[2].Club.DisplayedName);
        foreach(var row in new[]{rows[5],rows[9]})
        {
            Put(mem,row.BaseAddress,31000);
            Put(mem,31020,102);
            Put(mem,31028,30000);
            mem[31040]=255;
            Eq(31000,row.Resolve().BaseAddress);
            Eq(102,row.Team.IdRaw);
            Eq((sbyte)-1,row.Team.Type);
            Eq(101,row.Club.ID);
            Eq("Clube do Pará",row.Team.DisplayedName);
            Put(mem,31028,0);
            Eq(null,row.Club);
            Eq("",row.Team.DisplayedName);
        }
        Put(mem,rows[7].BaseAddress,32000);
        Name(mem,32040,46000,"Brasil");
        Eq("Brasil",rows[7].Resolve().DisplayedName);
    }

    public static void Run()
    {
        foreach (var line in File.ReadAllLines("docs/versoes.csv").Skip(1))
        {
            var a = line.Split(',');
            var mem = new Dictionary<int,byte>();
            var map = new Mapping(x=>mem[x],a[0],a[1],a[2]);
            var player = new Player(map,5000);
            Eq(null,new PlayerStaff(map,5000).Relations);
            Put(mem,5328,0);
            Eq(0,player.Relations.Count);
            Put(mem,5328,7000);
            mem[7004]=0;
            Eq(0,player.Relations.Count);
            mem[7004]=100;
            Eq(null,player.Relations);
            mem[7004]=255;
            Eq(null,player.Relations);
            mem[7004]=99;
            Put(mem,7000,8000);
            Eq(8784,player.Relations[98].BaseAddress);
            foreach (int invalid in new[]{0,-1,int.MaxValue-6})
            {
                Put(mem,7000,invalid);
                bool rejected=false;
                try { var ignored=player.Relations; }
                catch (InvalidDataException) { rejected=true; }
                Eq(true,rejected);
            }

            Put(mem,7000,8000);
            // ObjectType, Type2, Type, Value. Include mismatches and unknown bytes.
            byte[,] rows = {
                {3,79,1,255}, {3,0,2,1}, {1,0,3,51}, {1,0,4,50},
                {1,0,5,0}, {4,0,72,0}, {2,0,70,10}, {2,80,9,11},
                {2,0,9,12}, {5,80,72,13}, {3,80,9,14}, {222,223,224,225},
                {3,0,1,99}, {3,0,1,98}, {2,80,70,0}
            };
            mem[7004]=(byte)rows.GetLength(0);
            for (int i=0; i<mem[7004]; i++)
            {
                int slot=8000+8*i;
                Put(mem,slot,i==12?0:(i==13?10000:10000+i));
                for (int j=0;j<4;j++) mem[slot+4+j]=rows[i,j];
            }
            var r=player.Relations;
            Eq(15,r.Count);
            Eq("255,98",string.Join(",",r.FavoritePeople.Select(x=>x.Value)));
            Eq(10001,r.DislikedPeople.Single().ObjectAddress);
            Eq(10002,r.FavoriteClubs.Single().ObjectAddress);
            Eq(10003,r.DislikedClubs.Single().ObjectAddress);
            Eq(10004,r.RivalClubs.Single().ObjectAddress);
            Eq(10005,r.FormationClubs.Single().ObjectAddress);
            Eq("10006,10014",string.Join(",",r.FavoriteCountries.Select(x=>x.ObjectAddress)));
            Eq("10007,10008",string.Join(",",r.OtherNationalities.Select(x=>x.ObjectAddress)));
            Eq("10007,10014",string.Join(",",r.EligibleNations.Select(x=>x.Nation.BaseAddress)));
            Eq(10008,player.Info.OtherNationalities[1].BaseAddress);
            Eq(true,r[0].IsLegend);
            Eq(false,r[2].IsLegend);
            Eq(null,r[0].Nation);
            Eq((byte)222,(byte)r[11].ObjectType);
            Eq((byte)223,(byte)r[11].Type2);
            Eq((byte)224,(byte)r[11].Type);
            Eq((byte)225,r[11].Value);
            mem[8007]=42;
            Eq((byte)42,r[0].Value);
            CheckTargets(mem,map,r);
            Put(mem,5328,9000);
            mem[9004]=1;
            Put(mem,9000,9500);
            Eq(9500,player.Relations.Single().BaseAddress);
        }
        Console.WriteLine("OK: "+checks+" PlayerRelations checks");
    }
}
