using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FM09;

static class PlayerContractCheck
{
    static int checks;
    static void Eq(object expected,object actual)
    {
        if (!Equals(expected,actual)) throw new Exception("Contract: "+expected+" != "+actual);
        checks++;
    }
    static void Put(Dictionary<int,byte> mem,int address,int value)
    {
        for(int i=0;i<4;i++) mem[address+i]=unchecked((byte)(value>>(8*i)));
    }

    static void CheckTerms(Dictionary<int,byte> mem,PlayerContract c)
    {
        Eq(10000,c.BaseAddress);
        Put(mem,10004,5236);
        Put(mem,10008,0);
        Eq(null,c.Club);
        Put(mem,10008,20000);
        Put(mem,20020,109);
        Eq(5236,c.PersonPointer);
        Eq(109,c.Club.ID);
        Put(mem,10020,(2008<<16)+59);
        Put(mem,10028,(2011<<16)+180);
        Eq(new DateTime(2008,2,29),c.ContractStarted);
        Eq(new DateTime(2011,6,30),c.ContractExpiryDate);
        Eq((short)180,c.ContractExpiryDateRaw[0]);
        Put(mem,10012,5000);
        Put(mem,10060,100000000);
        Put(mem,10072,15);
        Put(mem,10076,15000);
        Put(mem,10080,100);
        Eq(5000,c.WagePerWeekRaw);
        Eq(9524,c.WagePerWeek(GameCurrency.Dollar));
        Eq(110000002,c.AgreedPrice(GameCurrency.Euro));
        Eq(17,c.AppearanceBonus(GameCurrency.Euro));
        Eq(28570,c.GoalBonus(GameCurrency.Dollar));
        Eq(100,c.CleanSheetBonus(GameCurrency.Pound));
        mem[10034]=3;
        mem[10058]=1;
        mem[10069]=16;
        mem[10049]=230;
        mem[10050]=255;
        Put(mem,10040,-1);
        Put(mem,10044,1);
        Eq(ContractType.FullTime,c.ContractType);
        Eq(SquadStatus.SquadRotation,c.TeamStatus);
        Eq(ContractJob.Manager,c.JobType);
        Eq((sbyte)-1,c.SquadNumber);
        Eq((byte)230,c.Happiness);
        Eq(8589934591L,c.Unhappy);
        for(int i=0;i<256;i++)
        {
            mem[10048]=(byte)i;
            int sale=(i&1)!=0?1:(i&4)!=0?4:(i&8)!=0?8:(i&16)!=0?16:0;
            int loan=(i&2)!=0?2:(i&64)!=0?64:0;
            Eq((TransferStatus)sale,c.TransferStatus);
            Eq((LoanStatus)loan,c.LoanStatus);
        }
    }

    static void CheckClauses(Dictionary<int,byte> mem,Player player)
    {
        mem[10092]=0;
        Eq(0,player.Clauses.Count);
        mem[10092]=8;
        Put(mem,10088,30000);
        for(int i=0;i<8;i++)
        {
            Put(mem,30004+i*12,15);
            mem[30008+i*12]=(byte)(i==7?255:i);
        }
        var entries=player.Clauses;
        Eq(8,entries.Count);
        for(int i=0;i<entries.Count;i++)
        {
            Eq((byte)(i==7?255:i),(byte)entries[i].Type);
            Eq(15,entries[i].ValueRaw);
            Eq(i<3?17:15,entries[i].Value(GameCurrency.Euro));
        }
        mem[10092]=99;
        Eq(31176,player.Clauses[98].BaseAddress);
        mem[10092]=100;
        Eq(null,player.Clauses);
        mem[10092]=1;
        foreach(int bad in new[]{0,-1,int.MaxValue-5})
        {
            Put(mem,10088,bad);
            bool failed=false;
            try { var ignored=player.Clauses; }
            catch(InvalidDataException) { failed=true; }
            Eq(true,failed);
        }
    }

    public static void Run()
    {
        foreach(var row in File.ReadAllLines("docs/versoes.csv").Skip(1))
        {
            var a=row.Split(',');
            var mem=new Dictionary<int,byte>();
            var map=new Mapping(x=>mem[x],a[0],a[1],a[2]);
            var dual=new PlayerStaff(map,5000);
            Put(mem,5168,7000);
            Put(mem,7000,10000);
            Eq(10000,dual.Contract.BaseAddress);
            Eq(false,dual.HasLoanContract);
            Eq(null,dual.FutureContract);
            Eq(null,dual.NumberOfContracts);
            Eq(null,dual.FutureTransferStatus);
            Eq(null,dual.Clauses);
            var p=new Player(map,5000);
            Put(mem,5404,0);
            Eq(false,p.HasContract);
            Eq(null,p.Clauses);
            Eq(null,p.LoanContract);
            Put(mem,5404,8000);
            Put(mem,8000,-1);
            Eq(false,p.HasContract);
            Put(mem,8000,10000);
            Eq(true,p.HasContract);
            mem[5408]=1;
            Eq(false,p.HasLoanContract);
            mem[5408]=2;
            Put(mem,8004,11000);
            Eq((byte)2,p.NumberOfContracts);
            Eq(11000,p.LoanContract.BaseAddress);
            Put(mem,8004,0);
            Eq(false,p.HasLoanContract);
            CheckTerms(mem,p.Contract);
            CheckClauses(mem,p);

            mem[5424]=7;
            Eq((byte)7,p.FutureTransferStatus);
            foreach(int offset in new[]{8,12,16})
            {
                Put(mem,5404+offset,12000+offset);
                Put(mem,12000+offset,13000+offset);
                Put(mem,13004+offset,14000+offset);
            }
            Eq(14012,p.FutureContract.BaseAddress);
            Put(mem,12012,0);
            Eq(null,p.FutureContract);
            Put(mem,5416,0);
            Eq(14008,p.FutureContract.BaseAddress);
            Put(mem,5412,-1);
            Eq(14016,p.FutureContract.BaseAddress);
            Put(mem,5420,0);
            Eq(null,p.FutureContract);
        }
        Console.WriteLine("OK: "+checks+" PlayerContract checks");
    }
}
