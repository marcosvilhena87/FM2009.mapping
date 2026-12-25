using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;

namespace FM09
{
    public enum RelationObjectType : byte
    {
        Club = 1, Country = 2, Person = 3, FormedClub = 4, Team = 5
    }

    public enum RelationType : byte
    {
        LikesPerson = 1, DislikesPerson = 2, LikesClub = 3, DislikesClub = 4,
        RivalClub = 5, OtherNationality = 9, LikesCountry = 70, FormedAtClub = 72
    }

    public enum RelationType2 : byte { Other = 0, Legend = 79, EligibleForNation = 80 }

    // Live view of one eight-byte record. Unknown enum values retain their raw bytes.
    public sealed class PlayerRelation
    {
        readonly Mapping map;
        public int BaseAddress { get; private set; }
        internal PlayerRelation(Mapping map, int address)
        {
            this.map = map;
            BaseAddress = address;
        }

        public int ObjectAddress { get { return map.Int(BaseAddress); } }
        public RelationObjectType ObjectType { get { return (RelationObjectType)map.Byte(BaseAddress + 4); } }
        public RelationType2 Type2 { get { return (RelationType2)map.Byte(BaseAddress + 5); } }
        public RelationType Type { get { return (RelationType)map.Byte(BaseAddress + 6); } }
        public byte Value { get { return map.Byte(BaseAddress + 7); } }
        public bool IsLegend { get { return Type2 == RelationType2.Legend; } }
        public bool IsEligibleForNation
        {
            get { return ObjectType == RelationObjectType.Country && Type2 == RelationType2.EligibleForNation; }
        }
        public Person Person
        {
            get { return ObjectType == RelationObjectType.Person ? FM09.Person.At(map, ObjectAddress) : null; }
        }
        public Team Team
        {
            get
            {
                var kind = ObjectType;
                if (kind != RelationObjectType.Team && kind != RelationObjectType.FormedClub) return null;
                int address = ObjectAddress;
                return address > 0 ? new Team(map, address) : null;
            }
        }
        public Club Club
        {
            get
            {
                if (ObjectType == RelationObjectType.Club)
                {
                    int address = ObjectAddress;
                    return address > 0 ? new Club(map, address) : null;
                }
                var team = Team;
                return team == null ? null : team.Club;
            }
        }
        public IRelationTarget Resolve(RelationPersonIndex people = null)
        {
            switch (ObjectType)
            {
                case RelationObjectType.Person: return people == null ? Person : people.Resolve(map, ObjectAddress);
                case RelationObjectType.Club: return Club;
                case RelationObjectType.Team:
                case RelationObjectType.FormedClub: return Team;
                case RelationObjectType.Country: return Nation;
                default: return null;
            }
        }
        public Nation Nation
        {
            get { return ObjectType == RelationObjectType.Country ? FM09.Nation.At(map, ObjectAddress) : null; }
        }
    }

    public sealed class PlayerRelations : ReadOnlyCollection<PlayerRelation>
    {
        private PlayerRelations(List<PlayerRelation> entries) : base(entries) {}

        // Player.get_RelationsAddress, get_RelationsTotal and get_Relations.
        internal static PlayerRelations Read(Mapping map, int player)
        {
            var entries = new List<PlayerRelation>();
            int slot = checked(player + map.Offset("PlayerOffsets.RelationsAddress"));
            if (slot > int.MaxValue - 3) throw new InvalidDataException("Slot de relações inválido");
            int descriptor = map.Int(slot);
            if (descriptor == 0) return new PlayerRelations(entries);
            if (descriptor < 0) throw new InvalidDataException("Descritor de relações inválido");
            int count = map.Byte(checked(descriptor + 4));
            if (count >= 100) return null;
            if (count == 0) return new PlayerRelations(entries);
            int start = map.Int(descriptor);
            if (start <= 0 || start > int.MaxValue - (8 * count - 1))
                throw new InvalidDataException("Intervalo de relações inválido");
            for (int i = 0; i < count; i++)
                entries.Add(new PlayerRelation(map, start + 8 * i));
            return new PlayerRelations(entries);
        }

        // Pairs from userRelation.fillCombo (06000AF6). Keep order and duplicates.
        public IEnumerable<PlayerRelation> Find(RelationObjectType target, RelationType type)
        {
            return this.Where(r => r.ObjectType == target && r.Type == type && r.ObjectAddress > 0);
        }

        public IEnumerable<PlayerRelation> FavoritePeople { get { return Find(RelationObjectType.Person, RelationType.LikesPerson); } }
        public IEnumerable<PlayerRelation> DislikedPeople { get { return Find(RelationObjectType.Person, RelationType.DislikesPerson); } }
        public IEnumerable<PlayerRelation> FavoriteClubs { get { return Find(RelationObjectType.Club, RelationType.LikesClub); } }
        public IEnumerable<PlayerRelation> DislikedClubs { get { return Find(RelationObjectType.Club, RelationType.DislikesClub); } }
        public IEnumerable<PlayerRelation> RivalClubs { get { return Find(RelationObjectType.Club, RelationType.RivalClub); } }
        public IEnumerable<PlayerRelation> FormationClubs { get { return Find(RelationObjectType.FormedClub, RelationType.FormedAtClub); } }
        public IEnumerable<PlayerRelation> FavoriteCountries { get { return Find(RelationObjectType.Country, RelationType.LikesCountry); } }
        public IEnumerable<PlayerRelation> OtherNationalities { get { return Find(RelationObjectType.Country, RelationType.OtherNationality); } }
        public IEnumerable<PlayerRelation> EligibleNations
        {
            get { return this.Where(r => r.IsEligibleForNation && r.ObjectAddress > 0); }
        }
    }
}
