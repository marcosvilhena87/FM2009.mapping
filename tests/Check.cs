using System;
using System.IO;
using System.Collections.Generic;
using FM09;

class Check
{
    static Dictionary<int,byte> bytes=new Dictionary<int,byte>();
    static int checks;
    static void Put(int a,int v,int n=4)
    {
        for(int i=0;i<n;i++) bytes[a+i]=(byte)(v>>(8*i));
    }
    static void Eq(object expected,object actual)
    {
        if(!object.Equals(expected,actual)) throw new Exception(expected+" != "+actual);
        checks++;
    }
    static void Profile(string product,string version,string build,int staff,int marker)
    {
        bytes.Clear();
        var m=new Mapping(a=>bytes[a],product,version,build);
        Eq(staff,m.Root("Staff"));
        Eq(marker,m.Tag("Player"));
        Put(staff,1000); Put(1004,2000); Put(2004,3000); Put(2008,4);
        int[] bases={5000,7000,9000,11000};
        int[] delta={236,56,0,56}, ca={180,42,-112,-514};
        string[] types={"Player","Staff","PlayerStaff","Gamer"};
        for(int i=0;i<4;i++) {
            int b=bases[i], p=b+delta[i];
            Put(3000+4*i,p); Put(p,m.Tag(types[i]));
            Put(b+ca[i],150+i,2); Put(b+ca[i]+2,-2,2);
        }
        var people=m.Collection("Staff");
        Eq(4,people.Length);
        for(int i=0;i<4;i++) {
            int b=m.PersonBase(people[i]);
            Eq(types[i],m.Kind(people[i])); Eq(bases[i],b);
            Eq((short)(150+i),m.Ability(b,types[i]));
            Eq((short)-2,m.Ability(b,types[i],true));
        }
        Eq((short)150,m.Raw(5000,"Player.get_CA"));
        Eq((short)152,m.Raw(9000,"PlayerStaff.get_CA"));
        Put(5304,23000); Put(9068,23000); Eq(m.Nation(5000),m.Nation(9000,true));
        Put(7220,0); Eq(-1,m.StaffContract(7000));
        Put(4000,42); Eq(0,m.PersonBase(4000));
        int a0=m.Root("Player");
        Put(a0,4100); Put(a0+4,1); Put(4100,5000);
        Eq(5000,m.Collection("Player")[0]);
        Put(m.Root("LanguagesSpoken"),4200); Put(4200,4300); Put(4204,1); Put(4300,4400);
        Eq(4400,m.Collection("LanguagesSpoken")[0]);
        Put(m.Root("ClubsDebt"),4500); Put(4504,4600); Put(4508,1); Put(4600,4700);
        Eq(4700,m.Collection("ClubsDebt")[0]);
        Put(12072,13000); Put(12076,2,1); Put(13000,14000); Put(13004,15000);
        Put(14028,12000); Put(14164,16000); Put(14168,1,1); Put(16000,5000);
        Put(5360,14000); Put(5256,-1);
        Eq(15000,m.Teams(12000)[1]); Eq(12000,m.Owner(m.Team(5000)));
        Eq(5000,m.Squad(m.Teams(12000)[0])[0]); Eq(uint.MaxValue,m.Uid(5000));
        Put(14168,200,1); Eq(0,m.Squad(14000).Length);
        Put(5404,0); Eq(-1,m.Contract(5000));
        Put(5404,17000); Put(5408,1,1); Put(17000,18000); Put(17004,19000);
        Put(18004,5236); Put(18008,22000); Put(19008,12000);
        Eq(-1,m.Contract(5000,true)); Put(5408,2,1);
        Eq(22000,m.ContractClub(m.Contract(5000)));
        Eq(12000,m.ContractClub(m.Contract(5000,true)));
        Eq(5236,m.ContractPerson(18000)); Eq(-1,m.Contract(9000,true,true));
        Put(12240,20000); Put(20004,-123456); Eq(-123456,m.BalanceRaw(12000));
        Put(12260,20100); Put(12264,1,1); Put(20100,20200); Eq(20200,m.Affiliations(12000)[0]);
        Put(14092,0); Eq(0,m.Stadium(14000)); Put(14092,21000); Put(21040,55000);
        Eq(55000,m.Capacity(m.Stadium(14000)));
        Put(23718,177,2); Put(23814,155,2);
        Eq(version.StartsWith("9.3")?177:155,m.Reputation(23000));
        Put(14068,24000); Put(24180,25000); Put(25000,26000); Put(26048,27000);
        Put(26996,2,1); Put(27000,14000); Put(27004,0,1); Put(27110,-3,2);
        int[] rows=m.Standings(m.League(14000));
        Eq(14000,m.Int(rows[0])); Eq(1,m.Position(rows[0])); Eq(-3,m.Points(rows[1]));
        Put(5280,28000); Put(28032,29000); Put(29012,30000);
        Put(30000,'Á',2); Put(30002,0,2); Eq("Á",m.Name(5280,true));
        Put(5328,31000); Put(31000,32000); Put(31004,2,1); Eq(32008,m.Relations(5000)[1]);
        Put(5008,33000); Put(33055,83,1); Put(33034,20,1);
        Eq(17,m.SignedAttribute(m.Skills(5000),"SkillOffsets.Finishing",5));
        Eq(20,m.SignedAttribute(m.Skills(5000),"PositionOffsets.Attacker"));
        Put(7008,34000); Put(8948,34000); Put(10452,34000); Put(34064,80,1);
        for(int i=1;i<4;i++)
            Eq(16,m.SignedAttribute(m.Coaching(bases[i],types[i]),"StaffSkillOffsets.CoachingFitness",5));
    }
    static void Main()
    {
        Profile("FM","9.1","26064",33896152,27610004);
        Profile("FM","9.2","30301",34250256,27764652);
        Profile("FM","9.3","36289",34475568,27970900);
        Profile("FM","9.3.1","22748",34475568,27970188);
        Profile("WSM","9.1","26584",33896152,27610036);
        Profile("WSM","9.1","26491",33896152,27610036);
        Profile("WSM","9.2","30301",34250256,27764684);
        Profile("WSM","9.3","36301",34475568,27970932);
        Profile("WSM","9.3.1","22748",34475568,27970204);
        var zero=new Mapping(a=>0,"FM","9.3.1","22748");
        var seen=new Dictionary<string,int>();
        foreach(var line in File.ReadAllLines("docs/campos.csv")) {
            if(line.StartsWith("token,")) continue;
            string name=line.Split(',')[1];
            int index;
            seen.TryGetValue(name,out index);
            Eq(true,zero.Raw(100000,name,index)!=null);
            seen[name]=index+1;
        }
        Console.WriteLine("OK: "+checks+" verificações em 9 perfis");
    }
}
