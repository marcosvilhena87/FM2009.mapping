using System;
using System.Collections.Generic;
using System.IO;

namespace FM09
{
    // Read-only views. Resolve the pointer on each access.
    public abstract class PlayerFields
    {
        readonly Mapping map;
        readonly Func<int> address;
        readonly int divisor;
        readonly Dictionary<string,string> keys;
        protected PlayerFields(Mapping map, Func<int> address, int divisor, Dictionary<string,string> keys)
        {
            this.map=map; this.address=address; this.divisor=divisor; this.keys=keys;
        }
        public sbyte Raw(string property)
        {
            int b=address();
            if(b<=0) throw new InvalidDataException("Invalid player block");
            return unchecked((sbyte)map.Byte(checked(b+map.Offset(keys[property]))));
        }
        protected int Value(string property) { return (int)Math.Round((double)Raw(property)/divisor); }
    }
    public sealed class TechnicalAttributes : PlayerFields
    {
        internal TechnicalAttributes(Mapping m, Func<int> a, int d) : base(m,a,d,new Dictionary<string,string> {
            {"Corners","SkillOffsets.Corners"},
            {"Crossing","SkillOffsets.Crossing"},
            {"Dribbling","SkillOffsets.Dribbling"},
            {"Finishing","SkillOffsets.Finishing"},
            {"FirstTouch","SkillOffsets.FirstTouch"},
            {"Freekicks","SkillOffsets.Freekicks"},
            {"Heading","SkillOffsets.Heading"},
            {"LongShots","SkillOffsets.LongShots"},
            {"Longthrows","SkillOffsets.Longthrows"},
            {"Marking","SkillOffsets.Marking"},
            {"Passing","SkillOffsets.Passing"},
            {"PenaltyTaking","SkillOffsets.PenaltyTaking"},
            {"Tackling","SkillOffsets.Tackling"},
            {"Technique","SkillOffsets.Technique"}
        }) {}
        public int Corners { get { return Value("Corners"); } }
        public int Crossing { get { return Value("Crossing"); } }
        public int Dribbling { get { return Value("Dribbling"); } }
        public int Finishing { get { return Value("Finishing"); } }
        public int FirstTouch { get { return Value("FirstTouch"); } }
        public int Freekicks { get { return Value("Freekicks"); } }
        public int Heading { get { return Value("Heading"); } }
        public int LongShots { get { return Value("LongShots"); } }
        public int Longthrows { get { return Value("Longthrows"); } }
        public int Marking { get { return Value("Marking"); } }
        public int Passing { get { return Value("Passing"); } }
        public int PenaltyTaking { get { return Value("PenaltyTaking"); } }
        public int Tackling { get { return Value("Tackling"); } }
        public int Technique { get { return Value("Technique"); } }
    }
    public sealed class GoalKeeperAttributes : PlayerFields
    {
        internal GoalKeeperAttributes(Mapping m, Func<int> a, int d) : base(m,a,d,new Dictionary<string,string> {
            {"AerialAbility","SkillOffsets.AerialAbility"},
            {"CommandOfArea","SkillOffsets.CommandOfArea"},
            {"Communication","SkillOffsets.Communication"},
            {"Eccentricity","SkillOffsets.Eccentricity"},
            {"Handling","SkillOffsets.Handling"},
            {"Kicking","SkillOffsets.Kicking"},
            {"OneOnOnes","SkillOffsets.OneOnOnes"},
            {"Reflexes","SkillOffsets.Reflexes"},
            {"RushingOut","SkillOffsets.RushingOut"},
            {"TendencyToPunch","SkillOffsets.TendencyToPunch"},
            {"Throwing","SkillOffsets.Throwing"}
        }) {}
        public int AerialAbility { get { return Value("AerialAbility"); } }
        public int CommandOfArea { get { return Value("CommandOfArea"); } }
        public int Communication { get { return Value("Communication"); } }
        public int Eccentricity { get { return Value("Eccentricity"); } }
        public int Handling { get { return Value("Handling"); } }
        public int Kicking { get { return Value("Kicking"); } }
        public int OneOnOnes { get { return Value("OneOnOnes"); } }
        public int Reflexes { get { return Value("Reflexes"); } }
        public int RushingOut { get { return Value("RushingOut"); } }
        public int TendencyToPunch { get { return Value("TendencyToPunch"); } }
        public int Throwing { get { return Value("Throwing"); } }
    }
    public sealed class HiddenAttributes : PlayerFields
    {
        internal HiddenAttributes(Mapping m, Func<int> a, int d) : base(m,a,d,new Dictionary<string,string> {
            {"Consistency","SkillOffsets.Consistency"},
            {"Dirtiness","SkillOffsets.Dirtiness"},
            {"ImportantMatches","SkillOffsets.ImportantMatches"},
            {"InjuryProness","SkillOffsets.InjuryProness"},
            {"Versatility","SkillOffsets.Versatility"}
        }) {}
        public int Consistency { get { return Value("Consistency"); } }
        public int Dirtiness { get { return Value("Dirtiness"); } }
        public int ImportantMatches { get { return Value("ImportantMatches"); } }
        public int InjuryProness { get { return Value("InjuryProness"); } }
        public int Versatility { get { return Value("Versatility"); } }
    }
    public sealed class MentalAttributes : PlayerFields
    {
        internal MentalAttributes(Mapping m, Func<int> a, int d) : base(m,a,d,new Dictionary<string,string> {
            {"Aggression","SkillOffsets.Aggression"},
            {"Anticipation","SkillOffsets.Anticipation"},
            {"Bravery","SkillOffsets.Bravery"},
            {"Composure","SkillOffsets.Composure"},
            {"Concentration","SkillOffsets.Concentration"},
            {"Creativity","SkillOffsets.Creativity"},
            {"Decisions","SkillOffsets.Decisions"},
            {"Determination","SkillOffsets.Determination"},
            {"Flair","SkillOffsets.Flair"},
            {"Influence","SkillOffsets.Influence"},
            {"OffTheBall","SkillOffsets.OffTheBall"},
            {"Positioning","SkillOffsets.Positioning"},
            {"Teamwork","SkillOffsets.Teamwork"},
            {"Workrate","SkillOffsets.Workrate"}
        }) {}
        public int Aggression { get { return Value("Aggression"); } }
        public int Anticipation { get { return Value("Anticipation"); } }
        public int Bravery { get { return Value("Bravery"); } }
        public int Composure { get { return Value("Composure"); } }
        public int Concentration { get { return Value("Concentration"); } }
        public int Creativity { get { return Value("Creativity"); } }
        public int Decisions { get { return Value("Decisions"); } }
        public int Determination { get { return Value("Determination"); } }
        public int Flair { get { return Value("Flair"); } }
        public int Influence { get { return Value("Influence"); } }
        public int OffTheBall { get { return Value("OffTheBall"); } }
        public int Positioning { get { return Value("Positioning"); } }
        public int Teamwork { get { return Value("Teamwork"); } }
        public int Workrate { get { return Value("Workrate"); } }
    }
    public sealed class PhysicalAttributes : PlayerFields
    {
        internal PhysicalAttributes(Mapping m, Func<int> a, int d) : base(m,a,d,new Dictionary<string,string> {
            {"Acceleration","SkillOffsets.Acceleration"},
            {"Agility","SkillOffsets.Agility"},
            {"Balance","SkillOffsets.Balance"},
            {"Jumping","SkillOffsets.Jumping"},
            {"LeftFoot","SkillOffsets.LeftFoot"},
            {"NaturalFitness","SkillOffsets.NaturalFitness"},
            {"Pace","SkillOffsets.Pace"},
            {"RightFoot","SkillOffsets.RightFoot"},
            {"Stamina","SkillOffsets.Stamina"},
            {"Strength","SkillOffsets.Strength"}
        }) {}
        public int Acceleration { get { return Value("Acceleration"); } }
        public int Agility { get { return Value("Agility"); } }
        public int Balance { get { return Value("Balance"); } }
        public int Jumping { get { return Value("Jumping"); } }
        public int LeftFoot { get { return Value("LeftFoot"); } }
        public int NaturalFitness { get { return Value("NaturalFitness"); } }
        public int Pace { get { return Value("Pace"); } }
        public int RightFoot { get { return Value("RightFoot"); } }
        public int Stamina { get { return Value("Stamina"); } }
        public int Strength { get { return Value("Strength"); } }
    }
    public sealed class Personality : PlayerFields
    {
        internal Personality(Mapping m, Func<int> a, int d) : base(m,a,1,new Dictionary<string,string> {
            {"Adaptability","SkillOffsets.Adaptability"},
            {"Ambition","SkillOffsets.Ambition"},
            {"Loyalty","SkillOffsets.Loyalty"},
            {"Pressure","SkillOffsets.Pressure"},
            {"Professional","SkillOffsets.Professional"},
            {"Sportsmanship","SkillOffsets.Sportmanship"},
            {"Temperament","SkillOffsets.Temperament"},
            {"Controversy","SkillOffsets.Controversy"}
        }) {}
        public int Adaptability { get { return Value("Adaptability"); } }
        public int Ambition { get { return Value("Ambition"); } }
        public int Loyalty { get { return Value("Loyalty"); } }
        public int Pressure { get { return Value("Pressure"); } }
        public int Professional { get { return Value("Professional"); } }
        public int Sportsmanship { get { return Value("Sportsmanship"); } }
        public int Temperament { get { return Value("Temperament"); } }
        public int Controversy { get { return Value("Controversy"); } }
    }
    public sealed class Positions : PlayerFields
    {
        internal Positions(Mapping m, Func<int> a, int d) : base(m,a,1,new Dictionary<string,string> {
            {"Attacker","PositionOffsets.Attacker"},
            {"AttackingMidfielder","PositionOffsets.AttackingMidfielder"},
            {"Centre","PositionOffsets.Centre"},
            {"Defender","PositionOffsets.Defender"},
            {"DefensiveMidfielder","PositionOffsets.DefensiveMidfielder"},
            {"FreeRole","PositionOffsets.FreeRole"},
            {"Goalkeeper","PositionOffsets.Goalkeeper"},
            {"Left","PositionOffsets.Left"},
            {"Midfielder","PositionOffsets.Midfielder"},
            {"Right","PositionOffsets.Right"},
            {"Sweeper","PositionOffsets.Sweeper"},
            {"WingBack","PositionOffsets.WingBack"}
        }) {}
        public int Attacker { get { return Value("Attacker"); } }
        public int AttackingMidfielder { get { return Value("AttackingMidfielder"); } }
        public int Centre { get { return Value("Centre"); } }
        public int Defender { get { return Value("Defender"); } }
        public int DefensiveMidfielder { get { return Value("DefensiveMidfielder"); } }
        public int FreeRole { get { return Value("FreeRole"); } }
        public int Goalkeeper { get { return Value("Goalkeeper"); } }
        public int Left { get { return Value("Left"); } }
        public int Midfielder { get { return Value("Midfielder"); } }
        public int Right { get { return Value("Right"); } }
        public int Sweeper { get { return Value("Sweeper"); } }
        public int WingBack { get { return Value("WingBack"); } }
    }
    public sealed class NewPositions : PlayerFields
    {
        internal NewPositions(Mapping m, Func<int> a, int d) : base(m,a,1,new Dictionary<string,string> {
            {"AttackerCentral","PositionOffsets.NewAttCentre"},
            {"AttackingMidCentral","PositionOffsets.NewAttMidCentre"},
            {"AttackingMidLeft","PositionOffsets.NewAttMidLeft"},
            {"AttackingMidRight","PositionOffsets.NewAttMidRight"},
            {"DefenderCentral","PositionOffsets.NewDefCentre"},
            {"DefenderLeft","PositionOffsets.NewDefLeft"},
            {"DefenderRight","PositionOffsets.NewDefRight"},
            {"DefensiveMidfielderCentral","PositionOffsets.NewDefMidCentre"},
            {"MidfielderCentral","PositionOffsets.NewMidCentre"},
            {"MidfielderLeft","PositionOffsets.NewMidLeft"},
            {"MidfielderRight","PositionOffsets.NewMidRight"},
            {"WingBackLeft","PositionOffsets.NewWingBackLeft"},
            {"WingBackRight","PositionOffsets.NewWingBackRight"}
        }) {}
        public int AttackerCentral { get { return Value("AttackerCentral"); } }
        public int AttackingMidCentral { get { return Value("AttackingMidCentral"); } }
        public int AttackingMidLeft { get { return Value("AttackingMidLeft"); } }
        public int AttackingMidRight { get { return Value("AttackingMidRight"); } }
        public int DefenderCentral { get { return Value("DefenderCentral"); } }
        public int DefenderLeft { get { return Value("DefenderLeft"); } }
        public int DefenderRight { get { return Value("DefenderRight"); } }
        public int DefensiveMidfielderCentral { get { return Value("DefensiveMidfielderCentral"); } }
        public int MidfielderCentral { get { return Value("MidfielderCentral"); } }
        public int MidfielderLeft { get { return Value("MidfielderLeft"); } }
        public int MidfielderRight { get { return Value("MidfielderRight"); } }
        public int WingBackLeft { get { return Value("WingBackLeft"); } }
        public int WingBackRight { get { return Value("WingBackRight"); } }
    }
    public sealed class Attributes
    {
        public TechnicalAttributes Technical { get; private set; }
        public MentalAttributes Mental { get; private set; }
        public PhysicalAttributes Physical { get; private set; }
        public GoalKeeperAttributes GoalKeeper { get; private set; }
        public HiddenAttributes Hidden { get; private set; }
        internal Attributes(Mapping m, Func<int> a, int d)
        {
            Technical=new TechnicalAttributes(m,a,d);
            Mental=new MentalAttributes(m,a,d);
            Physical=new PhysicalAttributes(m,a,d);
            GoalKeeper=new GoalKeeperAttributes(m,a,d);
            Hidden=new HiddenAttributes(m,a,d);
        }
    }
    public class Player
    {
        readonly Mapping map;
        public int BaseAddress { get; private set; }
        public bool Dual { get; private set; }
        public int Divisor { get; private set; }
        public uint UID { get { return map.Uid(BaseAddress,Dual); } }
        public short CA { get { return map.Ability(BaseAddress,Dual?"PlayerStaff":"Player"); } }
        public short PA { get { return map.Ability(BaseAddress,Dual?"PlayerStaff":"Player",true); } }
        // PlayerStaff has no confirmed relation descriptor for its own base.
        public PlayerRelations Relations { get { return Dual ? null : PlayerRelations.Read(map, BaseAddress); } }
        public PlayerContract Contract { get { return PlayerContract.At(map,map.Contract(BaseAddress,false,Dual)); } }
        public PlayerContract LoanContract { get { return PlayerContract.At(map,map.Contract(BaseAddress,true,Dual)); } }
        public bool HasContract { get { return Contract!=null; } }
        public bool HasLoanContract { get { return LoanContract!=null; } }
        int ContractSlot { get { return checked(BaseAddress+map.Offset("PlayerOffsets.ContractAddress")); } }
        public byte? NumberOfContracts { get { return Dual ? (byte?)null : map.Byte(checked(ContractSlot+4)); } }
        public byte? FutureTransferStatus { get { return Dual ? (byte?)null : map.Byte(checked(ContractSlot+20)); } }
        public PlayerContract FutureContract { get { return Dual ? null : PlayerContract.Future(map,ContractSlot); } }
        public IReadOnlyList<ContractClause> Clauses
        {
            get
            {
                if (Dual) return null;
                var contract=Contract;
                return contract==null ? null : contract.ReadClauses();
            }
        }
        public PlayerInfo Info { get; private set; }
        public Attributes Attributes { get; private set; }
        public Positions Positions { get; private set; }
        public NewPositions NewPositions { get; private set; }
        public Personality Personality { get; private set; }
        public Player(Mapping m,int b,int divisor=5) : this(m,b,divisor,false) {}
        protected Player(Mapping m,int b,int divisor,bool dual)
        {
            if(m==null) throw new ArgumentNullException("m");
            if(b<=0) throw new ArgumentOutOfRangeException("b");
            if(divisor!=1 && divisor!=5) throw new ArgumentOutOfRangeException("divisor");
            map=m; BaseAddress=b; Dual=dual; Divisor=divisor;
            Info=new PlayerInfo(m,this);
            Func<int> a=()=>map.Skills(BaseAddress,Dual);
            Attributes=new Attributes(m,a,divisor);
            Positions=new Positions(m,a,1);
            NewPositions=new NewPositions(m,a,1);
            Personality=new Personality(m,()=>map.Personality(BaseAddress,Dual),1);
        }
    }
    public sealed class PlayerStaff : Player
    {
        public PlayerStaff(Mapping m,int b,int divisor=5) : base(m,b,divisor,true) {}
    }
    public static class Players
    {
        public static IEnumerable<Player> Enumerate(Mapping m,int divisor=5)
        {
            foreach(int p in m.Collection("Staff"))
            {
                string kind=m.Kind(p);
                if(kind=="Player") yield return new Player(m,m.PersonBase(p),divisor);
                else if(kind=="PlayerStaff") yield return new PlayerStaff(m,m.PersonBase(p),divisor);
            }
        }
    }
}
