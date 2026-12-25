using System;
using System.Collections.Generic;
using System.IO;

namespace FM09
{
    public enum ContractType : byte { PartTime=0, FullTime=1, Amateur=2, Youth=3, NonContract=6 }
    public enum SquadStatus : byte
    {
        Indispensable=1, FirstTeam=2, SquadRotation=3, Backup=4, HotProspect=5,
        DecentYoung=6, NotNeeded=7, Unspecified=255
    }
    public enum TransferStatus : byte { Unspecified=0, Listed=1, None=4, ByRequest=8, NotForSale=16 }
    public enum LoanStatus : byte { None=0, Listed=2, NotForLoan=64 }
    public enum ContractJob : byte
    {
        Free=0, Coach=2, Chairman=4, Director=6, ManagingDirector=8, DirectorOfFootball=10,
        Physio=12, Scout=14, Manager=16, AssistantManager=20, GeneralManager=24,
        FitnessCoach=26, GoalkeepingCoach=34, YouthCoach=48, FirstTeamCoach=54
    }
    public enum ClauseType : byte
    {
        MinimumFeeRelease=0, RelegationRelease=1, NonPromotionRelease=2,
        YearlyWageRisePercentage=3, PromotionWageRisePercentage=4,
        RelegationWageDropPercentage=5, ManagerJobRelease=6
    }

    public sealed class ContractClause
    {
        readonly Mapping map;
        public int BaseAddress { get; private set; }
        internal ContractClause(Mapping map, int address) { this.map=map; BaseAddress=address; }
        public ClauseType Type { get { return (ClauseType)map.Byte(BaseAddress+8); } }
        public int ValueRaw { get { return map.Int(BaseAddress+4); } }
        public bool IsMonetary { get { return (byte)Type <= 2; } }
        public int Value(GameCurrency currency)
        {
            return IsMonetary ? PlayerConversions.ToDisplayCurrency(ValueRaw,currency) : ValueRaw;
        }
    }

    public sealed class PlayerContract
    {
        readonly Mapping map;
        public int BaseAddress { get; private set; }
        private PlayerContract(Mapping map,int address) { this.map=map; BaseAddress=address; }
        internal static PlayerContract At(Mapping map,int address)
        {
            return address > 0 ? new PlayerContract(map,address) : null;
        }

        // 060004BF selects the first positive outer pointer, not the first valid leaf.
        internal static PlayerContract Future(Mapping map,int slot)
        {
            int outer=map.Int(checked(slot+12));
            if (outer<=0) outer=map.Int(checked(slot+8));
            if (outer<=0) outer=map.Int(checked(slot+16));
            if (outer<=0) return null;
            int inner=map.Int(outer);
            return inner<=0 ? null : At(map,map.Int(checked(inner+4)));
        }

        object Raw(string name) { return map.Raw(BaseAddress,"Contract.get_"+name); }
        public int ClubPointer { get { return (int)Raw("ClubPointer"); } }
        public int PersonPointer { get { return (int)Raw("PersonPointer"); } }
        public Club Club
        {
            get { int p=ClubPointer; return p>0 ? new Club(map,p) : null; }
        }
        public short[] ContractStartedRaw { get { return (short[])Raw("ContractStarted"); } }
        public short[] ContractExpiryDateRaw { get { return (short[])Raw("ContractExpiryDate"); } }
        public DateTime ContractStarted { get { return PlayerConversions.DecodeDate(ContractStartedRaw); } }
        public DateTime ContractExpiryDate { get { return PlayerConversions.DecodeDate(ContractExpiryDateRaw); } }
        public ContractType ContractType { get { return (ContractType)(byte)Raw("ContractType"); } }
        public SquadStatus TeamStatus { get { return (SquadStatus)(byte)Raw("TeamStatus"); } }
        public ContractJob JobType { get { return (ContractJob)(byte)Raw("JobType"); } }
        public byte Happiness { get { return (byte)Raw("Happiness"); } }
        public long Unhappy { get { return (long)Raw("Unhappy"); } }
        public sbyte SquadNumber { get { return (sbyte)Raw("SquadNumber"); } }
        public byte TransferStatusRaw { get { return (byte)Raw("TransferStatus"); } }

        // 06000351 gives precedence to the lowest set bit within each group.
        public TransferStatus TransferStatus
        {
            get
            {
                int bits=TransferStatusRaw & 0x1D;
                return (TransferStatus)(bits & -bits);
            }
        }
        public LoanStatus LoanStatus
        {
            get
            {
                int bits=TransferStatusRaw & 0x42;
                return (LoanStatus)(bits & -bits);
            }
        }

        public int WagePerWeekRaw { get { return (int)Raw("WagePerWeek"); } }
        public int AppearanceBonusRaw { get { return (int)Raw("AppearanceBonus"); } }
        public int GoalBonusRaw { get { return (int)Raw("GoalBonus"); } }
        public int CleanSheetBonusRaw { get { return (int)Raw("CleanSheetBonus"); } }
        public int AgreedPriceRaw { get { return (int)Raw("AgreedPrice"); } }
        public int WagePerWeek(GameCurrency currency) { return PlayerConversions.ToDisplayCurrency(WagePerWeekRaw,currency); }
        public int AppearanceBonus(GameCurrency currency) { return PlayerConversions.ToDisplayCurrency(AppearanceBonusRaw,currency); }
        public int GoalBonus(GameCurrency currency) { return PlayerConversions.ToDisplayCurrency(GoalBonusRaw,currency); }
        public int CleanSheetBonus(GameCurrency currency) { return PlayerConversions.ToDisplayCurrency(CleanSheetBonusRaw,currency); }
        public int AgreedPrice(GameCurrency currency) { return PlayerConversions.ToDisplayCurrency(AgreedPriceRaw,currency); }

        // Only verified for the primary Player contract (060004B7-060004B9).
        internal IReadOnlyList<ContractClause> ReadClauses()
        {
            int slot=checked(BaseAddress+map.Offset("PlayerOffsets.ClausulesIntermediate"));
            int count=map.Byte(checked(slot+4));
            if (count>=100) return null;
            var result=new List<ContractClause>(count);
            if (count==0) return result.AsReadOnly();
            int start=map.Int(slot);
            if (start<=0 || start>int.MaxValue-(12*count-1))
                throw new InvalidDataException("Intervalo de cláusulas inválido");
            for (int i=0;i<count;i++) result.Add(new ContractClause(map,start+12*i));
            return result.AsReadOnly();
        }
    }
}
