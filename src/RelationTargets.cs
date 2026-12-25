using System;
using System.Collections.Generic;

namespace FM09
{
    public interface IRelationTarget
    {
        int BaseAddress { get; }
        string DisplayedName { get; }
    }

    public sealed class Club : IRelationTarget
    {
        readonly Mapping map;
        public int BaseAddress { get; private set; }
        internal Club(Mapping map, int address) { this.map = map; BaseAddress = address; }
        public int ID { get { return (int)map.Raw(BaseAddress, "Club.get_ID"); } }
        public string Name { get { return map.Name(checked(BaseAddress + map.Offset("ClubOffsets.Name"))); } }
        public string ShortName { get { return map.Name(checked(BaseAddress + map.Offset("ClubOffsets.ShortName"))); } }
        public string DisplayedName
        {
            get { string name = ShortName; return name.Length == 0 ? Name : name; }
        }
    }

    public sealed class Team : IRelationTarget
    {
        readonly Mapping map;
        public int BaseAddress { get; private set; }
        internal Team(Mapping map, int address) { this.map = map; BaseAddress = address; }
        // TeamOffsets.Id is present, but Team has no get_ID in this build.
        public int IdRaw { get { return map.Int(checked(BaseAddress + map.Offset("TeamOffsets.Id"))); } }
        public sbyte Type { get { return (sbyte)map.Raw(BaseAddress, "Team.get_Type"); } }
        public int ClubAddress { get { return (int)map.Raw(BaseAddress, "Team.get_ClubAddress"); } }
        public Club Club
        {
            get { int p = ClubAddress; return p > 0 ? new Club(map, p) : null; }
        }
        public string DisplayedName { get { var club = Club; return club == null ? "" : club.DisplayedName; } }
    }

    public sealed class Staff : IRelationTarget
    {
        readonly Mapping map;
        public int BaseAddress { get; private set; }
        internal Staff(Mapping map, int address) { this.map = map; BaseAddress = address; }
        public uint ID { get { return (uint)map.Raw(BaseAddress, "Staff.get_ID"); } }
        string Name(string field) { return map.Name(checked(BaseAddress + map.Offset("StaffOffsets." + field)), true); }
        public string FirstName { get { return Name("FirstName"); } }
        public string LastName { get { return Name("LastName"); } }
        public string Nickname { get { return Name("Nickname"); } }
        public string DisplayedName
        {
            get { string nick = Nickname; return nick == "" ? FirstName + " " + LastName : nick; }
        }
    }

    public sealed class Person : IRelationTarget
    {
        public int BaseAddress { get; private set; }
        public string Kind { get; private set; }
        public Player Player { get; private set; }
        public PlayerStaff PlayerStaff { get { return Player as PlayerStaff; } }
        public Staff Staff { get; private set; }
        public uint UID { get { return Player == null ? Staff.ID : Player.UID; } }
        public string DisplayedName { get { return Player == null ? Staff.DisplayedName : Player.Info.DisplayedName; } }

        private Person(Mapping map, int address, string kind)
        {
            BaseAddress = address;
            Kind = kind;
            if (kind == "Staff") Staff = new Staff(map, address);
            else if (kind == "PlayerStaff") Player = new PlayerStaff(map, address);
            else Player = new Player(map, address);
        }

        internal static Person At(Mapping map, int pointer)
        {
            if (pointer <= 0) return null;
            string kind = map.Kind(pointer);
            if (kind != "Player" && kind != "Staff" && kind != "PlayerStaff") return null;
            int address = Mapping.AdjustPersonBase(pointer, kind);
            return address > 0 ? new Person(map, address, kind) : null;
        }
    }

    // Optional index for repeated lookups. Rebuild after loading a different save.
    public sealed class RelationPersonIndex
    {
        readonly Mapping map;
        readonly Dictionary<int,int> pointers = new Dictionary<int,int>();

        public RelationPersonIndex(Mapping map) : this(map, map.Collection("Staff")) {}

        public RelationPersonIndex(Mapping map, IEnumerable<int> people)
        {
            this.map = map;
            foreach (int pointer in people)
            {
                if (pointer <= 0) continue;
                string kind = map.Kind(pointer);
                if (kind == "Player" || kind == "Staff" || kind == "PlayerStaff")
                    Add(pointer, pointer);
                // PlayerStaff inherits Player.get_AddressUsedInGame (0600045A).
                if (kind == "PlayerStaff") Add(checked(pointer + 236), pointer);
            }
        }

        void Add(int key, int pointer)
        {
            int prior;
            if (pointers.TryGetValue(key, out prior) && prior != pointer)
                pointers[key] = 0; // ambiguous
            else pointers[key] = pointer;
        }

        internal Person Resolve(Mapping source, int address)
        {
            if (source != map) throw new ArgumentException("Índice de outro mapeamento");
            int pointer;
            return pointers.TryGetValue(address, out pointer) ? Person.At(map, pointer) : null;
        }
    }
}
