using System;
using System.Collections.Generic;
using System.Linq;

namespace FM09
{
    // Raw and converted views share the same read-only source.
    public sealed class PlayerInfo
    {
        readonly Mapping map;
        readonly Player player;
        internal PlayerInfo(Mapping map, Player player) { this.map=map; this.player=player; }
        string Prefix { get { return player.Dual?"PlayerStaff":"Player"; } }
        object Raw(string name) { return map.Raw(player.BaseAddress,Prefix+".get_"+name); }
        int Slot(string name) { return checked(player.BaseAddress+map.Offset(Prefix+"Offsets."+name)); }
        public uint UID { get { return player.UID; } }
        public short CA { get { return player.CA; } }
        public short PA { get { return player.PA; } }
        public string FirstName { get { return map.Name(Slot("FirstName"),true); } }
        public string LastName { get { return map.Name(Slot("LastName"),true); } }
        public string Nickname { get { return map.Name(Slot("Nickname"),true); } }
        public string FullName { get { return FirstName + " " + LastName; } }
        public string AllNames { get { return FullName + " " + Nickname; } }
        public string DisplayedName
        {
            get
            {
                string nickname = Nickname;
                return nickname == "" ? FullName : nickname;
            }
        }
        public override string ToString() { return DisplayedName; }

        public int NationAddress { get { return (int)Raw("NationAddress"); } }
        public int CityOfBirthAddress { get { return (int)Raw("CityOfBirth"); } }
        public Nation Nation { get { return FM09.Nation.At(map, NationAddress); } }
        public City CityOfBirth
        {
            get
            {
                int address = CityOfBirthAddress;
                return address > 0 ? new City(map, address) : null;
            }
        }
        public Nation CountryOfBirth
        {
            get
            {
                City city = CityOfBirth;
                return city == null ? null : city.Nation;
            }
        }

        // null means unsupported for PlayerStaff or outside the editor's list limit.
        public IReadOnlyList<Nation> OtherNationalities
        {
            get
            {
                var relations = player.Relations;
                if (relations == null) return null;
                return relations.OtherNationalities.Select(r => r.Nation).Where(n => n != null).ToList().AsReadOnly();
            }
        }
        public bool? DeclaredForNation
        {
            get { return player.Dual ? (bool?)null : (byte)Raw("DeclaredForNation") == 1; }
        }
        public short[] BornRaw { get { return (short[])Raw("Born"); } }
        public short[] JoinedClubDateRaw { get { return player.Dual?null:(short[])Raw("JoinedClubDate"); } }
        public short[] JoinedCountryRaw { get { return player.Dual?null:(short[])Raw("JoinedCountry"); } }
        public int ValueRaw { get { return (int)Raw("Value"); } }
        public int AskValueRaw { get { return (int)Raw("AskValue"); } }
        public DateTime Born { get { return PlayerConversions.DecodeDate(BornRaw); } }
        public DateTime? JoinedClubDate { get { return player.Dual ? (DateTime?)null : PlayerConversions.DecodeDate(JoinedClubDateRaw); } }
        public DateTime? JoinedCountry { get { return player.Dual ? (DateTime?)null : PlayerConversions.DecodeDate(JoinedCountryRaw); } }
        public DateTime IngameDate
        {
            get
            {
                int address = map.Root("CurrentDateTime");
                return PlayerConversions.DecodeDate(map.Short(address), map.Short(checked(address + 2)));
            }
        }
        public int Age { get { return AgeOn(IngameDate); } }
        public int AgeOn(DateTime date)
        {
            return player.Dual ? PlayerConversions.PlayerStaffAge(Born, date)
                               : PlayerConversions.PlayerAge(Born, date);
        }
        public int Value(GameCurrency currency) { return PlayerConversions.ToDisplayCurrency(ValueRaw, currency); }
        public int AskValue(GameCurrency currency) { return PlayerConversions.ToDisplayCurrency(AskValueRaw, currency); }
        public short Fitness { get { return (short)Raw("Fitness"); } }
        public short Condition { get { return (short)Raw("Condition"); } }
        public short Jadeness { get { return (short)Raw("Jadeness"); } }
        public short? GameCondition { get { return player.Dual?(short?)null:(short)Math.Round((Condition*0.86+Fitness*0.14)/100.0); } }
        public byte Height { get { return (byte)Raw("Height"); } }
        public byte Weight { get { return (byte)Raw("Weight"); } }
        public byte Morale { get { return (byte)Raw("Morale"); } }
        public short WorldReputation { get { return (short)Raw("WorldReputation"); } }
        public short CurrentReputation { get { return (short)Raw("CurrentReputation"); } }
        public short HomeReputation { get { return (short)Raw("HomeReputation"); } }
        public byte IntCaps { get { return (byte)Raw("IntCaps"); } }
        public byte IntGoals { get { return (byte)Raw("IntGoals"); } }
        public byte U21Caps { get { return (byte)Raw("U21Caps"); } }
        public byte U21Goals { get { return (byte)Raw("U21Goals"); } }
        public byte? SkinColour { get { return player.Dual?(byte?)null:(byte)Raw("SkinColour"); } }
        public byte? HairColourRaw { get { return player.Dual?(byte?)null:(byte)Raw("HairColour"); } }
        public int? PlayerSID { get { return player.Dual?(int?)null:(int)Raw("PlayerSID"); } }
    }
}
