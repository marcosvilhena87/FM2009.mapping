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
            Put(mem,5328,9000);
            mem[9004]=1;
            Put(mem,9000,9500);
            Eq(9500,player.Relations.Single().BaseAddress);
        }
        Console.WriteLine("OK: "+checks+" PlayerRelations checks");
    }
}
