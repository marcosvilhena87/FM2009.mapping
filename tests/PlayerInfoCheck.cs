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
    static void PutDate(Dictionary<int,byte> mem,int address,int day,int year)
    {
        Put(mem,address,day,2);
        Put(mem,address+2,year,2);
    }

    static void CheckConversions()
    {
        Eq(new DateTime(2008,2,29),PlayerConversions.DecodeDate(59,2008));
        Eq(new DateTime(1900,3,1),PlayerConversions.DecodeDate(59,1900));
        Eq(new DateTime(2009,1,1),PlayerConversions.DecodeDate(365,2009));
        Eq(new DateTime(2009,12,31),PlayerConversions.DecodeDate(-1,2009));
        foreach(short year in new short[]{-1,0,10000})
            Eq(new DateTime(1900,1,1),PlayerConversions.DecodeDate(0,year));
        Eq(new DateTime(1900,1,1),PlayerConversions.DecodeDate(-1,1));
        Eq(new DateTime(1900,1,1),PlayerConversions.DecodeDate(365,9999));
        // 400 years cover the complete Gregorian leap-year cycle.
        for(var d=new DateTime(1800,1,1);d.Year<2200;d=d.AddDays(1))
        {
            var raw=PlayerConversions.EncodeDate(d);
            Eq(d,PlayerConversions.DecodeDate(raw[0],raw[1]));
        }
        var born=new DateTime(2000,1,1);
        Eq(0,PlayerConversions.PlayerAge(born,born));
        Eq(0,PlayerConversions.PlayerAge(born,born.AddDays(-365)));
        Eq(-1,PlayerConversions.PlayerStaffAge(born,born.AddDays(-365)));
        Eq(0,PlayerConversions.PlayerStaffAge(born,born.AddDays(-364)));
        Eq(4,PlayerConversions.PlayerAge(born,born.AddDays(1461)));
        Eq(17,PlayerConversions.ToDisplayCurrency(15,GameCurrency.Euro));
        Eq(110000002,PlayerConversions.ToDisplayCurrency(100000000,GameCurrency.Euro));
        Eq(9524,PlayerConversions.ToDisplayCurrency(5000,GameCurrency.Dollar));
        Eq(28570,PlayerConversions.ToDisplayCurrency(15000,GameCurrency.Dollar));
        Eq(-9524,PlayerConversions.ToDisplayCurrency(-5000,GameCurrency.Dollar));
        Eq(5000,PlayerConversions.ToGameCurrency(9524,GameCurrency.Dollar));
        Eq(15,PlayerConversions.ToGameCurrency(17,GameCurrency.Euro));
        Eq(int.MinValue,PlayerConversions.ToDisplayCurrency(int.MinValue,GameCurrency.Pound));
        Eq(42,PlayerConversions.ToGameCurrency(42,(GameCurrency)99));
        bool overflow=false;
        try { PlayerConversions.ToDisplayCurrency(int.MaxValue,GameCurrency.Dollar); }
        catch(OverflowException) { overflow=true; }
        Eq(true,overflow);
    }

    static void PutName(Dictionary<int,byte> mem,int slot,int ptr,string name,bool personal=false)
    {
        Put(mem,slot,ptr);
        if(personal) { Put(mem,ptr+32,ptr+64); ptr+=64; }
        Put(mem,ptr+12,ptr+128);
        int address=ptr+128;
        foreach(char c in name+"\0") { Put(mem,address,c,2); address+=2; }
    }

    static void CheckIdentity(Dictionary<int,byte> mem,int b,bool dual,PlayerInfo info)
    {
        int first=b+(dual?44:280);
        PutName(mem,first,20000,"João",true);
        PutName(mem,first+4,21000,"Sá",true);
        Put(mem,first+8,0);
        Eq("João Sá",info.FullName);
        Eq("João Sá ",info.AllNames);
        Eq("João Sá",info.DisplayedName);
        PutName(mem,first+8,22000,"Jô",true);
        Eq("Jô",info.DisplayedName);
        Eq("Jô",info.ToString());
        Eq("João Sá Jô",info.AllNames);

        int city=b+(dual?64:300), nation=b+(dual?68:304);
        if(dual) Put(mem,b+60,99999);
        Put(mem,city,30000);
        Put(mem,nation,31000);
        Put(mem,30020,17);
        PutName(mem,30028,40000,"Belém");
        Put(mem,30036,32000);
        Put(mem,31020,21);
        PutName(mem,31040,41000,"Portugal");
        Put(mem,32020,22);
        PutName(mem,32040,42000,"Brasil");
        Eq(17,info.CityOfBirth.ID);
        Eq("Belém",info.CityOfBirth.Name);
        Eq(21,info.Nation.ID);
        Eq("Portugal",info.Nation.Name);
        Eq(22,info.CityOfBirth.Nation.ID);
        Eq("Brasil",info.CountryOfBirth.Name);
        Put(mem,30036,0);
        Eq(null,info.CountryOfBirth);
        Put(mem,nation,0);
        Put(mem,city,0);
        Eq(null,info.CityOfBirth);
        Eq(null,info.CountryOfBirth);
        Eq(null,info.Nation);

        if(dual)
        {
            Eq(null,info.OtherNationalities);
            Eq(null,info.DeclaredForNation);
            return;
        }
        Put(mem,b+209,1,1); Eq(true,info.DeclaredForNation);
        Put(mem,b+209,2,1); Eq(false,info.DeclaredForNation);
        Put(mem,b+328,0);
        Eq(0,info.OtherNationalities.Count);
        Put(mem,b+328,50000);
        Put(mem,50004,0,1);
        Eq(0,info.OtherNationalities.Count);
        Put(mem,50000,51000);
        Put(mem,50004,5,1);
        // Two valid countries, a preference, a person and a null target.
        for(int i=0;i<5;i++)
        {
            int entry=51000+8*i;
            Put(mem,entry,i==4?0:(i==0?32000:31000));
            Put(mem,entry+4,i==2?3:2,1);
            Put(mem,entry+5,i==1?80:0,1);
            Put(mem,entry+6,i==1?70:9,1);
        }
        var others=info.OtherNationalities;
        Eq(2,others.Count);
        Eq("Brasil",others[0].Name);
        Eq("Portugal",others[1].Name);
        Put(mem,50004,100,1);
        Eq(null,info.OtherNationalities);
        Put(mem,50004,1,1);
        Put(mem,50000,0);
        bool invalid=false;
        try { var ignored=info.OtherNationalities; }
        catch(InvalidDataException) { invalid=true; }
        Eq(true,invalid);
    }

    public static void Run()
    {
        CheckConversions();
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
                    if(pi==null || getter=="DeclaredForNation") continue; // checked as a flag below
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
                Eq(new DateTime(1987,5,4),info.Born);
                PutDate(mem,born,0,2000);
                PutDate(mem,m.Root("CurrentDateTime"),364,2003);
                Eq(new DateTime(2003,12,31),info.IngameDate);
                Eq(dual?4:3,info.Age);
                Eq(4,info.AgeOn(new DateTime(2004,1,1)));
                PutDate(mem,m.Root("CurrentDateTime"),0,2004);
                Eq(4,info.Age);
                if(!dual)
                {
                    PutDate(mem,b+m.Offset("PlayerOffsets.DateJoinedClub"),59,2008);
                    PutDate(mem,b+452,59,2009);
                }
                Eq(dual?null:(object)new DateTime(2008,2,29),info.JoinedClubDate);
                Eq(dual?null:(object)new DateTime(2009,3,1),info.JoinedCountry);
                Put(mem,b+m.Offset(prefix+"Offsets.Value"),15);
                Put(mem,b+m.Offset(prefix+"Offsets.AskValue"),5000);
                Eq(17,info.Value(GameCurrency.Euro));
                Eq(9524,info.AskValue(GameCurrency.Dollar));
                Eq(15,info.ValueRaw);
                Eq(5000,info.AskValueRaw);
                foreach(string name in new[]{"FirstName","LastName","Nickname"})
                {
                    int slot=b+m.Offset(prefix+"Offsets."+name);
                    Put(mem,slot,10000); Put(mem,10032,11000); Put(mem,11012,12000);
                    Put(mem,12000,65,2); Put(mem,12002,233,2); Put(mem,12004,0,2);
                    Eq("Aé",typeof(PlayerInfo).GetProperty(name).GetValue(info,null));
                    Put(mem,slot,0); Eq("",typeof(PlayerInfo).GetProperty(name).GetValue(info,null));
                }
                CheckIdentity(mem,b,dual,info);
                // CIL 06000FAB e 06000FAC divergem. Fixar endereços sem consultar a tabela.
                Put(mem,b+(dual?-126:172),-321,2);
                Put(mem,b+(dual?-124:168),8765,2);
                Eq((short)-321,info.Jadeness);
                Eq((short)8765,info.Condition);
                Put(mem,b+m.Offset(prefix+"Offsets.Condition"),9000,2);
                Put(mem,b+m.Offset(prefix+"Offsets.Fitness"),8000,2);
                Eq(dual?null:(object)(short)89,info.GameCondition);
                if(dual) { Eq(null,info.JoinedClubDateRaw); Eq(null,info.JoinedCountryRaw); Eq(null,info.SkinColour); Eq(null,info.HairColourRaw); Eq(null,info.PlayerSID); }
            }
        }
        Console.WriteLine("OK: "+checks+" PlayerInfo checks");
    }
}
